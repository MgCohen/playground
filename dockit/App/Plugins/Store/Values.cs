using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json;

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

// The value of one property: a number, or text (which can hold references). In a file: a number, or text.
[JsonConverter(typeof(PropValueConverter))]
public sealed record PropValue(double? Number = null, RichText? Text = null)
{
    public static PropValue Of(double number) => new(Number: number);
    public static PropValue Of(RichText text) => new(Text: text);
    public static PropValue Of(string text) => new(Text: RichText.Plain(text));

    // The value for an index column: the number, or the literal text.
    public object? Column => Number is { } n ? n : Text?.Literal;
}

public sealed class PropValueConverter : JsonConverter<PropValue>
{
    public override PropValue Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? PropValue.Of(reader.GetDouble())
            : PropValue.Of(JsonSerializer.Deserialize<RichText>(ref reader, options)!);

    public override void Write(Utf8JsonWriter writer, PropValue value, JsonSerializerOptions options)
    {
        if (value.Number is { } n) writer.WriteNumberValue(n);
        else JsonSerializer.Serialize(writer, value.Text, options);
    }
}
