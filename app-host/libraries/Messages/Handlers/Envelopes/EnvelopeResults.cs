namespace Messages.Handlers;

using System.Collections.Concurrent;
using Messages.Contracts;

static class EnvelopeResults {
    internal const string FaultCode = "Fault";

    static readonly ConcurrentDictionary<Type, bool> hasResponse = new();

    internal static IMessageResult Untyped(Envelope envelope) => envelope.State switch {
        EnvelopeState.Rejected => Failed(envelope.Message.GetType(), envelope.Error!, envelope),
        EnvelopeState.Faulted => Failed(envelope.Message.GetType(), new Error(FaultCode, envelope.Exception!.Message), envelope),
        EnvelopeState.Accepted when envelope.Result is { } result => result,
        _ => throw new InvalidOperationException(
            $"Envelope {envelope.Id} is {envelope.State}, so it has no result."),
    };

    internal static IMessageResult? OutcomeOf(Envelope envelope) => envelope.State switch {
        EnvelopeState.Rejected or EnvelopeState.Faulted => Untyped(envelope),
        EnvelopeState.Accepted => envelope.Result,
        _ => null,
    };

    internal static Result OfReactions(Envelope envelope) => Untyped(envelope) switch {
        { Error: { } error } => ((Result)error).On(envelope),
        _ => Result.Success.On(envelope),
    };

    internal static IMessageResult Done(Type message) =>
        HasResponse(message) ? (Result<Unit>)Unit.Value : Result.Success;

    internal static IMessageResult Failed(Type message, Error error) =>
        HasResponse(message) ? (Result<Unit>)error : (Result)error;

    internal static Result<T> Of<T>(Envelope envelope) => envelope.State switch {
        EnvelopeState.Rejected => ((Result<T>)envelope.Error!).On(envelope),
        EnvelopeState.Faulted => ((Result<T>)new Error(FaultCode, envelope.Exception!.Message)).On(envelope),
        EnvelopeState.Accepted when envelope.Result is Result<T> result => result.On(envelope),
        EnvelopeState.Accepted when envelope.Result is { IsSuccess: false, Error: { } error } => ((Result<T>)error).On(envelope),
        EnvelopeState.Accepted => throw new InvalidOperationException(
            $"The handler of {envelope.Message.GetType().Name} returned "
            + $"{envelope.Result?.GetType().Name ?? "null"}, and the sender expects Result<{typeof(T).Name}>."),
        _ => throw new InvalidOperationException(
            $"Envelope {envelope.Id} is {envelope.State}, so it has no result."),
    };

    static IMessageResult Failed(Type message, Error error, Envelope envelope) =>
        HasResponse(message) ? ((Result<Unit>)error).On(envelope) : ((Result)error).On(envelope);

    internal static bool HasResponse(Type message) => hasResponse.GetOrAdd(message, type => MessageTypes.ResponseOf(type) is not null);
}
