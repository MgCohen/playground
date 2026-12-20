namespace DocKit.Features.Documents.Slices.RenderDocument;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Library.Slices.ReadLibrary;
using DocKit.Plugins.Cli.Handlers.Requests;
using Umpire.Messages.Contracts;

sealed class RenderDocumentHandler(
    IBus bus, LibraryView library, IDocs docs, HumanOutput human)
    : DocKitHandler<RenderDocumentRequest, RenderDocumentResponse> {
    protected override async Task<RenderDocumentResponse> Handle(RenderDocumentRequest request, CancellationToken ct) {
        library.Load((await bus.Publish(new ReadLibraryCommand(), ct)).Value.Library);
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
