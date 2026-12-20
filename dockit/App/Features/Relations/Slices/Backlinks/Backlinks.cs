using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Text;

namespace DocKit.Features.Relations.Slices.Backlinks;

// The documents that read this one. The reverse side of a link is never stored in the file.
public sealed record BacklinksRequest(string Doc) : IRequest<BacklinksResponse>;

public sealed record Backlink(string Doc, string? Title, string Field, string Kind, string? Prop);

public sealed record BacklinksResponse(string Doc, List<Backlink> Backlinks);

public sealed class BacklinksHandler(IndexQueries index, IDocs docs) : IHandler<BacklinksRequest, BacklinksResponse>
{
    public BacklinksResponse Handle(BacklinksRequest request)
    {
        var id = docs.One(request.Doc);
        return new(id, index.Backlinks(id).Select(r => new Backlink(r.Src, docs.Title(r.Src), r.Field, r.Kind, r.DstProp)).ToList());
    }
}
