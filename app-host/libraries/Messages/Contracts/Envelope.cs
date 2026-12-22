namespace Messages.Contracts;

public abstract class Envelope : IEnvelope {
    static long lastId;
    readonly List<Exception> handlerExceptions = [];
    int localRunStart;

    private protected Envelope(Envelope? parent, IServiceProvider services, CancellationToken cancellation) {
        Id = Interlocked.Increment(ref lastId);
        Parent = parent;
        Depth = parent is null ? 0 : parent.Depth + 1;
        Services = services;
        Cancellation = cancellation;
    }

    public long Id { get; }
    public Envelope? Parent { get; }
    public int Depth { get; }
    public EnvelopeState State { get; internal set; }
    public EnvelopeStage Stage { get; internal set; }
    public CancellationToken Cancellation { get; }
    public IServiceProvider Services { get; }
    public IDictionary<string, object?> Items { get; } = new Dictionary<string, object?>();
    public Error? Error { get; private set; }
    public IMessageResult? Result { get; private set; }
    public Exception? Exception { get; private set; }
    public IReadOnlyList<Exception> HandlerExceptions =>
        localRunStart == 0 ? handlerExceptions : handlerExceptions.GetRange(localRunStart, handlerExceptions.Count - localRunStart);
    public object Message => UntypedMessage;
    protected abstract object UntypedMessage { get; }

    public static Envelope<TMessage> For<TMessage>(
        TMessage message, IServiceProvider services, CancellationToken cancellation = default)
        where TMessage : class =>
        new(message, null, services, cancellation);

    public void Reject(Error error) {
        if (Stage > EnvelopeStage.BeforeHooks) {
            throw new InvalidOperationException(
                $"Envelope {Id} is in stage {Stage}. Reject it in a validator or a Before hook.");
        }
        Error = error ?? throw new ArgumentNullException(nameof(error));
        State = EnvelopeState.Rejected;
    }

    internal bool OutcomeOfResponder { get; private set; }

    internal void Accept(IMessageResult result) {
        Result = result;
        Error = result.Error;
        State = EnvelopeState.Accepted;
        OutcomeOfResponder = false;
    }

    internal void AcceptResponse(IMessageResult result) {
        Accept(result);
        OutcomeOfResponder = true;
    }

    internal void Restart() {
        State = EnvelopeState.Listed;
        Stage = EnvelopeStage.Waiting;
        Result = null;
        Error = null;
        Exception = null;
        OutcomeOfResponder = false;
        localRunStart = handlerExceptions.Count;
    }

    internal void EndLocalRuns() => localRunStart = 0;

    internal void AddHandlerException(Exception exception) => handlerExceptions.Add(exception);

    internal void Fault(Exception exception) {
        Exception = exception;
        State = EnvelopeState.Faulted;
    }

    public abstract Envelope InScope(IServiceProvider services);

    internal abstract void Replace(object message);

    internal abstract void RestoreOriginal();

    internal abstract object OriginalMessage { get; }
}

public sealed class Envelope<TMessage> : Envelope, IEnvelope<TMessage> where TMessage : class {
    internal Envelope(
        TMessage message, Envelope? parent, IServiceProvider services, CancellationToken cancellation)
        : base(parent, services, cancellation) {
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Original = message;
    }

    public new TMessage Message { get; private set; }
    public TMessage Original { get; }
    protected override object UntypedMessage => Message;

    public override Envelope InScope(IServiceProvider services) =>
        new Envelope<TMessage>(
            Message, Parent, services ?? throw new ArgumentNullException(nameof(services)), Cancellation);

    internal override void RestoreOriginal() => Message = Original;

    internal override object OriginalMessage => Original;

    internal override void Replace(object message) =>
        Message = message as TMessage ?? throw new InvalidOperationException(
            $"A Before hook returned {message?.GetType().Name ?? "null"} "
            + $"for {typeof(TMessage).Name}. "
            + $"Return a {typeof(TMessage).Name}: the same message, or a copy made with 'with'.");
}
