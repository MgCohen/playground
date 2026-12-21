namespace AppHosting;

public abstract class Validator<TMessage> : IValidation {
    public abstract Error? Validate(IEnvelope<TMessage> envelope);

    Error? IValidation.Validate(Envelope envelope) =>
        envelope is IEnvelope<TMessage> typed ? Validate(typed) : null;
}
