namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed record Field(string Name, FieldDef Def, JsonNode? Value) {
    public string Type => Def.Type;

    public static IEnumerable<Field> In(Dictionary<string, FieldDef> schema, JsonNode? data = null) =>
        schema.Select(kv => new Field(kv.Key, kv.Value, data?[kv.Key]));
}
