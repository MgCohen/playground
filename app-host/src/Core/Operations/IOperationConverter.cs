namespace AppHosting;

// Turns an operation into a message, and says which messages a host can send.
public interface IOperationConverter {
    IReadOnlyCollection<string> Names { get; }

    bool Accepts(Type message);

    Result<object> Convert(Operation operation);
}
