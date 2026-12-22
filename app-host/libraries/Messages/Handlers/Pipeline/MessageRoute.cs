namespace Messages.Handlers;

using System.Reflection;
using Messages.Contracts;

sealed class MessageRoute {
    internal MessageRoute(Type message) {
        Message = message;
        Create = Typed<Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>>(
            nameof(CreateEnvelope), message);
    }

    internal Type Message { get; }
    internal Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope> Create { get; }
    internal IReadOnlyList<Type> Validators { get; init; } = [];
    internal IReadOnlyList<Type> BeforeHooks { get; init; } = [];
    internal IReadOnlyList<Type> AfterHooks { get; init; } = [];

    static TDelegate Typed<TDelegate>(string method, Type message) where TDelegate : Delegate =>
        (TDelegate)typeof(MessageRoute)
            .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(message)
            .CreateDelegate(typeof(TDelegate));

    static Envelope CreateEnvelope<TMessage>(
        object message, Envelope? parent, IServiceProvider services, CancellationToken ct) where TMessage : class =>
        new Envelope<TMessage>((TMessage)message, parent, services, ct);
}
