namespace DocKit.Features.Documents.Slices.SaveDocument;

using Umpire.Vsa.Contracts.Requests;

public sealed record SaveDocumentRequest(string Doc, string? Data = null, string? Field = null, string? Value = null)
    : IRequest<SaveDocumentResponse> {
    public static string Name => "save";
}
