using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Text;

// What tokens and the resolver need to know about other documents.
public interface IDocs
{
    // The ids of the documents with this id or this title.
    IReadOnlyList<string> Find(string idOrTitle);

    string? Title(string id);

    TemplateDef? TemplateOf(string id);

    // The value of one property as the reader sees it: "title", a stored value, the titles of a link, or a stored rollup.
    PropValue? Prop(string id, string propId);
}

public static class DocsExtensions
{
    // The one document with this id or title. Two documents with one title need the id.
    public static string One(this IDocs docs, string idOrTitle)
    {
        var hits = docs.Find(idOrTitle);
        return hits.Count switch
        {
            0 => throw new DocKitException($"No document '{idOrTitle}'."),
            1 => hits[0],
            _ => throw new DocKitException($"'{idOrTitle}' is ambiguous: {string.Join(", ", hits)}. Use the id."),
        };
    }
}
