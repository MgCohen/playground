namespace DocKit.Features.Documents.Slices.RenderDocument;

using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;

sealed class RenderDocumentHandler(IDocs docs, HumanOutput human)
    : DocKitHandler<RenderDocumentRequest, RenderDocumentResponse> {
    protected override async Task<RenderDocumentResponse> Handle(RenderDocumentRequest request, CancellationToken ct) {
        var doc = docs.Get(docs.One(request.Doc))!;
        var content = human.Render(doc, request.Format);
        if (request.Out is { } path) {
            await File.WriteAllTextAsync(path, content, ct);
        }
        return new(doc.Id, request.Format, content, request.Out);
    }

    protected override string Shown(RenderDocumentResponse response) =>
        response.Out is { } path ? $"wrote {path}" : response.Content;
}
