namespace AppHosting;

// What the build puts in the artifact from the manifest (apphost.json): the hosts and the composition.
// The code that the build writes calls Register and AddComposition once, at load. One app for each process.
public static class AppBuilder {
    // The environment variable that selects the host to start.
    public const string HostVariable = "APPHOST_HOST";

    static readonly List<HostOption> hosts = [];
    static readonly List<Action<AppComposition>> compositions = [];

    public static IReadOnlyList<HostOption> Hosts => hosts;

    internal static IReadOnlyList<Action<AppComposition>> Compositions => compositions;

    public static void Register(params HostOption[] options) => hosts.AddRange(options);

    public static void AddComposition(Action<AppComposition> compose) => compositions.Add(compose);

    // The default use: the default app on the host that APPHOST_HOST selects.
    public static AppBuilder<DefaultApp> Create(string[] args) => AppBuilder<DefaultApp>.Create(args);
}
