namespace AppHosting;

using System.Collections.ObjectModel;

// The options of the host arguments, as a service. A key is not case-sensitive, and the last value wins.
public sealed class HostArguments(IReadOnlyDictionary<string, string?> values) {
    public static HostArguments Empty { get; } = new(new Dictionary<string, string?>());

    public IReadOnlyDictionary<string, string?> All { get; } = new ReadOnlyDictionary<string, string?>(
        new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase));

    public string? this[string key] => All.TryGetValue(key, out var value) ? value : null;

    public static HostArguments Read(IReadOnlyList<string> args) => new(CommandLine.Parse(args).Options);
}
