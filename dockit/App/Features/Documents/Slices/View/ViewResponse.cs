namespace DocKit.Features.Documents.Slices.View;

using Umpire.Vsa.Contracts.Requests;

public sealed record ViewResponse(string Template, List<string> Columns, List<string?[]> Rows) : IResponse;
