namespace AppHosting;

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
