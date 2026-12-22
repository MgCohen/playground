namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TypeScan;

// What an app adds in its one composition hook (App.Compose): its services and its operations.
// The operations come from three strategies: messages (each handled ICommand type of the type scan),
// descriptors and single operations (AddDescriptor, AddOperation) and exposed methods (Expose).
public sealed class AppComposition {
    internal AppComposition(IServiceCollection services) {
        Services = services;
    }

    public IServiceCollection Services { get; }

    // Exposes the methods of TTarget (the one Expose rule of OperationSet). TTarget is a singleton, unless the app
    // registers it.
    public AppComposition Expose<TTarget>(string? group = null) where TTarget : class {
        Services.TryAddSingleton<TTarget>();
        Services.AddSingleton<IOperationSource>(new InlineSource(set => set.Expose(typeof(TTarget), group)));
        return this;
    }

    // Adds a descriptor: a class that describes operations in code.
    public AppComposition AddDescriptor<TDescriptor>() where TDescriptor : class, IOperationSource {
        Services.AddSingleton<IOperationSource, TDescriptor>();
        return this;
    }

    // Adds one operation that calls a delegate.
    public AppComposition AddOperation(string name, Delegate run) => AddOperation(name, null, run);

    public AppComposition AddOperation(string name, string? description, Delegate run, Effect effect = Effect.Write) {
        ArgumentNullException.ThrowIfNull(run);
        Services.AddSingleton<IOperationSource>(new InlineSource(set => set.Add(name, description, run, effect)));
        return this;
    }

    // Adds assemblies to the type scan: the message integration finds the commands, the handlers and the stages there.
    // Each call adds. Without a call, the scan is the assembly of the app class and the entry assembly.
    public AppComposition ScanTypes(params Assembly[] assemblies) {
        ArgumentNullException.ThrowIfNull(assemblies);
        if (Services.LastOrDefault(d => d.ImplementationInstance is ScanList)?.ImplementationInstance is not ScanList list) {
            list = new ScanList();
            Services.AddSingleton(list);
        }
        list.Assemblies.AddRange(assemblies);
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
    // Without the descriptors, AppHost adds no OperationCall pipeline: Expose, AddDescriptor and AddOperation then have no effect.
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
