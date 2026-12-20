namespace AppHosting;

/// <summary>A host that an entry can start: its name and how to make it from the arguments.</summary>
public sealed record HostOption(string Name, Func<string[], AppHost> Create);

/// <summary>
/// The agnostic entry. The build gives the hosts of the artifact; the environment variable selects the one to start.
/// The app and the library do not know which host runs.
/// </summary>
public static class AppEntry {
    /// <summary>The environment variable that selects the host.</summary>
    public const string Variable = "APPHOST_HOST";

    static readonly List<HostOption> registered = [];

    /// <summary>The hosts in this artifact. The build registers them from the manifest.</summary>
    public static IReadOnlyList<HostOption> Hosts => registered;

    /// <summary>Adds hosts to the artifact. The code that the build writes calls it once, at load.</summary>
    public static void Register(params HostOption[] hosts) => registered.AddRange(hosts);

    /// <summary>Selects a registered host from <see cref="Variable"/> and runs the app on it. Exit code 2 if the selection fails.</summary>
    public static Task<int> Run<TApp>(string[] args) where TApp : App =>
        Run<TApp>(args, Environment.GetEnvironmentVariable(Variable), [.. registered]);

    /// <summary>Runs the app on the host with this name. With one host, the name is optional.</summary>
    public static async Task<int> Run<TApp>(string[] args, string? name, params HostOption[] hosts) where TApp : App {
        var selected = Select(hosts, name, out var error);
        if (selected is null) {
            await Console.Error.WriteLineAsync(error);
            return 2;
        }
        return await AppBuilder<TApp>.WithHost(selected.Create(args)).Run();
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
}
