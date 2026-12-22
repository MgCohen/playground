namespace AppHosting.Tests;

using Autofac;
using Autofac.Extensions.DependencyInjection;
using Calculator.Full;
using Microsoft.Extensions.DependencyInjection;

// Each default is a choice: the container, the scope, the converter, and the pipeline stages.
public class SwapTests {
    [Test]
    public async Task Another_container_builds_the_services() {
        await using var app = ProbeApp.On(new LocalHost())
            .WithContainer(services => {
                var builder = new ContainerBuilder();
                builder.Populate(services);
                return new AutofacServiceProvider(builder.Build());
            })
            .Run();

        var result = await app.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "1")));

        Assert.That(app.Provider, Is.TypeOf<AutofacServiceProvider>());
        Assert.That(result.Value, Is.EqualTo(2d));
    }

    [Test]
    public async Task A_host_can_give_its_own_scope() {
        var host = new ScopeHost();
        await using var app = ProbeApp.On(host)
            .WithServices(services => services.AddScoped<Counter>())
            .AddOperation("count/next", (Counter counter) => ++counter.Value)
            .Run();
        using var scope = app.Provider.CreateScope();

        await host.SendIn(scope.ServiceProvider, Operation.Of("count/next"));
        var second = await host.SendIn(scope.ServiceProvider, Operation.Of("count/next"));
        var own = await app.SendAsync(Operation.Of("count/next"));

        Assert.That(second.Value, Is.EqualTo(2));
        Assert.That(own.Value, Is.EqualTo(1));
    }

    [Test]
    public async Task The_app_can_add_a_converter_of_its_own() {
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services.AddSingleton<IOperationConverter, PingConverter>())
            .Run();

        var result = await app.SendAsync(Operation.Of("anything", ("name", "bo")));

        Assert.That(result.Value, Is.EqualTo(new Pong("pong bo")));
    }

    [Test]
    public async Task A_typed_send_that_two_converters_accept_is_ambiguous() {
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services.AddSingleton<IOperationConverter, PingConverter>())
            .Run();

        var result = await app.SendAsync((object)new Ping("bo"));

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.Ambiguous));
    }

    [Test]
    public async Task The_app_can_remove_a_default_strategy() {
        await using var noMessages = ProbeApp.On(new LocalHost()).WithStep(app => app.WithoutMessageIntegration()).Run();
        await using var noDescriptors = ProbeApp.On(new LocalHost()).WithStep(app => app.WithoutDescriptors()).Run();

        var ping = await noMessages.SendAsync(Operation.Of("tests/ping", ("name", "bo")));
        var add = await noMessages.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "2")));
        var noAdd = await noDescriptors.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "2")));
        var pong = await noDescriptors.SendAsync(Operation.Of("tests/ping", ("name", "bo")));

        Assert.That(ping.Error?.Code, Is.EqualTo(Errors.NotFound));
        Assert.That(add.Value, Is.EqualTo(3d));
        Assert.That(noAdd.Error?.Code, Is.EqualTo(Errors.NotFound));
        Assert.That(pong.Value, Is.EqualTo(new Pong("pong bo")));
    }

    [Test]
    public async Task Each_ScanTypes_call_adds_assemblies_and_turns_off_the_default() {
        await using var other = ProbeApp.On(new LocalHost()).ScanTypes(typeof(Calculator.Full.CalculatorApp).Assembly).Run();
        await using var both = ProbeApp.On(new LocalHost())
            .ScanTypes(typeof(Calculator.Full.CalculatorApp).Assembly)
            .ScanTypes(typeof(Ping).Assembly)
            .Run();

        var missing = await other.SendAsync(Operation.Of("tests/ping", ("name", "bo")));
        var found = await both.SendAsync(Operation.Of("tests/ping", ("name", "bo")));

        Assert.That(missing.Error?.Code, Is.EqualTo(Errors.NotFound));
        Assert.That(found.Value, Is.EqualTo(new Pong("pong bo")));
    }

    [Test]
    public async Task A_validation_stage_rejects_and_an_after_stage_sees_each_result() {
        var after = new Seen();
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services
                .AddSingleton(new NoNegative(on: true))
                .AddSingleton(after))
            .Run();

        var rejected = await app.SendAsync(Operation.Of("calc/add", ("a", "-1"), ("b", "1")));
        var passed = await app.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "1")));

        Assert.That(rejected.Error?.Code, Is.EqualTo("calc.negative"));
        Assert.That(passed.Value, Is.EqualTo(2d));
        Assert.That(after.Results, Is.EqualTo(new object?[] { "calc.negative", 2d }));
    }

    sealed class Counter {
        public int Value { get; set; }
    }

    sealed class ScopeHost : AppHost {
        protected override void Configure(string[] args) {
        }

        public Task<IMessageResult> SendIn(IServiceProvider scope, Operation operation) => Channel.SendAsync(operation, default, scope);
    }

    sealed class PingConverter : IOperationConverter {
        public IReadOnlyList<OperationInfo> Operations { get; } = [new("anything", null, [], typeof(Pong))];

        public bool Accepts(Type message) => message == typeof(Ping);

        public Result<object> Convert(Operation operation) => new Ping(operation.Values["name"] ?? "");
    }

    // The type scan finds each stage of the test assembly, so it runs in each app of the tests. A stage acts only
    // when its test registers it as a service; the bus then takes that instance.
    public sealed class NoNegative(bool on = false) : Validator<OperationCall> {
        public override Error? Validate(IEnvelope<OperationCall> envelope) =>
            on && envelope.Message.Name == "calc/add" && envelope.Message.Values["a"] is double a && a < 0
                ? new Error("calc.negative", "The calculator takes no negative numbers.")
                : null;
    }

    public sealed class Seen : AfterHook<OperationCall> {
        public List<object?> Results { get; } = [];

        public override Task AfterAsync(IEnvelope<OperationCall> envelope, IMessageResult outcome) {
            Results.Add(outcome.Error?.Code ?? outcome.Value);
            return Task.CompletedTask;
        }
    }
}
