namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// The one publish of the routing and of a gateway. The bus throws the exception of the responder to the caller.
// The routing is the edge of the app, so this gives an error result: each host then shows it in its own form.
static class BusSends {
    public static async Task<IMessageResult> PublishAsync(IServiceProvider scope, object message, CancellationToken ct) {
        try {
            return await scope.GetRequiredService<Bus>().PublishObject(message, ct).ConfigureAwait(false);
        } catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested) {
            scope.GetService<ILoggerFactory>()?.CreateLogger<AppHost>().LogError(e, "{Message} failed.", message.GetType().Name);
            return (Result<Unit>)Errors.Of(Errors.Failed, e.Message);
        }
    }
}
