namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class SlotWriter(ILibrary library, ISchemaCheck checker, Tokens tokens) {
    public List<string> Write(Document doc, SlotDef slot, JsonObject content) {
        JsonObject parsed;
        try {
            parsed = Parse(library.Block(slot.Block).Schema, content.DeepClone().AsObject());
        } catch (DocKitException e) {
            return [e.Message];
        }
        var errors = checker.Check(slot.Block, parsed);
        if (errors.Count == 0) {
            doc.Slots[slot.Id] = parsed;
        }
        return errors;
    }

    JsonObject Parse(Dictionary<string, FieldDef> schema, JsonObject content) {
        foreach (var field in Field.In(schema, content).Where(f => f.Value is not null).ToList()) {
            content[field.Name] = Parse(field);
        }
        return content;
    }

    JsonNode? Parse(Field field) => field.Type switch {
        "text" when field.Value is JsonValue value && value.TryGetValue<string>(out var text) =>
            tokens.Parse(text).ToJson(),
        "list" when field.Value is JsonArray items => new JsonArray([.. items.Select(i => i is JsonObject item
            ? Parse(field.Def.Of!, item.DeepClone().AsObject())
            : i?.DeepClone())]),
        "block" when field.Value is JsonObject child =>
            Parse(library.Block(field.Def.Block!).Schema, child.DeepClone().AsObject()),
        _ => field.Value!.DeepClone(),
    };
}
