namespace AppHosting;

public interface IHandler<in TMessage, TResult> where TMessage : IMessage<TResult> {
    Task<Result<TResult>> HandleAsync(IEnvelope<TMessage> envelope);
}
