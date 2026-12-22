namespace TypeScan;

using System.Reflection;

public sealed class TypeScope {
    public TypeScope(IEnumerable<Assembly> assemblies, IEnumerable<string> namespaces, IEnumerable<Type> closeArguments) {
        Assemblies = [.. (assemblies ?? throw new ArgumentNullException(nameof(assemblies))).Distinct()];
        Namespaces = [.. (namespaces ?? throw new ArgumentNullException(nameof(namespaces))).Distinct()];
        CloseArguments = [.. (closeArguments ?? throw new ArgumentNullException(nameof(closeArguments))).Distinct()];
    }

    public IReadOnlyList<Assembly> Assemblies { get; }

    public IReadOnlyList<string> Namespaces { get; }

    public IReadOnlyList<Type> CloseArguments { get; }

    public bool InNamespaces(Type type) =>
        type.Namespace is { } name
        && Namespaces.Any(root => name == root || name.StartsWith(root + ".", StringComparison.Ordinal));
}
