namespace DocKit.Features.Documents.Slices.Backlinks;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Infrastructure;
using DocKit.Plugins.Cli.Handlers.Requests;

sealed class BacklinksHandler(IndexQueries index, DocReader reader)
    : DocKitHandler<BacklinksRequest, BacklinksResponse> {
    protected override Task<BacklinksResponse> Handle(BacklinksRequest request, CancellationToken ct) {
        var id = reader.Docs.One(request.Doc);
        var links = index.Backlinks(id)
            .Select(r => new Backlink(r.Src, reader.Title(r.Src), r.Field, r.Kind, r.DstProp));
        return Task.FromResult(new BacklinksResponse(id, [.. links]));
    }
}
