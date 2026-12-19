namespace AppHosting.Hosts;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// ASP.NET Core minimal API with one endpoint for each operation (see OperationEndpoints).
public class WebHost : AppHost {
    WebApplicationBuilder? builder;
    WebApplication? web;
    StopSignals? signals;
    CancellationTokenRegistration stopping;

    public WebHost(string[] args) : base(args) {
    }

    protected virtual string Prefix => "/api";

    // The addresses of the server after the start, for example to find a free port that the system gave.
    public IReadOnlyList<string> Urls =>
        web?.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses.ToList() ?? [];

    protected override IServiceCollection CreateServices() {
        builder = WebApplication.CreateBuilder(Args);
        builder.Services.AddSingleton<IHostLifetime, NoConsoleLifetime>();
        return builder.Services;
    }

    protected override IServiceProvider BuildProvider(IServiceCollection services, Func<IServiceCollection, IServiceProvider>? container) {
        var built = builder ?? throw new InvalidOperationException($"{GetType().Name} has no services. Run it with an AppBuilder.");
        if (container is not null) {
            built.Host.UseServiceProviderFactory(new FunctionFactory(container));
        }
        web = built.Build();
        builder = null;
        OperationEndpoints.Map(web, Prefix, Channel);
        return web.Services;
    }

    protected override void Start(AppStop stop) {
        web!.StartAsync().GetAwaiter().GetResult();
        stopping = web.Lifetime.ApplicationStopping.Register(() => stop.Request());
        signals = StopSignals.Listen(stop);
    }

    protected override void Stop() {
        signals?.Dispose();
        stopping.Dispose();
        if (web is { } running) {
            web = null;
            running.StopAsync().GetAwaiter().GetResult();
            running.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }
}
