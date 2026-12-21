namespace TypeScan;

using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using TypeScan;

public sealed class TypesOf {
    readonly ConcurrentDictionary<Type, IReadOnlyList<ServiceImplementation>> found = new();
    readonly Lazy<IReadOnlyList<Type>> concrete;

    public TypesOf(TypeScope scope) {
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        concrete = new(() => [.. scope.Assemblies.SelectMany(LoadedTypes.Of).Where(IsConcrete)]);
        Registrations = new TypeRegistrations(this);
    }

    public TypeScope Scope { get; }

    // The concrete, closed types of the scope assemblies.
    public IReadOnlyList<Type> Declared => [.. concrete.Value.Where(type => !type.ContainsGenericParameters)];

    internal TypeRegistrations Registrations { get; }

    public IReadOnlyList<ServiceImplementation> Of(Type baseType) =>
        found.GetOrAdd(baseType ?? throw new ArgumentNullException(nameof(baseType)), Find);

    internal static TypesOf? In(IServiceCollection services) =>
        services.Where(d => !d.IsKeyedService).Select(d => d.ImplementationInstance).OfType<TypesOf>().LastOrDefault();

    internal static Type? ServiceOf(Type type, Type baseType) {
        if (!baseType.IsGenericTypeDefinition) {
            return baseType.IsAssignableFrom(type) && type != baseType ? baseType : null;
        }
        return ClosedBase.Of(type, baseType) ?? ClosedBase.InterfaceOf(type, baseType);
    }

    IReadOnlyList<ServiceImplementation> Find(Type baseType) => [.. concrete.Value
        .Where(type => ServiceOf(type, baseType) is not null)
        .SelectMany(type => type.IsGenericTypeDefinition ? OpenGenerics.CloseOver(type, Scope.CloseArguments).Prepend(type) : [type])
        .Select(type => ServiceOf(type, baseType) is { } service ? new ServiceImplementation(service, type) : null)
        .OfType<ServiceImplementation>()];

    static bool IsConcrete(Type type) =>
        !type.IsAbstract && type.IsClass && !type.IsDefined(typeof(CompilerGeneratedAttribute));
}
