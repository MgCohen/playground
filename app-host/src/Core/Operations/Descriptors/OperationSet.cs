namespace AppHosting;

using System.ComponentModel;
using System.Reflection;

// The operations of the descriptors and of Expose. Each one becomes an OperationCall message.
public sealed class OperationSet {
    readonly List<OperationEntry> entries = [];

    internal IReadOnlyList<OperationEntry> Entries => entries;

    // Adds an operation that calls a delegate. A parameter of a registered service type comes from the scope;
    // a CancellationToken is the cancel of the send; each other parameter is an operation value.
    public OperationSet Add(string name, string? description, Delegate run, Effect effect = Effect.Write) {
        ArgumentNullException.ThrowIfNull(run);
        return Add(new OperationEntry(name, description, run.Method, run.Target, null, effect));
    }

    public OperationSet Add(string name, Delegate run) => Add(name, null, run);

    // The one Expose rule. If the type has no [Operation] method, each public method that it declares is an operation.
    // If it has some, only those are operations, with the values of the attribute. The group is the given name,
    // else [Operations], else the type name. The scope gives the instance.
    public OperationSet Expose<TTarget>(string? group = null) where TTarget : class => Expose(typeof(TTarget), group);

    internal OperationSet Expose(Type target, string? group) {
        group ??= target.GetCustomAttribute<OperationsAttribute>()?.Group ?? target.Name;
        var methods = target.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .ToList();
        var marked = methods.Where(method => method.GetCustomAttribute<OperationAttribute>() is not null).ToList();
        foreach (var method in marked.Count > 0 ? marked : methods) {
            var attribute = method.GetCustomAttribute<OperationAttribute>();
            var name = OperationNames.Of(group, attribute?.Name ?? AsyncName(method.Name));
            Add(new OperationEntry(name, attribute?.Description, method, null, method.IsStatic ? null : target,
                attribute?.Effect ?? Effect.Write));
        }
        return this;
    }

    OperationSet Add(OperationEntry entry) {
        if (entries.Any(e => string.Equals(e.Name, entry.Name, StringComparison.OrdinalIgnoreCase))) {
            throw new InvalidOperationException($"The operation '{entry.Name}' is in the descriptors two times.");
        }
        entries.Add(entry);
        return this;
    }

    static string AsyncName(string name) => name.EndsWith("Async", StringComparison.Ordinal) ? name[..^5] : name;
}

// One operation of a descriptor. Target is the delegate target; Service is the type that the scope gives.
sealed record OperationEntry(string Name, string? Description, MethodInfo Method, object? Target, Type? Service, Effect Effect) {
    public static string? DescriptionOf(ParameterInfo parameter) => parameter.GetCustomAttribute<DescriptionAttribute>()?.Description;
}
