namespace DocKit.Features.Documents.Slices.ListLibrary;

using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;

sealed class ListLibraryHandler(ILibrary library) : DocKitHandler<ListLibraryRequest, ListLibraryResponse> {
    protected override Task<ListLibraryResponse> Handle(ListLibraryRequest request, CancellationToken ct) =>
        Task.FromResult(new ListLibraryResponse(
            library.Guide,
            [.. library.Blocks.Values.OrderBy(b => b.Id)],
            [.. library.Templates.Values.OrderBy(t => t.Id)]));
}
