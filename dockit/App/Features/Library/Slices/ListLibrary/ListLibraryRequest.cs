namespace DocKit.Features.Library.Slices.ListLibrary;

using Umpire.Vsa.Contracts.Requests;

public sealed record ListLibraryRequest : IRequest<ListLibraryResponse> {
    public static string Name => "library";
}
