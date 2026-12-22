namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The base of each host. It owns the hosting (services, arguments, start, stop) and the routing of each send:
// state check, scope, converters, bus. A subclass adds only its transport: it reads input, sends it through
// Channel, and writes the result. The app forwards its own sends to the same routing.
public abstract partial class AppHost : IDisposable {
    readonly object gate = new();
    readonly ManualResetEventSlim noSends = new(initialState: true);
    IServiceProvider? services;
    IReadOnlyList<IOperationConverter> converters = [];
    bool running;
    bool disposed;
    int sends;
    int claimed;

    // The constructor is free for the parts of the host. A deploy host (each public, concrete subclass outside the
    // core) needs a public constructor with no required parameter: the source generator stops the build if it has none.
    protected AppHost() {
        Channel = new RoutingChannel(this);
    }

    // The command line of the app. The builder gives it before Configure.
    protected string[] Args { get; private set; } = [];

    // The root provider of the app. Null before the start and after the stop.
    protected IServiceProvider? Services {
        get {
            lock (gate) {
                return services;
            }
        }
    }

    // The routing, as a transport sees it.
    protected IOperationChannel Channel { get; }

    IReadOnlyList<IOperationConverter> Converters {
        get {
            lock (gate) {
                return converters;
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
            if (!SendFlow.IsInside) {
                noSends.Wait();
            }
            IServiceProvider? ended;
            lock (gate) {
                ended = services;
                services = null;
                converters = [];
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

    // Each host reads its command line here, before the services. The builder calls it once.
    protected abstract void Configure(string[] args);

    // The services of the platform. The builder calls it before the composition of the app.
    protected virtual void ConfigureServices(IServiceCollection services) {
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
}
