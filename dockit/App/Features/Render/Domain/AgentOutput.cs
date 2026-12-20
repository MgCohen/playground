using System.Globalization;
using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Domain;

// The agent output (Q2 default): one entry for each field, in groups by slot.
// It is also the fill sheet: for an empty slot, each field has a path and a guide but no value.
public sealed record AgentDoc(string Doc, string Title, string Template, string LibraryGuide, string Context, List<AgentProp> Props, List<AgentSlot> Slots);

public sealed record AgentProp(string Name, string Type, string? Value, string? Shows);

public sealed record AgentSlot(string Slot, string Block, string Instructions, string? Use, string? Avoid, bool Filled,
    Dictionary<string, FieldDef> Shape, List<AgentField> Fields);

public sealed record AgentField(string Path, string? Value, string? Shows, string? Guide);

public sealed class AgentOutput(LibraryFiles library, Tokens tokens, Resolver resolver, IDocs docs)
{
    public AgentDoc Build(DocumentRecord doc)
    {
        var tpl = library.Template(doc.Template);
        return new AgentDoc(doc.Id, doc.Title, tpl.Id, library.Guide, doc.Context,
            tpl.Props.Select(p => Prop(doc.Id, p)).ToList(),
            tpl.Slots.Select(s => Slot(s, doc.Slots.GetValueOrDefault(s.Id))).ToList());
    }

    AgentProp Prop(string id, PropDef p)
    {
        var raw = docs.Prop(id, p.Id);
        var shows = resolver.Show(raw);
        var value = raw is null ? null : raw.Number is { } n ? n.ToString(CultureInfo.InvariantCulture) : p.Type == "link" ? shows : tokens.Unparse(raw.Text!);
        return new AgentProp(p.Name, p.Type, value, value is null || value == shows ? null : shows);
    }

    AgentSlot Slot(SlotDef s, JsonObject? content)
    {
        var block = library.Block(s.Block);
        var fields = new List<AgentField>();
        AddFields(block, block.Schema, content, s.Id, "", fields);
        return new AgentSlot(s.Id, s.Block, s.Instructions, block.Guide?.Use, block.Guide?.Avoid, content is not null, Shape(block.Schema), fields);
    }

    // One entry for each leaf field. An empty list gives one entry with "[]" in the path.
    void AddFields(BlockDef block, Dictionary<string, FieldDef> schema, JsonNode? content, string path, string guideKey, List<AgentField> output)
    {
        foreach (var f in Field.In(schema, content))
        {
            var at = $"{path}.{f.Name}";
            var key = guideKey == "" ? f.Name : $"{guideKey}.{f.Name}";
            if (f.Type == "list" && f.Value is JsonArray { Count: > 0 } items)
                for (int i = 0; i < items.Count; i++) AddFields(block, f.Def.Of!, items[i], $"{at}[{i}]", key, output);
            else if (f.Type == "list")
                AddFields(block, f.Def.Of!, null, at + "[]", key, output);
            else if (f.Type == "block")
                AddFields(library.Block(f.Def.Block!), library.Block(f.Def.Block!).Schema, f.Value, at, "", output);
            else
            {
                var text = RichText.From(f.Value);
                var value = text is null ? null : tokens.Unparse(text);
                var shows = text is null ? null : resolver.Show(text);
                output.Add(new AgentField(at, value, shows == value ? null : shows, block.FieldGuide(key)));
            }
        }
    }

    // The schema of the block, with each child block written in full.
    Dictionary<string, FieldDef> Shape(Dictionary<string, FieldDef> schema) => schema.ToDictionary(kv => kv.Key, kv => kv.Value.Type switch
    {
        "block" => kv.Value with { Fields = Shape(library.Block(kv.Value.Block!).Schema) },
        "list" => kv.Value with { Of = Shape(kv.Value.Of!) },
        _ => kv.Value,
    });
}
