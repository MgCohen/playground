namespace DocKit.Features.Documents.Domain;

using System.Globalization;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;
using DocKit.Plugins.Cli.Domain;

public sealed class PropValues(DocReader reader, Tokens tokens) {
    public void Set(Document doc, PropDef prop, JsonNode? value) {
        switch (prop.Type) {
            case "rollup":
                throw new DocKitException($"'{prop.Name}' is a rollup. DocKit calculates it.");
            case "link":
                doc.Links[prop.Id] = [.. Texts(value).Select(v => Target(prop, v))];
                break;
            case "number":
                doc.Props[prop.Id] = PropValue.Of(Number(prop, Single(prop, value)));
                break;
            default:
                doc.Props[prop.Id] = PropValue.Of(tokens.Parse(Single(prop, value)));
                break;
        }
    }

    static List<string> Texts(JsonNode? value) =>
        value is JsonArray list ? [.. list.Select(x => x?.ToString() ?? "")] : [value?.ToString() ?? ""];

    static string Single(PropDef prop, JsonNode? value) =>
        Texts(value) is [var one] ? one : throw new DocKitException($"'{prop.Name}' takes one value.");

    static double Number(PropDef prop, string value) =>
        double.TryParse(value, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new DocKitException($"'{prop.Name}' must be a number.");

    string Target(PropDef prop, string value) {
        var id = reader.Docs.One(value);
        if (prop.Target is { } target && reader.TemplateOf(id)!.Id != target) {
            throw new DocKitException($"'{prop.Name}' links to template '{target}' only.");
        }
        return id;
    }
}
