namespace Messages.Handlers;

using Messages.Contracts;

sealed class PipelineRun(Pipeline pipeline, IReadOnlyList<RouteHandler> handlers, RouteHandler? responder, bool alone) {
    internal const string NoHandlerCode = "message.no_handler";

    readonly ThrowStop throwStop = pipeline.Definition.ThrowStop ?? ThrowStop.Handler;
    bool threwInLocalRun;
    bool responded;

    internal async Task ExecuteAsync(Envelope envelope) {
        CurrentEnvelope.Value = envelope;
        envelope.State = EnvelopeState.Running;
        var fault = new FirstFault(envelope);
        IReadOnlyList<IAfterCall> wideAfterHooks = [];
        try {
            var scoped = pipeline.ScopedOf(envelope);
            var wideLists = alone ? scoped.AloneWide : scoped.At(TriggerScope.EachPipeline);
            var wide = RunBehaviours.Of(wideLists, envelope, made => wideAfterHooks = made);
            var narrow = RunBehaviours.Of(scoped.At(TriggerScope.EachHandler), envelope, _ => { });
            await UntilHandledAsync(envelope, wide, narrow, fault);
        } catch (Exception e) {
            fault.Add(e);
        }
        envelope.Stage = EnvelopeStage.AfterHooks;
        await EachAfterAsync(wideAfterHooks, envelope, fault);
        envelope.Stage = EnvelopeStage.Done;
        fault.ThrowIfAny();
    }

    async Task UntilHandledAsync(Envelope envelope, RunBehaviours wide, RunBehaviours narrow, FirstFault fault) {
        envelope.Stage = EnvelopeStage.Validate;
        if (!Passes(wide.Validators, envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.BeforeHooks;
        if (!await BeforeAsync(wide.BeforeHooks, envelope)) {
            return;
        }
        if (await HandleAsync(envelope, narrow, fault) is { } outcome) {
            Accept(envelope, outcome, responded);
        }
    }

    internal static bool Passes(IEnumerable<IValidation> validators, Envelope envelope) {
        foreach (var validator in validators) {
            if (validator.Validate(envelope) is { } error) {
                envelope.Reject(error);
                return false;
            }
        }
        return true;
    }

    internal static async Task<bool> BeforeAsync(IEnumerable<IBeforeCall> calls, Envelope envelope) {
        foreach (var call in calls) {
            var message = await call.CallAsync(envelope);
            if (envelope.State == EnvelopeState.Rejected) {
                return false;
            }
            envelope.Replace(message);
        }
        return true;
    }

    async Task<IMessageResult?> HandleAsync(Envelope envelope, RunBehaviours narrow, FirstFault fault) {
        var type = envelope.Message.GetType();
        IMessageResult? response = null;
        var result = EnvelopeResults.Done(type);
        foreach (var handler in ByPriority(envelope)) {
            var handled = await AroundAsync(handler, envelope, narrow, fault);
            if (handled is null) {
                return null;
            }
            if (threwInLocalRun) {
                responded = handler.Route == responder;
                return responded ? handled : EnvelopeResults.Failed(type, handled.Error!);
            }
            if (handler.Route == responder) {
                response = handled;
            } else if (!handled.IsSuccess && result.IsSuccess) {
                result = EnvelopeResults.Failed(type, handled.Error!);
            }
        }
        responded = response is not null;
        return response ?? result;
    }

    static void Accept(Envelope envelope, IMessageResult outcome, bool ofResponder) {
        if (ofResponder) {
            envelope.AcceptResponse(outcome);
        } else {
            envelope.Accept(outcome);
        }
    }

    IEnumerable<PlacedHandler> ByPriority(Envelope envelope) =>
        RunBehaviours.HighestFirst(handlers.Select(h => PlacedHandler.Of(h, envelope)));

    async Task<IMessageResult?> AroundAsync(
        PlacedHandler handler, Envelope envelope, RunBehaviours narrow, FirstFault fault) {
        IMessageResult? handled = null;
        try {
            envelope.Stage = EnvelopeStage.Validate;
            if (Passes(narrow.Validators, envelope)) {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if (await BeforeAsync(narrow.BeforeHooks, envelope)) {
                    envelope.Stage = EnvelopeStage.Handle;
                    handled = ThrowsToCaller(handler)
                        ? await pipeline.CallAsync(handler.Route, handler.Resolved, envelope)
                        : await OneOfManyAsync(handler, envelope);
                    if (narrow.AfterHooks.Count > 0) {
                        Accept(envelope, handled, handler.Route == responder);
                    }
                }
            }
        } catch (Exception e) {
            fault.Add(e);
        }
        if (narrow.AfterHooks.Count > 0) {
            envelope.Stage = EnvelopeStage.AfterHooks;
            await EachAfterAsync(narrow.AfterHooks, envelope, fault);
        }
        return envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted ? null : handled;
    }

    async Task<IMessageResult> OneOfManyAsync(PlacedHandler handler, Envelope envelope) {
        try {
            return await pipeline.CallAsync(handler.Route, handler.Resolved, envelope);
        } catch (Exception e)
            when (e is not OperationCanceledException || !envelope.Cancellation.IsCancellationRequested) {
            envelope.AddHandlerException(e);
            threwInLocalRun = throwStop == ThrowStop.LocalRun;
            return EnvelopeResults.Failed(
                envelope.Message.GetType(), new Error(EnvelopeResults.FaultCode, $"{handler.Route.Handler.Name} failed: {e.Message}"));
        }
    }

    bool ThrowsToCaller(PlacedHandler handler) =>
        throwStop == ThrowStop.Publish || (throwStop == ThrowStop.Handler && handler.Route == responder);

    internal static async Task EachAfterAsync(IEnumerable<IAfterCall> calls, Envelope envelope, FirstFault fault) {
        foreach (var call in calls) {
            try {
                await call.CallAsync(envelope);
            } catch (Exception e) {
                fault.Add(e);
            }
        }
    }
}
