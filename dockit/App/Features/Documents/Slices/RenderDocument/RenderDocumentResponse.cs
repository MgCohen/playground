namespace DocKit.Features.Documents.Slices.RenderDocument;

using Umpire.Vsa.Contracts.Requests;

public sealed record RenderDocumentResponse(string Doc, string Format, string Content, string? Out) : IResponse;
