using System.Globalization;
using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Domain;

// Converts what an agent writes to what the file keeps: tokens to $ref parts, titles to $link ids.
public sealed class DocumentEdits(FileStore store, IDocs docs, Tokens tokens)
{
    public string Resolve(string idOrTitle) => docs.One(idOrTitle);

    public JsonNode? Prop(PropDef def, JsonNode? value) => def.Type switch
    {
        _ when value is null => null,
        "rollup" => throw new DocKitException($"'{def.Name}' is a rollup. DocKit calculates it."),
        "link" => value is JsonObject o && o["$link"] is not null ? o.DeepClone() : Link(def, value),
        "number" => value is JsonValue v && v.TryGetValue<double>(out var d) ? d
                  : double.TryParse(value.ToString(), CultureInfo.InvariantCulture, out var p) ? p
                  : throw new DocKitException($"'{def.Name}' must be a number."),
        _ => value is JsonValue s && s.TryGetValue<string>(out var text) ? tokens.Parse(text) : value.DeepClone(),
    };

    JsonObject Link(PropDef def, JsonNode value)
    {
        var names = value is JsonArray a ? a.Select(x => x!.ToString()) : [value.ToString()];
        var ids = new JsonArray();
        foreach (var name in names)
        {
            var id = Resolve(name);
            var tpl = docs.TemplateOf(id)!.Id;
            if (def.Target is not null && tpl != def.Target)
                throw new DocKitException($"'{def.Name}' links to template '{def.Target}', not '{tpl}'.");
            ids.Add(id);
        }
        return new JsonObject { ["$link"] = ids };
    }

    // Walks the slot data with the block schema. Each text field with tokens becomes a list of parts.
    public JsonNode? ParseTokens(string blockId, JsonNode? data) => Walk(store.Block(blockId).Schema, data);

    JsonNode? Walk(JsonObject fields, JsonNode? data)
    {
        if (data is not JsonObject obj) return data;
        foreach (var (name, def) in fields)
        {
            var value = obj[name];
            if (value is null) continue;
            obj[name] = def!["type"]!.GetValue<string>() switch
            {
                "text" when value is JsonValue v && v.TryGetValue<string>(out var s) => tokens.Parse(s),
                "list" when value is JsonArray items => new JsonArray(items.Select(i => Walk(def["of"]!.AsObject(), i?.DeepClone())).ToArray()),
                "block" => Walk(store.Block(def["block"]!.GetValue<string>()).Schema, value.DeepClone()),
                _ => value.DeepClone(),
            };
        }
        return obj;
    }
}
