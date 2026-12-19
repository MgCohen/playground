using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Plugins.Index;

// Answers the questions of tokens and the resolver from the files and the index.
public sealed class DocLookup(FileStore store, SqliteIndex index) : IDocs
{
    public IReadOnlyList<string> Find(string idOrTitle) =>
        store.Exists(idOrTitle) ? [idOrTitle] : index.FindByTitle(idOrTitle);

    public string? Title(string id) => store.Load(id) is { } d ? Doc.Title(d) : null;

    public TemplateDef? TemplateOf(string id) => store.Load(id) is { } d ? store.Template(Doc.Template(d)) : null;

    public JsonNode? Prop(string id, string propId)
    {
        var doc = store.Load(id);
        if (doc is null) return null;
        if (propId == "title") return Doc.Title(doc);
        var tpl = store.Template(Doc.Template(doc));
        var def = tpl.Prop(propId);
        // A rollup is read from the stored value in the index (open question Q7, default).
        if (def?.Rollup is not null) return index.Stored(id, tpl.Id, def.Id) is double v ? JsonValue.Create(v) : null;
        return Doc.Props(doc)[propId]?.DeepClone();
    }
}
