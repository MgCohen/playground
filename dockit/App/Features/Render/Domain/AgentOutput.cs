using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Domain;

// The agent output (open question Q2, default): JSON with one entry for each field, in groups by slot.
// Each slot gives its slot instruction; each field gives its address, its value in token form and its guide.
public sealed record AgentDoc(string Doc, string Title, string Template, string LibraryGuide, string Context, List<AgentProp> Props, List<AgentSlot> Slots);

public sealed record AgentProp(string Name, string Type, JsonNode? Value, string? Shows);

public sealed record AgentSlot(string Slot, string Block, string Instructions, string? Use, string? Avoid, bool Filled, JsonObject Shape, List<AgentField> Fields);

public sealed record AgentField(string Path, JsonNode? Value, string? Shows, string? Guide);

public sealed class AgentOutput(FileStore store, Tokens tokens, Resolver resolver, IDocs docs)
{
    public AgentDoc Build(JsonObject doc)
    {
        var id = Doc.Id(doc);
        var tpl = store.Template(Doc.Template(doc));
        var props = tpl.Props.Select(p =>
        {
            var raw = docs.Prop(id, p.Id);
            var shows = resolver.Show(raw);
            var value = p.Type == "link" ? JsonValue.Create(shows) : raw is null ? null : (JsonNode)tokens.Unparse(raw);
            return new AgentProp(p.Name, p.Type, value, value is null || value.ToString() == shows ? null : shows);
        }).ToList();

        var slots = tpl.Slots.Select(s =>
        {
            var block = store.Block(s.Block);
            var data = Doc.Slots(doc)[s.Id];
            var fields = new List<AgentField>();
            Leaves(block, block.Schema, data, s.Id, fields);
            return new AgentSlot(s.Id, s.Block, s.Instructions,
                block.Guide["use"]?.GetValue<string>(), block.Guide["avoid"]?.GetValue<string>(),
                data is not null, Shape(block.Schema), fields);
        }).ToList();

        return new AgentDoc(id, Doc.Title(doc), tpl.Id, store.LibraryGuide, doc["context"]?.GetValue<string>() ?? "", props, slots);
    }

    // The schema of the block, with each child block written in full.
    JsonObject Shape(JsonObject fields)
    {
        var shape = fields.DeepClone().AsObject();
        foreach (var (name, def) in fields)
        {
            if (def!["type"]!.GetValue<string>() == "block")
                shape[name]!["fields"] = Shape(store.Block(def["block"]!.GetValue<string>()).Schema);
            else if (def["of"] is JsonObject of)
                shape[name]!["of"] = Shape(of);
        }
        return shape;
    }

    // An empty list gives one entry with "[]" in the path, so the agent sees the fields of an item.
    void Leaves(BlockDef block, JsonObject fields, JsonNode? data, string at, List<AgentField> output, string guideAt = "")
    {
        foreach (var (name, def) in fields)
        {
            var path = $"{at}.{name}";
            var key = guideAt == "" ? name : $"{guideAt}.{name}";
            var value = data?[name];
            switch (def!["type"]!.GetValue<string>())
            {
                case "list":
                    var items = value as JsonArray;
                    if (items is null || items.Count == 0) Leaves(block, def["of"]!.AsObject(), null, path + "[]", output, key);
                    else for (int i = 0; i < items.Count; i++) Leaves(block, def["of"]!.AsObject(), items[i], $"{path}[{i}]", output, key);
                    break;
                case "block":
                    var child = store.Block(def["block"]!.GetValue<string>());
                    Leaves(child, child.Schema, value, path, output);
                    break;
                default:
                    var text = value is null ? null : tokens.Unparse(value);
                    var shows = value is null ? null : resolver.Show(value);
                    output.Add(new AgentField(path, text, shows == text ? null : shows, block.FieldGuide(key)));
                    break;
            }
        }
    }
}
