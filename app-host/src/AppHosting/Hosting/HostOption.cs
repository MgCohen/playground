namespace AppHosting;

// A host that the build put in the artifact: its name and how to make it.
public sealed record HostOption(string Name, Func<AppHost> Create) {
    // Finds the host. It does not guess: several hosts and no name is an error.
    public static HostOption? Select(IReadOnlyList<HostOption> hosts, string? name, out string error) {
        error = "";
        var names = string.Join(", ", hosts.Select(host => host.Name));
        if (hosts.Count == 0) {
            error = "The artifact has no host.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(name)) {
            if (hosts.Count == 1) return hosts[0];
            error = $"Set {AppBuilder.HostVariable} to the host to start: {names}.";
            return null;
        }
        var found = hosts.FirstOrDefault(host => string.Equals(host.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (found is null) error = $"The host '{name}' is not in this artifact. The hosts are: {names}.";
        return found;
    }
}

// The host of a failed selection: it writes the error and stops the app with exit code 2.
sealed class NoHost(string error) : AppHost {
    protected override void Configure(string[] args) {
    }

    protected override void Start(AppStop stop) {
        Console.Error.WriteLine(error);
        stop.Request(2);
    }
}
