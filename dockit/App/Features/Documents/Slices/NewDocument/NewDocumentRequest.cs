namespace DocKit.Features.Documents.Slices.NewDocument;

using Umpire.Vsa.Contracts.Requests;

public sealed record NewDocumentRequest(string Template, string Title, string? Context = null, string? Props = null)
    : IRequest<NewDocumentResponse> {
    public static string Name => "new";
}
