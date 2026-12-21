namespace Calculator.Full;

using AppHosting;
using Messages.Contracts;
using Messages.Handlers;
using Microsoft.Extensions.Logging;

// Infrastructure: a pipeline stage that logs each call and its result. The type scan finds it, so the app does not
// register it.
public sealed class CallLog(ILogger<CallLog> log) : AfterHook<IMessage> {
    public override Task AfterAsync(IEnvelope<IMessage> envelope, IMessageResult outcome) {
        var name = envelope.Message is OperationCall call ? call.Name : envelope.Message.GetType().Name;
        if (outcome.Error is { } error) {
            log.LogWarning("{Operation} failed: {Code}", name, error.Code);
        } else {
            log.LogInformation("{Operation} ran.", name);
        }
        return Task.CompletedTask;
    }
}
