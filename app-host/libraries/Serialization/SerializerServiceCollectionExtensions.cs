namespace Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TypeScan;

public static class SerializerServiceCollectionExtensions {
    public static IServiceCollection AddSerializer(this IServiceCollection services, TypesOf types) {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormat, JsonFormat>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<Converter, CommandConverter>());
        foreach (var type in types.Declared) {
            if (type.IsSubclassOf(typeof(Converter))) {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(Converter), type));
            } else if (typeof(IFormat).IsAssignableFrom(type)) {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(IFormat), type));
            }
        }
        services.TryAddSingleton(types);
        services.TryAddSingleton<ISerializer, Serializer>();
        return services;
    }
}
