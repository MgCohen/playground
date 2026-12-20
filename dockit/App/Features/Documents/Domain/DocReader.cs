namespace DocKit.Features.Documents.Domain;

using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class DocReader(IDocs docs, ILibrary library) {
    public IDocs Docs => docs;

    public string? Title(string id) => docs.Get(id)?.Title;

    public TemplateDef? TemplateOf(string id) => docs.Get(id) is { } doc ? library.Template(doc.Template) : null;

    public PropValue? Prop(string id, string propId) {
        if (docs.Get(id) is not { } doc) {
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
            return docs.Rollup(id, doc.Template, prop.Id) is { } value ? PropValue.Of(value) : null;
        }
        return doc.Props.GetValueOrDefault(propId);
    }
}
