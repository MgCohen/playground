namespace AppHosting;

public sealed record OperationInfo(string Name, string? Description, IReadOnlyList<OperationParameter> Parameters, Type Result);

public sealed record OperationParameter(string Name, Type Type, bool Required, string? Description = null);
