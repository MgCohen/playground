namespace DocKit.Features.Library.Slices.ListLibrary;

using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;

sealed class ListLibraryHandler(ILibrary library) : DocKitHandler<ListLibraryRequest, ListLibraryResponse> {
    protected override ListLibraryResponse Handle(ListLibraryRequest request) => new(
        library.Guide,
        [.. library.Blocks.Values.OrderBy(b => b.Id)],
        [.. library.Templates.Values.OrderBy(t => t.Id)]);
}
