using System.Globalization;
using System.Text.Json.Nodes;

namespace DocKit.Plugins.Text;

// Reads the current value of each $ref at render time. Nothing is copied into the document.
public sealed class Resolver(IDocs docs)
{
    public const int MaxDepth = 4;

    public string Show(JsonNode? node) => Show(node, []);

    string Show(JsonNode? node, List<string> path) => node switch
    {
        null => "",
        JsonArray parts => string.Concat(parts.Select(p => Show(p, path))),
        JsonObject r when r["$ref"] is not null => Ref(r["$ref"]!.GetValue<string>(), r["prop"]!.GetValue<string>(), path),
        JsonObject l when l["$link"] is JsonArray ids => string.Join(", ", ids.Select(i => docs.Title(i!.GetValue<string>()) ?? "[missing document]")),
        JsonValue v when v.TryGetValue<double>(out var d) => d.ToString(CultureInfo.InvariantCulture),
        JsonValue v => v.ToString(),
        _ => node.ToJsonString(),
    };

    string Ref(string id, string prop, List<string> path)
    {
        if (path.Contains(id)) return "[cycle]";
        if (path.Count >= MaxDepth) return "[too deep]";
        if (docs.Title(id) is null) return "[missing document]";
        return Show(docs.Prop(id, prop), [.. path, id]);
    }
}
