namespace AppHosting;

// The pipeline stages: before (can replace the message), validation (can reject it), after (sees the result).
// Register each stage as a service of its interface. The bus runs them in the order of registration.
public interface IBeforeCall {
    ValueTask BeforeAsync(Envelope envelope);
}

public interface IValidation {
    Error? Validate(Envelope envelope);
}

public interface IAfterCall {
    ValueTask AfterAsync(Envelope envelope, IMessageResult result);
}

public abstract class Validator<TMessage> : IValidation {
    public abstract Error? Validate(IEnvelope<TMessage> envelope);

    Error? IValidation.Validate(Envelope envelope) =>
        envelope is IEnvelope<TMessage> typed ? Validate(typed) : null;
}
