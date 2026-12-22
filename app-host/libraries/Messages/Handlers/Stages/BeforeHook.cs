namespace Messages.Handlers;

using Messages.Contracts;

public abstract class BeforeHook<TMessage> : IBeforeCall where TMessage : class {
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<TMessage> BeforeAsync(IEnvelope<TMessage> envelope);

    async Task<object> IBeforeCall.CallAsync(Envelope envelope) => await BeforeAsync((IEnvelope<TMessage>)envelope);
}
