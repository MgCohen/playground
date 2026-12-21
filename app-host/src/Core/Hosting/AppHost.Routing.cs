namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
        lock (gate) {
            services = provider;
            converters = [.. provider.GetServices<IOperationConverter>()];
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
            if (message is Operation operation) {
                var converted = Convert(convert, operation);
                if (converted.Error is { } error) {
                    return (Result<Unit>)error;
                }
                message = converted.Value;
            } else if (!convert.Any(c => c.Accepts(message.GetType()))) {
                return (Result<Unit>)Errors.Of(Errors.NotExposed,
                    $"The app does not expose {message.GetType().Name}. A send needs a message that a converter accepts.");
            }
            if (scope is not null) {
                return await PublishAsync(scope, message, ct).ConfigureAwait(false);
            }
            await using var owned = root.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            return await PublishAsync(owned.ServiceProvider, message, ct).ConfigureAwait(false);
        } finally {
            lock (gate) {
                if (--sends == 0) {
                    noSends.Set();
                }
            }
        }
    }

    // The bus throws the exception of the responder to the caller. The routing is the edge of the app, so it gives
    // an error result: each host then shows it in its own form.
    static async Task<IMessageResult> PublishAsync(IServiceProvider scope, object message, CancellationToken ct) {
        try {
            return await scope.GetRequiredService<Bus>().PublishObject(message, ct).ConfigureAwait(false);
        } catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested) {
            scope.GetService<ILoggerFactory>()?.CreateLogger<AppHost>().LogError(e, "{Message} failed.", message.GetType().Name);
            return (Result<Unit>)Errors.Of(Errors.Failed, e.Message);
        }
    }

    // The one name lookup over all converters: the full name, or a short name that one operation has.
    // The converter that has the name gets the operation with its full name.
    static Result<object> Convert(IReadOnlyList<IOperationConverter> converters, Operation operation) {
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
        return found.Count > 1
            ? Errors.Of(Errors.Ambiguous, $"Two converters have the operation '{name.Value}'. Give one of them another name.")
            : found[0].Converter.Convert(operation with { Name = found[0].Name });
    }
}
