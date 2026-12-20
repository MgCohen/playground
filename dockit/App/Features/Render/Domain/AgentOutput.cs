using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Domain;

// The agent output (Q2 default): JSON with one entry for each field, in groups by slot.
// It is also the fill sheet: for an empty slot, each field has a path and a guide but no value.
public sealed record AgentDoc(string Doc, string Title, string Template, string LibraryGuide, string Context, List<AgentProp> Props, List<AgentSlot> Slots);

public sealed record AgentProp(string Name, string Type, JsonNode? Value, string? Shows);

public sealed record AgentSlot(string Slot, string Block, string Instructions, string? Use, string? Avoid, bool Filled, JsonObject Shape, List<AgentField> Fields);

public sealed record AgentField(string Path, string? Value, string? Shows, string? Guide);

public sealed class AgentOutput(LibraryFiles library, Tokens tokens, Resolver resolver, IDocs docs)
{
    public AgentDoc Build(JsonObject doc)
    {
        var tpl = library.Template(Doc.Template(doc));
        var props = tpl.Props.Select(p => Prop(Doc.Id(doc), p)).ToList();
        var slots = tpl.Slots.Select(s => Slot(s, Doc.Slots(doc)[s.Id])).ToList();
        return new AgentDoc(Doc.Id(doc), Doc.Title(doc), tpl.Id, library.Guide, doc["context"]?.GetValue<string>() ?? "", props, slots);
    }

    AgentProp Prop(string id, PropDef p)
    {
        var raw = docs.Prop(id, p.Id);
        var shows = resolver.Show(raw);
        var value = raw is null ? null : p.Type == "link" ? shows : tokens.Unparse(raw);
        return new AgentProp(p.Name, p.Type, value, value is null || value == shows ? null : shows);
    }

    AgentSlot Slot(SlotDef s, JsonNode? data)
    {
        var block = library.Block(s.Block);
        var fields = new List<AgentField>();
        AddFields(block, block.Schema, data, s.Id, "", fields);
        return new AgentSlot(s.Id, s.Block, s.Instructions, block.Guide["use"]?.GetValue<string>(), block.Guide["avoid"]?.GetValue<string>(),
            data is not null, Shape(block.Schema), fields);
    }

    // One entry for each leaf field. An empty list gives one entry with "[]" in the path.
    void AddFields(BlockDef block, JsonObject schema, JsonNode? data, string path, string guideKey, List<AgentField> output)
    {
        foreach (var f in Field.In(schema, data))
        {
            var at = $"{path}.{f.Name}";
            var key = guideKey == "" ? f.Name : $"{guideKey}.{f.Name}";
            if (f.Type == "list" && f.Value is JsonArray { Count: > 0 } items)
                for (int i = 0; i < items.Count; i++) AddFields(block, f.Of, items[i], $"{at}[{i}]", key, output);
            else if (f.Type == "list")
                AddFields(block, f.Of, null, at + "[]", key, output);
            else if (f.Type == "block")
                AddFields(library.Block(f.Block), library.Block(f.Block).Schema, f.Value, at, "", output);
            else
            {
                var value = f.Value is null ? null : tokens.Unparse(f.Value);
                var shows = f.Value is null ? null : resolver.Show(f.Value);
                output.Add(new AgentField(at, value, shows == value ? null : shows, block.FieldGuide(key)));
            }
        }
    }

    // The schema of the block, with each child block written in full.
    JsonObject Shape(JsonObject schema)
    {
        var shape = schema.DeepClone().AsObject();
        foreach (var f in Field.In(schema))
        {
            if (f.Type == "block") shape[f.Name]!["fields"] = Shape(library.Block(f.Block).Schema);
            if (f.Type == "list") shape[f.Name]!["of"] = Shape(f.Of);
        }
        return shape;
    }
}
