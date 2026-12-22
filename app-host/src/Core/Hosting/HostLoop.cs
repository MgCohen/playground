namespace AppHosting;

// The work of a transport on a background task, with its cancel and its stop signals.
// Each process host (console, pipe, MCP) uses one: Run at the start, Stop at the stop.
public sealed class HostLoop {
    readonly CancellationTokenSource cancel = new();
    StopSignals? signals;
    Task? work;

    public CancellationToken Token => cancel.Token;

    // Ctrl+C and SIGTERM call onSignal. Do not use it for an app inside another process (for example Unity).
    public HostLoop ListenForSignals(Action onSignal) {
        signals = StopSignals.Listen(onSignal);
        return this;
    }

    public void Run(Func<CancellationToken, Task> run) => work = Task.Run(() => run(cancel.Token));

    public void Cancel() => cancel.Cancel();

    // Stops the signals, cancels the work and waits for its end.
    public void Stop() {
        signals?.Dispose();
        cancel.Cancel();
        try {
            work?.GetAwaiter().GetResult();
        } catch (OperationCanceledException) {
        }
    }
}
