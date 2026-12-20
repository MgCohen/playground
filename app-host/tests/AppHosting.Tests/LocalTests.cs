namespace AppHosting.Tests;

using Calculator.Full;

// The code that holds the app sends with app.SendAsync. It needs no reference to the host.
public class LocalTests {
    CalculatorApp app = null!;

    [SetUp]
    public void Start() => app = AppBuilder<CalculatorApp>.WithHost(new LocalHost()).Run();

    [TearDown]
    public async Task Stop() => await app.DisposeAsync();

    [Test]
    public async Task An_operation_runs_the_library() {
        var result = await app.SendAsync(Operation.Of("calc/add", ("a", "2"), ("b", "3")));

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Value, Is.EqualTo(5d));
    }

    [Test]
    public async Task A_typed_message_gives_a_typed_result() {
        var result = await app.SendAsync(new Ping("ann"));

        Assert.That(result.Value, Is.EqualTo("pong ann"));
    }

    [Test]
    public async Task A_short_name_finds_one_operation() {
        var result = await app.SendAsync(Operation.Of("divide", ("a", "6"), ("b", "3")));

        Assert.That(result.Value, Is.EqualTo(2d));
    }

    [TestCase("nope", Errors.NotFound)]
    [TestCase("add", Errors.Ambiguous)]
    public async Task A_wrong_name_gives_an_error(string name, string code) {
        var result = await app.SendAsync(Operation.Of(name));

        Assert.That(result.Error?.Code, Is.EqualTo(code));
    }

    [Test]
    public async Task A_missing_or_wrong_value_gives_not_valid() {
        var missing = await app.SendAsync(Operation.Of("calc/add", ("a", "2")));
        var wrong = await app.SendAsync(Operation.Of("calc/add", ("a", "2"), ("b", "x")));

        Assert.That(missing.Error?.Code, Is.EqualTo(Errors.NotValid));
        Assert.That(wrong.Error?.Code, Is.EqualTo(Errors.NotValid));
    }

    [Test]
    public async Task An_exception_of_the_library_gives_failed() {
        var result = await app.SendAsync(Operation.Of("calc/divide", ("a", "1"), ("b", "0")));

        Assert.That(result.Error, Is.EqualTo(new Error(Errors.Failed, "Division by zero.")));
    }

    [Test]
    public async Task A_JSON_value_binds_to_a_complex_parameter() {
        var result = await app.SendAsync(Operation.Of("notes/add", ("text", "hi"), ("tags", "[\"a\",\"b\"]")));

        Assert.That(result.Value, Is.TypeOf<Calculator.Core.Note>());
        Assert.That(((Calculator.Core.Note)result.Value!).Tags, Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public async Task An_async_method_with_a_cancel_token_runs() {
        await app.SendAsync(Operation.Of("notes/add", ("text", "one")));

        var result = await app.SendAsync(Operation.Of("notes/list"));

        Assert.That(((IReadOnlyList<Calculator.Core.Note>)result.Value!).Count, Is.EqualTo(1));
    }

    [Test]
    public async Task A_message_with_no_handler_is_not_exposed() {
        var result = await app.SendAsync(new Unknown());

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.NotExposed));
    }

    [Test]
    public async Task A_send_after_the_stop_gives_not_running() {
        app.Stop();

        var result = await app.SendAsync(Operation.Of("calc/history"));

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.NotRunning));
    }

    sealed record Unknown : IMessage<Unit>;
}
