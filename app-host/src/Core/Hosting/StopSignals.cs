namespace AppHosting;

using System.Runtime.InteropServices;

// Ctrl+C and SIGTERM for the hosts of a process (console, pipe, web, MCP). The base host does not listen,
// so an embedded app (for example in Unity) gets no signal handling.
public sealed class StopSignals : IDisposable {
    readonly Action signal;
    readonly PosixSignalRegistration? terminate;

    StopSignals(Action signal) {
        this.signal = signal;
        Console.CancelKeyPress += OnCancel;
        try {
            terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => {
                context.Cancel = true;
                signal();
            });
        } catch (PlatformNotSupportedException) {
            terminate = null;
        }
    }

    public static StopSignals Listen(Action signal) => new(signal ?? throw new ArgumentNullException(nameof(signal)));

    public static StopSignals Listen(AppStop stop) => new(() => stop.Request());

    public void Dispose() {
        Console.CancelKeyPress -= OnCancel;
        terminate?.Dispose();
    }

    void OnCancel(object? sender, ConsoleCancelEventArgs e) {
        e.Cancel = true;
        signal();
    }
}
