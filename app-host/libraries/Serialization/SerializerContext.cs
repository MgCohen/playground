namespace Serialization;

using TypeScan;

public sealed class SerializerContext(Type baseType, TypesOf types, IFormat format) {
    public Type Base { get; } = baseType;

    public TypesOf Types { get; } = types;

    public IFormat Format { get; } = format;

    public string? Key { get; set; }

    public object? Content { get; set; }

    public Func<Type, bool>? Accepts { get; set; }
}
