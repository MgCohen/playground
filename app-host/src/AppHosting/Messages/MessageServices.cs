namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

public static class MessageServices {
    // Registers THandler as a scoped service for each IHandler<TMessage, TResult> that it implements.
    public static IServiceCollection AddHandler<THandler>(this IServiceCollection services) where THandler : class {
        var contracts = typeof(THandler).GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHandler<,>))
            .ToList();
        if (contracts.Count == 0) {
            throw new ArgumentException($"{typeof(THandler).Name} implements no IHandler<TMessage, TResult>.");
        }
        foreach (var contract in contracts) {
            services.AddScoped(contract, typeof(THandler));
        }
        return services;
    }
}
