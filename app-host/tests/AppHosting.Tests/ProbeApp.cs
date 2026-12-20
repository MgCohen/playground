namespace AppHosting.Tests;

using Calculator.AppHost;

// The calculator app, with its services visible to the test.
public sealed class ProbeApp : CalculatorApp {
    public IServiceProvider Provider => Services ?? throw new InvalidOperationException("The app does not run.");

    public static AppBuilder<ProbeApp> On(AppHost host) => AppBuilder<ProbeApp>.WithHost(host);
}
