namespace DocKit.Features.Relations.Slices.Backlinks;

using Umpire.Vsa.Contracts.Requests;

public sealed record BacklinksRequest(string Doc) : IRequest<BacklinksResponse>;
