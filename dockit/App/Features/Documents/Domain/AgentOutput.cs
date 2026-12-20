namespace DocKit.Features.Documents.Domain;

using System.Globalization;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class AgentOutput(ILibrary library, Tokens tokens, Resolver resolver, DocReader reader) {
    public AgentDoc Build(Document doc) {
        var template = library.Template(doc.Template);
        return new AgentDoc(doc.Id, doc.Title, template.Id, library.Guide, doc.Context,
            [.. template.Props.Select(p => Prop(doc.Id, p))],
            [.. template.Slots.Select(s => Slot(s, doc.Slots.GetValueOrDefault(s.Id)))]);
    }

    AgentProp Prop(string id, PropDef prop) {
        var raw = reader.Prop(id, prop.Id);
        var shows = resolver.Show(raw);
        var value = raw switch {
            null => null,
            { Number: { } number } => number.ToString(CultureInfo.InvariantCulture),
            _ when prop.Type == "link" => shows,
            _ => tokens.Unparse(raw.Text!),
        };
        return new AgentProp(prop.Name, prop.Type, value, value is null || value == shows ? null : shows);
    }

    AgentSlot Slot(SlotDef slot, JsonObject? content) {
        var block = library.Block(slot.Block);
        var fields = new List<AgentField>();
        AddFields(block, block.Schema, content, new FieldPlace(slot.Id, ""), fields);
        return new AgentSlot(slot.Id, slot.Block, slot.Instructions, block.Guide?.Use, block.Guide?.Avoid,
            content is not null, Shape(block.Schema), fields);
    }

    void AddFields(
        BlockDef block,
        Dictionary<string, FieldDef> schema,
        JsonNode? content,
        FieldPlace place,
        List<AgentField> output) {
        foreach (var field in Field.In(schema, content)) {
            var at = place.Child(field.Name);
            if (field.Type == "list" && field.Value is JsonArray { Count: > 0 } items) {
                for (var i = 0; i < items.Count; i++) {
                    AddFields(block, field.Def.Of!, items[i], at.Item(i), output);
                }
            } else if (field.Type == "list") {
                AddFields(block, field.Def.Of!, null, at.Item(null), output);
            } else if (field.Type == "block") {
                var child = library.Block(field.Def.Block!);
                AddFields(child, child.Schema, field.Value, at with { GuideKey = "" }, output);
            } else {
                output.Add(Leaf(block, field, at));
            }
        }
    }

    AgentField Leaf(BlockDef block, Field field, FieldPlace at) {
        var text = RichText.From(field.Value);
        var value = text is null ? null : tokens.Unparse(text);
        var shows = text is null ? null : resolver.Show(text);
        var guide = block.Guide?.Fields?.GetValueOrDefault(at.GuideKey);
        return new AgentField(at.Path, value, shows == value ? null : shows, guide);
    }

    Dictionary<string, FieldDef> Shape(Dictionary<string, FieldDef> schema) => schema.ToDictionary(
        kv => kv.Key,
        kv => kv.Value.Type switch {
            "block" => kv.Value with { Fields = Shape(library.Block(kv.Value.Block!).Schema) },
            "list" => kv.Value with { Of = Shape(kv.Value.Of!) },
            _ => kv.Value,
        });
}
