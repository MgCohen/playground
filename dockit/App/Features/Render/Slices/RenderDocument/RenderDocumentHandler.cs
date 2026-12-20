namespace DocKit.Features.Render.Slices.RenderDocument;

using DocKit.Features.Render.Domain;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed class RenderDocumentHandler(DocumentFiles files, IDocs docs, HumanOutput human)
    : DocKitHandler<RenderDocumentRequest, RenderDocumentResponse> {
    protected override RenderDocumentResponse Handle(RenderDocumentRequest request) {
        var doc = files.Get(docs.One(request.Doc));
        var content = human.Render(doc, request.Format);
        if (request.Out is { } path) {
            File.WriteAllText(path, content);
        }
        return new(doc.Id, request.Format, content, request.Out);
    }

    protected override string Shown(RenderDocumentResponse response) =>
        response.Out is { } path ? $"wrote {path}" : response.Content;
}
