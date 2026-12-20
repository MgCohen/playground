using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Schema;

// Compiles the short form of a block schema to JSON Schema.
//   line   one line of text           text    text, or a list of parts with $ref
//   number a number                    bool    true or false
//   list   items of the shape "of"     block   the data of a child block
// Each field is required, unless it has "optional": true. "min" and "max" limit length, count or value.
public sealed class SchemaCompiler(LibraryFiles library)
{
    public JsonObject Compile(string blockId) => Object(library.Block(blockId).Schema, [blockId]);

    JsonObject Object(Dictionary<string, FieldDef> schema, HashSet<string> parents)
    {
        var fields = Field.In(schema).ToList();
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject(fields.Select(f => KeyValuePair.Create(f.Name, (JsonNode?)Type(f, parents)))),
            ["required"] = new JsonArray(fields.Where(f => !f.Def.Optional).Select(f => (JsonNode)f.Name).ToArray()),
            ["additionalProperties"] = false,
        };
    }

    JsonObject Type(Field f, HashSet<string> parents)
    {
        var s = f.Type switch
        {
            "line" => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["pattern"] = "^[^\\n]*$" },
            "text" => Text(),
            "number" => new JsonObject { ["type"] = "number" },
            "bool" => new JsonObject { ["type"] = "boolean" },
            "list" => new JsonObject { ["type"] = "array", ["items"] = Object(f.Def.Of!, parents) },
            "block" => Child(f.Def.Block!, parents),
            _ => throw new DocKitException($"Unknown field type '{f.Type}'."),
        };
        var (min, max) = f.Type switch { "list" => ("minItems", "maxItems"), "number" => ("minimum", "maximum"), _ => ("minLength", "maxLength") };
        if (f.Def.Min is { } lo) s[min] = lo;
        if (f.Def.Max is { } hi) s[max] = hi;
        return s;
    }

    JsonObject Child(string blockId, HashSet<string> parents)
    {
        if (parents.Contains(blockId)) throw new DocKitException($"Block '{blockId}' contains itself.");
        return Object(library.Block(blockId).Schema, [.. parents, blockId]);
    }

    static JsonObject Text() => JsonNode.Parse("""
        { "type": ["string", "array"], "minLength": 1, "minItems": 1,
          "items": { "anyOf": [
            { "type": "string" },
            { "type": "object", "required": ["$ref", "prop"], "additionalProperties": false,
              "properties": { "$ref": { "type": "string" }, "prop": { "type": "string" } } } ] } }
        """)!.AsObject();
}
