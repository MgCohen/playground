using Orchestrator.Store;
using Orchestrator.Store.Local;

namespace Orchestrator.Cli;

/// <summary>orch store: the store root, and the migration of the old store in the checkout to the default store root (H4).</summary>
public static class StoreCommands
{
    public static int Store(CommandContext c)
    {
        var word = c.Args.Positional.Count < 2 ? "root" : c.Args.Positional[1];
        if (word is "archive" or "size" && !StoreArchive.IsLocal(c.Store.Root))
            throw new UsageException($"orch store {word} works only on a store folder, not on {c.Store.Root}");
        return word switch
        {
            "root" => Root(c),
            "migrate" => Migrate(c),
            "upgrade" => Upgrade(c),
            "archive" => Archive(c),
            "size" => Size(c),
            _ => throw new UsageException($"unknown store command {word}: use root, migrate, upgrade, archive or size"),
        };
    }

    /// <summary>
    /// Upgrades the store from version 1 or 2 to version 3: meta.json and control.json of each session become the registry
    /// entry session.json. The old files stay as a backup. A store of version 1 also gets the history mark of its envelopes.
    /// </summary>
    static int Upgrade(CommandContext c)
    {
        var repos = c.Store.Repositories;
        var now = DateTimeOffset.UtcNow;
        var live = StoreUpgrade.LiveSessions(repos, now);
        if (live.Count > 0 && !c.Args.Flag("force"))
        {
            c.Output.WriteLine($"No upgrade: {live.Count} session(s) have a heartbeat in the last {StoreUpgrade.LiveWindow.TotalSeconds:0} s ({string.Join(", ", live.Take(5))}). Stop the supervisor, the tray and these sessions, then run the upgrade again (--force skips this check). Nothing changed.");
            return 1;
        }
        var dry = c.Args.Flag("dry-run");
        var result = StoreUpgrade.ToVersion3(repos, now, c.Provider.Name, dry);
        foreach (var line in result.Lines) c.Output.WriteLine($"  {line}");
        if (result.From == 3) return 0;
        c.Output.WriteLine(dry
            ? $"Dry run: the upgrade makes {result.Entries} registry entries in {repos.Location}. Nothing changed."
            : $"Upgraded {repos.Location} to version 3: {result.Entries} registry entries. meta.json and control.json stay as a backup. Restart the supervisor.");
        return 0;
    }

    /// <summary>The default age of the files that <c>orch store archive</c> moves (FX2).</summary>
    public const int ArchiveDays = 7;

    /// <summary>
    /// Moves old files into <c>&lt;store&gt;-archive/&lt;month&gt;.zip</c>: the day folders of the envelopes and bodies,
    /// the mirror files of the sessions, and the sessions archived before the cut. It keeps the envelopes of open
    /// questions and the last report and update of each session that is not archived. Safe to stop and run again.
    /// </summary>
    static int Archive(CommandContext c)
    {
        var days = int.TryParse(c.Args.Option("days"), out var d) && d >= 1 ? d : ArchiveDays;
        var dry = c.Args.Flag("dry-run");
        var root = c.Store.Root;
        var cut = DateTimeOffset.UtcNow.AddDays(-days);
        var archived = new Dictionary<string, DateTimeOffset>();
        var keep = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in c.Store.AllSessions())
        {
            var entry = c.Store.Session(id);
            if (entry.Lifecycle.Phase == Core.Contract.ControlStates.Archived)
            {
                if (DateTimeOffset.TryParse(entry.Lifecycle.At, out var at) && at < cut) archived[id] = at;
                continue;
            }
            foreach (var kind in new[] { Core.Events.EventKinds.Report, Core.Events.EventKinds.Update })
                if (c.Store.LastPost(id, kind) is { } last) Keep(keep, last);
        }
        var open = c.Store.OpenDecisions().Select(q => q.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var e in c.Store.Events.All().Where(e => open.Contains(e.Id) || e.Thread is { } t && open.Contains(t))) Keep(keep, e);
        var kept = new List<string>();
        var items = StoreArchive.Plan(root, cut, archived, keep, kept);
        var result = StoreArchive.Run(root, items, kept, dry, line => c.Output.WriteLine($"  {line}"));
        var months = string.Join(", ", result.Moved.Select(m => $"{m.Key} {m.Value}"));
        c.Output.WriteLine(dry
            ? $"Dry run: the archive moves {items.Count} files older than {days} days into {result.Folder} ({months}). {kept.Count} old files stay (open questions, last reports). Nothing changed."
            : $"Moved {result.Total} files older than {days} days into {result.Folder} ({months}). {kept.Count} old files stay (open questions, last reports). orch read finds an archived envelope in the zip.");
        foreach (var line in StoreHealth.Measure(root).Warnings()) c.Output.WriteLine($"Warning: {line}");
        return 0;
    }

    static void Keep(HashSet<string> keep, Core.Events.Event e)
    {
        keep.Add($"{Core.Contract.StoreFiles.Events}/{LocalEventRepository.Day(long.Parse(e.Id.Split('-')[0]))}/{e.Id}.json");
        if (!string.IsNullOrEmpty(e.Body)) keep.Add(e.Body.Replace('\\', '/'));
    }

    /// <summary>orch store size: the store alarm (FX2). Exit 1 when a limit is passed.</summary>
    static int Size(CommandContext c)
    {
        var size = StoreHealth.Measure(c.Store.Root);
        c.Output.WriteLine($"{c.Store.Root}: {size.Line}. Limits: {StoreSize.FileLimit:N0} files, {StoreSize.DayLimit:N0} events in one day.");
        foreach (var line in size.Warnings()) c.Output.WriteLine($"Warning: {line}");
        return size.Warnings().Count == 0 ? 0 : 1;
    }

    /// <summary>The newest old default store root that holds a store: %LOCALAPPDATA%\orch\store, then the checkout store.</summary>
    public static string? OldStore() => Home.OldStoreRoots().FirstOrDefault(StoreMigration.IsStore);

    static int Root(CommandContext c)
    {
        c.Output.WriteLine(c.Store.Root);
        if (!c.Store.Repositories.Exists() && OldStore() is { } old)
            c.Output.WriteLine($"This store does not exist. The old store {old} exists: run orch store migrate --from \"{old}\".");
        return 0;
    }

    /// <summary>Copies the old store to the store root, checks the copy, and tells what to do with the old folder. It deletes nothing.</summary>
    static int Migrate(CommandContext c)
    {
        var from = Path.GetFullPath(c.Args.Option("from") ?? OldStore() ?? Home.OldStoreRoot());
        var to = Path.GetFullPath(c.Args.Option("to") ?? c.Store.Root);
        if (StoreMigration.Refuse(from, to) is { } reason)
        {
            c.Output.WriteLine($"No migration: {reason}. Nothing changed.");
            return 1;
        }
        var now = DateTimeOffset.UtcNow;
        var live = StoreMigration.LiveSessions(from, now);
        if (live.Count > 0 && !c.Args.Flag("force"))
        {
            c.Output.WriteLine($"No migration: {live.Count} session(s) of {from} have a heartbeat in the last {StoreMigration.LiveWindow.TotalSeconds:0} s ({string.Join(", ", live.Take(5))}). They still write to the old store. Stop the supervisor, the tray and these sessions, then run the migration again (--force skips this check). Nothing changed.");
            return 1;
        }
        if (c.Args.Flag("dry-run"))
        {
            c.Output.WriteLine($"Dry run: the migration copies {from} to {to}. Nothing changed.");
            return 0;
        }
        var result = StoreMigration.Copy(from, to, now);
        if (!result.Ok)
        {
            c.Output.WriteLine($"The check of the copy failed: {result.Differences.Count} difference(s). The target {to} was not made. The source did not change.");
            foreach (var difference in result.Differences.Take(10)) c.Output.WriteLine($"  {difference}");
            c.Output.WriteLine($"The partial copy is in {StoreMigration.TempOf(to)}. Stop each writer of the old store, delete that copy, and run the migration again.");
            return 1;
        }
        c.Output.WriteLine($"Copied {result.Files} files ({result.Bytes:N0} bytes) from {from} to {to}. The check found no difference.");
        if (result.SetAside is { } aside) c.Output.WriteLine($"The target had a fresh store with no data (only version.json and policy.json). It is now in {aside}. Delete that folder when you like.");
        c.Output.WriteLine("The old store did not change. Next steps:");
        c.Output.WriteLine($"  1. Remove ORCH_STORE where it names {from}, or set it to {to}.");
        c.Output.WriteLine("  2. Run install.ps1 again: the tray shortcut then names the new store.");
        c.Output.WriteLine("  3. Start the supervisor and the tray, and run orch doctor.");
        c.Output.WriteLine($"  4. When the new store works, move {from} out of the checkout as a backup (a git clean -fdx deletes it). Do not delete it before the check of step 3.");
        return 0;
    }
}
