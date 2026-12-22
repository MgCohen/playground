namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TypeScan;

// What an app adds in its one composition hook (App.Compose): its services and its operations.
// The operations come from three strategies: messages (each handled ICommand type of the type scan),
// manual operations (AddOperations) and exposed methods (Expose).
public sealed class AppComposition {
    internal AppComposition(IServiceCollection services) {
        Services = services;
    }

    public IServiceCollection Services { get; }

    // Adds a descriptor: an IOperationSource with a constructor with no parameters, or a class with [Operation] methods.
    public AppComposition AddOperations<TSource>() where TSource : class {
        if (typeof(IOperationSource).IsAssignableFrom(typeof(TSource))) {
            Services.AddSingleton(typeof(IOperationSource), typeof(TSource));
        } else {
            Services.TryAddScoped<TSource>();
            Services.AddSingleton<IOperationSource>(new InlineSource(set => set.AddMethods(typeof(TSource))));
        }
        return this;
    }

    // Exposes each public method of TTarget as an operation. TTarget is a singleton, unless the app registers it.
    public AppComposition Expose<TTarget>(string? group = null) where TTarget : class {
        Services.TryAddSingleton<TTarget>();
        Services.AddSingleton<IOperationSource>(new InlineSource(set => set.AddType(typeof(TTarget), group)));
        return this;
    }

    public AppComposition AddOperations(Action<OperationSet> describe) {
        ArgumentNullException.ThrowIfNull(describe);
        Services.AddSingleton<IOperationSource>(new InlineSource(describe));
        return this;
    }

    // The assemblies of the type scan: the message integration finds the commands and their handlers there.
    // The default is the assembly of the app class and the entry assembly.
    public AppComposition ScanTypes(params Assembly[] assemblies) {
        Services.AddTypeScan(TypeScopes.Of(assemblies));
        return this;
    }

    // Fronts an app that keeps its own container: its handled commands become operations, and each send goes to its
    // own bus. The container needs the type scan, the serializer and the bus of the shared libraries. With a gateway,
    // the commands that the gateway accepts belong to it, so each command has one owner. The type scan of AppHost stays,
    // so the stages of the app still run on its other operations. The app owns the container and disposes it.
    public AppComposition AddGateway(IServiceProvider app) {
        ArgumentNullException.ThrowIfNull(app);
        var gateway = new GatewayConverter(app);
        Services.AddSingleton(gateway);
        Services.AddSingleton<IOperationConverter>(gateway);
        return this;
    }

    // Removes a default strategy. Without the message integration, no command of the type scan is an operation.
    // Without the descriptors, AppHost adds no OperationCall pipeline: Expose and AddOperations then have no effect.
    public AppComposition WithoutMessageIntegration() {
        Services.AddSingleton(new DefaultChoice(DefaultChoice.Messages));
        return this;
    }

    public AppComposition WithoutDescriptors() {
        Services.AddSingleton(new DefaultChoice(DefaultChoice.Descriptors));
        return this;
    }

    sealed class InlineSource(Action<OperationSet> describe) : IOperationSource {
        public void Describe(OperationSet set) => describe(set);
    }
}
