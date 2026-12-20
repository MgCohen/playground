namespace DocKit.Features.Documents.Slices.NewDocument;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Library.Slices.ReadLibrary;
using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;
using DocKit.Plugins.Cli.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Infrastructure;

sealed class NewDocumentHandler(
    IBus bus, LibraryView library, IDocs docs, IRepository<Document, string> repository, DocumentEditor editor)
    : DocKitHandler<NewDocumentRequest, NewDocumentResponse> {
    protected override async Task<NewDocumentResponse> Handle(NewDocumentRequest request, CancellationToken ct) {
        library.Load((await bus.Publish(new ReadLibraryCommand(), ct)).Value.Library);
        var template = library.Template(request.Template);
        var id = Document.NewId(request.Title, taken => docs.Get(taken) is not null);
        var context = request.Context is null ? "" : TextInput.Read(request.Context);
        var doc = new Document(id, template.Id, request.Title, context);
        var result = request.Changes is null ? null : editor.Apply(doc, TextInput.ReadObject(request.Changes));
        if (result is { Errors.Count: > 0 }) {
            throw new DocKitException(string.Join(" ", result.Errors.SelectMany(e => e.Value)));
        }
        repository.Add(doc);
        await repository.SaveChangesAsync(ct);
        return new(doc.Id, template.Id, [.. template.Slots.Select(s => s.Id)]);
    }
}
