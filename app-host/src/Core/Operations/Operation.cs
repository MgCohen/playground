namespace AppHosting;

// The transport-neutral message of a host: a name ("group/name") and text values.
// A value that is not text (a number, an object) is its JSON text. The binder reads both.
public sealed record Operation(string Name, IReadOnlyDictionary<string, string?> Values) {
    public static Operation Of(string name, params (string Key, string? Value)[] values) =>
        new(name, values.ToDictionary(v => v.Key, v => v.Value, StringComparer.OrdinalIgnoreCase));
}
