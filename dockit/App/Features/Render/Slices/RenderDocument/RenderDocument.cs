using System.Text.Json;
using DocKit.Features.Render.Domain;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Slices.RenderDocument;

// One source, two outputs: html or md for people, agent for the agent (also the fill sheet).
public sealed record RenderDocumentRequest(string Doc, string Format) : IRequest<RenderDocumentResponse>;

public sealed record RenderDocumentResponse(string Doc, string Format, string Content);

public sealed class RenderDocumentHandler(FileStore store, IDocs docs, HumanOutput human, AgentOutput agent)
    : IHandler<RenderDocumentRequest, RenderDocumentResponse>
{
    public RenderDocumentResponse Handle(RenderDocumentRequest request)
    {
        var doc = store.Get(docs.One(request.Doc));
        var content = request.Format == "agent"
            ? JsonSerializer.Serialize(agent.Build(doc), FileStore.Json)
            : human.Render(doc, request.Format);
        return new(Doc.Id(doc), request.Format, content);
    }
}
