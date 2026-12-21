namespace AppHosting.Hosts;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Only the stop path of the app reacts to Ctrl+C.
sealed class NoConsoleLifetime : IHostLifetime {
    public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

// The container function of the builder as the provider factory of ASP.NET Core.
sealed class FunctionFactory(Func<IServiceCollection, IServiceProvider> build) : IServiceProviderFactory<IServiceCollection> {
    public IServiceCollection CreateBuilder(IServiceCollection services) => services;

    public IServiceProvider CreateServiceProvider(IServiceCollection containerBuilder) => build(containerBuilder);
}
