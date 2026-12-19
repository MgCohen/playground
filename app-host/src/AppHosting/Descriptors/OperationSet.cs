namespace AppHosting;

using System.ComponentModel;
using System.Reflection;

// A descriptor: it binds operations to the methods of a library that knows nothing of AppHost.
public interface IOperationSource {
    void Describe(OperationSet set);
}

public sealed class OperationSet {
    readonly List<OperationEntry> entries = [];

    internal IReadOnlyList<OperationEntry> Entries => entries;

    // Adds an operation that calls a delegate. A parameter of a registered service type comes from the scope;
    // a CancellationToken is the cancel of the send; each other parameter is an operation value.
    public OperationSet Add(string name, string? description, Delegate run) {
        ArgumentNullException.ThrowIfNull(run);
        return Add(new OperationEntry(name, description, run.Method, run.Target, null));
    }

    public OperationSet Add(string name, Delegate run) => Add(name, null, run);

    // Adds each [Operation] method of TTarget. The scope gives the TTarget instance.
    public OperationSet AddMethods<TTarget>() where TTarget : class => AddMethods(typeof(TTarget));

    internal OperationSet AddMethods(Type target) {
        var group = target.GetCustomAttribute<OperationsAttribute>()?.Group ?? target.Name.Replace("Operations", "");
        foreach (var method in target.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)) {
            if (method.GetCustomAttribute<OperationAttribute>() is { } marked) {
                var name = OperationNames.Of(group, marked.Name ?? AsyncName(method.Name));
                Add(new OperationEntry(name, marked.Description, method, null, method.IsStatic ? null : target));
            }
        }
        return this;
    }

    OperationSet Add(OperationEntry entry) {
        if (entries.Any(e => string.Equals(e.Name, entry.Name, StringComparison.OrdinalIgnoreCase))) {
            throw new InvalidOperationException($"The operation '{entry.Name}' is in the descriptor two times.");
        }
        entries.Add(entry);
        return this;
    }

    static string AsyncName(string name) => name.EndsWith("Async", StringComparison.Ordinal) ? name[..^5] : name;
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class OperationsAttribute(string group) : Attribute {
    public string Group { get; } = group;
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class OperationAttribute(string? description = null) : Attribute {
    public string? Description { get; } = description;
    public string? Name { get; init; }
}

// One operation of a descriptor. Target is the delegate target; Service is the type that the scope gives.
sealed record OperationEntry(string Name, string? Description, MethodInfo Method, object? Target, Type? Service) {
    public static string? DescriptionOf(ParameterInfo parameter) => parameter.GetCustomAttribute<DescriptionAttribute>()?.Description;
}
