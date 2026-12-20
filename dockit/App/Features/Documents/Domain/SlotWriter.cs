using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Schema;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Domain;

// Writes the content of one slot into a document: tokens become references, then the schema check runs.
// If the check fails, the slot keeps its old content.
public sealed class SlotWriter(LibraryFiles library, SchemaChecker checker, Tokens tokens)
{
    public List<string> Write(DocumentRecord doc, SlotDef slot, JsonObject content)
    {
        JsonObject parsed;
        try { parsed = Parse(library.Block(slot.Block).Schema, content.DeepClone().AsObject()); }
        catch (DocKitException e) { return [e.Message]; }
        var errors = checker.Check(slot.Block, parsed);
        if (errors.Count == 0) doc.Slots[slot.Id] = parsed;
        return errors;
    }

    JsonObject Parse(Dictionary<string, FieldDef> schema, JsonObject content)
    {
        foreach (var f in Field.In(schema, content).Where(f => f.Value is not null).ToList())
            content[f.Name] = f.Type switch
            {
                "text" when f.Value is JsonValue v && v.TryGetValue<string>(out var s) => tokens.Parse(s).ToJson(),
                "list" when f.Value is JsonArray items => new JsonArray(items.Select(i => i is JsonObject o ? Parse(f.Def.Of!, o.DeepClone().AsObject()) : i?.DeepClone()).ToArray()),
                "block" when f.Value is JsonObject o => Parse(library.Block(f.Def.Block!).Schema, o.DeepClone().AsObject()),
                _ => f.Value!.DeepClone(),
            };
        return content;
    }
}
