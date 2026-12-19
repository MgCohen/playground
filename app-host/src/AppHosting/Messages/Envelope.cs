namespace AppHosting;

public interface IEnvelope<out TMessage> {
    TMessage Message { get; }
    IServiceProvider Services { get; }
    CancellationToken Cancellation { get; }
    IDictionary<string, object?> Items { get; }
}

// One run of one message through the pipeline. A before stage can replace the message with one of the same type.
public abstract class Envelope {
    protected Envelope(IServiceProvider services, CancellationToken cancellation) {
        Services = services;
        Cancellation = cancellation;
    }

    public abstract object Message { get; }
    public abstract Type MessageType { get; }
    public IServiceProvider Services { get; }
    public CancellationToken Cancellation { get; }
    public IDictionary<string, object?> Items { get; } = new Dictionary<string, object?>();

    public abstract void Replace(object message);
}

sealed class Envelope<TMessage>(TMessage message, IServiceProvider services, CancellationToken cancellation)
    : Envelope(services, cancellation), IEnvelope<TMessage> where TMessage : notnull {
    public TMessage Typed { get; private set; } = message;

    TMessage IEnvelope<TMessage>.Message => Typed;

    public override object Message => Typed;

    public override Type MessageType => typeof(TMessage);

    public override void Replace(object message) =>
        Typed = message is TMessage typed ? typed : throw new ArgumentException(
            $"A stage can replace {typeof(TMessage).Name} only with a {typeof(TMessage).Name}.", nameof(message));
}
