namespace Serialization;

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

sealed class ConverterBridge(Serializer serializer, ConverterBridge? root = null, Type? except = null)
    : JsonConverterFactory {
    readonly ConcurrentDictionary<Type, JsonSerializerOptions> optionsOf = new();
    JsonSerializerOptions? outer;

    ConverterBridge Root => root ?? this;

    Serializer Serializer => serializer;

    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert != except && serializer.CustomOf(typeToConvert) is not null;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(Field<>).MakeGenericType(typeToConvert), serializer)!;

    internal static JsonSerializerOptions Except(Type type, JsonSerializerOptions options) =>
        options.Converters.OfType<ConverterBridge>().FirstOrDefault() is { } bridge
            && bridge.Serializer.CustomOf(type) is not null
            ? bridge.Root.OptionsFor(type, options)
            : options;

    JsonSerializerOptions OptionsFor(Type type, JsonSerializerOptions options) {
        outer ??= options;
        return optionsOf.GetOrAdd(type, _ => {
            var copy = new JsonSerializerOptions(outer);
            copy.Converters.Remove(this);
            copy.Converters.Insert(0, new ConverterBridge(serializer, this, type));
            return copy;
        });
    }

    sealed class Field<T>(Serializer serializer) : JsonConverter<T> {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
            var converter = serializer.CustomOf(typeToConvert)!;
            var context = new SerializerContext(typeToConvert, serializer.Types, new JsonFormat(options, options)) {
                Content = JsonNode.Parse(ref reader),
            };
            var type = converter.TypeOf(context);
            var bound = type.Error is { } notFound ? notFound : converter.Make(type.Value, context);
            return bound.Error is { } error ? throw new JsonException(error.Message) : (T)bound.Value;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) {
            var converter = serializer.CustomOf(value!.GetType())!;
            var node = converter.NodeOf(value, Except(value.GetType(), options));
            if (node is null) {
                writer.WriteNullValue();
            } else {
                node.WriteTo(writer, options);
            }
        }
    }
}
