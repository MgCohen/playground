namespace DocKit.Features.Documents.Slices.RenderDocument;

using Umpire.Vsa.Contracts.Requests;

public sealed record RenderDocumentRequest(string Doc, string Format = "html", string? Out = null)
    : IRequest<RenderDocumentResponse> {
    public static string Name => "render";
}
