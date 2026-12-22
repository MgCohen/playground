namespace AppHosting.Tests;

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
