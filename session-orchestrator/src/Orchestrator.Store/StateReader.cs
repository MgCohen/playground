using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Core.Leases;
using Orchestrator.Core.Lifecycle;
using Orchestrator.Core.Stack;
using Orchestrator.Providers;

namespace Orchestrator.Store;

/// <summary>Reads the lifecycle facts of one session into a <see cref="Snapshot"/>, and reads and writes state.json.</summary>
public sealed class StateReader(FileStore store, IProvider? provider = null)
{
    readonly IProvider provider = provider ?? ProviderFactory.Default;

    /// <summary>The state file. <c>Invalid</c> is true when the file exists but is not valid JSON or names no known state.</summary>
    public (StateFile? File, bool Invalid) State(string id)
    {
        if (!store.Has(id, StoreFiles.State)) return (null, false);
        var file = store.ReadJson<StateFile>(id, StoreFiles.State);
        if (file is null || file.State is null) return (null, true);
        return (file, file.State != States.Unknown && !States.IsKnown(file.State));
    }

    /// <summary>The longest look back of a lifecycle query. Older envelopes changed the state long ago.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(24);

    public void Save(string id, StateFile file) => store.WriteJson(id, file, StoreFiles.State);

    /// <summary>One read of the store for one session. The supervisor gives the facts that only it knows.</summary>
    public Snapshot Read(string id, DateTimeOffset now, bool supervisorTurn, bool failedTurns)
    {
        var policy = store.Policy;
        var meta = store.Session(id);
        var lease = store.Lease(id);
        var beat = store.Heartbeat(id);
        var leaseSince = Times.Parse(lease.Since);
        var newest = beat is { } b && leaseSince is { } l ? (b > l ? b : l) : beat ?? leaseSince;
        var beatAge = newest is { } n ? now - n : (TimeSpan?)null;
        var fresh = beatAge is { } age && age.TotalSeconds < policy.Lifecycle.StaleSeconds;
        var status = store.Status(id);
        var running = supervisorTurn || status?.State == "running" && fresh;
        var turn = store.ReadJson<TurnMarker>(id, StoreFiles.Turn);
        var idleSince = Latest(status?.State == "idle" ? Times.Parse(status.At) : null, Times.Parse(turn?.Ended));
        var report = store.Report(id);
        var reportAt = Times.Parse(report?.At);
        var self = Parties.Session(id);
        // Bounded queries (review of PR #14, item 9): the own events of the hung window, the inputs after the report or the turn.
        var hung = TimeSpan.FromMinutes(policy.Lifecycle.HungMinutes + 1);
        var floor = now - Window;
        bool Own(Event e) => e.From == self || e.Kind == EventKinds.TurnStart && e.Session == id;
        // The hung window first; only when it is empty, the 24 h window. No event at all: null, not hung (a new turn).
        // The index by session gives only the envelopes of this session (finding B2-9).
        var lastOwn = store.Events.OfSession(id, now - hung).Where(Own).Select(e => Times.Parse(e.At)).Max()
            ?? store.Events.OfSession(id, floor).Where(Own).Select(e => Times.Parse(e.At)).Max();
        // FX4 case 5: a hung turn counts from the start of the turn. The quiet time of an idle session before the turn
        // (a turn that ended normally, a wait for the parent or for a background task) does not count.
        if (status?.State == "running") lastOwn = Latest(lastOwn, Times.Parse(status.At));
        bool InputAfter(DateTimeOffset? at) => at is { } t && store.Events.OfSession(id, t > floor ? t : floor).Any(e => e.To == self && store.IsDeliverable(e) && Times.Parse(e.At) > t);
        var undelivered = store.Undelivered(id);
        var openDecisions = store.OpenDecisions(id).Count;
        var latch = store.StopLatch(id);
        var appId = meta.Engine.AppId;
        // C3-F6: the app path (archive, Remote Control) is only for a session that is in the app: imported by the
        // supervisor, or enabled from an app session. An app record of a session with no import does not count.
        var app = appId is not null && meta.Engine.Imported == true ? provider.Read(appId) : new AppFacts(false, false);
        var inApp = app.InApp;
        return new Snapshot(now)
        {
            Timers = policy.Lifecycle,
            AutoArchive = policy.AutoArchive,
            Enabled = store.IsEnabled(id),
            Control = meta.Lifecycle.Phase,
            Started = meta.Lifecycle.Started == true,
            Running = running,
            StatusRunning = status?.State == "running",
            SupervisorTurn = supervisorTurn,
            Holder = lease.Holder,
            BeatAge = beatAge,
            ProcessAlive = lease.Holder == Holders.Live && lease.Pid is { } pid ? Processes.IsAlive(pid, lease.Started) : null,
            FailedTurns = failedTurns,
            StopLatch = latch?.Reason,
            // O1-3: the input of a live holder counts from the take of its lease. An envelope that waited while another
            // writer held the lease does not count as one that the live process left.
            InputAge = undelivered.Count > 0 && Times.Parse(undelivered[0].At) is { } first
                ? now - (lease.Holder == Holders.Live && leaseSince is { } taken && taken > first ? taken : first)
                : null,
            SinceEvent = lastOwn is { } own ? now - own : null,
            IdleFor = !running && idleSince is { } idle ? now - idle : null,
            Report = report?.State,
            ReportAge = reportAt is { } r ? now - r : null,
            InputAfterReport = InputAfter(reportAt),
            InputAfterTurn = InputAfter(idleSince),
            WaitReason = WaitReason(id, openDecisions, report?.State),
            OpenDecisions = openDecisions,
            OpenPrs = store.Stacks(id).SelectMany(e => e.Versions).Count(v => v.State is VersionStates.Open or VersionStates.Ready && v.Pr is not null),
            InApp = inApp,
            AppArchived = app.Archived,
        };
    }

    string WaitReason(string id, int openDecisions, string? report)
    {
        if (openDecisions > 0) return WaitReasons.Decision;
        var children = store.Sessions().Where(s => store.Session(s).Parent == id);
        if (children.Any(c => State(c).File?.State is not (States.Done or States.Archived))) return WaitReasons.Child;
        if (report == ReportStates.Blocked) return WaitReasons.Blocked;
        return WaitReasons.None;
    }

    static DateTimeOffset? Latest(DateTimeOffset? a, DateTimeOffset? b) => a is null ? b : b is null ? a : a > b ? a : b;
}
