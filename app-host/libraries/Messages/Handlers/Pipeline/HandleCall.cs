namespace Messages.Handlers;

using Messages.Contracts;

interface IHandleCall {
    Task<IMessageResult> CallAsync(object handler, Envelope envelope);
}

sealed class HandleCall<TMessage, TResponse> : IHandleCall where TMessage : class, IMessage<TResponse> {
    public async Task<IMessageResult> CallAsync(object handler, Envelope envelope) =>
        await ((IHandler<TMessage, TResponse>)handler).HandleAsync((IEnvelope<TMessage>)envelope);
}

sealed class ReactionCall<TMessage> : IHandleCall where TMessage : class {
    public async Task<IMessageResult> CallAsync(object handler, Envelope envelope) =>
        await ((IHandler<TMessage>)handler).HandleAsync((IEnvelope<TMessage>)envelope);
}

static class HandleCalls {
    internal static IHandleCall For(RouteHandler handler) =>
        (IHandleCall)Activator.CreateInstance(MessageTypes.ResponseOfHandler(handler.Handler, handler.Message) is { } response
            ? typeof(HandleCall<,>).MakeGenericType(handler.Message, response)
            : typeof(ReactionCall<>).MakeGenericType(handler.Message))!;
}
