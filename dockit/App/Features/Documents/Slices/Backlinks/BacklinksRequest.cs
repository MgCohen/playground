namespace DocKit.Features.Documents.Slices.Backlinks;

using Umpire.Vsa.Contracts.Requests;

public sealed record BacklinksRequest(string Doc) : IRequest<BacklinksResponse>;
