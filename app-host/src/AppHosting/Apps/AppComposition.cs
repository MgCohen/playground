namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// What an app adds in its one composition hook (App.Compose): its services and its operation descriptors.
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

    public AppComposition AddOperations(Action<OperationSet> describe) {
        ArgumentNullException.ThrowIfNull(describe);
        Services.AddSingleton<IOperationSource>(new InlineSource(describe));
        return this;
    }

    sealed class InlineSource(Action<OperationSet> describe) : IOperationSource {
        public void Describe(OperationSet set) => describe(set);
    }
}

// One step of the composition, after the composition of the app. For a custom builder or a test.
public interface ICompositionStep {
    void Apply(AppComposition composition);
}
