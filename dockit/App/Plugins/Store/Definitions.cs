using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DocKit.Plugins.Store;

// One field of a block schema, in a short form:
//   line, text, number, bool, list (items of the shape Of), block (the data of a child block).
// Min and Max limit length, count or value. Fields is set only in the shape of the agent output.
public sealed record FieldDef(string Type, double? Min = null, double? Max = null, bool Optional = false,
    Dictionary<string, FieldDef>? Of = null, string? Block = null, Dictionary<string, FieldDef>? Fields = null);

// How to write a block: when to use it, when not, and one rule for each field path ("topics.text").
public sealed record BlockGuide(string? Use = null, string? Avoid = null, Dictionary<string, string>? Fields = null);

// A block: the shape of its data (schema), its guide, and one render file for each format in its folder.
public sealed record BlockDef(string Id, Dictionary<string, FieldDef> Schema, BlockGuide? Guide = null)
{
    [JsonIgnore] public string Folder { get; init; } = "";

    public string? Render(string format) =>
        File.Exists(Path.Combine(Folder, format + ".mustache")) ? File.ReadAllText(Path.Combine(Folder, format + ".mustache")) : null;

    public string? FieldGuide(string path) => Guide?.Fields?.GetValueOrDefault(path);
}

// A typed property of a document. The id is fixed; the name is only a label.
// Types: line, text, number, link (Target = template), rollup (calculated from linked documents).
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

// One field of a block schema, with its value in the slot data (null if the data has none).
public sealed record Field(string Name, FieldDef Def, JsonNode? Value)
{
    public string Type => Def.Type;

    public static IEnumerable<Field> In(Dictionary<string, FieldDef> schema, JsonNode? data = null) =>
        schema.Select(kv => new Field(kv.Key, kv.Value, data?[kv.Key]));
}
