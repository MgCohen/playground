namespace AppHosting.Hosts.Web;

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// ASP.NET Core minimal API. GET {prefix} lists the operations with their input schema.
// GET or POST {prefix}/{group}/{name} runs one operation: the query and the JSON body give the values.
// Each request runs in the request scope of ASP.NET Core.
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
        web.MapGet(Prefix, () => Results.Json(new JsonArray([.. Operations.Select(o => (JsonNode)OperationJson.Describe(o))])));
        web.MapMethods(Prefix + "/{**name}", [HttpMethods.Get, HttpMethods.Post], HandleAsync);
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

    async Task<IResult> HandleAsync(HttpContext http, string name) {
        Dictionary<string, string?> values;
        try {
            values = await ValuesAsync(http.Request, http.RequestAborted);
        } catch (JsonException e) {
            return Problem(Errors.Of(Errors.NotValid, $"The body is not a JSON object: {e.Message}"));
        }
        var result = await SendAsync(new Operation(name, values), http.RequestAborted, http.RequestServices);
        return result.Error is { } error ? Problem(error) : Results.Json(OperationJson.Value(result.Value), OperationJson.Options);
    }

    static async Task<Dictionary<string, string?>> ValuesAsync(HttpRequest request, CancellationToken ct) {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (HttpMethods.IsPost(request.Method) && request.ContentLength != 0) {
            using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
            if (body.RootElement.ValueKind != JsonValueKind.Object) {
                throw new JsonException("The body must be a JSON object.");
            }
            values = OperationJson.Values(body.RootElement);
        }
        foreach (var (key, query) in request.Query) {
            values.TryAdd(key, query.ToString());
        }
        return values;
    }

    static IResult Problem(Error error) =>
        Results.Problem(title: error.Code, detail: error.Message, statusCode: Errors.HttpStatus(error));

    // Only the stop path of the app reacts to Ctrl+C.
    sealed class NoConsoleLifetime : IHostLifetime {
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    sealed class FunctionFactory(Func<IServiceCollection, IServiceProvider> build) : IServiceProviderFactory<IServiceCollection> {
        public IServiceCollection CreateBuilder(IServiceCollection services) => services;

        public IServiceProvider CreateServiceProvider(IServiceCollection containerBuilder) => build(containerBuilder);
    }
}
