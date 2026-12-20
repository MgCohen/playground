namespace DocKit.Plugins.Store.Domain;

using System.Text.Json.Nodes;
using DocKit.Plugins.Store.Domain.Shared;

public sealed record Field(string Name, FieldDef Def, JsonNode? Value) {
    public string Type => Def.Type;

    public static IEnumerable<Field> In(Dictionary<string, FieldDef> schema, JsonNode? data = null) =>
        schema.Select(kv => new Field(kv.Key, kv.Value, data?[kv.Key]));
}
