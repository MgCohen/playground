namespace DocKit.Features.Documents.Slices.NewDocument;

using System.Text.RegularExpressions;
using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed partial class NewDocumentHandler(ILibrary library, DocumentFiles files, SqliteIndex index, PropValues props)
    : DocKitHandler<NewDocumentRequest, NewDocumentResponse> {
    protected override NewDocumentResponse Handle(NewDocumentRequest request) {
        var template = library.Template(request.Template);
        var doc = new DocumentRecord {
            Id = NewId(request.Title),
            Template = template.Id,
            Title = request.Title,
            Context = TextOf(request.Context),
        };
        foreach (var (name, values) in ChangeSet.PropsFromText(request.Props)) {
            props.Set(doc, DocumentChanges.PropOf(template, name), values);
        }
        index.Update(doc, files.Save(doc));
        return new(doc.Id, template.Id, [.. template.Slots.Select(s => s.Id)]);
    }

    static string TextOf(string? context) =>
        context is not null && File.Exists(context) ? File.ReadAllText(context) : context ?? "";

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlug();

    string NewId(string title) {
        var slug = NotSlug().Replace(title.ToLowerInvariant(), "-").Trim('-');
        var id = slug;
        for (var n = 2; files.Exists(id); n++) {
            id = $"{slug}-{n}";
        }
        return id;
    }
}
