namespace AppHosting;

// Optional marks for Expose<T>. [Operations] gives the group when the Expose call gives none. If T has [Operation]
// methods, only those are operations, with the name, description and effect of the attribute.
[AttributeUsage(AttributeTargets.Class)]
public sealed class OperationsAttribute(string group) : Attribute {
    public string Group { get; } = group;
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class OperationAttribute(string? description = null) : Attribute {
    public string? Description { get; } = description;
    public string? Name { get; init; }
    public Effect Effect { get; init; } = Effect.Write;
}
