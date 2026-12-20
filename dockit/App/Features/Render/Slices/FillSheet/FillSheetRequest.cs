namespace DocKit.Features.Render.Slices.FillSheet;

using Umpire.Vsa.Contracts.Requests;

public sealed record FillSheetRequest(string Doc) : IRequest<FillSheetResponse> {
    public static string Name => "sheet";
}
