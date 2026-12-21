namespace Serialization;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Messages.Contracts;

static class SerializerJson {
    public static JsonSerializerOptions Options { get; } = new() {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = {
            new NameEnumConverter(),
            new TextBoolConverter(),
        },
    };

    public static JsonSerializerOptions WriteOptions { get; } = new() {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Result<object> Bind(Type type, JsonNode values, JsonSerializerOptions options) {
        if (!IsStrict(options)
            && values is JsonObject fields
            && MissingValue(type, fields) is { } missing) {
            return SerializerErrors.NotValid($"{type.Name} needs the value '{missing}'.");
        }
        try {
            return values.Deserialize(type, ConverterBridge.Except(type, options)) is { } bound
                ? bound
                : SerializerErrors.NotValid($"{type.Name} has no value.");
        } catch (Exception e) when (e is JsonException or NotSupportedException or FormatException
            or InvalidOperationException or ArgumentException or System.Reflection.TargetInvocationException) {
            return SerializerErrors.NotValid(IsStrict(options) ? e.Message
                : e is JsonException { Path: { Length: > 2 } path }
                    ? $"The value '{path.Substring(2)}' of {type.Name} is not valid."
                : $"The values of {type.Name} are not valid.");
        }
    }

    static bool IsStrict(JsonSerializerOptions options) =>
        options.UnmappedMemberHandling == JsonUnmappedMemberHandling.Disallow;

    static string? MissingValue(Type type, JsonObject values) {
        var constructors = type.GetConstructors();
        if (constructors.Length != 1) {
            return null;
        }
        return constructors[0].GetParameters()
            .Where(p => !p.HasDefaultValue)
            .Select(p => p.Name!)
            .FirstOrDefault(name =>
                !values.Any(pair => string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase)));
    }

    sealed class TextBoolConverter : JsonConverter<bool> {
        public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType switch {
                JsonTokenType.True => true,
                JsonTokenType.False => false,
                JsonTokenType.String when bool.TryParse(reader.GetString(), out var value) => value,
                _ => throw new JsonException("The value must be true or false."),
            };

        public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
            writer.WriteBooleanValue(value);
    }

    sealed class NameEnumConverter : JsonConverterFactory {
        static readonly JsonStringEnumConverter names = new(namingPolicy: null, allowIntegerValues: false);

        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(
                typeof(OneName<>).MakeGenericType(typeToConvert), names.CreateConverter(typeToConvert, options))!;
    }

    sealed class OneName<T>(JsonConverter inner) : JsonConverter<T> where T : struct, Enum {
        readonly JsonConverter<T> names = (JsonConverter<T>)inner;
        readonly bool flags = typeof(T).IsDefined(typeof(FlagsAttribute), false);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            !flags && reader.TokenType == JsonTokenType.String && reader.GetString()!.Contains(',')
                ? throw new JsonException($"{typeof(T).Name} takes one name.")
                : names.Read(ref reader, typeToConvert, options);

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            names.Write(writer, value, options);
    }
}
