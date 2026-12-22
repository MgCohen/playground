namespace AppHosting.Tests;

using System.Net.Http.Json;
using System.Text.Json;
using AppHosting.Hosts;
using Microsoft.Extensions.DependencyInjection;
using Serialization;
using TypeScan;

// An app that keeps its own container (an encapsulated VSA app) and has no AppHost code. AppHost fronts it with a
// gateway: two containers, and each send reaches the bus of the app container.
[NonParallelizable]
public class GatewayTests {
    static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    [Test]
    public async Task Local_sends_reach_the_bus_and_the_stages_of_the_app() {
        using var inner = EncapsulatedApp();
        await using var app = AppBuilder<DefaultApp>.WithHost(new LocalHost())
            .WithStep(composition => composition.AddGateway(inner))
            .Run();

        Result<Pong> typed = await app.SendAsync(new Ping("ann"));
        var byName = await app.SendAsync(Operation.Of("ping", ("name", "bo")));

        Assert.That(typed.Value, Is.EqualTo(new Pong("pong ann")));
        Assert.That(byName.Value, Is.EqualTo(new Pong("pong bo")));
        Assert.That(inner.GetRequiredService<InnerCalls>().Names, Is.EqualTo(new[] { "ann", "bo" }));
    }

    [Test]
    public async Task A_host_lists_and_runs_the_commands_of_the_app() {
        using var inner = EncapsulatedApp();
        var output = new StringWriter();

        var exit = await AppBuilder<DefaultApp>.WithHost(new ConsoleHost(output, new StringWriter()), ["tests", "ping", "--name", "bo"])
            .WithStep(composition => composition.AddGateway(inner))
            .Run().Completion.WaitAsync(Wait);

        Assert.That(exit, Is.EqualTo(0));
        Assert.That(output.ToString(), Does.Contain("pong bo"));
    }

    [Test]
    public async Task Each_command_has_one_owner() {
        using var inner = EncapsulatedApp();
        await using var app = AppBuilder<DefaultApp>.WithHost(new LocalHost())
            .WithStep(composition => composition.AddGateway(inner))
            .Run();

        var result = await app.SendAsync(Operation.Of("nope"));

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.NotFound));
        Assert.That(result.Error?.Message, Does.Contain("tests/ping"));
        Assert.That(result.Error?.Message, Does.Not.Contain("calc/"));
    }

    [Test]
    public async Task The_stages_of_the_app_still_run_on_its_own_operations() {
        using var inner = EncapsulatedApp();
        var seen = new SwapTests.Seen();
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services.AddSingleton(seen))
            .WithStep(composition => composition.AddGateway(inner))
            .Run();

        var sum = await app.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "2")));
        var pong = await app.SendAsync(Operation.Of("tests/ping", ("name", "ann")));

        Assert.That(sum.Value, Is.EqualTo(3d));
        Assert.That(seen.Results, Is.EqualTo(new object?[] { 3d }));
        Assert.That(pong.Value, Is.EqualTo(new Pong("pong ann")));
        Assert.That(inner.GetRequiredService<InnerCalls>().Names, Is.EqualTo(new[] { "ann" }));
    }

    [Test]
    public async Task A_handler_of_the_app_that_throws_gives_failed() {
        using var inner = EncapsulatedApp();
        await using var app = AppBuilder<DefaultApp>.WithHost(new LocalHost())
            .WithStep(composition => composition.AddGateway(inner))
            .Run();

        var result = await app.SendAsync(new Ping("boom"));

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.Failed));
    }

    [Test]
    public async Task The_web_host_runs_the_commands_of_the_app() {
        using var inner = EncapsulatedApp();
        var host = new WebHost();
        await using var app = AppBuilder<DefaultApp>.WithHost(host, ["--urls", "http://127.0.0.1:0"])
            .WithStep(composition => composition.AddGateway(inner))
            .Run();
        using var http = new HttpClient { BaseAddress = new Uri(host.Urls[0]) };

        var pong = await http.PostAsJsonAsync("/api/tests/ping", new { name = "bo" });

        Assert.That((await pong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("text").GetString(), Is.EqualTo("pong bo"));
        Assert.That(inner.GetRequiredService<InnerCalls>().Names, Is.EqualTo(new[] { "bo" }));
    }

    [Test]
    public void A_container_without_the_shared_libraries_gives_a_clear_error() {
        using var empty = new ServiceCollection().BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() =>
            AppBuilder<DefaultApp>.WithHost(new LocalHost()).WithStep(composition => composition.AddGateway(empty)).Run());

        Assert.That(error!.Message, Does.Contain("ISerializer"));
    }

    // The container of the app: its own type scan, serializer and bus. Nothing here references AppHost.
    static ServiceProvider EncapsulatedApp() {
        var types = new TypesOf(new TypeScope([typeof(Ping).Assembly], [typeof(Ping).Namespace!], []));
        var services = new ServiceCollection();
        services.AddSingleton<InnerCalls>();
        services.AddSerializer(types);
        services.AddBus();
        return services.BuildServiceProvider();
    }
}

public sealed class InnerCalls {
    public List<string> Names { get; } = [];
}

// A stage of the app container. The type scan of other test apps finds it too; there it has no InnerCalls and does nothing.
public sealed class InnerCallLog : AfterHook<Ping> {
    public override Task AfterAsync(IEnvelope<Ping> envelope, IMessageResult outcome) {
        envelope.Services.GetService<InnerCalls>()?.Names.Add(envelope.Message.Name);
        return Task.CompletedTask;
    }
}
