using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Plugins.Index;

// Answers the questions of tokens and the resolver from the files and the index.
public sealed class DocLookup(LibraryFiles library, DocumentFiles files, IndexQueries index) : IDocs
{
    public IReadOnlyList<string> Find(string idOrTitle) =>
        files.Exists(idOrTitle) ? [idOrTitle] : index.FindByTitle(idOrTitle);

    public string? Title(string id) => files.Load(id)?.Title;

    public TemplateDef? TemplateOf(string id) => files.Load(id) is { } d ? library.Template(d.Template) : null;

    public PropValue? Prop(string id, string propId)
    {
        if (files.Load(id) is not { } doc) return null;
        if (propId == "title") return PropValue.Of(doc.Title);
        var def = library.Template(doc.Template).Prop(propId);
        if (def?.Type == "link")
            return doc.Links.TryGetValue(def.Id, out var ids) ? PropValue.Of(string.Join(", ", ids.Select(i => Title(i) ?? "[missing document]"))) : null;
        // A rollup is read from its stored value in the index (Q7 default).
        if (def?.Rollup is not null)
            return index.Stored(id, doc.Template, def.Id) is double v ? PropValue.Of(v) : null;
        return doc.Props.GetValueOrDefault(propId);
    }
}
