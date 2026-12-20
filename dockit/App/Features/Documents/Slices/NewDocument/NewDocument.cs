using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Slices.NewDocument;

// Makes a document with empty slots. The context dump stays in the document for a later fill or refill.
public sealed record NewDocumentRequest(string Template, string Title, string? Context = null, JsonObject? Props = null)
    : IRequest<NewDocumentResponse>;

public sealed record NewDocumentResponse(string Id, string Template, string[] Slots);

public sealed partial class NewDocumentHandler(LibraryFiles library, DocumentFiles files, SqliteIndex index, PropValues values)
    : IHandler<NewDocumentRequest, NewDocumentResponse>
{
    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlug();

    public NewDocumentResponse Handle(NewDocumentRequest request)
    {
        var tpl = library.Template(request.Template);
        var slug = NotSlug().Replace(request.Title.ToLowerInvariant(), "-").Trim('-');
        var id = slug;
        for (int n = 2; files.Exists(id); n++) id = $"{slug}-{n}";

        var props = new JsonObject();
        foreach (var (name, value) in request.Props ?? [])
        {
            var def = tpl.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{tpl.Id}'.");
            props[def.Id] = values.Convert(def, value);
        }

        var doc = new JsonObject
        {
            ["id"] = id,
            ["template"] = tpl.Id,
            ["title"] = request.Title,
            ["context"] = request.Context ?? "",
            ["props"] = props,
            ["slots"] = new JsonObject(),
        };
        index.Update(doc, files.Save(doc));
        return new(id, tpl.Id, tpl.Slots.Select(s => s.Id).ToArray());
    }
}
