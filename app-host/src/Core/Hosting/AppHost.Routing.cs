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
        // Out of the lock: the converters run the descriptor code of the app, and the checks of each bus.
        IReadOnlyList<IOperationConverter> found = [.. provider.GetServices<IOperationConverter>()];
        provider.GetService<Pipelines>()?.CheckStart();
        foreach (var gateway in found.OfType<GatewayConverter>()) {
            gateway.CheckStart();
        }
        lock (gate) {
            services = provider;
            converters = found;
            running = true;
        }
        Start(stop);
    }

    internal IReadOnlyList<OperationInfo> OperationList() =>
        [.. Converters.SelectMany(c => c.Operations).OrderBy(o => o.Name, StringComparer.Ordinal)];

    internal IReadOnlyCollection<string> OperationNameList() => [.. OperationList().Select(o => o.Name)];

    internal async Task<IMessageResult> RouteAsync(object message, CancellationToken ct, IServiceProvider? scope) {
        ArgumentNullException.ThrowIfNull(message);
        IServiceProvider root;
        IReadOnlyList<IOperationConverter> convert;
        lock (gate) {
            if (!running || services is null) {
                return (Result<Unit>)Errors.Of(Errors.NotRunning, $"{GetType().Name} does not run.");
            }
            root = services;
            convert = converters;
            sends++;
            noSends.Reset();
        }
        try {
            SendFlow.Enter();
            IOperationConverter? owner;
            if (message is Operation operation) {
                var converted = Convert(convert, operation);
                if (converted.Error is { } error) {
                    return (Result<Unit>)error;
                }
                (message, owner) = converted.Value;
            } else {
                var accepting = convert.Where(c => c.Accepts(message.GetType())).ToList();
                if (accepting.Count == 0) {
                    return (Result<Unit>)Errors.Of(Errors.NotExposed,
                        $"The app does not expose {message.GetType().Name}. A send needs a message that a converter accepts.");
                }
                if (accepting.Count > 1) {
                    return (Result<Unit>)Errors.Of(Errors.Ambiguous,
                        $"Two converters accept {message.GetType().Name}: {string.Join(", ", accepting.Select(c => c.GetType().Name))}.");
                }
                owner = accepting[0];
            }
            if (owner is IMessageDispatcher dispatcher) {
                return await dispatcher.DispatchAsync(message, ct).ConfigureAwait(false);
            }
            if (scope is not null) {
                return await BusSends.PublishAsync(scope, message, ct).ConfigureAwait(false);
            }
            await using var owned = root.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            return await BusSends.PublishAsync(owned.ServiceProvider, message, ct).ConfigureAwait(false);
        } finally {
            lock (gate) {
                if (--sends == 0) {
                    noSends.Set();
                }
            }
        }
    }

    // The one name lookup over all converters: the full name, or a short name that one operation has.
    // The converter that has the name gets the operation with its full name.
    static Result<(object Message, IOperationConverter Owner)> Convert(IReadOnlyList<IOperationConverter> converters, Operation operation) {
        if (converters.Count == 0) {
            return Errors.Of(Errors.NotExposed, "The app has no operation converter.");
        }
        var owners = converters
            .SelectMany(c => c.Operations.Select(o => (Name: o.Name, Converter: c)))
            .GroupBy(o => o.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
        var name = OperationNames.Find(owners.Keys, operation.Name);
        if (name.Error is { } notFound) {
            return notFound;
        }
        var found = owners[name.Value];
        if (found.Select(f => f.Converter).Distinct().Count() > 1) {
            return Errors.Of(Errors.Ambiguous, $"Two converters have the operation '{name.Value}'. Give one of them another name.");
        }
        var converted = found[0].Converter.Convert(operation with { Name = found[0].Name });
        if (converted.Error is { } error) {
            return error;
        }
        return (converted.Value, found[0].Converter);
    }
}
