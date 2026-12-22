namespace TypeScan;

using Microsoft.Extensions.DependencyInjection;

public static class TypeScanServiceCollectionExtensions {
    public static IServiceCollection AddTypeScan(this IServiceCollection services, TypeScope scope) {
        if (TypesOf.In(services) is not null) {
            throw new InvalidOperationException(
                "The services already have a type scan. Call AddTypeScan one time for each service collection.");
        }
        services.AddSingleton(new TypesOf(scope));
        return services;
    }

    public static IServiceCollection AddTypesOf<TBase>(
        this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped) =>
        services.AddTypesOf(typeof(TBase), lifetime);

    public static IServiceCollection AddTypesOf(
        this IServiceCollection services, Type baseType, ServiceLifetime lifetime = ServiceLifetime.Scoped) {
        if (baseType is null) {
            throw new ArgumentNullException(nameof(baseType));
        }
        var types = TypesOf.In(services) ?? throw new InvalidOperationException(
            $"AddTypesOf({baseType.Name}) has no type scan to read. Call AddTypeScan before AddTypesOf.");
        types.Registrations.Add(services, baseType, lifetime);
        return services;
    }
}
