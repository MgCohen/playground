namespace AppHosting;

// Optional, on a converter: it sends its messages itself, to a bus that is not the bus of the app container.
// The routing then gives each message of that converter to it, not to the app bus.
public interface IMessageDispatcher {
    Task<IMessageResult> DispatchAsync(object message, CancellationToken ct);
}
