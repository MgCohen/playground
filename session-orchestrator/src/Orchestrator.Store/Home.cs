using Orchestrator.Core.Contract;
using Orchestrator.Core.Policy;
using Orchestrator.Core.Storage;
using Orchestrator.Core.Templates;

namespace Orchestrator.Store;

public static class Home
{
    public const string Solution = "Orchestrator.slnx";

    /// <summary>
    /// The home folder: the folder that holds <c>templates/</c> and <c>config/</c>. <c>ORCH_HOME</c>, else the checkout
    /// above the program, else the copy that the build put next to the program (an installed tool), else the checkout
    /// that the build embedded, else the current folder. The bundled copy comes before the embedded checkout: it has the
    /// version of the program, and an embedded worktree can be deleted (P1-F1).
    /// </summary>
    public static string Root() =>
        Environment.GetEnvironmentVariable("ORCH_HOME") is { Length: > 0 } home ? home : FindUp(AppContext.BaseDirectory) ?? Bundled(AppContext.BaseDirectory) ?? Built() ?? Environment.CurrentDirectory;

    /// <summary>The source checkout of this build, for the install checks: the checkout above the program, else the embedded one. Null: none.</summary>
    public static string? Repo() =>
        Environment.GetEnvironmentVariable("ORCH_HOME") is { Length: > 0 } home && File.Exists(Path.Combine(home, Solution)) ? home : FindUp(AppContext.BaseDirectory) ?? Built();

    /// <summary>The folder of the program when the build copied <c>templates/</c> and <c>config/</c> next to it. Null: no copy.</summary>
    public static string? Bundled(string folder) =>
        Directory.Exists(Path.Combine(folder, "templates", "_spec")) && File.Exists(Path.Combine(folder, "config", "policy.default.json")) ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) : null;

    static string? Built() =>
        typeof(Home).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false).OfType<System.Reflection.AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "OrchHome")?.Value is { } path && File.Exists(Path.Combine(path, Solution)) ? Path.GetFullPath(path) : null;

    /// <summary>The store root: <c>ORCH_STORE</c>, else <see cref="DefaultStoreRoot"/>.</summary>
    /// <summary>
    /// The folder of the <c>orch</c> tool that the supervisor gives to its turns (C3-F5): <c>ORCH_BIN</c>, else the folder
    /// of the running program when it holds <c>orch.exe</c> or <c>orch</c>. Null: none.
    /// </summary>
    public static string? OrchDir(string? bin = null, string? folder = null)
    {
        bin ??= Environment.GetEnvironmentVariable("ORCH_BIN");
        if (bin is { Length: > 0 }) return Path.GetFullPath(bin);
        folder ??= AppContext.BaseDirectory;
        return File.Exists(Path.Combine(folder, "orch.exe")) || File.Exists(Path.Combine(folder, "orch")) ? Path.GetFullPath(folder) : null;
    }

    public static string StoreRoot() =>
        Environment.GetEnvironmentVariable("ORCH_STORE") is { Length: > 0 } store ? (StoreBackends.IsRemote(store) ? store : Path.GetFullPath(store)) : DefaultStoreRoot();

    /// <summary>The default port of the supervisor.</summary>
    public const int DefaultPort = 7777;

    /// <summary>
    /// The store of the <c>orch</c> command (H5). <c>ORCH_URL</c>: the store API of that supervisor (HTTP mode). With no
    /// <c>ORCH_URL</c>, no <c>ORCH_STORE</c> and no folder at the default store root, the store API on 127.0.0.1
    /// (<c>ORCH_PORT</c>, else 7777), if <paramref name="fallback"/>. Else the local folder. A <paramref name="local"/>
    /// command (the supervisor start, the store migration) always uses the local folder.
    /// </summary>
    public static string CliStoreRoot(bool local = false, bool fallback = true)
    {
        if (local) return StoreRoot();
        if (Environment.GetEnvironmentVariable("ORCH_URL") is { Length: > 0 } url) return url.TrimEnd('/');
        if (!fallback || Environment.GetEnvironmentVariable("ORCH_STORE") is { Length: > 0 } || Directory.Exists(DefaultStoreRoot())) return StoreRoot();
        var port = int.TryParse(Environment.GetEnvironmentVariable("ORCH_PORT"), out var p) ? p : DefaultPort;
        return $"http://127.0.0.1:{port}";
    }

    /// <summary>
    /// The default store root (FX2): <c>%USERPROFILE%\.orch\store</c> (<c>$HOME/.orch/store</c>). It is out of the checkout,
    /// so a <c>git clean -fdx</c> cannot delete it. It is out of AppData: the packaged desktop app redirects the writes of
    /// its processes to AppData into a private copy, so the sessions in the app and the tray outside it saw two stores.
    /// The plugin (<c>backend.ts</c> <c>storeRoot</c>) and <c>install.ps1 -Store</c> use the same default.
    /// </summary>
    public static string DefaultStoreRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify), ".orch", "store");

    /// <summary>The default store root before H4: <c>&lt;home&gt;/store</c> in the checkout.</summary>
    public static string OldStoreRoot() => Path.Combine(Root(), "store");

    /// <summary>The default store root from H1 to FX2: <c>%LOCALAPPDATA%\orch\store</c>.</summary>
    public static string AppDataStoreRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "orch", "store");

    /// <summary>The old default store roots, newest first: the sources of <c>orch store migrate</c>.</summary>
    public static IReadOnlyList<string> OldStoreRoots() => [AppDataStoreRoot(), OldStoreRoot()];

    public static string Config(string name) => Path.Combine(Root(), "config", name);

    public static string Templates() => Path.Combine(Root(), "templates");

    /// <summary>The spec of the template system: the files of templates/_spec in the home folder.</summary>
    public static TemplateSpec Spec() => TemplateSpec.Load(Templates());

    /// <summary>
    /// One catalog of the template system: the core definitions of the tool, and the definitions of the store that add
    /// to them or replace them. No store root: the core definitions only.
    /// </summary>
    public static LayeredDefinitions Definitions(Catalog catalog, string? storeRoot) =>
        DefinitionsOf(catalog, storeRoot is null ? null : StoreBackends.Create(storeRoot));

    /// <summary>One catalog of the template system on the repositories of a store (a local folder or the store API).</summary>
    public static LayeredDefinitions DefinitionsOf(Catalog catalog, IRepositories? store) =>
        new(catalog, StoreBackends.Core(Templates(), catalog), store is null ? null : StoreBackends.Store(store, catalog));

    /// <summary>The message templates of a store root.</summary>
    public static TemplateStore TemplateStore(string? storeRoot) => new(Definitions(Catalog.Templates, storeRoot), Spec);

    public static TemplateSet LoadTemplates(string? storeRoot) => new(TemplateStore(storeRoot), Templates());

    /// <summary>The message templates of the repositories of a store.</summary>
    public static TemplateSet LoadTemplatesOf(IRepositories store) => new(new TemplateStore(DefinitionsOf(Catalog.Templates, store), Spec), Templates());

    /// <summary>The session modes (S1) of a store root.</summary>
    public static DefinitionCatalog<ModeDefinition> Modes(string? storeRoot)
    {
        var spec = new Lazy<TemplateSpec>(Spec);
        return new(Definitions(Catalog.Modes, storeRoot), (name, d) => ModeDefinition.Check(name, d, spec.Value));
    }

    /// <summary>The workflow definitions (C1) of a store root. <paramref name="templates"/> checks the message kinds that a step names.</summary>
    public static DefinitionCatalog<WorkflowDefinition> Workflows(string? storeRoot, TemplateSet? templates = null)
    {
        var spec = new Lazy<TemplateSpec>(Spec);
        return new(Definitions(Catalog.Workflows, storeRoot), (name, d) => WorkflowDefinition.Check(name, d, spec.Value, templates is null ? null : templates.Has));
    }

    public static Policy LoadPolicy(string storeRoot) => LoadPolicy(StoreBackends.Create(storeRoot));

    /// <summary>The policy of the store. A store with no policy gets a copy of config/policy.default.json.</summary>
    public static Policy LoadPolicy(IRepositories repos)
    {
        if (repos.Policies.Read(StoreIds.Policy) is { } stored) return stored;
        var source = Config("policy.default.json");
        var policy = Policy.Parse(File.ReadAllText(source), source);
        repos.Policies.TryCreate(StoreIds.Policy, policy);
        return policy;
    }

    public static StoreVersion CheckVersion(string storeRoot, DateTimeOffset now) => CheckVersion(StoreBackends.Create(storeRoot), now);

    public static StoreVersion CheckVersion(IRepositories repos, DateTimeOffset now)
    {
        var storeRoot = repos.Location;
        if (repos.StoreVersions.Read(StoreIds.Version) is { } found)
        {
            if (found.Version > StoreVersion.Current)
                throw new InvalidDataException($"store {storeRoot} has version {found.Version}, newer than this supervisor ({StoreVersion.Current}). Update the orchestrator.");
            if (found.Version < StoreVersion.Current)
                throw new InvalidDataException($"store {storeRoot} has version {found.Version}, older than this supervisor ({StoreVersion.Current}). {(found.Version is 1 or 2 ? "Run orch store upgrade to make it version 3." : "There is no migration: move the old store to another folder and start with a new store.")}");
            return found;
        }
        var version = new StoreVersion(StoreVersion.Current, Core.Leases.Times.Format(now));
        repos.StoreVersions.Put(StoreIds.Version, version);
        return version;
    }

    static string? FindUp(string start)
    {
        for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, Solution))) return dir.FullName;
        return null;
    }
}
