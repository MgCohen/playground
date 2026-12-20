using System.Text.Json.Nodes;

namespace DocKit.Plugins.Store;

// One field of a block schema, with its value in the slot data (null if the data has none).
public sealed record Field(string Name, FieldDef Def, JsonNode? Value)
{
    public string Type => Def.Type;

    public static IEnumerable<Field> In(Dictionary<string, FieldDef> schema, JsonNode? data = null) =>
        schema.Select(kv => new Field(kv.Key, kv.Value, data?[kv.Key]));
}
