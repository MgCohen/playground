namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The base of each host. It owns the hosting (services, arguments, start, stop) and the routing of each send:
// state check, scope, converter, bus. A subclass adds only its transport: it reads input, calls SendAsync,
// and writes the result. The app forwards its own sends to the same routing.
public abstract class AppHost : IDisposable {
    readonly object gate = new();
    readonly ManualResetEventSlim noSends = new(initialState: true);
    IServiceProvider? services;
    IOperationConverter? converter;
    bool running;
    bool disposed;
    int sends;
    int claimed;

    protected AppHost(string[] args) {
        Args = args ?? throw new ArgumentNullException(nameof(args));
    }

    protected string[] Args { get; set; }

    // The root provider of the app. Null before the start and after the stop.
    protected IServiceProvider? Services {
        get {
            lock (gate) {
                return services;
            }
        }
    }

    // The operations of the converter, with their metadata if the converter has a catalog.
    protected IReadOnlyList<OperationInfo> Operations => Converter switch {
        IOperationCatalog catalog => catalog.Operations,
        { } plain => [.. plain.Names.Select(n => new OperationInfo(n, null, [], typeof(object)))],
        null => [],
    };

    protected IReadOnlyCollection<string> OperationNames => Converter?.Names ?? [];

    IOperationConverter? Converter {
        get {
            lock (gate) {
                return converter;
            }
        }
    }

    public void Dispose() {
        lock (gate) {
            if (disposed) {
                return;
            }
            disposed = true;
            running = false;
        }
        try {
            Stop();
        } finally {
            if (!HostWork.IsCurrent) {
                noSends.Wait();
            }
            IServiceProvider? ended;
            lock (gate) {
                ended = services;
                services = null;
                converter = null;
            }
            switch (ended) {
                case IAsyncDisposable async:
                    async.DisposeAsync().AsTask().GetAwaiter().GetResult();
                    break;
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
            }
            GC.SuppressFinalize(this);
        }
    }

    protected virtual IServiceCollection CreateServices() => new ServiceCollection();

    // The services of the platform. The builder calls it before the kernel and the modules.
    protected virtual void Configure(IServiceCollection services) {
    }

    // The container is a choice: the builder gives its container function, else the default provider.
    protected virtual IServiceProvider BuildProvider(IServiceCollection services, Func<IServiceCollection, IServiceProvider>? container) =>
        container?.Invoke(services) ?? services.BuildServiceProvider();

    protected virtual HostArguments Arguments(string[] args) => HostArguments.Read(args);

    // Starts the transport, and sends each stop source of the transport to stop.Request.
    protected virtual void Start(AppStop stop) {
    }

    // Stops the transport. Dispose calls it, then waits for the sends, then disposes the services.
    protected virtual void Stop() {
    }

    // The routing. scope: a scope that the transport already has (for example an HTTP request); else a new scope.
    protected Task<IMessageResult> SendAsync(Operation operation, CancellationToken ct = default, IServiceProvider? scope = null) =>
        RouteAsync(operation, ct, scope);

    protected Task<IMessageResult> SendAsync(object message, CancellationToken ct = default, IServiceProvider? scope = null) =>
        RouteAsync(message, ct, scope);

    internal void Claim() {
        if (Interlocked.Exchange(ref claimed, 1) == 1) {
            throw new InvalidOperationException($"{GetType().Name} is for one app only. Give a new host to each AppBuilder.");
        }
    }

    internal HostArguments ReadArguments() => Arguments(Args);

    internal IServiceCollection NewServices() => CreateServices();

    internal void ConfigureServices(IServiceCollection services) => Configure(services);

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
            HostWork.Mark();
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

// A host with no transport: the code that holds the app sends with app.SendAsync.
public sealed class LocalHost() : AppHost([]);
