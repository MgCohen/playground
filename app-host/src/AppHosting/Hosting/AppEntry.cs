namespace AppHosting;

/// <summary>A host that an entry can start: its name and how to make it from the arguments.</summary>
public sealed record HostOption(string Name, Func<string[], AppHost> Create);

/// <summary>
/// The agnostic entry. The build registers the hosts and the composition of the manifest (apphost.json);
/// the environment variable selects the host to start. The app and the library do not know which host runs.
/// </summary>
public static class AppEntry {
    /// <summary>The environment variable that selects the host.</summary>
    public const string Variable = "APPHOST_HOST";

    static readonly List<HostOption> registered = [];
    static readonly List<Action<AppComposition>> composed = [];

    /// <summary>The hosts in this artifact. The build registers them from the manifest.</summary>
    public static IReadOnlyList<HostOption> Hosts => registered;

    /// <summary>Adds hosts to the artifact. The code that the build writes calls it once, at load.</summary>
    public static void Register(params HostOption[] hosts) => registered.AddRange(hosts);

    /// <summary>Adds the composition of the manifest. The code that the build writes calls it once, at load.</summary>
    public static void Compose(Action<AppComposition> compose) => composed.Add(compose);

    /// <summary>Default and minimal use: runs the default app. The manifest composes it; <paramref name="compose"/> is an optional tweak.</summary>
    public static Task<int> Run(string[] args, Action<AppComposition>? compose = null) =>
        Run<DefaultApp>(args, compose is null ? null : builder => builder.WithStep(compose));

    /// <summary>Full use: runs your app class. <paramref name="build"/> is an optional change to the builder.</summary>
    public static Task<int> Run<TApp>(string[] args, Action<AppBuilder<TApp>>? build = null) where TApp : App =>
        Run(args, Environment.GetEnvironmentVariable(Variable), [.. registered], build);

    /// <summary>Runs the app on the host with this name. With one host, the name is optional. Exit code 2 if the selection fails.</summary>
    public static async Task<int> Run<TApp>(string[] args, string? name, IReadOnlyList<HostOption> hosts, Action<AppBuilder<TApp>>? build = null)
        where TApp : App {
        var selected = Select(hosts, name, out var error);
        if (selected is null) {
            await Console.Error.WriteLineAsync(error);
            return 2;
        }
        var builder = AppBuilder<TApp>.WithHost(selected.Create(args));
        foreach (var compose in composed) {
            builder.WithStep(compose);
        }
        build?.Invoke(builder);
        return await builder.Run();
    }

    /// <summary>Finds the host. It does not guess: several hosts and no name is an error.</summary>
    public static HostOption? Select(IReadOnlyList<HostOption> hosts, string? name, out string error) {
        error = "";
        var names = string.Join(", ", hosts.Select(host => host.Name));
        if (hosts.Count == 0) {
            error = "The artifact has no host.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(name)) {
            if (hosts.Count == 1) return hosts[0];
            error = $"Set {Variable} to the host to start: {names}.";
            return null;
        }
        var found = hosts.FirstOrDefault(host => string.Equals(host.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (found is null) error = $"The host '{name}' is not in this artifact. The hosts are: {names}.";
        return found;
    }

    /// <summary>The app of the default and minimal use: no class of your own.</summary>
    public sealed class DefaultApp : App;
}
