namespace Calculator.Full;

using AppHosting;
using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;

// The composition root of the app: one hook. The same app runs on each host.
public class CalculatorApp : AppHosting.App {
    protected override void Compose(AppComposition app) {
        app.Services
            .AddSingleton<Calculator>()
            .AddSingleton<NoteBook>()
            .AddHandler<PingHandler>();
        app.AddOperations<CalculatorOperations>()
            .AddOperations<NotesOperations>();
    }
}
