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
            .WithOperations(set => set.Add("count/next", (Counter counter) => ++counter.Value))
            .Run();
        using var scope = app.Provider.CreateScope();

        await host.SendIn(scope.ServiceProvider, Operation.Of("count/next"));
        var second = await host.SendIn(scope.ServiceProvider, Operation.Of("count/next"));
        var own = await app.SendAsync(Operation.Of("count/next"));

        Assert.That(second.Value, Is.EqualTo(2));
        Assert.That(own.Value, Is.EqualTo(1));
    }

    [Test]
    public async Task The_app_can_replace_the_converter() {
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services.AddSingleton<IOperationConverter, PingConverter>())
            .Run();

        var result = await app.SendAsync(Operation.Of("anything", ("name", "bo")));

        Assert.That(result.Value, Is.EqualTo("pong bo"));
    }

    [Test]
    public async Task A_validation_stage_rejects_and_an_after_stage_sees_each_result() {
        var after = new Seen();
        await using var app = ProbeApp.On(new LocalHost())
            .WithServices(services => services
                .AddSingleton<IValidation, NoNegative>()
                .AddSingleton<IAfterCall>(after))
            .Run();

        var rejected = await app.SendAsync(Operation.Of("calc/add", ("a", "-1"), ("b", "1")));
        var passed = await app.SendAsync(Operation.Of("calc/add", ("a", "1"), ("b", "1")));

        Assert.That(rejected.Error?.Code, Is.EqualTo("calc.negative"));
        Assert.That(passed.Value, Is.EqualTo(2d));
        Assert.That(after.Results, Is.EqualTo(new object?[] { 2d }));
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
        public IReadOnlyCollection<string> Names => ["anything"];

        public bool Accepts(Type message) => message == typeof(Ping);

        public Result<object> Convert(Operation operation) => new Ping(operation.Values["name"] ?? "");
    }

    sealed class NoNegative : Validator<OperationCall> {
        public override Error? Validate(IEnvelope<OperationCall> envelope) =>
            envelope.Message.Name == "calc/add" && envelope.Message.Values["a"] is double a && a < 0
                ? new Error("calc.negative", "The calculator takes no negative numbers.")
                : null;
    }

    sealed class Seen : IAfterCall {
        public List<object?> Results { get; } = [];

        public ValueTask AfterAsync(Envelope envelope, IMessageResult result) {
            Results.Add(result.Value);
            return ValueTask.CompletedTask;
        }
    }
}
