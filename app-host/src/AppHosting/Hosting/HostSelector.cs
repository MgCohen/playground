namespace AppHosting;

// Selects the host of an entry at run time: "--host <name>" on the command line, else the variable APPHOST_HOST,
// else the first host added. The factory gets the arguments without the --host option.
public sealed class HostSelector(string[] args) {
    public const string Option = "host";
    public const string Variable = "APPHOST_HOST";

    readonly List<(string Name, Func<string[], AppHost> Create)> hosts = [];

    public IReadOnlyList<string> Names => [.. hosts.Select(h => h.Name)];

    public HostSelector Add(string name, Func<string[], AppHost> create) {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(create);
        hosts.Add((name, create));
        return this;
    }

    public AppHost Select() {
        if (hosts.Count == 0) {
            throw new InvalidOperationException("Add one host or more before Select.");
        }
        var (name, rest) = Split(args);
        name ??= Environment.GetEnvironmentVariable(Variable);
        if (string.IsNullOrEmpty(name)) {
            return hosts[0].Create(rest);
        }
        var found = hosts.FirstOrDefault(h => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase));
        return found.Create?.Invoke(rest) ?? throw new InvalidOperationException(
            $"The app has no host '{name}'. The hosts are: {string.Join(", ", Names)}.");
    }

    static (string? Name, string[] Others) Split(string[] args) {
        var rest = new List<string>();
        string? name = null;
        for (var i = 0; i < args.Length; i++) {
            if (args[i] == "--" + Option && i + 1 < args.Length) {
                name = args[++i];
            } else if (args[i].StartsWith($"--{Option}=", StringComparison.Ordinal)) {
                name = args[i][(Option.Length + 3)..];
            } else {
                rest.Add(args[i]);
            }
        }
        return (name, [.. rest]);
    }
}
