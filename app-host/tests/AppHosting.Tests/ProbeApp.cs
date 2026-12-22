namespace AppHosting.Tests;

using Calculator.Full;
using Microsoft.Extensions.DependencyInjection;

// The calculator app of the Full sample, plus the Ping command of the test assembly (the type scan finds it), with its services visible to the test.
public sealed class ProbeApp : CalculatorApp {
    public IServiceProvider Provider => Services ?? throw new InvalidOperationException("The app does not run.");

    public static AppBuilder<ProbeApp> On(AppHost host) => AppBuilder<ProbeApp>.WithHost(host);
}
