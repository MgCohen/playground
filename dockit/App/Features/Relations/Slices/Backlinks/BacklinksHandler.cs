namespace DocKit.Features.Relations.Slices.Backlinks;

using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed class BacklinksHandler(IndexQueries index, IDocs docs) : DocKitHandler<BacklinksRequest, BacklinksResponse> {
    protected override BacklinksResponse Handle(BacklinksRequest request) {
        var id = docs.One(request.Doc);
        var links = index.Backlinks(id).Select(r => new Backlink(r.Src, docs.Title(r.Src), r.Field, r.Kind, r.DstProp));
        return new(id, [.. links]);
    }
}
