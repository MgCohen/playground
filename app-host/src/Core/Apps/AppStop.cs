namespace AppHosting;

// The one stop path for code inside the app: a module, a handler, a host. The first request gives the exit code.
public sealed class AppStop {
    readonly object gate = new();
    Action<int>? listener;
    int? exitCode;

    public void Request(int exitCode = 0) {
        Action<int>? notify;
        lock (gate) {
            if (this.exitCode is not null) {
                return;
            }
            this.exitCode = exitCode;
            notify = listener;
        }
        notify?.Invoke(exitCode);
    }

    internal void Listen(Action<int> listener) {
        int? requested;
        lock (gate) {
            this.listener = listener;
            requested = exitCode;
        }
        if (requested is { } code) {
            listener(code);
        }
    }
}
