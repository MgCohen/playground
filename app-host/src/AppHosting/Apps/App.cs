namespace AppHosting;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

public enum AppState {
    Stopped,
    Starting,
    Running,
    Stopping,
}

public interface IApp {
    AppState State { get; }

    Task<int> Completion { get; }

    void Stop(int exitCode = 0);

    Task<IMessageResult> SendAsync(object message, CancellationToken ct = default);
}

// The handle of one run: lifecycle (start, state, stop, exit code) and one entry to send messages.
// A send goes to the routing of the host. The app has no routing and no transport.
public abstract class App : IApp, IAsyncDisposable {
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

    internal void Start(AppHost runHost, IServiceProvider provider, AppStop stop) {
        lock (gate) {
            if (ran) {
                throw new InvalidOperationException($"{GetType().Name} already ran. Give a new app to each AppBuilder.");
            }
            ran = true;
            state = AppState.Starting;
            startThread = Environment.CurrentManagedThreadId;
            appThread = SynchronizationContext.Current;
            host = runHost;
            services = provider;
        }
        try {
            stop.Listen(Request);
            runHost.Begin(provider, stop);
            lock (gate) {
                state = AppState.Running;
            }
            OnStart();
        } catch (Exception e) {
            try {
                runHost.Dispose();
            } finally {
                lock (gate) {
                    state = AppState.Stopped;
                    host = null;
                    services = null;
                    startThread = -1;
                }
                stopped.Set();
                completion.TrySetException(e);
                _ = completion.Task.Exception;
            }
            throw;
        }
        bool queue;
        lock (gate) {
            startThread = -1;
            queue = requested && !queued;
            queued |= queue;
        }
        if (queue) {
            Queue();
        }
    }

    void Request(int code) {
        lock (gate) {
            if (state is AppState.Stopped or AppState.Stopping || queued && requested) {
                return;
            }
            if (!requested) {
                requested = true;
                exitCode = code;
            }
            if (state == AppState.Starting || startThread == Environment.CurrentManagedThreadId) {
                return;
            }
            queued = true;
        }
        Queue();
    }

    void Queue() {
        SynchronizationContext? target;
        lock (gate) {
            target = appThread;
        }
        // No flow of the execution context: the stop is not part of the send that asked for it.
        using var noFlow = ExecutionContext.SuppressFlow();
        if (target is null) {
            ThreadPool.UnsafeQueueUserWorkItem(_ => StopNow(rethrow: false), null);
        } else {
            target.Post(_ => StopNow(rethrow: false), null);
        }
    }

    void StopNow(bool rethrow) {
        AppHost? stopping;
        lock (gate) {
            if (state != AppState.Running) {
                return;
            }
            state = AppState.Stopping;
            stopping = host;
        }
        Exception? error = null;
        try {
            OnStop();
        } catch (Exception e) {
            error = e;
        }
        try {
            stopping?.Dispose();
        } catch (Exception e) {
            error ??= e;
        }
        int code;
        lock (gate) {
            state = AppState.Stopped;
            host = null;
            services = null;
            stopError = error;
            code = exitCode;
        }
        stopped.Set();
        if (error is null) {
            completion.TrySetResult(code);
            return;
        }
        completion.TrySetException(error);
        _ = completion.Task.Exception;
        if (rethrow) {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    bool OnAppThread() {
        lock (gate) {
            return appThread is not null && SynchronizationContext.Current == appThread;
        }
    }

    bool InStart() {
        lock (gate) {
            return startThread == Environment.CurrentManagedThreadId;
        }
    }
}
