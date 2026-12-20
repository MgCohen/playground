using System.Globalization;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Domain;

// Sets one property of a document from what the agent writes.
// A link takes titles or ids and keeps ids. A number takes a number. A text takes tokens and keeps references.
public sealed class PropValues(IDocs docs, Tokens tokens)
{
    public void Set(DocumentRecord doc, PropDef def, IReadOnlyList<string> values)
    {
        switch (def.Type)
        {
            case "rollup":
                throw new DocKitException($"'{def.Name}' is a rollup. DocKit calculates it.");
            case "link":
                doc.Links[def.Id] = values.Select(v => Target(def, v)).ToList();
                break;
            case "number":
                doc.Props[def.Id] = PropValue.Of(double.TryParse(Single(def, values), CultureInfo.InvariantCulture, out var n)
                    ? n : throw new DocKitException($"'{def.Name}' must be a number."));
                break;
            default:
                doc.Props[def.Id] = PropValue.Of(tokens.Parse(Single(def, values)));
                break;
        }
    }

    string Target(PropDef def, string value)
    {
        var id = docs.One(value);
        if (def.Target is { } target && docs.TemplateOf(id)!.Id != target)
            throw new DocKitException($"'{def.Name}' links to template '{target}' only.");
        return id;
    }

    static string Single(PropDef def, IReadOnlyList<string> values) =>
        values.Count == 1 ? values[0] : throw new DocKitException($"'{def.Name}' takes one value.");
}
