namespace AppHosting;

using System.ComponentModel;
using System.Reflection;

[AttributeUsage(AttributeTargets.Class)]
public sealed class OperationsAttribute(string group) : Attribute {
    public string Group { get; } = group;
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class OperationAttribute(string? description = null) : Attribute {
    public string? Description { get; } = description;
    public string? Name { get; init; }
}
