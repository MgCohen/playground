namespace DocKit.Features.Documents.Domain;

using System.Text.Json;
using System.Text.Json.Serialization;

[JsonConverter(typeof(Converter))]
public sealed record PropValue(double? Number = null, RichText? Text = null) {
    public object? Column => Number is { } number ? number : Text?.Literal;

    public static PropValue Of(double number) => new(Number: number);

    public static PropValue Of(RichText text) => new(Text: text);

    public static PropValue Of(string text) => new(Text: RichText.Plain(text));

    sealed class Converter : JsonConverter<PropValue> {
        public override PropValue Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.Number
                ? Of(reader.GetDouble())
                : Of(JsonSerializer.Deserialize<RichText>(ref reader, options)!);

        public override void Write(Utf8JsonWriter writer, PropValue value, JsonSerializerOptions options) {
            if (value.Number is { } number) {
                writer.WriteNumberValue(number);
            } else {
                JsonSerializer.Serialize(writer, value.Text, options);
            }
        }
    }
}
