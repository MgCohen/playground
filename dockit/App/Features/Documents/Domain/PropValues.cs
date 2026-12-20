namespace DocKit.Features.Documents.Domain;

using System.Globalization;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Domain.Shared;

public sealed class PropValues(IDocs docs, Tokens tokens) {
    public void Set(DocumentRecord doc, PropDef prop, IReadOnlyList<string> values) {
        switch (prop.Type) {
            case "rollup":
                throw new DocKitException($"'{prop.Name}' is a rollup. DocKit calculates it.");
            case "link":
                doc.Links[prop.Id] = [.. values.Select(v => Target(prop, v))];
                break;
            case "number":
                doc.Props[prop.Id] = PropValue.Of(Number(prop, Single(prop, values)));
                break;
            default:
                doc.Props[prop.Id] = PropValue.Of(tokens.Parse(Single(prop, values)));
                break;
        }
    }

    static string Single(PropDef prop, IReadOnlyList<string> values) =>
        values.Count == 1 ? values[0] : throw new DocKitException($"'{prop.Name}' takes one value.");

    static double Number(PropDef prop, string value) =>
        double.TryParse(value, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new DocKitException($"'{prop.Name}' must be a number.");

    string Target(PropDef prop, string value) {
        var id = docs.One(value);
        if (prop.Target is { } target && docs.TemplateOf(id)!.Id != target) {
            throw new DocKitException($"'{prop.Name}' links to template '{target}' only.");
        }
        return id;
    }
}
