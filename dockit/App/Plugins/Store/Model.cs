using System.Text.Json.Nodes;

namespace DocKit.Plugins.Store;

// A block: the shape of its data (schema), how to write each field (guide), and one render file for each format.
public sealed record BlockDef(string Id, JsonObject Schema, JsonObject Guide, string Folder)
{
    public string? Render(string format)
    {
        var path = Path.Combine(Folder, format + ".mustache");
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    public string? FieldGuide(string path) => Guide["fields"]?[path]?.GetValue<string>();
}

// A typed property of a document. The id is fixed; the name is only a label.
// Types: line, text, number, link (Target = template), rollup (computed from linked documents).
public sealed record PropDef(string Id, string Name, string Type, string? Target = null, RollupDef? Rollup = null);

// Count or sum over the documents of Template that link to this document through the property Via.
public sealed record RollupDef(string Template, string Via, string Fn, string? Prop = null);

// One slot: one block and one slot instruction (what to put in the slot).
public sealed record SlotDef(string Id, string Block, string Instructions);

public sealed record TemplateDef(string Id, string Name, List<PropDef> Props, List<SlotDef> Slots)
{
    public PropDef? Prop(string idOrName) =>
        Props.FirstOrDefault(p => p.Id == idOrName)
        ?? Props.FirstOrDefault(p => string.Equals(p.Name, idOrName, StringComparison.OrdinalIgnoreCase));

    public SlotDef? Slot(string id) => Slots.FirstOrDefault(s => s.Id == id);
}

// A document is data only: { id, template, title, context, props, slots }.
public static class Doc
{
    public static string Id(JsonObject d) => d["id"]!.GetValue<string>();
    public static string Template(JsonObject d) => d["template"]!.GetValue<string>();
    public static string Title(JsonObject d) => d["title"]!.GetValue<string>();
    public static JsonObject Props(JsonObject d) => (JsonObject)(d["props"] ??= new JsonObject());
    public static JsonObject Slots(JsonObject d) => (JsonObject)(d["slots"] ??= new JsonObject());
}

// One field of a block schema, with its value in the slot data (null if the data has none).
public sealed record Field(string Name, string Type, JsonObject Def, JsonNode? Value)
{
    public JsonObject Of => Def["of"]!.AsObject();
    public string Block => Def["block"]!.GetValue<string>();
    public bool Optional => Def["optional"]?.GetValue<bool>() == true;

    public static IEnumerable<Field> In(JsonObject schema, JsonNode? data = null) =>
        schema.Select(kv => new Field(kv.Key, kv.Value!["type"]!.GetValue<string>(), kv.Value.AsObject(), data?[kv.Key]));
}
