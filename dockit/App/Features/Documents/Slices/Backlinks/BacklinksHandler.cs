namespace DocKit.Features.Documents.Slices.Backlinks;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Infrastructure;
using DocKit.Features.Library.Slices.ReadLibrary;
using DocKit.Plugins.Cli.Handlers.Requests;
using Umpire.Messages.Contracts;

sealed class BacklinksHandler(
    IBus bus, LibraryView library, IndexQueries index, DocReader reader)
    : DocKitHandler<BacklinksRequest, BacklinksResponse> {
    protected override async Task<BacklinksResponse> Handle(BacklinksRequest request, CancellationToken ct) {
        library.Load((await bus.Publish(new ReadLibraryCommand(), ct)).Value.Library);
        var id = reader.Docs.One(request.Doc);
        var links = index.Backlinks(id)
            .Select(r => new Backlink(r.Src, reader.Title(r.Src), r.Field, r.Kind, r.DstProp));
        return new BacklinksResponse(id, [.. links]);
    }
}
