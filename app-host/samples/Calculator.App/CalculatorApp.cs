namespace Calculator.App;

using System.ComponentModel;
using AppHosting;
using Microsoft.Extensions.DependencyInjection;

public sealed class CalculatorApp : AppHosting.App {
    // The same composition on each host: only the host changes.
    public static AppBuilder<CalculatorApp> Builder(AppHost host) => Compose(AppBuilder<CalculatorApp>.WithHost(host));

    public static AppBuilder<TApp> Compose<TApp>(AppBuilder<TApp> builder) where TApp : AppHosting.App =>
        builder
            .WithServices(services => services
                .AddSingleton<Calculator>()
                .AddSingleton<NoteBook>()
                .AddHandler<PingHandler>())
            .WithOperations<CalculatorOperations>()
            .WithOperations<NotesOperations>();
}

// a) A hand-written descriptor: it binds operations to the methods of the library.
public sealed class CalculatorOperations : IOperationSource {
    public void Describe(OperationSet set) => set
        .Add("calc/add", "Adds two numbers.", (Calculator calculator, [Description("The first number.")] double a, double b) => calculator.Add(a, b))
        .Add("calc/subtract", "Subtracts b from a.", (Calculator calculator, double a, double b) => calculator.Subtract(a, b))
        .Add("calc/divide", "Divides a by b.", (Calculator calculator, double a, double b) => calculator.Divide(a, b))
        .Add("calc/history", "Shows the results so far.", (Calculator calculator) => calculator.History);
}

// b) Attributes on a class that the app owns. The scope gives the instance.
[Operations("notes")]
public sealed class NotesOperations(NoteBook book) {
    [Operation("Adds a note.")]
    public Note Add(string text, string[]? tags = null) => book.Add(text, tags);

    [Operation("Lists the notes.")]
    public async Task<IReadOnlyList<Note>> ListAsync(CancellationToken ct) {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return book.All();
    }
}

// c) A typed message and its handler, for code that holds the app (for example a Unity shell).
public sealed record Ping(string Name) : IMessage<string>;

public sealed class PingHandler : IHandler<Ping, string> {
    public Task<Result<string>> HandleAsync(IEnvelope<Ping> envelope) =>
        Task.FromResult<Result<string>>($"pong {envelope.Message.Name}");
}
