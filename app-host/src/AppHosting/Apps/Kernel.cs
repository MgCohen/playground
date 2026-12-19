namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The install point of an architecture (for example the VSA kernel). The default kernel installs nothing.
public class Kernel {
    protected internal virtual void Configure(IServiceCollection services) {
    }
}

// A unit of services of the app. The builder installs the modules in the order of WithModules.
public abstract class Module {
    protected internal abstract void Configure(IServiceCollection services);
}

// One step of the composition, after the kernel and the modules.
public interface ICompositionStep {
    void Apply(IServiceCollection services);
}
