namespace Messages.Handlers;

using Messages.Contracts;

public abstract class AfterHook<TMessage> : IAfterCall where TMessage : class {
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome);

    private protected virtual IMessageResult OutcomeOf(Envelope envelope) => EnvelopeResults.Untyped(envelope);

    private protected virtual bool HasNoOutcome(Envelope envelope) => false;

    Task IAfterCall.CallAsync(Envelope envelope) =>
        HasNoOutcome(envelope) ? Task.CompletedTask : AfterAsync((IEnvelope<TMessage>)envelope, OutcomeOf(envelope));
}

public abstract class AfterHook<TMessage, TResponse> : AfterHook<TMessage> where TMessage : class, IMessage<TResponse> {
    public abstract Task AfterAsync(IEnvelope<TMessage> envelope, Result<TResponse> outcome);

    public sealed override Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome) =>
        AfterAsync(envelope, (Result<TResponse>)outcome);

    private protected sealed override IMessageResult OutcomeOf(Envelope envelope) => EnvelopeResults.Of<TResponse>(envelope);

    private protected sealed override bool HasNoOutcome(Envelope envelope) =>
        envelope.State == EnvelopeState.Accepted && !envelope.OutcomeOfResponder;
}
