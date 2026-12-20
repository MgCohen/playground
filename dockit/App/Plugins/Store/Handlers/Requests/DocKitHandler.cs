namespace DocKit.Plugins.Store.Handlers.Requests;

using DocKit.Plugins.Store.Domain;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Requests;

public abstract class DocKitHandler<TRequest, TResponse> : RequestHandler<TRequest, TResponse>
    where TRequest : class, IRequest<TResponse>
    where TResponse : IResponse {
    public const string ErrorCode = "dockit";

    public override Task<Result<TResponse>> HandleAsync(IEnvelope<TRequest> envelope) {
        try {
            var response = Handle(envelope.Message);
            Console.Out.WriteLine(Shown(response));
            return Task.FromResult<Result<TResponse>>(response);
        } catch (DocKitException e) {
            return Task.FromResult<Result<TResponse>>(new Error(ErrorCode, e.Message));
        }
    }

    protected abstract TResponse Handle(TRequest request);

    protected virtual string Shown(TResponse response) => JsonText.Write(response);
}
