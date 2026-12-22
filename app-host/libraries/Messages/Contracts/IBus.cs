namespace Messages.Contracts;

public interface IBus {
    Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);

    Task<Result> Publish(IMessage message, CancellationToken ct = default);
}
