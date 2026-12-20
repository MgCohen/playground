using System.Globalization;
using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Domain;

// Converts a property value that the agent writes to the value that the file keeps.
// A link takes titles or ids and keeps ids. A text takes tokens and keeps $ref parts.
public sealed class PropValues(IDocs docs, Tokens tokens)
{
    public JsonNode? Convert(PropDef def, JsonNode? value) => def.Type switch
    {
        _ when value is null => null,
        "rollup" => throw new DocKitException($"'{def.Name}' is a rollup. DocKit calculates it."),
        "link" => value is JsonObject o && o["$link"] is not null ? o.DeepClone() : Link(def, value),
        "number" => Number(def, value),
        _ => value is JsonValue v && v.TryGetValue<string>(out var text) ? tokens.Parse(text) : value.DeepClone(),
    };

    JsonObject Link(PropDef def, JsonNode value)
    {
        var names = value is JsonArray a ? a.Select(x => x!.ToString()) : [value.ToString()];
        var ids = names.Select(docs.One).ToList();
        foreach (var id in ids)
            if (def.Target is { } target && docs.TemplateOf(id)!.Id != target)
                throw new DocKitException($"'{def.Name}' links to template '{target}' only.");
        return new JsonObject { ["$link"] = new JsonArray(ids.Select(i => (JsonNode)i).ToArray()) };
    }

    static double Number(PropDef def, JsonNode value) =>
        value is JsonValue v && v.TryGetValue<double>(out var d) ? d
        : double.TryParse(value.ToString(), CultureInfo.InvariantCulture, out var p) ? p
        : throw new DocKitException($"'{def.Name}' must be a number.");
}
