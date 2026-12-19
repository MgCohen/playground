namespace AppHosting;

// A message that gives a result of type TResult.
public interface IMessage<TResult>;

public sealed record Error(string Code, string Message);

public readonly record struct Unit {
    public static Unit Value => default;
}

// A result value that sets the exit code of a console run.
public interface IExitCode {
    int ExitCode { get; }
}

public interface IMessageResult {
    bool IsSuccess { get; }
    Error? Error { get; }
    object? Value { get; }
}

public readonly record struct Result<T> : IMessageResult {
    Result(T value, Error? error) {
        Value = value;
        Error = error;
    }

    public T Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    object? IMessageResult.Value => Value;

    public static implicit operator Result<T>(T value) => new(value, null);
    public static implicit operator Result<T>(Error error) => new(default!, error);
}

public interface IHandler<in TMessage, TResult> where TMessage : IMessage<TResult> {
    Task<Result<TResult>> HandleAsync(IEnvelope<TMessage> envelope);
}

public interface IBus {
    Task<Result<TResult>> PublishAsync<TResult>(IMessage<TResult> message, CancellationToken ct = default);

    Task<IMessageResult> PublishObjectAsync(object message, CancellationToken ct = default);
}
