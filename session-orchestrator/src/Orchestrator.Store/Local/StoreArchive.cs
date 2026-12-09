using System.IO.Compression;
using Orchestrator.Core.Contract;

namespace Orchestrator.Store.Local;

/// <summary>One file of the store that the archive moves: its path in the store, and the month zip that gets it.</summary>
public sealed record ArchiveItem(string Path, string Month);

/// <summary>The result of an archive run: the moved files for each month, and the files that stay with the reason.</summary>
public sealed record ArchiveResult(IReadOnlyDictionary<string, int> Moved, IReadOnlyList<string> Kept, string Folder)
{
    public int Total => Moved.Values.Sum();
}

/// <summary>
/// The store archive (FX2): moves old files of the store into <c>&lt;store&gt;-archive/&lt;yyyy-MM&gt;.zip</c>. It deletes
/// no data: a file leaves the store only after the zip has it with the same bytes.
/// </summary>
/// <remarks>
/// A run is safe to stop and run again. For each month it writes a new zip next to the old one (<c>.zip.new</c>),
/// checks it, and only then replaces the old zip and deletes the moved files. A stop before the replace leaves the
/// store and the old zip as they were. A stop after the replace leaves files that the zip already has: the next
/// run finds the same bytes in the zip and deletes them.
/// </remarks>
public static class StoreArchive
{
    /// <summary>The archive folder of a store root: <c>%LOCALAPPDATA%\orch\store</c> gives <c>%LOCALAPPDATA%\orch\store-archive</c>.</summary>
    public static string FolderOf(string root) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + "-archive";

    /// <summary>True for a store folder; false for the store API of a supervisor or a Notion store.</summary>
    public static bool IsLocal(string root) => !root.Contains("://", StringComparison.Ordinal) && !root.StartsWith("notion:", StringComparison.Ordinal);

    public static string Month(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM");

    /// <summary>
    /// The files to move. <paramref name="archivedSessions"/>: the sessions with the phase archived before the cut,
    /// with the archive time. <paramref name="keep"/>: store paths that stay (the envelopes and bodies of open
    /// questions and of the last report of each session that is not archived).
    /// </summary>
    public static IReadOnlyList<ArchiveItem> Plan(string root, DateTimeOffset cut, IReadOnlyDictionary<string, DateTimeOffset> archivedSessions, ISet<string> keep, List<string> kept)
    {
        var items = new List<ArchiveItem>();
        var cutDay = cut.UtcDateTime.ToString("yyyy-MM-dd");
        foreach (var area in new[] { StoreFiles.Events, StoreFiles.Bodies })
        {
            var folder = Path.Combine(root, area);
            foreach (var day in Files.Names(folder).Where(d => Directory.Exists(Path.Combine(folder, d)) && string.CompareOrdinal(d, cutDay) < 0))
                foreach (var name in Files.Names(Path.Combine(folder, day)))
                {
                    var path = $"{area}/{day}/{name}";
                    if (keep.Contains(path)) kept.Add(path);
                    else items.Add(new ArchiveItem(path, day[..7]));
                }
        }
        var sessions = Path.Combine(root, StoreFiles.Sessions);
        foreach (var id in Files.Names(sessions).Where(id => Directory.Exists(Path.Combine(sessions, id))))
        {
            if (archivedSessions.TryGetValue(id, out var at))
            {
                var month = Month(at);
                items.AddRange(Under(root, $"{StoreFiles.Sessions}/{id}").Select(p => new ArchiveItem(p, month)));
                continue;
            }
            var mirror = Path.Combine(sessions, id, StoreFiles.Mirror);
            foreach (var name in Files.Names(mirror))
                if (MirrorTime(name) is { } time && time < cut)
                    items.Add(new ArchiveItem($"{StoreFiles.Sessions}/{id}/{StoreFiles.Mirror}/{name}", Month(time)));
        }
        return items;
    }


    static DateTimeOffset? MirrorTime(string name) =>
        long.TryParse(name.Split('-')[0], out var ms) ? DateTimeOffset.FromUnixTimeMilliseconds(ms) : null;

    static IEnumerable<string> Under(string root, string relative) =>
        Directory.EnumerateFiles(Path.Combine(root, relative), "*", SearchOption.AllDirectories)
            .Select(full => Path.GetRelativePath(root, full).Replace('\\', '/'));

    /// <summary>Moves the items into their month zips. With <paramref name="dryRun"/> it only counts.</summary>
    public static ArchiveResult Run(string root, IReadOnlyList<ArchiveItem> items, List<string> kept, bool dryRun, Action<string>? progress = null)
    {
        var folder = FolderOf(root);
        var moved = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var month in items.GroupBy(i => i.Month).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var paths = month.Select(i => i.Path).Distinct().ToList();
            if (dryRun)
            {
                moved[month.Key] = paths.Count;
                continue;
            }
            Directory.CreateDirectory(folder);
            var count = MoveMonth(root, Path.Combine(folder, $"{month.Key}.zip"), paths, kept);
            moved[month.Key] = count;
            progress?.Invoke($"{month.Key}: {count} files into {Path.Combine(folder, month.Key + ".zip")}");
        }
        if (!dryRun) RemoveEmptyFolders(root, items);
        return new ArchiveResult(moved, kept, folder);
    }

    static int MoveMonth(string root, string zip, List<string> paths, List<string> kept)
    {
        var next = zip + ".new";
        if (File.Exists(next)) File.Delete(next);
        var done = new List<string>();
        using (var target = ZipFile.Open(next, ZipArchiveMode.Create))
        {
            var old = File.Exists(zip) ? ZipFile.OpenRead(zip) : null;
            using (old)
            {
                var inOld = old?.Entries.ToDictionary(e => e.FullName, StringComparer.Ordinal) ?? [];
                foreach (var entry in inOld.Values) Copy(entry, target);
                foreach (var path in paths)
                {
                    var source = Path.Combine(root, path);
                    if (Read(source) is not { } bytes) continue;
                    if (inOld.TryGetValue(path, out var existing))
                    {
                        if (Same(existing, bytes)) done.Add(path);
                        else kept.Add($"{path} (the zip has another file with this name)");
                        continue;
                    }
                    var entry = target.CreateEntry(path, CompressionLevel.Fastest);
                    entry.LastWriteTime = File.GetLastWriteTime(source);
                    using (var stream = entry.Open()) stream.Write(bytes);
                    done.Add(path);
                }
            }
        }
        Check(next, root, done);
        File.Move(next, zip, overwrite: true);
        foreach (var path in done) Files.Delete(Path.Combine(root, path));
        return done.Count;
    }

    static void Copy(ZipArchiveEntry entry, ZipArchive target)
    {
        var copy = target.CreateEntry(entry.FullName, CompressionLevel.Fastest);
        copy.LastWriteTime = entry.LastWriteTime;
        using var from = entry.Open();
        using var to = copy.Open();
        from.CopyTo(to);
    }

    /// <summary>Reads the new zip again: each moved file must be in it with the same bytes, else nothing moves.</summary>
    static void Check(string zip, string root, List<string> done)
    {
        using var read = ZipFile.OpenRead(zip);
        var entries = read.Entries.ToDictionary(e => e.FullName, StringComparer.Ordinal);
        foreach (var path in done)
            if (!entries.TryGetValue(path, out var entry) || Read(Path.Combine(root, path)) is not { } bytes || !Same(entry, bytes))
                throw new InvalidDataException($"the check of {zip} failed for {path}. The store did not change. Delete {zip} and run the archive again.");
    }

    static bool Same(ZipArchiveEntry entry, byte[] bytes)
    {
        if (entry.Length != bytes.Length) return false;
        using var stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.GetBuffer().AsSpan(0, (int)memory.Length).SequenceEqual(bytes);
    }

    static byte[]? Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    static void RemoveEmptyFolders(string root, IReadOnlyList<ArchiveItem> items)
    {
        var folders = items.Select(i => Path.GetDirectoryName(Path.Combine(root, i.Path))!).Distinct()
            .OrderByDescending(f => f.Length).ToList();
        foreach (var folder in folders)
            for (var current = folder; current.Length > root.Length && Directory.Exists(current) && !Directory.EnumerateFileSystemEntries(current).Any(); current = Path.GetDirectoryName(current)!)
                Directory.Delete(current);
    }

    /// <summary>
    /// Finds a store file in the archive: the month zips, newest first. Null when no zip has it.
    /// <paramref name="path"/> is the store path, for example <c>events/2026-11-29/&lt;id&gt;.json</c>.
    /// </summary>
    public static (string Zip, string Text)? Find(string root, string path)
    {
        if (!IsLocal(root)) return null;
        var folder = FolderOf(root);
        if (!Directory.Exists(folder)) return null;
        foreach (var zip in Directory.EnumerateFiles(folder, "*.zip").OrderDescending(StringComparer.Ordinal))
        {
            using var read = ZipFile.OpenRead(zip);
            if (read.GetEntry(path) is not { } entry) continue;
            using var reader = new StreamReader(entry.Open());
            return (zip, reader.ReadToEnd());
        }
        return null;
    }

    /// <summary>True when the archive has files of this session: a read can then say where the session went.</summary>
    public static string? ZipOfSession(string root, string idPrefix)
    {
        if (!IsLocal(root)) return null;
        var folder = FolderOf(root);
        if (!Directory.Exists(folder)) return null;
        var prefix = $"{StoreFiles.Sessions}/{idPrefix}";
        foreach (var zip in Directory.EnumerateFiles(folder, "*.zip").OrderDescending(StringComparer.Ordinal))
        {
            using var read = ZipFile.OpenRead(zip);
            if (read.Entries.Any(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal))) return zip;
        }
        return null;
    }
}
