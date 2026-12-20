namespace Calculator.Full;

using AppHosting;
using Microsoft.Extensions.Logging;

// Infrastructure: a pipeline stage that logs each call and its result.
public sealed class CallLog(ILogger<CallLog> log) : IAfterCall {
    public ValueTask AfterAsync(Envelope envelope, IMessageResult result) {
        var name = envelope.Message is OperationCall call ? call.Name : envelope.Message.GetType().Name;
        if (result.Error is { } error) {
            log.LogWarning("{Operation} failed: {Code}", name, error.Code);
        } else {
            log.LogInformation("{Operation} ran.", name);
        }
        return ValueTask.CompletedTask;
    }
}
