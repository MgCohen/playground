namespace Messages.Contracts;

public interface IHandler : IBehaviour;

public interface IHandler<in TMessage> : IHandler where TMessage : class {
    Task<Result> HandleAsync(IEnvelope<TMessage> envelope);
}

public interface IHandler<in TMessage, TResponse> : IHandler where TMessage : class, IMessage<TResponse> {
    Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
