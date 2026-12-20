namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

[JsonConverter(typeof(Converter))]
public sealed record RichText(IReadOnlyList<TextPart> Parts) {
    public IEnumerable<TextPart> Refs => Parts.Where(p => p.IsRef);

    public string Literal => string.Concat(Parts.Select(p => p.Literal));

    public static RichText Plain(string text) => new([new TextPart(text)]);

    public static RichText? From(JsonNode? node) => node?.Deserialize<RichText>(JsonText.Options);

    public JsonNode ToJson() => JsonSerializer.SerializeToNode(this, JsonText.Options)!;

    sealed class Converter : JsonConverter<RichText> {
        public override RichText Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            JsonNode.Parse(ref reader) switch {
                JsonValue value => Plain(value.ToString()),
                JsonArray parts => new(parts.Select(Part).ToList()),
                _ => throw new JsonException("Text must be a string or a list of parts."),
            };

        public override void Write(Utf8JsonWriter writer, RichText value, JsonSerializerOptions options) {
            if (value.Parts is [{ IsRef: false } only]) {
                writer.WriteStringValue(only.Literal);
                return;
            }
            writer.WriteStartArray();
            foreach (var part in value.Parts) {
                if (part.IsRef) {
                    writer.WriteStartObject();
                    writer.WriteString("$ref", part.Ref);
                    writer.WriteString("prop", part.Prop);
                    writer.WriteEndObject();
                } else {
                    writer.WriteStringValue(part.Literal);
                }
            }
            writer.WriteEndArray();
        }

        static TextPart Part(JsonNode? node) => node is JsonObject reference
            ? new TextPart(Ref: reference["$ref"]!.GetValue<string>(), Prop: reference["prop"]!.GetValue<string>())
            : new TextPart(node!.GetValue<string>());
    }
}
