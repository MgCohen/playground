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

    sealed class InlineSource(Action<OperationSet> describe) : IOperationSource {
        public void Describe(OperationSet set) => describe(set);
    }
}
