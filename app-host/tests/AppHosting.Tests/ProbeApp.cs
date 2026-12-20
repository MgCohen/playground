namespace AppHosting.Tests;

using Calculator.Full;
using Microsoft.Extensions.DependencyInjection;

// The calculator app of the Full sample, plus a typed test message, with its services visible to the test.
public sealed class ProbeApp : CalculatorApp {
    public IServiceProvider Provider => Services ?? throw new InvalidOperationException("The app does not run.");

    public static AppBuilder<ProbeApp> On(AppHost host) => AppBuilder<ProbeApp>.WithHost(host);

    protected override void Compose(AppComposition app) {
        base.Compose(app);
        app.Services.AddHandler<PingHandler>();
    }
}
