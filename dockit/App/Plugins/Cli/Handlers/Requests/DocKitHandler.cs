namespace DocKit.Plugins.Cli.Handlers.Requests;

using DocKit.Plugins.Cli.Domain;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Requests;

public abstract class DocKitHandler<TRequest, TResponse> : RequestHandler<TRequest, TResponse>
    where TRequest : class, IRequest<TResponse>
    where TResponse : IResponse {
    public const string ErrorCode = "dockit";

    public override async Task<Result<TResponse>> HandleAsync(IEnvelope<TRequest> envelope) {
        try {
            var response = await Handle(envelope.Message, envelope.Cancellation);
            await Console.Out.WriteLineAsync(Shown(response));
            return response;
        } catch (DocKitException e) {
            return new Error(ErrorCode, e.Message);
        }
    }

    protected abstract Task<TResponse> Handle(TRequest request, CancellationToken ct);

    protected virtual string Shown(TResponse response) => JsonText.Write(response);
}
