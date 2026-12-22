namespace AppHosting;

sealed class OperationCallHandler : IHandler<OperationCall, object?> {
    public TriggerScope? Scope => null;

    public int Priority => 0;

    public async Task<Result<object?>> HandleAsync(IEnvelope<OperationCall> envelope) =>
        await envelope.Message.Operation.InvokeAsync(envelope.Message.Arguments, envelope.Services, envelope.Cancellation).ConfigureAwait(false);
}
