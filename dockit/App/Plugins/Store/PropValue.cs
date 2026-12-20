using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocKit.Plugins.Store;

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
