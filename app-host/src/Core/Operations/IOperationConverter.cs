namespace AppHosting;

// One strategy that gives operations to the hosts. The app has one or more: the message converter (each handled
// ICommand type), the descriptor converter (manual operations and exposed methods), or a converter of its own.
// The routing finds the converter that has the operation name, and gives it the operation with its full name.
public interface IOperationConverter {
    IReadOnlyList<OperationInfo> Operations { get; }

    bool Accepts(Type message);

    Result<object> Convert(Operation operation);
}
