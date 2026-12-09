using System.Text.Json;
using Orchestrator.Cli.Git;
using Orchestrator.Core.Templates;
using Orchestrator.Store;
using Orchestrator.Store.Local;

namespace Orchestrator.Cli;

public static class ToolCommands
{
    public static int Template(CommandContext c)
    {
        var set = c.Store.Templates;
        var word = c.Args.Positional.Count < 2 ? "list" : c.Args.Positional[1];
        switch (word)
        {
            case "list":
                return TemplateList(c, set);
            case "check":
                return TemplateCheckCommand(c, set);
            case "add":
                var added = set.Store.Add(ReadFolder(c.Args.Required(2, "folder")), c.Args.Flag("replace"));
                c.Output.WriteLine($"Added {added.Kind} to {added.Location}{(added.ReplacesCore ? ". It replaces the core template" : "")}. A running supervisor uses it after a restart.");
                return 0;
            case "modes":
                return DefinitionList(c, Home.Modes(c.Store.Root).List());
            case "workflows":
                return DefinitionList(c, Home.Workflows(c.Store.Root).List());
            case "remove":
                var kind = c.Args.Required(2, "kind");
                set.Store.Remove(kind);
                c.Output.WriteLine($"Removed {kind} from the store. The old files are in {LocalDefinitionRepository.Removed}/. A running supervisor applies it after a restart.");
                return 0;
        }
        if (!set.Has(word))
        {
            c.Output.WriteLine($"no template {word}. orch template lists the templates.");
            return 1;
        }
        var template = set[word];
        if (c.Args.Option("check") is { } check)
        {
            var result = set.Validate(template.Kind, JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(check)));
            c.Output.WriteLine(result.IsValid ? $"{check} is a valid {template.Kind}." : $"{check} is not a valid {template.Kind}: {result.Message}");
            return result.IsValid ? 0 : 1;
        }
        if (c.Args.Option("render") is { } render)
        {
            c.Output.WriteLine(set.Render(template.Kind, Render.Fields(JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(render))), c.Args.Option("name")));
            return 0;
        }
        var schema = JsonDocument.Parse(template.SchemaText).RootElement;
        var required = schema.TryGetProperty("required", out var r) ? r.EnumerateArray().Select(x => x.GetString()).ToHashSet() : [];
        c.Output.WriteLine($"{template.Kind}: {Description(template)}");
        foreach (var p in schema.GetProperty("properties").EnumerateObject())
        {
            var description = p.Value.TryGetProperty("description", out var d) ? d.GetString() : "";
            var type = p.Value.TryGetProperty("type", out var ty) ? ty.ToString() : p.Value.TryGetProperty("enum", out var en) ? string.Join("|", en.EnumerateArray()) : "";
            c.Output.WriteLine($"  {p.Name}{(required.Contains(p.Name) ? " (required)" : "")}: {type}. {description}".TrimEnd(' ', '.') + ".");
        }
        if (template.RenderNames() is { Count: > 0 } names) c.Output.WriteLine($"  renders: {string.Join(", ", names)}");
        return 0;
    }

    /// <summary>A template folder of the user. The folder name is the kind.</summary>
    static TemplateFiles ReadFolder(string folder) =>
        TemplateFiles.From(Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder))), LocalDefinitionRepository.ReadFolder(folder));

    static int DefinitionList(CommandContext c, IReadOnlyList<TemplateInfo> list)
    {
        foreach (var d in list)
            c.Output.WriteLine($"{d.Kind,-12} {(d.Source == TemplateSources.Store ? (d.ReplacesCore ? "store, replaces core" : "store") : "core"),-21} {d.Location}");
        return 0;
    }

    static int TemplateList(CommandContext c, TemplateSet set)
    {
        foreach (var t in set.All.OrderBy(t => t.Kind, StringComparer.Ordinal))
        {
            var source = t.Source == TemplateSources.Store ? (t.ReplacesCore ? "store, replaces core" : "store") : "core";
            c.Output.WriteLine($"{t.Kind,-9} {source,-21} {Description(t)}");
        }
        foreach (var e in set.LoadErrors) c.Output.WriteLine($"not loaded: {e}");
        return set.LoadErrors.Count == 0 ? 0 : 1;
    }

    /// <summary>
    /// orch template check [&lt;kind&gt;] [--folder DIR]: the checks of the spec (templates/_spec) for one template, a
    /// folder, or all. With no kind and no folder, it also checks each mode and each workflow.
    /// </summary>
    static int TemplateCheckCommand(CommandContext c, TemplateSet set)
    {
        var spec = Home.Spec();
        var all = c.Args.Option("folder") is null && c.Args.Positional.Count <= 2;
        var targets = c.Args.Option("folder") is { } folder ? [ReadFolder(folder)]
            : c.Args.Positional.Count > 2 ? [set.Store.Get(c.Args.Positional[2]) ?? throw new TemplateException($"no template {c.Args.Positional[2]}")]
            : set.Store.List().Select(info => set.Store.Get(info.Kind)).OfType<TemplateFiles>().ToList();
        var bad = 0;
        foreach (var files in targets)
        {
            var errors = TemplateCheck.Check(files, spec);
            if (errors.Count > 0) bad++;
            c.Output.WriteLine(errors.Count == 0 ? $"{files.Kind}: ok" : files.Kind + ":" + string.Concat(errors.Select(e => Environment.NewLine + "  " + e)));
        }
        if (all)
        {
            bad += CheckCatalog(c, Home.Modes(c.Store.Root));
            bad += CheckCatalog(c, Home.Workflows(c.Store.Root, set));
        }
        foreach (var e in set.LoadErrors) c.Output.WriteLine($"not loaded: {e}");
        return bad == 0 && set.LoadErrors.Count == 0 ? 0 : 1;
    }

    static int CheckCatalog<T>(CommandContext c, DefinitionCatalog<T> catalog) where T : class
    {
        var bad = 0;
        foreach (var info in catalog.List())
        {
            var errors = catalog.Check(info.Kind, catalog.Files(info.Kind)!);
            if (errors.Count > 0) bad++;
            var name = $"{catalog.Catalog.Folder}/{info.Kind}";
            c.Output.WriteLine(errors.Count == 0 ? $"{name}: ok" : name + ":" + string.Concat(errors.Select(e => Environment.NewLine + "  " + e)));
        }
        return bad;
    }

    static string Description(Template t) =>
        JsonDocument.Parse(t.SchemaText).RootElement.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";

    public static int Doctor(CommandContext c)
    {
        var failures = 0;
        void Check(string name, Func<(bool Ok, string Detail)> test)
        {
            (bool Ok, string Detail) result;
            try
            {
                result = test();
            }
            catch (Exception e)
            {
                result = (false, e.Message);
            }
            if (!result.Ok) failures++;
            c.Output.WriteLine($"{(result.Ok ? "ok  " : "FAIL")} {name}: {result.Detail}");
        }
        var shell = new Shell(c.Cwd);
        Check("home", () => (Directory.Exists(Home.Templates()), Home.Root()));
        Check("install", () => Home.Repo() is { } repo ? Install.Check(new Shell(repo), Install.Commit) : (true, "no source checkout: the templates come with the tool"));
        Check("app", () => Home.Repo() is { } repo ? Install.CheckApp(new Shell(repo), SupervisorHost.AppRoot()) : (true, "no source checkout"));
        Check("store", () => (c.Store.Repositories.Exists(), c.Store.Repositories.Exists() || StoreCommands.OldStore() is not { } old ? c.Store.Root : $"{c.Store.Root} does not exist. The old store {old} exists: run orch store migrate --from \"{old}\""));
        Check("policy", () =>
        {
            var policy = Home.LoadPolicy(c.Store.Repositories);
            return (true, string.Join(", ", policy.Levels.Select(l => $"{l.Name} {(l.TimeoutSeconds is { } t ? $"{t} s" : "never")}")));
        });
        Check("templates", () =>
        {
            var bad = c.Store.Templates.All.Where(t => !c.Store.Templates.Validate(t.Kind, JsonSerializer.Deserialize<JsonElement>(t.Example ?? "{}")).IsValid).ToList();
            var loadErrors = c.Store.Templates.LoadErrors;
            var ok = bad.Count == 0 && loadErrors.Count == 0;
            return (ok, ok ? $"{c.Store.Templates.All.Count()} kinds, each example is valid" : string.Join("; ", bad.Select(t => $"invalid example: {t.Kind}").Concat(loadErrors.Select(e => $"not loaded: {e}"))));
        });
        // The first engine check comes before gh and the others after it, in the order of the checks before the provider boundary.
        var engine = c.Provider.Doctor((program, arguments) => shell.Run(program, arguments) is var r ? (r.Ok, r.Text) : default);
        foreach (var check in engine.Take(1)) Check(check.Name, check.Test);
        Check("gh", () => shell.Run("gh", "auth", "status") is var r && r.Ok ? (true, "signed in") : (false, "not signed in: run gh auth login"));
        foreach (var check in engine.Skip(1)) Check(check.Name, check.Test);
        Check("supervisor", () =>
        {
            var port = int.TryParse(Environment.GetEnvironmentVariable("ORCH_PORT"), out var p) ? p : 7777;
            var (live, lines) = LiveCheck(c.Store.Root, port, DateTimeOffset.UtcNow, SupervisorHost.SessionIds(port), c.Store.Sessions());
            return (live, $"http://127.0.0.1:{port}: {lines[^1]}");
        });
        Check("store size", () => StoreArchive.IsLocal(c.Store.Root) && StoreHealth.Measure(c.Store.Root) is var size
            ? (size.Warnings().Count == 0, size.Warnings().Count == 0 ? size.Line : string.Join(" ", size.Warnings()))
            : (true, "not a store folder"));
        return failures == 0 ? 0 : 1;
    }

    /// <summary>Starts, stops or shows the supervisor of the store. The process runs on its own, out of the session that starts it.</summary>
    /// <summary>The longest age of the supervisor heartbeat of a live supervisor. The tick runs each 5 s.</summary>
    public static readonly TimeSpan BeatAge = TimeSpan.FromSeconds(60);

    /// <summary>The longest age of the last log line, for a supervisor of an old version with no heartbeat file.</summary>
    public static readonly TimeSpan LogAge = TimeSpan.FromMinutes(30);

    /// <summary>
    /// orch supervisor live (FX2): exit 0 only when a supervisor answers on the port, lists the sessions of this
    /// store, and ticks on this store. A supervisor that answers with other sessions runs with another store root.
    /// </summary>
    static int Live(CommandContext c, int port)
    {
        var (live, lines) = LiveCheck(c.Store.Root, port, DateTimeOffset.UtcNow, SupervisorHost.SessionIds(port), c.Store.Sessions());
        foreach (var line in lines) c.Output.WriteLine(line);
        return live ? 0 : 1;
    }

    /// <summary>
    /// The live check. <paramref name="apiSessions"/>: the sessions that the supervisor lists, null when it does not
    /// answer. <paramref name="storeSessions"/>: the enabled sessions of this store. The two stores are the same when
    /// this store has no session, or when the supervisor lists at least one session of this store.
    /// </summary>
    public static (bool Live, IReadOnlyList<string> Lines) LiveCheck(string root, int port, DateTimeOffset now, IReadOnlyCollection<string>? apiSessions, IReadOnlyCollection<string> storeSessions)
    {
        var answers = apiSessions is not null;
        var lines = new List<string> { $"port {port}: {(answers ? $"answers, {apiSessions!.Count} session(s)" : "no answer")}; this store: {storeSessions.Count} session(s)" };
        var beat = StoreArchive.IsLocal(root) ? StoreHealth.LastBeat(root) : null;
        var log = StoreArchive.IsLocal(root) ? StoreHealth.LastLogLine(root) : null;
        string Age(DateTimeOffset at) => $"{(now - at).TotalSeconds:N0} s ago";
        lines.Add(beat is { } b ? $"heartbeat: {b.At:O} ({Age(b.At)}), pid {b.Pid?.ToString() ?? "unknown"}" : "heartbeat: none (a supervisor before FX2 writes none)");
        lines.Add(log is { } l ? $"last log line: {l.At:O} ({Age(l.At)}): {l.Line}" : "last log line: none");
        var sameStore = answers && (storeSessions.Count == 0 || apiSessions!.Intersect(storeSessions).Any());
        var ticks = beat is { } beatAt ? now - beatAt.At <= BeatAge : log is { } logAt && now - logAt.At <= LogAge;
        var live = sameStore && ticks;
        if (live) lines.Add($"live: the supervisor ticks on {root}");
        else if (!answers) lines.Add($"NOT LIVE: no supervisor answers on port {port}. Start it: orch supervisor start.");
        else if (!sameStore) lines.Add($"NOT LIVE: the supervisor on port {port} lists none of the {storeSessions.Count} session(s) of {root}. It runs with another store root. Stop it and start it with this store (ORCH_STORE).");
        else lines.Add($"NOT LIVE: the supervisor on port {port} writes no heartbeat or log line to {root}. Its tick stopped, or it runs with another store root.");
        return (live, lines);
    }

    public static int Supervisor(CommandContext c)
    {
        var port = int.TryParse(c.Args.Option("port") ?? Environment.GetEnvironmentVariable("ORCH_PORT"), out var p) ? p : 7777;
        switch (c.Args.Required(1, "start|stop|status"))
        {
            case "start":
                var (started, record) = SupervisorHost.Start(c.Store.Root, port, TimeSpan.FromSeconds(120));
                c.Output.WriteLine(started
                    ? $"Started the supervisor: http://127.0.0.1:{port}/, store {c.Store.Root}, pid {record!.Pid}, log {record.Log}"
                    : $"A supervisor already answers on http://127.0.0.1:{port}/.");
                return 0;
            case "stop":
                var stopped = SupervisorHost.Stop(port);
                c.Output.WriteLine(stopped is not null
                    ? $"Stopped the supervisor of port {port} (pid {stopped.Pid}). Its turns continue after the next start."
                    : SupervisorHost.Answers(port)
                        ? $"The supervisor on port {port} was not started by orch or the tray. Stop it where it runs."
                        : $"No supervisor runs on port {port}.");
                return stopped is not null || !SupervisorHost.Answers(port) ? 0 : 1;
            case "status":
                var answers = SupervisorHost.Answers(port);
                var known = SupervisorHost.Record(port);
                c.Output.WriteLine($"port {port}: {(answers ? "answers" : "no answer")}");
                if (known is not null) c.Output.WriteLine($"pid {known.Pid}, store {known.Store}, started {known.Started}, log {known.Log}, command {known.Command}");
                return answers ? 0 : 1;
            case "live":
                return Live(c, port);
            default:
                throw new UsageException("orch supervisor start|stop|status|live [--port P]");
        }
    }

    /// <summary>
    /// Prints the id and the start time of the parent process: the process that ran orch. In a session, that is the engine
    /// process, so the plugin writes them in lease.json and the supervisor can check if the holder of a live lease is alive.
    /// </summary>
    public static int Process(CommandContext c)
    {
        var self = Environment.ProcessId;
        if (Processes.ParentOf(self) is not { } parent || Processes.StartTime(parent) is not { } start)
            throw new MessageException("the parent process is not known");
        c.Output.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { pid = parent, started = Core.Leases.Times.Format(start.ToUniversalTime()) }));
        return 0;
    }
}
