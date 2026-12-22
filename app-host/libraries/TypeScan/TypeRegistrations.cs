namespace TypeScan;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

sealed class TypeRegistrations(TypesOf types) {
    readonly List<TypeRegistration> all = [];

    internal void Add(IServiceCollection services, Type baseType, ServiceLifetime lifetime) {
        if (all.Exists(registration => registration.Base == baseType)) {
            return;
        }
        var registration = new TypeRegistration(baseType, lifetime);
        all.Add(registration);
        foreach (var found in types.Of(baseType)) {
            if (found.Implementation.IsGenericTypeDefinition) {
                services.TryAdd(new ServiceDescriptor(found.Implementation, found.Implementation, lifetime));
            } else {
                Add(services, found.Implementation, lifetime, [new RegisteredService(found.Service, lifetime)]);
            }
        }
    }

    internal IReadOnlyList<Type> Open() => [.. all
        .SelectMany(registration => types.Of(registration.Base))
        .Select(found => found.Implementation)
        .Where(implementation => implementation.IsGenericTypeDefinition)
        .Distinct()];

    internal IReadOnlyList<RegisteredService> ServicesOf(Type closed) => [.. all
        .Select(registration => TypesOf.ServiceOf(closed, registration.Base) is { } service
            ? new RegisteredService(service, registration.Lifetime)
            : null)
        .OfType<RegisteredService>()];

    internal static void Add(
        IServiceCollection services, Type closed, ServiceLifetime lifetime, IEnumerable<RegisteredService> registered) {
        services.TryAdd(new ServiceDescriptor(closed, closed, lifetime));
        foreach (var service in registered) {
            services.Add(new ServiceDescriptor(service.Service, new Forward(closed).Resolve, service.Lifetime));
        }
    }

    internal static Type? ImplementationOf(ServiceDescriptor descriptor) =>
        descriptor.IsKeyedService
            ? null
            : descriptor.ImplementationType ?? (descriptor.ImplementationFactory?.Target as Forward)?.Implementation;

    sealed record TypeRegistration(Type Base, ServiceLifetime Lifetime);

    sealed class Forward(Type implementation) {
        public Type Implementation => implementation;

        public object Resolve(IServiceProvider provider) => provider.GetRequiredService(implementation);
    }
}

sealed record RegisteredService(Type Service, ServiceLifetime Lifetime);
