using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Plugins.Index;

// Answers the questions of tokens and the resolver from the files and the index.
public sealed class DocLookup(LibraryFiles library, DocumentFiles files, IndexQueries index) : IDocs
{
    public IReadOnlyList<string> Find(string idOrTitle) =>
        files.Exists(idOrTitle) ? [idOrTitle] : index.FindByTitle(idOrTitle);

    public string? Title(string id) => files.Load(id) is { } d ? Doc.Title(d) : null;

    public TemplateDef? TemplateOf(string id) => files.Load(id) is { } d ? library.Template(Doc.Template(d)) : null;

    public JsonNode? Prop(string id, string propId)
    {
        if (files.Load(id) is not { } doc) return null;
        if (propId == "title") return Doc.Title(doc);
        var tpl = library.Template(Doc.Template(doc));
        // A rollup is read from its stored value in the index (Q7 default).
        if (tpl.Prop(propId) is { Rollup: not null } rollup)
            return index.Stored(id, tpl.Id, rollup.Id) is double v ? JsonValue.Create(v) : null;
        return Doc.Props(doc)[propId]?.DeepClone();
    }
}
