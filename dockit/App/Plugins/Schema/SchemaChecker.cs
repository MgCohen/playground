using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using Json.Schema;

namespace DocKit.Plugins.Schema;

// A block schema uses a short form. This class compiles it to JSON Schema and checks slot data.
//   line   one line of text           text    text, or a list of text parts with $ref
//   number a number                    bool    true or false
//   list   items of the shape "of"     block   the data of another block (a child block)
// Each field is required, unless it has "optional": true.
public sealed class SchemaChecker(FileStore store)
{
    readonly Dictionary<string, JsonSchema> cache = new();

    public JsonObject Compile(string blockId) => Fields(store.Block(blockId).Schema, [blockId]);

    public List<string> Check(string blockId, JsonNode? data)
    {
        if (!cache.TryGetValue(blockId, out var schema))
            cache[blockId] = schema = JsonSchema.FromText(Compile(blockId).ToJsonString());

        using var json = JsonDocument.Parse(data?.ToJsonString() ?? "null");
        var result = schema.Evaluate(json.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid) return [];
        return (result.Details ?? [result])
            .Where(d => d.Errors is { Count: > 0 })
            .Where(d => !d.Errors!.Values.All(e => e.StartsWith("Some properties")))
            .SelectMany(d => d.Errors!.Select(e => $"{Where(d.InstanceLocation.ToString())}: {e.Value}"))
            .Distinct()
            .ToList();
    }

    static string Where(string pointer) => pointer is "" or "#" ? "(slot)" : pointer.TrimStart('#');

    JsonObject Fields(JsonObject fields, HashSet<string> seen)
    {
        var props = new JsonObject();
        var required = new JsonArray();
        foreach (var (name, def) in fields)
        {
            props[name] = Field(def!.AsObject(), seen);
            if (def["optional"]?.GetValue<bool>() != true) required.Add(name);
        }
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = props,
            ["required"] = required,
            ["additionalProperties"] = false,
        };
    }

    JsonObject Field(JsonObject f, HashSet<string> seen)
    {
        var type = f["type"]!.GetValue<string>();
        var s = type switch
        {
            "line" => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["pattern"] = "^[^\\n]*$" },
            "text" => Text(),
            "number" => new JsonObject { ["type"] = "number" },
            "bool" => new JsonObject { ["type"] = "boolean" },
            "list" => new JsonObject { ["type"] = "array", ["items"] = Fields(f["of"]!.AsObject(), seen) },
            "block" => Child(f["block"]!.GetValue<string>(), seen),
            _ => throw new Host.DocKitException($"Unknown field type '{type}'."),
        };
        if (f["max"] is { } max) s[type == "list" ? "maxItems" : type == "number" ? "maximum" : "maxLength"] = max.DeepClone();
        if (f["min"] is { } min) s[type == "list" ? "minItems" : type == "number" ? "minimum" : "minLength"] = min.DeepClone();
        return s;
    }

    JsonObject Child(string blockId, HashSet<string> seen)
    {
        if (!seen.Add(blockId)) throw new Host.DocKitException($"Block '{blockId}' contains itself.");
        var s = Fields(store.Block(blockId).Schema, seen);
        seen.Remove(blockId);
        return s;
    }

    // Plain text, or a list of parts: text, or a reference to a property of another document.
    static JsonObject Text() => JsonNode.Parse("""
        { "type": ["string", "array"], "minLength": 1, "minItems": 1,
          "items": { "anyOf": [
            { "type": "string" },
            { "type": "object", "required": ["$ref", "prop"], "additionalProperties": false,
              "properties": { "$ref": { "type": "string" }, "prop": { "type": "string" } } } ] } }
        """)!.AsObject();
}
