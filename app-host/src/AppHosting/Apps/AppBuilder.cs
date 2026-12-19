namespace AppHosting;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

// The execution root: it makes one app, composes its services and runs it on one host.
public sealed class AppBuilder<TApp> where TApp : App {
    readonly AppHost host;
    readonly List<Module> modules = [];
    readonly List<ICompositionStep> steps = [];
    Func<IServiceCollection, IServiceProvider>? container;
    Func<TApp> create = Create;
    int ran;

    AppBuilder(AppHost host) {
        this.host = host;
    }

    public static AppBuilder<TApp> WithHost(AppHost host) {
        ArgumentNullException.ThrowIfNull(host);
        host.Claim();
        return new AppBuilder<TApp>(host);
    }

    public AppBuilder<TApp> WithModules(params Module[] add) {
        ArgumentNullException.ThrowIfNull(add);
        modules.AddRange(add);
        return this;
    }

    public AppBuilder<TApp> WithServices(Action<IServiceCollection> configure) {
        ArgumentNullException.ThrowIfNull(configure);
        return WithStep(new ServicesStep(configure));
    }

    public AppBuilder<TApp> WithStep(ICompositionStep step) {
        steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
        return this;
    }

    // The container is a choice: give a function that builds a provider from the service collection.
    public AppBuilder<TApp> WithContainer(Func<IServiceCollection, IServiceProvider> build) {
        container = build ?? throw new ArgumentNullException(nameof(build));
        return this;
    }

    // Adds a descriptor: an IOperationSource with a constructor with no parameters, or a class with [Operation] methods.
    public AppBuilder<TApp> WithOperations<TSource>() where TSource : class =>
        WithServices(services => {
            if (typeof(IOperationSource).IsAssignableFrom(typeof(TSource))) {
                services.AddSingleton(typeof(IOperationSource), typeof(TSource));
                return;
            }
            services.TryAddScoped<TSource>();
            services.AddSingleton<IOperationSource>(new InlineSource(set => set.AddMethods(typeof(TSource))));
        });

    public AppBuilder<TApp> WithOperations(Action<OperationSet> describe) {
        ArgumentNullException.ThrowIfNull(describe);
        return WithServices(services => services.AddSingleton<IOperationSource>(new InlineSource(describe)));
    }

    public AppBuilder<TApp> WithApp(Func<TApp> factory) {
        create = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public TApp Run() {
        if (Interlocked.Exchange(ref ran, 1) == 1) {
            throw new InvalidOperationException($"This AppBuilder already ran {typeof(TApp).Name}. Make a new AppBuilder for the next run.");
        }
        TApp app;
        IServiceProvider provider;
        try {
            app = create() ?? throw new InvalidOperationException($"The factory of WithApp gave no {typeof(TApp).Name}.");
            var services = host.NewServices();
            Compose(app, services);
            provider = host.NewProvider(services, container);
        } catch {
            host.Dispose();
            throw;
        }
        app.Start(host, provider, provider.GetRequiredService<AppStop>());
        return app;
    }

    // The fixed order: host, kernel, modules, steps, then the defaults. Each default uses TryAdd,
    // so a registration of the app replaces it.
    void Compose(TApp app, IServiceCollection services) {
        host.ConfigureServices(services);
        app.Kernel.Configure(services);
        foreach (var module in modules) {
            module.Configure(services);
        }
        foreach (var step in steps) {
            step.Apply(services);
        }
        services.TryAddSingleton(host.ReadArguments());
        services.TryAddSingleton<AppStop>();
        services.TryAddSingleton<BusContext>();
        services.TryAddScoped<IBus, Bus>();
        services.TryAddScoped<IHandler<OperationCall, object?>, OperationCallHandler>();
        services.TryAddSingleton<IOperationConverter, DescriptorConverter>();
        if (!services.Any(d => d.ServiceType == typeof(ILoggerFactory))) {
            services.AddLogging();
        }
    }

    static TApp Create() {
        var constructor = typeof(TApp).IsAbstract ? null : typeof(TApp).GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        if (constructor is null) {
            throw new InvalidOperationException(
                $"{typeof(TApp).Name} has no constructor with no parameters. Give one with WithApp(() => new {typeof(TApp).Name}(...)).");
        }
        try {
            return (TApp)constructor.Invoke(null);
        } catch (TargetInvocationException e) when (e.InnerException is { } inner) {
            ExceptionDispatchInfo.Capture(inner).Throw();
            throw;
        }
    }

    sealed class ServicesStep(Action<IServiceCollection> configure) : ICompositionStep {
        public void Apply(IServiceCollection services) => configure(services);
    }

    sealed class InlineSource(Action<OperationSet> describe) : IOperationSource {
        public void Describe(OperationSet set) => describe(set);
    }
}
