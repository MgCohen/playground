namespace Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;

public static class ScopeRouting {
    public static IDisposable JoinRouter(this IServiceProvider scope) {
        if (scope is null) {
            throw new ArgumentNullException(nameof(scope));
        }
        return scope.GetService<Bus>() is { } bus ? bus.Join() : new Unsubscribe(() => { });
    }
}
