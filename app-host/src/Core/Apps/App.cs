namespace AppHosting;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

// The handle of one run: lifecycle (start, state, stop, exit code) and one entry to send messages.
// A send goes to the routing of the host. The app has no routing and no transport.
public abstract partial class App : IApp, IAsyncDisposable {
    readonly object gate = new();
    readonly ManualResetEventSlim stopped = new();
    readonly TaskCompletionSource<int> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    AppHost? host;
    IServiceProvider? services;
    SynchronizationContext? appThread;
    AppState state;
    bool ran;
    bool requested;
    bool queued;
    int startThread = -1;
    int exitCode;
    Exception? stopError;

    public AppState State {
        get {
            lock (gate) {
                return state;
            }
        }
    }

    public Task<int> Completion {
        get {
            lock (gate) {
                return ran ? completion.Task : throw new InvalidOperationException(
                    $"{GetType().Name} does not run. Run it with AppBuilder<{GetType().Name}>.WithHost(host).Run().");
            }
        }
    }

    protected IServiceProvider? Services {
        get {
            lock (gate) {
                return services;
            }
        }
    }

    public TaskAwaiter<int> GetAwaiter() => Completion.GetAwaiter();

    public Task<IMessageResult> SendAsync(object message, CancellationToken ct = default) {
        AppHost? target;
        lock (gate) {
            target = state == AppState.Running ? host : null;
        }
        return target is null
            ? Task.FromResult<IMessageResult>((Result<Unit>)Errors.Of(Errors.NotRunning, $"{GetType().Name} does not run."))
            : target.RouteAsync(message, ct, null);
    }

    public async Task<Result<TResult>> SendAsync<TResult>(IMessage<TResult> message, CancellationToken ct = default) {
        var result = await SendAsync((object)message, ct).ConfigureAwait(false);
        return result is Result<TResult> typed ? typed
            : result.Error is { } error ? error
            : throw new InvalidOperationException($"{message.GetType().Name} gave a {result.Value?.GetType().Name}, not a {typeof(TResult).Name}.");
    }

    public void Stop(int exitCode = 0) {
        lock (gate) {
            if (!ran || state == AppState.Stopped) {
                return;
            }
            if (!requested) {
                requested = true;
                this.exitCode = exitCode;
            }
        }
        if (OnAppThread() && !InStart() && !SendFlow.IsInside) {
            StopNow(rethrow: true);
            return;
        }
        Request(this.exitCode);
        if (SendFlow.IsInside || InStart()) {
            return;
        }
        stopped.Wait();
        Exception? error;
        lock (gate) {
            error = stopError;
        }
        if (error is not null) {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    public async ValueTask DisposeAsync() {
        lock (gate) {
            if (!ran) {
                return;
            }
        }
        Request(0);
        try {
            await completion.Task.ConfigureAwait(false);
        } catch {
            // Completion keeps the error for its readers.
        }
        GC.SuppressFinalize(this);
    }

    // The one composition hook of the app: its services and its operations. The builder calls it after the
    // services of the host and before the steps of the builder.
    protected internal virtual void Compose(AppComposition app) {
    }

    protected virtual void OnStart() {
    }

    protected virtual void OnStop() {
    }
}
