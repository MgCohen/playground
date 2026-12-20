namespace DocKit.Plugins.Store.Infrastructure;

using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Domain.Shared;

public sealed class DocLookup(ILibrary library, DocumentFiles files, IndexQueries index) : IDocs {
    public IReadOnlyList<string> Find(string idOrTitle) =>
        files.Exists(idOrTitle) ? [idOrTitle] : index.FindByTitle(idOrTitle);

    public string? Title(string id) => files.Load(id)?.Title;

    public TemplateDef? TemplateOf(string id) => files.Load(id) is { } doc ? library.Template(doc.Template) : null;

    public PropValue? Prop(string id, string propId) {
        if (files.Load(id) is not { } doc) {
            return null;
        }
        if (propId == "title") {
            return PropValue.Of(doc.Title);
        }
        var prop = library.Template(doc.Template).Prop(propId);
        if (prop?.Type == "link") {
            return doc.Links.TryGetValue(prop.Id, out var ids)
                ? PropValue.Of(string.Join(", ", ids.Select(i => Title(i) ?? "[missing document]")))
                : null;
        }
        if (prop?.Rollup is not null) {
            return index.Stored(id, doc.Template, prop.Id) is double value ? PropValue.Of(value) : null;
        }
        return doc.Props.GetValueOrDefault(propId);
    }
}
