namespace AppHosting;

using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// The thread of the app scope. If it is set, each publish runs on it (for example the Unity main thread).
public sealed class BusContext {
    public SynchronizationContext? Context { get; set; }
}

// One bus for each scope: it gets the stages and the handler from its scope.
sealed class Bus(IServiceProvider services, BusContext context, ILogger<Bus> log) : IBus {
    static readonly ConcurrentDictionary<Type, Func<Bus, object, CancellationToken, Task<IMessageResult>>> runs = new();
    static readonly MethodInfo runMethod = typeof(Bus).GetMethod(nameof(RunAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public async Task<Result<TResult>> PublishAsync<TResult>(IMessage<TResult> message, CancellationToken ct = default) {
        var result = await PublishObjectAsync(message, ct).ConfigureAwait(false);
        return result is Result<TResult> typed ? typed
            : result.Error is { } error ? error
            : throw new InvalidOperationException($"{message.GetType().Name} gave a {result.Value?.GetType().Name}, not a {typeof(TResult).Name}.");
    }

    public Task<IMessageResult> PublishObjectAsync(object message, CancellationToken ct = default) {
        ArgumentNullException.ThrowIfNull(message);
        var run = runs.GetOrAdd(message.GetType(), RunOf);
        var target = context.Context;
        if (target is null || SynchronizationContext.Current == target) {
            return run(this, message, ct);
        }
        var done = new TaskCompletionSource<IMessageResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        target.Post(async _ => {
            try {
                done.TrySetResult(await run(this, message, ct));
            } catch (OperationCanceledException e) {
                done.TrySetCanceled(e.CancellationToken);
            } catch (Exception e) {
                done.TrySetException(e);
            }
        }, null);
        return done.Task;
    }

    static Func<Bus, object, CancellationToken, Task<IMessageResult>> RunOf(Type message) {
        var results = message.GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessage<>))
            .Select(i => i.GetGenericArguments()[0])
            .ToList();
        if (results.Count != 1) {
            throw new InvalidOperationException(
                $"{message.FullName} must implement IMessage<TResult> one time. It implements it {results.Count} times.");
        }
        return runMethod.MakeGenericMethod(message, results[0])
            .CreateDelegate<Func<Bus, object, CancellationToken, Task<IMessageResult>>>();
    }

    async Task<IMessageResult> RunAsync<TMessage, TResult>(object message, CancellationToken ct)
        where TMessage : IMessage<TResult> {
        var envelope = new Envelope<TMessage>((TMessage)message, services, ct);
        foreach (var before in services.GetServices<IBeforeCall>()) {
            await before.BeforeAsync(envelope).ConfigureAwait(false);
        }
        foreach (var validation in services.GetServices<IValidation>()) {
            if (validation.Validate(envelope) is { } rejected) {
                return (Result<TResult>)rejected;
            }
        }
        if (services.GetService<IHandler<TMessage, TResult>>() is not { } handler) {
            return (Result<TResult>)Errors.Of(Errors.NoHandler, $"{typeof(TMessage).Name} has no handler.");
        }
        Result<TResult> result;
        try {
            result = await handler.HandleAsync(envelope).ConfigureAwait(false);
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            throw;
        } catch (Exception e) {
            log.LogError(e, "The handler of {Message} threw.", typeof(TMessage).Name);
            result = Errors.Of(Errors.Failed, e.Message);
        }
        foreach (var after in services.GetServices<IAfterCall>()) {
            await after.AfterAsync(envelope, result).ConfigureAwait(false);
        }
        return result;
    }
}
