namespace DocKit.Features.Documents.Slices.SaveDocument;

using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed class SaveDocumentHandler(DocumentFiles files, SqliteIndex index, IDocs docs, DocumentChanges changes)
    : DocKitHandler<SaveDocumentRequest, SaveDocumentResponse> {
    protected override SaveDocumentResponse Handle(SaveDocumentRequest request) {
        var doc = files.Get(docs.One(request.Doc));
        var result = changes.Apply(doc, ChangesOf(request));
        if (result.Saved.Count > 0) {
            index.Update(doc, files.Save(doc));
        }
        return new(doc.Id, result.Saved, result.Errors);
    }

    static ChangeSet ChangesOf(SaveDocumentRequest request) {
        if (request.Field is { } field) {
            return ChangeSet.FromField(field, request.Value ?? throw new DocKitException("A field needs a value."));
        }
        var data = request.Data ?? Console.In.ReadToEnd();
        return ChangeSet.FromJson(File.Exists(data) ? File.ReadAllText(data) : data);
    }
}
