using DocKit.Host;
using DocKit.Plugins.Index;

namespace DocKit.Features.Relations.Slices.Reindex;

// Makes the index again from the JSON files. Each start also does this when a file time changed (Q9, default).
public sealed record ReindexRequest : IRequest<ReindexResponse>;

public sealed record ReindexResponse(int Documents);

public sealed class ReindexHandler(SqliteIndex index) : IHandler<ReindexRequest, ReindexResponse>
{
    public ReindexResponse Handle(ReindexRequest request) => new(index.Rebuild());
}
