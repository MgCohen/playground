namespace AppHosting;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Serialization;
using TypeScan;

// The execution root: it makes one app, composes its services and runs it on one host.
public sealed class AppBuilder<TApp> where TApp : App {
    readonly AppHost host;
    readonly List<ICompositionStep> steps = [];
    Func<IServiceCollection, IServiceProvider>? container;
    Func<TApp> create = Create;
    int ran;

    AppBuilder(AppHost host) {
        this.host = host;
    }

    // The host and the command line of the app. The host reads the command line in its Configure.
    public static AppBuilder<TApp> WithHost(AppHost host, string[]? args = null) {
        ArgumentNullException.ThrowIfNull(host);
        host.Claim();
        host.UseArgs(args ?? []);
        return new AppBuilder<TApp>(host);
    }

    // Selects the host of the artifact with APPHOST_HOST, and adds the composition of the manifest.
    public static AppBuilder<TApp> Create(string[] args) =>
        Create(args, Environment.GetEnvironmentVariable(AppBuilder.HostVariable), AppBuilder.Hosts);

    // Selects the host with this name from these hosts. A failed selection runs no app: it exits with code 2.
    public static AppBuilder<TApp> Create(string[] args, string? hostName, IReadOnlyList<HostOption> hosts) {
        ArgumentNullException.ThrowIfNull(args);
        var selected = HostOption.Select(hosts, hostName, out var error);
        var builder = WithHost(selected is null ? new NoHost(error) : selected.Create(), args);
        foreach (var compose in AppBuilder.Compositions) {
            builder.WithStep(compose);
        }
        return builder;
    }

    public AppBuilder<TApp> WithServices(Action<IServiceCollection> configure) {
        ArgumentNullException.ThrowIfNull(configure);
        return WithStep(new Step(app => configure(app.Services)));
    }

    public AppBuilder<TApp> WithStep(ICompositionStep step) {
        steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
        return this;
    }

    public AppBuilder<TApp> WithStep(Action<AppComposition> apply) {
        ArgumentNullException.ThrowIfNull(apply);
        return WithStep(new Step(apply));
    }

    // The container is a choice: give a function that builds a provider from the service collection.
    public AppBuilder<TApp> WithContainer(Func<IServiceCollection, IServiceProvider> build) {
        container = build ?? throw new ArgumentNullException(nameof(build));
        return this;
    }

    // The same verbs as AppComposition, so the minimal level needs no lambda.
    public AppBuilder<TApp> Expose<TTarget>(string? group = null) where TTarget : class =>
        WithStep(new Step(app => app.Expose<TTarget>(group)));

    public AppBuilder<TApp> AddDescriptor<TDescriptor>() where TDescriptor : class, IOperationSource =>
        WithStep(new Step(app => app.AddDescriptor<TDescriptor>()));

    public AppBuilder<TApp> AddOperation(string name, Delegate run) => WithStep(new Step(app => app.AddOperation(name, run)));

    public AppBuilder<TApp> AddOperation(string name, string? description, Delegate run, Effect effect = Effect.Write) =>
        WithStep(new Step(app => app.AddOperation(name, description, run, effect)));

    public AppBuilder<TApp> ScanTypes(params Assembly[] assemblies) => WithStep(new Step(app => app.ScanTypes(assemblies)));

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

    // The fixed order: host, app, steps, then the defaults. Each default uses TryAdd, so a registration of the app
    // replaces it. The app removes a default strategy with AppComposition.Without...
    void Compose(TApp app, IServiceCollection services) {
        host.AddServices(services);
        var composition = new AppComposition(services);
        app.Compose(composition);
        foreach (var step in steps) {
            step.Apply(composition);
        }
        services.TryAddSingleton(host.ReadArguments());
        services.TryAddSingleton<AppStop>();
        if (services.LastOrDefault(d => !d.IsKeyedService && d.ImplementationInstance is TypesOf)?.ImplementationInstance is not TypesOf types) {
            var scan = services.LastOrDefault(d => d.ImplementationInstance is ScanList)?.ImplementationInstance as ScanList;
            services.AddTypeScan(scan is null ? TypeScopes.Default(typeof(TApp)) : TypeScopes.Of(scan.Assemblies));
            types = (TypesOf)services.Last(d => !d.IsKeyedService && d.ImplementationInstance is TypesOf).ImplementationInstance!;
        }
        services.AddSerializer(types);
        services.AddBus();
        if (!DefaultChoice.IsRemoved(services, DefaultChoice.Messages)) {
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IOperationConverter, MessageConverter>());
        }
        if (!DefaultChoice.IsRemoved(services, DefaultChoice.Descriptors)) {
            if (!services.HasPipeline(typeof(OperationCall))) {
                services.AddPipeline(new PipelineBuilder<OperationCall>().Handlers(typeof(OperationCallHandler)));
            }
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IOperationConverter, DescriptorConverter>());
        }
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

    sealed class Step(Action<AppComposition> apply) : ICompositionStep {
        public void Apply(AppComposition composition) => apply(composition);
    }
}
