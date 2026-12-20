using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Text;

namespace DocKit.Features.Relations.Slices.Refs;

// The fields of a document that read other documents: links ($link) and values inside text ($ref).
public sealed record RefsRequest(string Doc) : IRequest<RefsResponse>;

public sealed record RefInfo(string Field, string Kind, string Target, string? TargetTitle, string? Prop);

public sealed record RefsResponse(string Doc, List<RefInfo> Refs);

public sealed class RefsHandler(IndexQueries index, IDocs docs) : IHandler<RefsRequest, RefsResponse>
{
    public RefsResponse Handle(RefsRequest request)
    {
        var id = docs.One(request.Doc);
        return new(id, index.Refs(id).Select(r => new RefInfo(r.Field, r.Kind, r.Dst, docs.Title(r.Dst), r.DstProp)).ToList());
    }
}
