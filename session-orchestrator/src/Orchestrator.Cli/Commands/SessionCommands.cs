using System.Text.Json;
using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Core.Leases;
using Orchestrator.Store;

namespace Orchestrator.Cli;

public static class SessionCommands
{
    public static int New(CommandContext c)
    {
        var a = c.Args;
        var brief = new BriefFields
        {
            Title = a.RequiredOption("title"),
            Goal = a.Option("goal") ?? (a.Option("goal-file") is { } file ? File.ReadAllText(file) : throw new UsageException("missing --goal or --goal-file")),
            Scope = a.Option("scope"),
            DoneWhen = a.Option("done-when"),
            Skills = a.List("skills"),
            Agent = a.Option("agent"),
            Type = a.Option("type"),
            Stream = a.Option("stream"),
            Workflow = a.Option("workflow"),
            Cwd = Path.GetFullPath(a.Option("cwd") ?? c.Cwd).Replace('\\', '/'),
            Worktree = a.Flag("worktree") ? true : null,
            AllowDefaults = a.Flag("allow-defaults") ? true : null,
            Background = a.Flag("background") ? true : null,
            Where = a.Option("where"),
            Parent = a.Option("parent") is { } parent ? c.Messages.RequireSession(parent) : null,
        };
        var createdBy = a.Option("created-by") ?? "orch";
        var from = brief.Parent is { } p ? Parties.Session(p) : Parties.User;
        if (a.Flag("app-start") && AppStart(c, brief, createdBy, from)) return 0;
        var id = c.Messages.NewSession(brief, createdBy, from);
        c.Output.WriteLine(id);
        return 0;
    }

    /// <summary>The first line of the output of <c>orch new --app-start</c> when the parent must start the child in the app.</summary>
    public const string AppStartMark = "app-start";

    /// <summary>
    /// R-F8: a caller in the app starts a child that is not a background child in the app, so the child shows in the
    /// app with Remote Control from the start. The brief goes to a start file, and the output tells the parent which
    /// app call to make. False: the supervisor starts the child, as before (a background child, a cloud child, a
    /// caller outside the app, or an engine with no app start).
    /// </summary>
    static bool AppStart(CommandContext c, BriefFields brief, string createdBy, string from)
    {
        if (brief.Background == true || Places.IsCloud(brief.Where) || !c.Provider.CallerInApp()) return false;
        c.Messages.BriefOf(brief);
        var file = new AppStartFile(c.Store.Root, brief, createdBy, from).Write();
        var instruction = c.Provider.AppStartInstruction(new AppStartRequest(brief.Title!, brief.Cwd!, brief.Worktree == true, $"orch join \"{file}\"") { ParentCwd = c.Cwd });
        if (instruction is null)
        {
            File.Delete(file);
            return false;
        }
        c.Output.WriteLine($"{AppStartMark} {file}");
        c.Output.WriteLine(instruction);
        return true;
    }

    /// <summary>
    /// The first command of a child that the app started: the registry entry with the engine id of the child, the brief
    /// of the start file, the parent link and the enabled file. The store is the store of the parent (the start file
    /// names it), so a child of a test supervisor joins the test store.
    /// </summary>
    public static int Join(CommandContext c)
    {
        var path = c.Args.Required(1, "start file");
        var start = AppStartFile.Read(path);
        var store = c.Store;
        var id = c.Args.Option("id") ?? c.Provider.CallerSessionId()
            ?? throw new UsageException($"no session id: run this inside a {c.Provider.Name} session, or give --id");
        if (store.Registry.Exists(id)) throw new UsageException($"{Short(id)} is in the store already: it joined before");
        var cwd = Path.GetFullPath(c.Cwd).Replace('\\', '/');
        var brief = start.Brief with { Cwd = cwd, Worktree = null };
        // R-18: a session that the app made has its own app id, not the app id of its engine session id.
        var appId = c.Args.Option("app-id") ?? c.Provider.CallerAppId() ?? c.Provider.AppId(id);
        // O1-2: the live lease comes before the brief. Else the supervisor sees a brief and no live holder, and runs its
        // own turn on this engine session while the join turn still runs: two writers split the transcript (S0).
        // The plugin writes its own lease (with the process id) when it activates after this tool result.
        store.SaveLease(id, new Lease(Holders.Live, Times.Format(store.Clock.GetUtcNow()), JsonSerializer.SerializeToElement(new { @event = "orch join" })));
        new Messages(store).NewSession(brief, start.CreatedBy, start.From, join: new SessionJoin(id, appId, cwd));
        var meta = store.Session(id);
        store.Events.Append(EventKinds.SessionStart, start.From, Parties.Session(id), Messages.Fields(("text", $"{meta.Title} started in the app"), ("title", meta.Title)),
            meta.Parent is { } parent ? Messages.Fields(("parent", parent)) : null, id);
        File.Delete(path);
        c.Output.WriteLine($"Joined as {id} ({meta.Title}){(meta.Parent is { } q ? $", child of {Short(q)}" : "")}.");
        c.Output.WriteLine($"The plugin activates after this tool result: the {c.Provider.PluginTools} tools, the inbox and the live lease. Your brief arrives as the next message.");
        if (meta.Parent is not null && c.Provider.WorkerGroupInstruction(appId) is { } group) c.Output.WriteLine(group);
        return 0;
    }

    /// <summary>
    /// The store id of the session that runs this command (P1-F11). <c>ORCH_SESSION_ID</c> (a supervisor turn), else the
    /// entry of the engine session id, else, in the app, the entry of the app id of the caller. The app can give a session
    /// a new engine session: then the entry records the new id in <c>engine.sessionId</c>, so a resume finds it. Exit 1: no entry.
    /// </summary>
    /// <summary>The store id of the session that runs this command, with no output and no change. Null: not a session.</summary>
    public static string? CallerId(CommandContext c)
    {
        if (Environment.GetEnvironmentVariable("ORCH_SESSION_ID") is { Length: > 0 } given && c.Store.Registry.Exists(given)) return given;
        if (c.Provider.CallerSessionId() is not { Length: > 0 } engine) return null;
        if (c.Store.Registry.Exists(engine)) return engine;
        return c.Store.Registry.List(e => e.Engine.SessionId == engine).FirstOrDefault()?.Id;
    }

    public static int WhoAmI(CommandContext c)
    {
        if (Environment.GetEnvironmentVariable("ORCH_SESSION_ID") is { Length: > 0 } given && c.Store.Registry.Exists(given))
        {
            c.Output.WriteLine(given);
            return 0;
        }
        var engine = c.Provider.CallerSessionId();
        if (engine is not null && c.Store.Registry.Exists(engine))
        {
            c.Output.WriteLine(engine);
            return 0;
        }
        var live = Environment.GetEnvironmentVariable("ORCH_HOLDER") is null or "" or Holders.Live;
        var appId = live ? c.Provider.CallerAppId() : null;
        var entry = c.Store.Registry.List(e => engine is not null && e.Engine.SessionId == engine).FirstOrDefault()
            ?? (appId is null ? null : c.Store.Registry.List(e => e.Engine.AppId == appId && e.Lifecycle.Phase != ControlStates.Archived).FirstOrDefault());
        if (entry is null)
        {
            c.Output.WriteLine("this session is not in the store");
            return 1;
        }
        if (engine is not null && entry.Engine.SessionId != engine)
        {
            c.Store.Registry.Update(entry.Id, e => e with { Engine = e.Engine with { SessionId = engine } }, Parties.Session(entry.Id));
            c.Store.Log($"{entry.Id} engine session {engine} (app {appId}): the app gave the session a new engine session");
        }
        c.Output.WriteLine(entry.Id);
        return 0;
    }

    public static int Enable(CommandContext c)
    {
        var id = c.Args.Option("id") ?? c.Provider.CallerSessionId()
            ?? throw new UsageException($"no session id: run this inside a {c.Provider.Name} session, or give --id");
        var parent = c.Args.Option("parent") is { } p ? c.Messages.RequireSession(p) : null;
        var meta = new Lifecycle(c.Store).Enable(id, Path.GetFullPath(c.Cwd).Replace('\\', '/'), c.Args.Option("title"), parent, "orch enable");
        c.Output.WriteLine($"Enabled as {id} ({meta.Title}){(parent is not null ? $", child of {Short(parent)}" : "")}.");
        c.Output.WriteLine($"The plugin activates after this tool result: the {c.Provider.PluginTools} tools, the inbox and the live lease.");
        c.Output.WriteLine($"A child joins with: orch enable --parent {id} --title \"<title>\"");
        return 0;
    }

    public static int Send(CommandContext c)
    {
        var session = c.Session(1);
        var text = c.Args.Rest(2);
        if (text.Length == 0) throw new UsageException("missing <text>");
        var from = c.Args.Option("from") is { } f ? EventCommands.Party(c, f) : EventCommands.DefaultSender(c);
        var e = c.Messages.Send(session, text, from);
        c.Output.WriteLine($"Sent to {Short(session)} as {e.Id}.");
        return 0;
    }

    public static int Tree(CommandContext c)
    {
        var store = c.Store;
        var stream = c.Args.Option("stream");
        var metas = store.AllSessions().Select(store.Session).Where(m => InStream(m, stream)).ToList();
        var all = metas.Select(m => m.Id).ToHashSet();
        var now = store.Clock.GetUtcNow();
        void Print(SessionEntry meta, int depth)
        {
            c.Output.WriteLine($"{new string(' ', depth * 2)}{Line(store, meta, now)}");
            foreach (var child in metas.Where(m => m.Parent == meta.Id).OrderBy(m => m.Created?.At)) Print(child, depth + 1);
        }
        foreach (var root in metas.Where(m => m.Parent is null || !all.Contains(m.Parent)).OrderBy(m => m.Created?.At)) Print(root, 0);
        if (metas.Count == 0) c.Output.WriteLine(stream is null ? "No sessions." : $"No sessions in stream {stream}.");
        return 0;
    }

    /// <summary>True when there is no stream filter, or the session is in the stream (the registry entry, no case).</summary>
    public static bool InStream(SessionEntry meta, string? stream) =>
        stream is null || string.Equals(meta.Stream, stream, StringComparison.OrdinalIgnoreCase);

    /// <summary>The status of one session, or with <c>--stream</c> the status of each session of that stream.</summary>
    public static int Status(CommandContext c)
    {
        if (c.Args.Option("stream") is not { } stream) return Status(c, c.Session(1));
        if (c.Args.Positional.Count > 1) throw new UsageException("give a <session> or --stream, not both");
        var metas = c.Store.AllSessions().Select(c.Store.Session).Where(m => InStream(m, stream)).OrderBy(m => m.Created?.At, StringComparer.Ordinal).ToList();
        foreach (var meta in metas) Status(c, meta.Id);
        if (metas.Count == 0) c.Output.WriteLine($"No sessions in stream {stream}.");
        return 0;
    }

    static int Status(CommandContext c, string id)
    {
        var store = c.Store;
        var meta = store.Session(id);
        var now = store.Clock.GetUtcNow();
        c.Output.WriteLine(Line(store, meta, now));
        c.Output.WriteLine($"  id: {id}");
        c.Output.WriteLine($"  cwd: {store.Cwd(id)}");
        c.Output.WriteLine($"  code: {store.Registry.FullCode(id)}");
        if (meta.Stream is { } inStream) c.Output.WriteLine($"  stream: {inStream}");
        if (meta.Work.Branch is { } branch) c.Output.WriteLine($"  worktree: {meta.Work.Cwd} on {branch} (repository {meta.Work.Repo})");
        if (meta.Parent is { } parent) c.Output.WriteLine($"  parent: {parent}");
        var lease = store.Lease(id);
        c.Output.WriteLine($"  lease: {lease.Holder} since {lease.Since}{(store.IsLive(id, now) ? " (live)" : "")}");
        if (store.Report(id) is { } report) c.Output.WriteLine($"  report: {report.State}: {report.Summary}");
        if (store.Blocked(id)?.Reason is { } blocked) c.Output.WriteLine($"  blocked: {blocked}");
        foreach (var d in store.OpenDecisions(id)) c.Output.WriteLine($"  open question {d.Id} ({d.Risk}): {d.Question}");
        foreach (var entry in store.Stacks(id))
            foreach (var v in entry.Versions)
                c.Output.WriteLine($"  stack {v.Branch} on {v.Base}: {v.State}{(v.Pr is { } pr ? $", PR #{pr}" : "")}");
        return 0;
    }

    public static string Line(FileStore store, SessionEntry meta, DateTimeOffset now)
    {
        var id = meta.Id;
        var state = store.Status(id)?.State ?? "new";
        var report = store.Report(id)?.State;
        var open = store.OpenDecisions(id).Count;
        var flags = new List<string> { store.Lease(id).Holder + (store.IsLive(id, now) ? " live" : ""), state };
        if (report is not null) flags.Add($"report {report}");
        if (open > 0) flags.Add($"{open} open");
        if (store.Blocked(id)?.Reason is not null) flags.Add("blocked");
        if (new Lifecycle(store).Control(id).Phase is var control && control != Core.Contract.ControlStates.Active) flags.Add(control);
        return $"{Short(id)} {meta.Title ?? "(no title)"} [{string.Join(", ", flags)}]";
    }

    public static string Short(string id) => id.Length > 8 ? id[..8] : id;
}
