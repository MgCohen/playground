namespace AppHosting;

// An operation as a host sees it. The effect gives the HTTP method on the web host: Read is GET, Write is POST,
// Delete is DELETE.
public sealed record OperationInfo(
    string Name, string? Description, IReadOnlyList<OperationParameter> Parameters, Type Result, Effect Effect = Effect.Write);

public sealed record OperationParameter(string Name, Type Type, bool Required, string? Description = null);
