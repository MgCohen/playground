namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Domain;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class SchemaCompiler(ILibrary library) {
    const string TextSchema = """
        { "type": ["string", "array"], "minLength": 1, "minItems": 1,
          "items": { "anyOf": [
            { "type": "string" },
            { "type": "object", "required": ["$ref", "prop"], "additionalProperties": false,
              "properties": { "$ref": { "type": "string" }, "prop": { "type": "string" } } } ] } }
        """;

    public JsonObject Compile(string blockId) => Object(library.Block(blockId).Schema, [blockId]);

    JsonObject Object(Dictionary<string, FieldDef> schema, HashSet<string> parents) {
        var fields = Field.In(schema).ToList();
        return new JsonObject {
            ["type"] = "object",
            ["properties"] = new JsonObject(
                fields.Select(f => KeyValuePair.Create(f.Name, (JsonNode?)Type(f, parents)))),
            ["required"] = new JsonArray([.. fields.Where(f => !f.Def.Optional).Select(f => (JsonNode)f.Name)]),
            ["additionalProperties"] = false,
        };
    }

    JsonObject Type(Field field, HashSet<string> parents) {
        var schema = field.Type switch {
            "line" => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["pattern"] = "^[^\\n]*$" },
            "text" => JsonNode.Parse(TextSchema)!.AsObject(),
            "number" => new JsonObject { ["type"] = "number" },
            "bool" => new JsonObject { ["type"] = "boolean" },
            "list" => new JsonObject { ["type"] = "array", ["items"] = Object(field.Def.Of!, parents) },
            "block" => Child(field.Def.Block!, parents),
            _ => throw new DocKitException($"Unknown field type '{field.Type}'."),
        };
        var (min, max) = field.Type switch {
            "list" => ("minItems", "maxItems"),
            "number" => ("minimum", "maximum"),
            _ => ("minLength", "maxLength"),
        };
        if (field.Def.Min is { } low) {
            schema[min] = low;
        }
        if (field.Def.Max is { } high) {
            schema[max] = high;
        }
        return schema;
    }

    JsonObject Child(string blockId, HashSet<string> parents) => parents.Contains(blockId)
        ? throw new DocKitException($"Block '{blockId}' contains itself.")
        : Object(library.Block(blockId).Schema, [.. parents, blockId]);
}
