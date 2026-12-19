namespace AppHosting.Tests;

using Calculator.App;

// The calculator composition on an app that shows its services to the test.
public sealed class ProbeApp : App {
    public IServiceProvider Provider => Services ?? throw new InvalidOperationException("The app does not run.");

    public static AppBuilder<ProbeApp> On(AppHost host) => CalculatorApp.Compose(AppBuilder<ProbeApp>.WithHost(host));
}
