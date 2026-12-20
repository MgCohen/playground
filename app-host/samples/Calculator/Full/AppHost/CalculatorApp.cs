namespace Calculator.Full;

using AppHosting;
using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// The app class: its one composition hook and its lifecycle hooks. It adds no behavior to the library.
public class CalculatorApp : App {
    protected override void Compose(AppComposition app) {
        app.Services
            .AddSingleton<Calculator>()
            .AddSingleton<NoteBook>()
            .AddSingleton<IAfterCall, CallLog>();   // infrastructure: a pipeline stage
        app.AddOperations<CalculatorOperations>()   // descriptors: they map library methods to operations
            .AddOperations<NotesOperations>();
    }

    protected override void OnStart() => Log("started");

    protected override void OnStop() => Log("stopped");

    void Log(string state) => Services?.GetService<ILogger<CalculatorApp>>()?.LogInformation("The calculator app {State}.", state);
}
