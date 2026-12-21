namespace AppHosting;

public interface IBus {
    Task<Result<TResult>> PublishAsync<TResult>(IMessage<TResult> message, CancellationToken ct = default);

    Task<IMessageResult> PublishObjectAsync(object message, CancellationToken ct = default);
}
