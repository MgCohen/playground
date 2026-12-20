namespace DocKit.Features.Documents.Slices.SaveDocument;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Library.Slices.ReadLibrary;
using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;
using DocKit.Plugins.Cli.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Infrastructure;

sealed class SaveDocumentHandler(
    IBus bus, LibraryView library, IDocs docs, IRepository<Document, string> repository, DocumentEditor editor)
    : DocKitHandler<SaveDocumentRequest, SaveDocumentResponse> {
    protected override async Task<SaveDocumentResponse> Handle(SaveDocumentRequest request, CancellationToken ct) {
        library.Load((await bus.Publish(new ReadLibraryCommand(), ct)).Value.Library);
        var id = docs.One(request.Doc);
        var doc = await repository.GetAsync(id, ct) ?? throw new DocKitException($"No document '{id}'.");
        var result = editor.Apply(doc, TextInput.ReadObject(request.Changes));
        if (result.Saved.Count > 0) {
            repository.Add(doc);
            await repository.SaveChangesAsync(ct);
        }
        return new(doc.Id, result.Saved, result.Errors);
    }
}
