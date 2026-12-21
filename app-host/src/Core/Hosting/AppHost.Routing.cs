namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The part of the base host that the builder and the app use: claim, start, and the routing of each send.
public abstract partial class AppHost {
    internal void Claim() {
        if (Interlocked.Exchange(ref claimed, 1) == 1) {
            throw new InvalidOperationException($"{GetType().Name} is for one app only. Give a new host to each AppBuilder.");
        }
    }

    internal HostArguments ReadArguments() => Arguments(Args);

    internal IServiceCollection NewServices() => CreateServices();

    internal void UseArgs(string[] args) {
        Args = args ?? throw new ArgumentNullException(nameof(args));
        Configure(Args);
    }

    internal void AddServices(IServiceCollection services) => ConfigureServices(services);

    internal IServiceProvider NewProvider(IServiceCollection services, Func<IServiceCollection, IServiceProvider>? container) =>
        BuildProvider(services, container);

    internal void Begin(IServiceProvider provider, AppStop stop) {
        if (provider.GetService<BusContext>() is { } context) {
            context.Context ??= SynchronizationContext.Current;
        }
        lock (gate) {
            services = provider;
            converter = provider.GetService<IOperationConverter>();
            running = true;
        }
        Start(stop);
    }

    internal IReadOnlyList<OperationInfo> OperationList() => Converter switch {
        IOperationCatalog catalog => catalog.Operations,
        { } plain => [.. plain.Names.Select(n => new OperationInfo(n, null, [], typeof(object)))],
        null => [],
    };

    internal IReadOnlyCollection<string> OperationNameList() => Converter?.Names ?? [];

    internal async Task<IMessageResult> RouteAsync(object message, CancellationToken ct, IServiceProvider? scope) {
        ArgumentNullException.ThrowIfNull(message);
        IServiceProvider root;
        IOperationConverter? convert;
        lock (gate) {
            if (!running || services is null) {
                return (Result<Unit>)Errors.Of(Errors.NotRunning, $"{GetType().Name} does not run.");
            }
            root = services;
            convert = converter;
            sends++;
            noSends.Reset();
        }
        try {
            SendFlow.Enter();
            if (message is Operation operation) {
                if (convert is null) {
                    return (Result<Unit>)Errors.Of(Errors.NotExposed, "The app has no operation converter.");
                }
                var converted = convert.Convert(operation);
                if (converted.Error is { } error) {
                    return (Result<Unit>)error;
                }
                message = converted.Value;
            } else if (convert?.Accepts(message.GetType()) != true) {
                return (Result<Unit>)Errors.Of(Errors.NotExposed,
                    $"The app does not expose {message.GetType().Name}. A send needs a message that the converter accepts.");
            }
            if (scope is not null) {
                return await scope.GetRequiredService<IBus>().PublishObjectAsync(message, ct).ConfigureAwait(false);
            }
            await using var owned = root.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            return await owned.ServiceProvider.GetRequiredService<IBus>().PublishObjectAsync(message, ct).ConfigureAwait(false);
        } finally {
            lock (gate) {
                if (--sends == 0) {
                    noSends.Set();
                }
            }
        }
    }
}
