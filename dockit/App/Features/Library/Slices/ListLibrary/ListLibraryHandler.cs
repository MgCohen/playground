namespace DocKit.Features.Library.Slices.ListLibrary;

using DocKit.Features.Library.Infrastructure;
using DocKit.Plugins.Cli.Handlers.Requests;

sealed class ListLibraryHandler(LibraryFiles files) : DocKitHandler<ListLibraryRequest, ListLibraryResponse> {
    protected override Task<ListLibraryResponse> Handle(ListLibraryRequest request, CancellationToken ct) =>
        Task.FromResult(new ListLibraryResponse(
            files.Snapshot.Guide,
            [.. files.Snapshot.Blocks.Values.OrderBy(b => b.Id)],
            [.. files.Snapshot.Templates.Values.OrderBy(t => t.Id)]));
}
