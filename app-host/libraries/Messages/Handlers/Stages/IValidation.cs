namespace Messages.Handlers;

using Messages.Contracts;

public interface IValidation : IBehaviour {
    Error? Validate(Envelope envelope);
}
