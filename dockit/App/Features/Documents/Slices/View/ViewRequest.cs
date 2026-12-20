namespace DocKit.Features.Documents.Slices.View;

using Umpire.Vsa.Contracts.Requests;

public sealed record ViewRequest(
    string Template, string? Where = null, string? Sort = null, bool Desc = false, int Limit = 50)
    : IRequest<ViewResponse>;
