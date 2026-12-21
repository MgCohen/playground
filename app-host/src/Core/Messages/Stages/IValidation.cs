namespace AppHosting;

public interface IValidation {
    Error? Validate(Envelope envelope);
}
