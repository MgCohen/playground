namespace AppHosting;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

// The lifecycle of the app: start, stop requests, and the stop on the app thread.
public abstract partial class App {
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
