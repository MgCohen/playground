namespace AppHosting;

// The view of the host routing that a transport uses: the operations, and the send.
// A transport never calls the converter or the bus.
public interface IOperationChannel {
    IReadOnlyList<OperationInfo> Operations { get; }

    IReadOnlyCollection<string> Names { get; }

    // scope: a scope that the transport already has (for example an HTTP request); else the routing opens one.
    Task<IMessageResult> SendAsync(object message, CancellationToken ct = default, IServiceProvider? scope = null);
}
