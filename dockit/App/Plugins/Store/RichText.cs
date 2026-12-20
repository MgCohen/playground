using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DocKit.Plugins.Store;

// One part of a text: literal text, or a reference to a property of another document.
public sealed record TextPart(string? Literal = null, string? Ref = null, string? Prop = null)
{
    public bool IsRef => Ref is not null;
}

// Text with values of other documents. In a file: a string, or a list of strings and { "$ref": id, "prop": propId }.
[JsonConverter(typeof(RichTextConverter))]
public sealed record RichText(IReadOnlyList<TextPart> Parts)
{
    public static RichText Plain(string text) => new([new TextPart(text)]);

    public IEnumerable<TextPart> Refs => Parts.Where(p => p.IsRef);

    // The text without its references: for the index, which keeps only literal text.
    public string Literal => string.Concat(Parts.Select(p => p.Literal));

    public static RichText? From(JsonNode? node) => node?.Deserialize<RichText>(JsonText.Options);

    public JsonNode ToJson() => JsonSerializer.SerializeToNode(this, JsonText.Options)!;
}

public sealed class RichTextConverter : JsonConverter<RichText>
{
    public override RichText Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        var node = JsonNode.Parse(ref reader);
        return node switch
        {
            JsonValue v => RichText.Plain(v.ToString()),
            JsonArray a => new(a.Select(p => p is JsonObject r
                ? new TextPart(Ref: r["$ref"]!.GetValue<string>(), Prop: r["prop"]!.GetValue<string>())
                : new TextPart(p!.GetValue<string>())).ToList()),
            _ => throw new JsonException("Text must be a string or a list of parts."),
        };
    }

    public override void Write(Utf8JsonWriter writer, RichText value, JsonSerializerOptions options)
    {
        if (value.Parts is [{ IsRef: false } only]) { writer.WriteStringValue(only.Literal); return; }
        writer.WriteStartArray();
        foreach (var p in value.Parts)
        {
            if (!p.IsRef) { writer.WriteStringValue(p.Literal); continue; }
            writer.WriteStartObject();
            writer.WriteString("$ref", p.Ref);
            writer.WriteString("prop", p.Prop);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
