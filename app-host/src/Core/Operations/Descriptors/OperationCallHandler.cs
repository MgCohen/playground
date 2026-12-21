namespace AppHosting;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;

sealed class OperationCallHandler : IHandler<OperationCall, object?> {
    public async Task<Result<object?>> HandleAsync(IEnvelope<OperationCall> envelope) =>
        await envelope.Message.Operation.InvokeAsync(envelope.Message.Arguments, envelope.Services, envelope.Cancellation).ConfigureAwait(false);
}
