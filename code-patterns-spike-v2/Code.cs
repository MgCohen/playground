using System.Runtime.CompilerServices;
using System.Text;

namespace OperationPatterns;

public sealed class TypeRef
{
    static readonly Dictionary<Type, string> Keywords = new()
    {
        [typeof(string)] = "string",
        [typeof(int)] = "int",
        [typeof(bool)] = "bool",
        [typeof(object)] = "object",
    };

    TypeRef(string name, string? space, IReadOnlyList<TypeRef> arguments)
    {
        Name = name;
        Namespace = space;
        Arguments = arguments;
    }

    public string Name { get; }

    public string? Namespace { get; }

    public IReadOnlyList<TypeRef> Arguments { get; }

    public static TypeRef String { get; } = Of<string>();

    public static TypeRef Of<T>() => Of(typeof(T));

    public static TypeRef Of(Type type, params TypeRef[] arguments)
    {
        if (Keywords.TryGetValue(type, out var keyword))
        {
            return new(keyword, null, []);
        }
        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            throw new InvalidOperationException($"Give the open type and its arguments, for example TypeRef.Of(typeof(Action<>), argument), not '{type}'.");
        }
        var count = type.IsGenericTypeDefinition ? type.GetGenericArguments().Length : 0;
        if (count != arguments.Length)
        {
            throw new InvalidOperationException($"Type '{type.Name}' needs {count} type arguments, but {arguments.Length} were given.");
        }
        var name = count == 0 ? type.Name : type.Name[..type.Name.IndexOf('`')];
        if (type.IsNested)
        {
            if (type.DeclaringType!.IsGenericType)
            {
                throw new InvalidOperationException($"Type '{type.Name}' is nested in a generic type. The spike does not support it.");
            }
            name = Of(type.DeclaringType).Name + "." + name;
        }
        return new(name, type.Namespace, arguments);
    }

    internal static TypeRef Generated(string name) => new(name, null, []);

    public string Text => Arguments.Count == 0 ? Name : $"{Name}<{string.Join(", ", Arguments.Select(argument => argument.Text))}>";

    internal string Key => (Namespace is null ? "" : Namespace + ".") + (Arguments.Count == 0 ? Name : $"{Name}<{string.Join(",", Arguments.Select(argument => argument.Key))}>");

    internal string Render(IReadOnlySet<string> qualified) =>
        (Namespace is not null && qualified.Contains(Name) ? Namespace + "." : "")
        + (Arguments.Count == 0 ? Name : $"{Name}<{string.Join(", ", Arguments.Select(argument => argument.Render(qualified)))}>");

    internal IEnumerable<TypeRef> All => Arguments.SelectMany(argument => argument.All).Prepend(this);

    internal static IReadOnlySet<string> Clashes(IEnumerable<TypeRef> types, IReadOnlyList<string> usings)
    {
        var all = types.SelectMany(type => type.All).ToList();
        var clashes = all
            .GroupBy(type => type.Name)
            .Where(group => group.Select(type => type.Namespace ?? "").Distinct().Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();
        foreach (var type in all.Where(type => type.Namespace is not null))
        {
            var outer = type.Name.Split('.')[0];
            var metadata = type.Arguments.Count == 0 || type.Name.Contains('.') ? outer : $"{outer}`{type.Arguments.Count}";
            if (usings.Any(space => space != type.Namespace && FrameworkTypes.Has(space, metadata)))
            {
                clashes.Add(type.Name);
            }
        }
        return clashes;
    }

    internal IEnumerable<string> Namespaces => (Namespace is null ? [] : new[] { Namespace }).Concat(Arguments.SelectMany(argument => argument.Namespaces));

    public override string ToString() => Text;
}

public enum ValueKind
{
    Input,
    Need,
    Local,
}

public sealed class Value
{
    internal Value(string hint, TypeRef? type, ValueKind kind)
    {
        Hint = hint;
        Type = type;
        Kind = kind;
    }

    public string Hint { get; internal set; }

    public TypeRef? Type { get; internal set; }

    public ValueKind Kind { get; }
}

public sealed class FieldRef
{
    internal FieldRef(Value owner, string name, TypeRef type, string pattern, bool ofOutput)
    {
        OfOutput = ofOutput;
        Owner = owner;
        Name = name;
        Type = type;
        Pattern = pattern;
    }

    public Value Owner { get; }

    public string Name { get; }

    public TypeRef Type { get; }

    public string Pattern { get; }

    public bool OfOutput { get; }
}

public sealed record FieldValue(string Name, Code Value);

internal sealed record Construct(string Pattern, TypeRef Type, IReadOnlyList<FieldValue> Fields);

public sealed record Lit(string Text)
{
    public static Lit Of(string text) => new(text);

    internal string Render()
    {
        var builder = new StringBuilder("\"");
        foreach (var character in Text)
        {
            builder.Append(character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ when char.IsControl(character) || character is '\u2028' or '\u2029' => $"\\u{(int)character:x4}",
                _ => character.ToString(),
            });
        }
        return builder.Append('"').ToString();
    }
}

internal sealed class NextMarker
{
    public static NextMarker Instance { get; } = new();
}

public sealed class Code
{
    internal Code(IReadOnlyList<object> parts) => Parts = parts;

    internal IReadOnlyList<object> Parts { get; }

    internal static Code Next { get; } = new([NextMarker.Instance]);

    public static Code Of(CodeHandler code) => new(code.Parts);

    internal int CountNext() => Parts.Sum(part => part switch
    {
        NextMarker => 1,
        Code inner => inner.CountNext(),
        Construct construct => construct.Fields.Sum(field => field.Value.CountNext()),
        _ => 0,
    });

    internal Code Replace(Code next) => new(Parts.Select(part => part switch
    {
        NextMarker => next,
        Code inner => inner.Replace(next),
        Construct construct => construct with { Fields = construct.Fields.Select(field => field with { Value = field.Value.Replace(next) }).ToList() },
        _ => part,
    }).ToList());

    internal IEnumerable<object> Leaves() => Parts.SelectMany(part => part switch
    {
        Code inner => inner.Leaves(),
        Construct construct => construct.Fields.SelectMany(field => field.Value.Leaves()).Prepend(construct.Type).Prepend(construct),
        _ => [part],
    });
}

[InterpolatedStringHandler]
public readonly struct CodeHandler
{
    readonly List<object> parts;

    public CodeHandler(int literalLength, int formattedCount) => parts = [];

    public void AppendLiteral(string text) => parts.Add(text);

    public void AppendFormatted(Value value) => parts.Add(value);

    public void AppendFormatted(FieldRef field) => parts.Add(field);

    public void AppendFormatted(TypeRef type) => parts.Add(type);

    public void AppendFormatted(Code code) => parts.Add(code);

    public void AppendFormatted(Lit literal) => parts.Add(literal);

    internal IReadOnlyList<object> Parts => parts;
}

public abstract record Stmt
{
    internal abstract IEnumerable<Code> Codes { get; }

    internal abstract Stmt Replace(Code next);
}

public sealed record Do(Code Code) : Stmt
{
    internal override IEnumerable<Code> Codes => [Code];

    internal override Stmt Replace(Code next) => new Do(Code.Replace(next));
}

public sealed record Let(Value Local, Code Value) : Stmt
{
    internal override IEnumerable<Code> Codes => [Value];

    internal override Stmt Replace(Code next) => new Let(Local, Value.Replace(next));
}

public sealed record Return(Code Value) : Stmt
{
    internal override IEnumerable<Code> Codes => [Value];

    internal override Stmt Replace(Code next) => new Return(Value.Replace(next));
}

public sealed record If(Code Condition, IReadOnlyList<Stmt> Then) : Stmt
{
    internal override IEnumerable<Code> Codes => Then.SelectMany(stmt => stmt.Codes).Prepend(Condition);

    internal override Stmt Replace(Code next) => new If(Condition.Replace(next), Then.Select(stmt => stmt.Replace(next)).ToList());
}

internal sealed record LocalFunction(Value Name, IReadOnlyList<Stmt> Body) : Stmt
{
    internal override IEnumerable<Code> Codes => Body.SelectMany(stmt => stmt.Codes);

    internal override Stmt Replace(Code next) => new LocalFunction(Name, Body.Select(stmt => stmt.Replace(next)).ToList());
}
