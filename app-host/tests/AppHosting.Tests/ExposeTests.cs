namespace AppHosting.Tests;

using Calculator.Core;

// The default use: a manifest exposes a library type with no descriptor and no app class.
public class ExposeTests {
    AppEntry.DefaultApp app = null!;

    [SetUp]
    public void Start() => app = AppBuilder<AppEntry.DefaultApp>.WithHost(new LocalHost())
        .WithStep(composition => composition.Expose<Calculator>("calc").Expose<NoteBook>("notes"))
        .Run();

    [TearDown]
    public async Task Stop() => await app.DisposeAsync();

    [Test]
    public async Task Each_public_method_is_an_operation() {
        var result = await app.SendAsync(Operation.Of("calc/add", ("a", "2"), ("b", "3")));

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Value, Is.EqualTo(5d));
    }

    [Test]
    public async Task Properties_are_not_operations() {
        var result = await app.SendAsync(Operation.Of("calc/history"));

        Assert.That(result.Error?.Code, Is.EqualTo(Errors.NotFound));
    }

    [Test]
    public async Task The_exposed_type_is_one_instance() {
        await app.SendAsync(Operation.Of("notes/add", ("text", "a")));
        var result = await app.SendAsync(Operation.Of("notes/all"));

        Assert.That((IReadOnlyList<Note>)result.Value!, Has.Count.EqualTo(1));
    }
}
