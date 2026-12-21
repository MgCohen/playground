namespace Messages.Handlers;

using Messages.Contracts;

static class PublishResults {
    internal static void Settle(PublishRun run) {
        var envelope = run.Envelope;
        if (envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted) {
            return;
        }
        var type = envelope.Message.GetType();
        if (run.Response is { } response && run.OfResponder) {
            envelope.AcceptResponse(response);
            return;
        }
        envelope.Accept(run.Response ?? (run.FirstError is { } error ? EnvelopeResults.Failed(type, error) : EnvelopeResults.Done(type)));
    }

    internal static Result Untyped(PublishRun run) {
        var envelope = run.Envelope;
        return run.FirstError is { } error ? ((Result)error).On(envelope) : Result.Success.On(envelope);
    }

    internal static Result<TResponse> Typed<TResponse>(PublishRun run) {
        var envelope = run.Envelope;
        var message = envelope.Message.GetType();
        if (envelope.State == EnvelopeState.Rejected) {
            return ((Result<TResponse>)envelope.Error!).On(envelope);
        }
        if (run.Response is { } response) {
            return response switch {
                Result<TResponse> value => value.On(envelope),
                { Error: { } error } => ((Result<TResponse>)error).On(envelope),
                _ => throw new InvalidOperationException(
                    $"The responder of {message.Name} returned {response.GetType().Name}, "
                    + $"and the sender expects Result<{typeof(TResponse).Name}>."),
            };
        }
        if (run.FirstError is { } failed) {
            return ((Result<TResponse>)failed).On(envelope);
        }
        if (typeof(TResponse) == typeof(Unit)) {
            return ((Result<TResponse>)(object)(Result<Unit>)Unit.Value).On(envelope);
        }
        return new Error(EnvelopeResults.FaultCode,
            $"{message.FullName} returns {typeof(TResponse).Name}, and its run ended before the responder with no error, "
            + "for example a runner swallowed a fault, so the publish has no value.");
    }
}
