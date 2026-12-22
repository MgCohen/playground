namespace Serialization;

using System.Collections.Concurrent;
using System.Text.Json;
using TypeScan;
using Messages.Contracts;

sealed class Serializer(TypesOf types, IEnumerable<Converter> converters, IEnumerable<IFormat> formats) : ISerializer {
    readonly IReadOnlyList<Converter> converters = [.. converters];
    readonly IReadOnlyList<IFormat> formats = [.. formats];
    readonly ConcurrentDictionary<Type, Converter> byType = new();

    internal TypesOf Types => types;

    public Result<T> From<T, TFormat>(object? content, Func<Type, bool>? accepts = null) where TFormat : IFormat {
        var context = new SerializerContext(typeof(T), types, Format<TFormat>()) {
            Content = content,
            Accepts = accepts,
        };
        if (content is Serialized serialized) {
            context.Key = serialized.Key;
            context.Content = serialized.Content;
        }
        var type = ConverterOf(typeof(T)).TypeOf(context);
        if (type.Error is { } notFound) {
            return notFound;
        }
        var made = ConverterOf(type.Value).Make(type.Value, context);
        return made.Error is { } error ? error : (T)made.Value;
    }

    public object To<T, TFormat>(T value) where TFormat : IFormat {
        var format = Format<TFormat>();
        return format.Write(JsonSerializer.SerializeToNode(value, typeof(T), format.WriteOptions));
    }

    public Result<Type> Find<T>(string? key, Func<Type, bool>? accepts = null) =>
        ConverterOf(typeof(T)).TypeOf(
            new SerializerContext(typeof(T), types, Format<JsonFormat>()) { Key = key, Accepts = accepts });

    internal Converter? CustomOf(Type type) =>
        ConverterOf(type) is var found && converters.Contains(found) ? found : null;

    Converter ConverterOf(Type type) => byType.GetOrAdd(type, Choose);

    Converter Choose(Type type) {
        var matches = converters.Where(converter => converter.Base.IsAssignableFrom(type)).ToList();
        return matches
            .OrderByDescending(converter => matches.Count(other => other.Base.IsAssignableFrom(converter.Base)))
            .FirstOrDefault()
            ?? (Converter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(type))!;
    }

    IFormat Format<TFormat>() where TFormat : IFormat => formats.OfType<TFormat>().First();
}
