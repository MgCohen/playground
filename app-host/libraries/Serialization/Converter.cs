namespace Serialization;

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Messages.Contracts;

public abstract class Converter {
    internal abstract Type Base { get; }

    internal abstract Result<Type> TypeOf(SerializerContext context);

    internal abstract Result<object> Make(Type type, SerializerContext context);

    internal abstract JsonNode? NodeOf(object value, JsonSerializerOptions options);
}

public class Converter<TBase> : Converter {
    readonly ConcurrentDictionary<Type, IReadOnlyList<KeyedType>> keyed = new();

    internal override Type Base => typeof(TBase);

    internal override Result<Type> TypeOf(SerializerContext context) {
        try {
            return GetType(context);
        } catch (ArgumentException e) {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    internal override Result<object> Make(Type type, SerializerContext context) {
        try {
            var values = GetValues(type, context);
            if (values.Error is { } notRead) {
                return notRead;
            }
            var bound = Bind(type, values.Value, context);
            return bound.Error is { } notBound ? notBound : bound.Value!;
        } catch (ArgumentException e) {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    internal override JsonNode? NodeOf(object value, JsonSerializerOptions options) => ToNode((TBase)value, options);

    protected virtual Result<Type> GetType(SerializerContext context) =>
        context.Base is { IsAbstract: false, IsInterface: false }
            || context.Format.ReadOptions.Converters.Any(converter => converter.CanConvert(context.Base))
            ? context.Base
            : Find(context);

    protected virtual Result<JsonNode> GetValues(Type type, SerializerContext context) {
        try {
            return context.Format.Read(context.Content);
        } catch (Exception e) when (e is JsonException or ArgumentException or FormatException) {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    protected virtual Result<TBase> Bind(Type type, JsonNode values, SerializerContext context) {
        var bound = SerializerJson.Bind(type, values, context.Format.ReadOptions);
        return bound.Error is { } error ? error : (TBase)bound.Value;
    }

    protected virtual JsonNode? ToNode(TBase value, JsonSerializerOptions options) =>
        JsonSerializer.SerializeToNode(value, value!.GetType(), options);

    protected virtual IEnumerable<Type> Candidates(SerializerContext context) =>
        context.Types.Declared.Where(context.Base.IsAssignableFrom);

    Result<Type> Find(SerializerContext context) {
        var all = keyed.GetOrAdd(context.Base, _ => KeysOf(context));
        var accepted = context.Accepts is { } accepts ? [.. all.Where(k => accepts(k.Type))] : all;
        var types = accepted.Select(k => k.Type).Distinct().ToList();
        if (context.Key is null && types.Count == 1) {
            return types[0];
        }
        var found = accepted.Where(k => string.Equals(k.Key, context.Key, StringComparison.OrdinalIgnoreCase))
            .Select(k => k.Type)
            .Distinct()
            .ToList();
        return found.Count switch {
            1 => found[0],
            0 => SerializerErrors.NotFound(context.Base, context.Key, accepted.Select(k => k.Key).Distinct()),
            _ => SerializerErrors.Ambiguous(context.Base, context.Key!, found),
        };
    }

    IReadOnlyList<KeyedType> KeysOf(SerializerContext context) =>
        [.. Candidates(context).SelectMany(type => TypeKeys.Of(type, context.Base, context.Types)
            .Distinct()
            .Select(key => new KeyedType(key, type)))];

    sealed record KeyedType(string Key, Type Type);
}
