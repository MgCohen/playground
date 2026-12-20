namespace DocKit.Features.Documents.Slices.NewDocument;

using Umpire.Vsa.Contracts.Requests;

public sealed record NewDocumentResponse(string Id, string Template, List<string> Slots) : IResponse;
