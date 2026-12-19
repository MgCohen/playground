namespace AppHosting;

// The transport-neutral message of a host: a name ("group/name") and text values.
// A value that is not text (a number, an object) is its JSON text. The binder reads both.
public sealed record Operation(string Name, IReadOnlyDictionary<string, string?> Values) {
    public static Operation Of(string name, params (string Key, string? Value)[] values) =>
        new(name, values.ToDictionary(v => v.Key, v => v.Value, StringComparer.OrdinalIgnoreCase));
}

// Turns an operation into a message, and says which messages a host can send.
public interface IOperationConverter {
    IReadOnlyCollection<string> Names { get; }

    bool Accepts(Type message);

    Result<object> Convert(Operation operation);
}

// Optional, beside IOperationConverter: the description and the parameters of each operation.
public interface IOperationCatalog {
    IReadOnlyList<OperationInfo> Operations { get; }
}

public sealed record OperationInfo(string Name, string? Description, IReadOnlyList<OperationParameter> Parameters, Type Result);

public sealed record OperationParameter(string Name, Type Type, bool Required, string? Description = null);
