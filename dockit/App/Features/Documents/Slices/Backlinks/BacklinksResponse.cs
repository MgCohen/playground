namespace DocKit.Features.Documents.Slices.Backlinks;

using Umpire.Vsa.Contracts.Requests;

public sealed record BacklinksResponse(string Doc, List<Backlink> Backlinks) : IResponse;
