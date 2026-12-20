namespace OperationPatterns;

public static class Order
{
    public const int First = -100;
    public const int Normal = 0;
    public const int Last = 100;
}

public static class Ports
{
    public const string Host = "host";
    public const string Input = "input";
    public const string Output = "output";
    public const string Result = "result";

    public static string InputField(string name) => $"input.{name}";

    public static string OutputField(string name) => $"output.{name}";
}

public abstract class Pattern
{
    public abstract string Name { get; }

    public abstract string Summary { get; }

    public virtual IReadOnlyList<string> Needs => [];

    public virtual IReadOnlyList<string> Gives => [];

    public virtual void Contract(Spec spec, Contract contract)
    {
    }

    public virtual void Apply(Spec spec, Operation operation)
    {
    }
}

public sealed record Field(string Name, TypeRef Type);

internal sealed record RecordDecl(string Pattern, TypeRef Type, IReadOnlyList<Field> Fields);

internal sealed record NeedDecl(string Pattern, Value Value);

internal enum StepKind
{
    Before,
    Around,
    After,
}

internal sealed record Step(string Pattern, int Order, int Index, StepKind Kind, IReadOnlyList<Stmt> Stmts);

internal sealed record ResultDecl(string Pattern, Code Value);

internal sealed record HostDecl(string Pattern, Func<HostView, string> Render);

public sealed record HostView(string Namespace, string Feature, IReadOnlyList<string> Usings, string InputType, string InputName, string Output, IReadOnlyList<string> Needs, IReadOnlyList<string> Body)
{
    public string Input => $"{InputType} {InputName}";

    public string UsingBlock => Usings.Count == 0 ? "" : string.Join("\n", Usings.Select(space => $"using {space};")) + "\n\n";

    public string BodyAt(string indent) => string.Join("\n", Body.Select((line, index) => index == 0 || line.Length == 0 ? line : indent + line));
}

public sealed class Model(Spec spec)
{
    readonly Dictionary<string, HashSet<string>> used = [];
    readonly Dictionary<string, HashSet<string>> given = [];

    public Spec Spec => spec;

    internal Value Input { get; } = new("input", null, ValueKind.Input);

    internal RecordDecl? InputRecord { get; set; }

    internal TypeRef? OutputType { get; set; }

    internal RecordDecl? OutputRecord { get; set; }

    internal List<RecordDecl> Records { get; } = [];

    internal List<NeedDecl> Needs { get; } = [];

    internal List<Step> Steps { get; } = [];

    internal ResultDecl? Result { get; set; }

    internal HostDecl? Host { get; set; }

    internal bool InContract { get; set; } = true;

    internal IReadOnlyDictionary<string, HashSet<string>> Used => used;

    internal IReadOnlyDictionary<string, HashSet<string>> Given => given;

    internal void Use(Pattern pattern, string port)
    {
        if (!pattern.Needs.Contains(port))
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' uses port '{port}', but its Needs do not list it. Add '{port}' to Needs.");
        }
        Set(used, pattern.Name).Add(port);
    }

    internal void Give(Pattern pattern, string port)
    {
        if (!pattern.Gives.Contains(port))
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' gives port '{port}', but its Gives do not list it. Add '{port}' to Gives.");
        }
        Set(given, pattern.Name).Add(port);
    }

    internal void CheckDeclared(Pattern pattern)
    {
        var unused = pattern.Needs.Except(Set(used, pattern.Name)).ToList();
        if (unused.Count > 0)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' lists {string.Join(", ", unused)} in Needs, but does not use it. Remove it from Needs.");
        }
        var missing = pattern.Gives.Except(Set(given, pattern.Name)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' lists {string.Join(", ", missing)} in Gives, but does not give it. Remove it from Gives.");
        }
    }

    internal TypeRef AddRecord(string pattern, string name, IReadOnlyList<Field> fields)
    {
        Names.Check(name, pattern);
        foreach (var field in fields)
        {
            Names.Check(field.Name, pattern);
            if (field.Name == name)
            {
                throw new InvalidOperationException($"Pattern '{pattern}' declares the record '{name}' with a field of the same name. Rename the field.");
            }
        }
        var twice = fields.GroupBy(field => field.Name).FirstOrDefault(group => group.Count() > 1);
        if (twice is not null)
        {
            throw new InvalidOperationException($"Pattern '{pattern}' declares the field '{twice.Key}' of '{name}' more than one time.");
        }
        var clash = Records.FirstOrDefault(record => record.Type.Name == name);
        if (clash is not null)
        {
            throw new InvalidOperationException($"Patterns '{clash.Pattern}' and '{pattern}' both declare the record '{name}'.");
        }
        var type = TypeRef.Generated(name);
        Records.Add(new(pattern, type, fields));
        return type;
    }

    internal void AddStep(string pattern, int order, StepKind kind, IReadOnlyList<Stmt> stmts) =>
        Steps.Add(new(pattern, order, Steps.Count(step => step.Pattern == pattern), kind, stmts));

    static HashSet<string> Set(Dictionary<string, HashSet<string>> map, string key) =>
        map.TryGetValue(key, out var set) ? set : map[key] = [];
}

public sealed class Contract
{
    readonly Model model;
    readonly Pattern pattern;

    internal Contract(Model model, Pattern pattern)
    {
        this.model = model;
        this.pattern = pattern;
    }

    public TypeRef Record(string name, params Field[] fields)
    {
        CheckPhase();
        return model.AddRecord(pattern.Name, name, fields);
    }

    public void Accepts(TypeRef record, string hint)
    {
        CheckPhase();
        model.Give(pattern, Ports.Input);
        Once(model.Input.Type, "Accepts");
        var declared = model.Records.FirstOrDefault(candidate => candidate.Type == record)
            ?? throw new InvalidOperationException($"Pattern '{pattern.Name}' accepts '{record}', but no pattern of the spec declares that record.");
        foreach (var field in declared.Fields)
        {
            model.Give(pattern, Ports.InputField(field.Name));
        }
        model.InputRecord = declared;
        model.Input.Type = record;
        model.Input.Hint = Names.Check(hint, pattern.Name);
    }

    public void Returns(TypeRef type)
    {
        CheckPhase();
        model.Give(pattern, Ports.Output);
        Once(model.OutputType, "Returns");
        model.OutputType = type;
        model.OutputRecord = model.Records.FirstOrDefault(candidate => candidate.Type == type);
        foreach (var field in model.OutputRecord?.Fields ?? [])
        {
            model.Give(pattern, Ports.OutputField(field.Name));
        }
    }

    public void Host(Func<HostView, string> render)
    {
        CheckPhase();
        model.Give(pattern, Ports.Host);
        model.Use(pattern, Ports.Input);
        model.Use(pattern, Ports.Output);
        Once(model.Host, "Host");
        model.Host = new(pattern.Name, render);
    }

    void Once(object? current, string member)
    {
        if (current is not null)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' calls {member} more than one time. Call it one time.");
        }
    }

    void CheckPhase()
    {
        if (!model.InContract)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' changes the contract in Apply. Do it in Contract.");
        }
    }
}

public sealed class Operation
{
    readonly Model model;
    readonly Pattern pattern;

    internal Operation(Model model, Pattern pattern)
    {
        this.model = model;
        this.pattern = pattern;
    }

    public Value Input
    {
        get
        {
            model.Use(pattern, Ports.Input);
            return model.Input.Type is null ? throw NotGiven(Ports.Input) : model.Input;
        }
    }

    public TypeRef InputType => Input.Type!;

    public TypeRef Output
    {
        get
        {
            model.Use(pattern, Ports.Output);
            return model.OutputType ?? throw NotGiven(Ports.Output);
        }
    }

    public FieldRef InputField(string name, TypeRef type)
    {
        CheckField(model.InputRecord, name, "input");
        model.Use(pattern, Ports.InputField(name));
        return new(model.Input, name, type, pattern.Name, ofOutput: false);
    }

    public FieldRef OutputField(Value value, string name, TypeRef type)
    {
        CheckField(model.OutputRecord, name, "output");
        model.Use(pattern, Ports.OutputField(name));
        if (value.Type is null || model.OutputType is null || value.Type.Key != model.OutputType.Key)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' reads the output field '{name}' of '{value.Hint}', but '{value.Hint}' is a {value.Type?.Text ?? "value with no type"}, not the output {model.OutputType?.Text}.");
        }
        return new(value, name, type, pattern.Name, ofOutput: true);
    }

    public Code NewOutput(params FieldValue[] fields)
    {
        var output = Output;
        foreach (var field in fields)
        {
            CheckField(model.OutputRecord, field.Name, "output");
            model.Use(pattern, Ports.OutputField(field.Name));
        }
        return new([new Construct(pattern.Name, output, fields)]);
    }

    public Value Need(TypeRef type, string hint)
    {
        ArgumentNullException.ThrowIfNull(type);
        model.Use(pattern, Ports.Host);
        var need = new Value(Names.Check(hint, pattern.Name), type, ValueKind.Need);
        model.Needs.Add(new(pattern.Name, need));
        return need;
    }

    public Value Local(TypeRef? type, string hint) => new(Names.Check(hint, pattern.Name), type, ValueKind.Local);

    public TypeRef Record(string name, params Field[] fields) => model.AddRecord(pattern.Name, name, fields);

    public void Before(IReadOnlyList<Stmt> stmts, int order = Order.Normal)
    {
        model.Use(pattern, Ports.Host);
        CheckStmts(stmts);
        model.AddStep(pattern.Name, order, StepKind.Before, stmts);
    }

    public void Around(Func<Code, IReadOnlyList<Stmt>> build, int order = Order.Normal) => AddAround(build, order, StepKind.Around);

    void AddAround(Func<Code, IReadOnlyList<Stmt>> build, int order, StepKind kind)
    {
        model.Use(pattern, Ports.Host);
        var stmts = build(Code.Next);
        CheckStmts(stmts);
        var count = stmts.SelectMany(stmt => stmt.Codes).Sum(code => code.CountNext());
        if (count != 1)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' must use 'next' one time in Around. It uses it {count} times.");
        }
        model.AddStep(pattern.Name, order, kind, stmts);
    }

    public void After(Func<Value, IReadOnlyList<Stmt>> build, int order = Order.Normal)
    {
        var output = Output;
        AddAround(next =>
        {
            var result = Local(output, "result");
            return [new Let(result, next), .. build(result), new Return(Code.Of($"{result}"))];
        }, order, StepKind.After);
    }

    public void Result(Code value)
    {
        model.Use(pattern, Ports.Host);
        model.Give(pattern, Ports.Result);
        if (model.Result is not null)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' gives the result more than one time. Call Result one time.");
        }
        model.Result = new(pattern.Name, value);
    }

    void CheckStmts(IReadOnlyList<Stmt>? stmts)
    {
        if (stmts is null || stmts.Any(stmt => stmt is null))
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' gives a null statement list or a null statement.");
        }
        foreach (var stmt in stmts)
        {
            switch (stmt)
            {
                case Let let when let.Local is null || let.Local.Kind != ValueKind.Local:
                    throw new InvalidOperationException($"Pattern '{pattern.Name}' declares '{let.Local?.Hint}' with Let, but it is not a local. Use operation.Local(...) for the value of a Let.");
                case If branch:
                    CheckStmts(branch.Then);
                    break;
            }
            if (stmt.Codes.Any(code => code is null || code.Leaves().Any(leaf => leaf is null)))
            {
                throw new InvalidOperationException($"Pattern '{pattern.Name}' gives a statement with a null code or a null value in a hole.");
            }
        }
    }

    void CheckField(RecordDecl? record, string name, string side)
    {
        if (record is not null && record.Fields.All(field => field.Name != name))
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' uses the {side} field '{name}', but '{record.Type}' has only {string.Join(", ", record.Fields.Select(field => field.Name))}.");
        }
    }

    InvalidOperationException NotGiven(string port) =>
        new($"Pattern '{pattern.Name}' uses port '{port}', but no pattern gave it in Contract.");
}

internal static class Names
{
    static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
        "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
        "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
        "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "virtual", "void", "volatile", "while", "var",
    ];

    public static bool IsKeyword(string text) => Keywords.Contains(text);

    public static string Check(string name, string pattern) =>
        !string.IsNullOrEmpty(name) && (char.IsLetter(name[0]) || name[0] == '_') && name.All(c => char.IsLetterOrDigit(c) || c == '_') && !Keywords.Contains(name)
            ? name
            : throw new InvalidOperationException($"Pattern '{pattern}' uses '{name}' as a name. A name has letters, digits and '_', and is not a C# keyword.");
}
