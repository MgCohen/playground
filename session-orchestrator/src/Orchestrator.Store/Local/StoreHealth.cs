using Orchestrator.Core.Contract;

namespace Orchestrator.Store.Local;

/// <summary>The size of a store: all files, and the envelopes of the largest day.</summary>
public sealed record StoreSize(int Files, string? BusiestDay, int BusiestDayEvents)
{
    /// <summary>The alarm limit of the files in the store (FX2).</summary>
    public const int FileLimit = 250_000;

    /// <summary>The alarm limit of the envelopes of one day (FX2).</summary>
    public const int DayLimit = 15_000;

    /// <summary>The warnings of the store alarm. Empty: the store is in its limits.</summary>
    public IReadOnlyList<string> Warnings()
    {
        var warnings = new List<string>();
        if (Files > FileLimit) warnings.Add($"the store has {Files:N0} files, more than {FileLimit:N0}. Run orch store archive.");
        if (BusiestDayEvents > DayLimit) warnings.Add($"the day {BusiestDay} has {BusiestDayEvents:N0} events, more than {DayLimit:N0}. Find the session that posts so much.");
        return warnings;
    }

    public string Line => $"{Files:N0} files; the busiest day {BusiestDay ?? "none"} has {BusiestDayEvents:N0} events";
}

/// <summary>
/// The store alarm and the supervisor live data of a local store (FX2). Only this folder touches store files
/// (see <c>ArchitectureTests</c>).
/// </summary>
public static class StoreHealth
{
    /// <summary>The file that the supervisor writes at each tick: the ISO time and the process id.</summary>
    public const string SupervisorHeartbeat = "supervisor/heartbeat.txt";

    /// <summary>Counts the files of the store and the envelopes of each day. A listing only: no file opens.</summary>
    public static StoreSize Measure(string root)
    {
        var files = Directory.Exists(root) ? Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Count() : 0;
        var events = Path.Combine(root, StoreFiles.Events);
        var busiest = Directory.Exists(events)
            ? Directory.EnumerateDirectories(events).Select(d => (Day: Path.GetFileName(d), Count: Directory.EnumerateFiles(d).Count()))
                .OrderByDescending(d => d.Count).FirstOrDefault()
            : default;
        return new StoreSize(files, busiest.Day, busiest.Count);
    }

    /// <summary>Writes the heartbeat of the supervisor: the time and the process id.</summary>
    public static void Beat(string root, DateTimeOffset now) =>
        Files.Write(Path.Combine(root, SupervisorHeartbeat), $"{now.UtcDateTime:O} {Environment.ProcessId}");

    /// <summary>The last heartbeat of the supervisor, with its process id. Null when there is no heartbeat file.</summary>
    public static (DateTimeOffset At, int? Pid)? LastBeat(string root)
    {
        if (Files.ReadText(Path.Combine(root, SupervisorHeartbeat)) is not { } text) return null;
        var parts = text.Trim().Split(' ');
        if (!DateTimeOffset.TryParse(parts[0], null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)) return null;
        return (at, parts.Length > 1 && int.TryParse(parts[1], out var pid) ? pid : null);
    }

    /// <summary>The time and the text of the last line of <c>supervisor/log.txt</c>. Reads only the end of the file.</summary>
    public static (DateTimeOffset At, string Line)? LastLogLine(string root)
    {
        var path = Path.Combine(root, StoreFiles.SupervisorLog);
        if (!File.Exists(path)) return null;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        stream.Seek(Math.Max(0, stream.Length - 4096), SeekOrigin.Begin);
        var tail = new StreamReader(stream).ReadToEnd();
        var line = tail.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        if (line is null) return null;
        var first = line.Split(' ')[0];
        var at = DateTimeOffset.TryParse(first, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed) ? parsed : new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
        return (at, line);
    }
}
