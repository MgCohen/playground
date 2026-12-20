using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Schema;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Domain;

// Writes the data of one slot into a document: tokens become $ref parts, then the schema check runs.
// If the check fails, the slot keeps its old data.
public sealed class SlotWriter(LibraryFiles library, SchemaChecker checker, Tokens tokens)
{
    public List<string> Write(JsonObject doc, SlotDef slot, JsonNode? data)
    {
        JsonNode? parsed;
        try { parsed = Parse(library.Block(slot.Block).Schema, data?.DeepClone()); }
        catch (DocKitException e) { return [e.Message]; }
        var errors = checker.Check(slot.Block, parsed);
        if (errors.Count == 0) Doc.Slots(doc)[slot.Id] = parsed;
        return errors;
    }

    JsonNode? Parse(JsonObject schema, JsonNode? data)
    {
        if (data is not JsonObject obj) return data;
        foreach (var f in Field.In(schema, obj).Where(f => f.Value is not null).ToList())
            obj[f.Name] = f.Type switch
            {
                "text" when f.Value is JsonValue v && v.TryGetValue<string>(out var s) => tokens.Parse(s),
                "list" when f.Value is JsonArray items => new JsonArray(items.Select(i => Parse(f.Of, i?.DeepClone())).ToArray()),
                "block" => Parse(library.Block(f.Block).Schema, f.Value!.DeepClone()),
                _ => f.Value!.DeepClone(),
            };
        return obj;
    }
}
