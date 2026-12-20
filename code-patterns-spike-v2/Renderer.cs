using System.Text.RegularExpressions;

namespace OperationPatterns;

public sealed record GeneratedFile(string Name, string Text);

public sealed record Rendered(IReadOnlyList<GeneratedFile> Files, IReadOnlyList<string> Trace);

public static class Renderer
{
    public static Rendered Render(Model model)
    {
        var files = new List<GeneratedFile> { new("Generated.csproj", Project) };
        foreach (var group in model.Records.GroupBy(record => record.Pattern))
        {
            var suffix = group.Key == model.Host?.Pattern ? "Types" : "";
            files.Add(new($"{model.Spec.Feature}{group.Key}{suffix}.cs", RecordsFile(model.Spec, group.ToList())));
        }
        var trace = PortTrace(model).ToList();
        if (model.Host is not null)
        {
            var writer = new HostWriter(model);
            files.Add(new($"{model.Spec.Feature}{model.Host.Pattern}.cs", writer.File()));
            trace.AddRange(writer.Trace());
        }
        var clash = files.GroupBy(file => file.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1);
        if (clash is not null)
        {
            throw new InvalidOperationException($"Two generated files have the name '{clash.Key}'. Rename a pattern or a record.");
        }
        return new(files, trace);
    }

    static IEnumerable<string> PortTrace(Model model)
    {
        yield return "Ports:";
        var ports = model.Given.Values.SelectMany(ports => ports).Distinct().Order(StringComparer.Ordinal).ToList();
        var width = ports.Select(port => port.Length).DefaultIfEmpty(0).Max() + 1;
        foreach (var port in ports)
        {
            var giver = model.Given.First(entry => entry.Value.Contains(port)).Key;
            var users = model.Used.Where(entry => entry.Value.Contains(port)).Select(entry => entry.Key).Order(StringComparer.Ordinal);
            var readers = port == Ports.Result ? "the host returns it" : string.Join(", ", users);
            yield return $"  {port.PadRight(width)}{giver} -> {readers}";
        }
    }

    static string RecordsFile(Spec spec, IReadOnlyList<RecordDecl> records)
    {
        var usings = records.SelectMany(record => record.Fields).SelectMany(field => field.Type.Namespaces).Distinct().Order(StringComparer.Ordinal).ToList();
        var qualified = TypeRef.Clashes(records.SelectMany(record => record.Fields.Select(field => field.Type).Append(record.Type)), usings);
        var header = usings.Count == 0 ? "" : string.Join("\n", usings.Select(space => $"using {space};")) + "\n\n";
        var declarations = records.Select(record =>
            $"public sealed record {record.Type.Name}({string.Join(", ", record.Fields.Select(field => $"{field.Type.Render(qualified)} {field.Name}"))});");
        return $"{header}namespace {spec.Namespace};\n\n{string.Join("\n\n", declarations)}\n";
    }

    const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <ImplicitUsings>disable</ImplicitUsings>
            <Nullable>enable</Nullable>
          </PropertyGroup>
        </Project>

        """;
}

internal sealed partial class HostWriter
{
    readonly Model model;
    readonly List<Step> steps;
    readonly IReadOnlyList<Stmt> flow;
    readonly Dictionary<Value, string> names = [];
    readonly HashSet<string> taken = [];
    readonly List<Value> needs = [];
    readonly IReadOnlySet<string> qualified;

    public HostWriter(Model model)
    {
        this.model = model;
        steps = model.Steps.OrderBy(step => step.Order).ThenBy(step => step.Pattern, StringComparer.Ordinal).ThenBy(step => step.Index).ToList();
        flow = Fold();
        Name(model.Input);
        var groups = model.Needs
            .GroupBy(need => need.Value.Type!.Key + " " + need.Value.Hint)
            .Select(group => group.OrderBy(need => need.Pattern, StringComparer.Ordinal).ThenBy(need => need.Value.Hint, StringComparer.Ordinal).ToList())
            .OrderBy(group => group[0].Pattern, StringComparer.Ordinal).ThenBy(group => group[0].Value.Hint, StringComparer.Ordinal);
        foreach (var group in groups)
        {
            var name = Name(group[0].Value);
            foreach (var shared in group.Skip(1))
            {
                names[shared.Value] = name;
            }
            needs.Add(group[0].Value);
        }
        NameLocals(flow);
        var usings = UsedTypes().SelectMany(type => type.Namespaces).Distinct().ToList();
        qualified = TypeRef.Clashes(UsedTypes().Concat(model.Records.Select(record => record.Type)), usings);
        CheckFields();
        CheckTextNames();
    }

    public string File()
    {
        var usings = UsedTypes().SelectMany(type => type.Namespaces).Distinct().Order(StringComparer.Ordinal).ToList();
        var body = new List<string>();
        foreach (var stmt in flow)
        {
            Write(stmt, "", body, trace: false);
        }
        var view = new HostView(
            model.Spec.Namespace,
            model.Spec.Feature,
            usings,
            Type(model.Input.Type!),
            names[model.Input],
            Type(model.OutputType!),
            needs.Select(need => $"{Type(need.Type!)} {names[need]}").ToList(),
            body);
        string? text;
        try
        {
            text = model.Host!.Render(view);
        }
        catch (Exception error)
        {
            throw new InvalidOperationException($"Pattern '{model.Host!.Pattern}' failed in its host render: {error.GetType().Name}: {error.Message}");
        }
        if (text is null)
        {
            throw new InvalidOperationException($"Pattern '{model.Host.Pattern}' returns no text from its host render.");
        }
        return text.EndsWith('\n') ? text : text + "\n";
    }

    IEnumerable<TypeRef> UsedTypes() =>
        new[] { model.Input.Type!, model.OutputType! }
            .Concat(needs.Select(need => need.Type!))
            .Concat(flow.SelectMany(stmt => stmt.Codes).SelectMany(code => code.Leaves()).OfType<TypeRef>());

    string Type(TypeRef type) => type.Render(qualified);

    public IEnumerable<string> Trace()
    {
        yield return "Needs:";
        foreach (var need in needs)
        {
            var users = model.Needs.Where(candidate => names[candidate.Value] == names[need]).Select(candidate => candidate.Pattern).Distinct().Order(StringComparer.Ordinal);
            yield return $"  {Type(need.Type!)} {names[need]} ({string.Join(", ", users)})";
        }
        yield return "Steps, outer to inner:";
        foreach (var step in steps)
        {
            var lines = new List<string>();
            foreach (var stmt in step.Stmts)
            {
                Write(stmt, "", lines, trace: true);
            }
            var kind = step.Kind.ToString().ToLowerInvariant();
            yield return $"  {step.Pattern,-9} {kind,-7}{OrderName(step.Order),-7}{string.Join(" ", lines.Select(line => line.Trim()))}";
        }
        yield return model.Result is null
            ? "  (none)    result        throws NotImplementedException"
            : $"  {model.Result.Pattern,-9} result        {Text(model.Result.Value, trace: true)}";
    }

    IReadOnlyList<Stmt> Fold()
    {
        IReadOnlyList<Stmt> inner = model.Result is { } result
            ? [new Return(result.Value)]
            : [new Do(Code.Of($"throw new {TypeRef.Of<NotImplementedException>()}()"))];
        for (var index = steps.Count - 1; index >= 0; index--)
        {
            var step = steps[index];
            if (step.Kind == StepKind.Before)
            {
                inner = [.. step.Stmts, .. inner];
            }
            else if (inner is [Return only])
            {
                inner = step.Stmts.Select(stmt => stmt.Replace(only.Value)).ToList();
            }
            else
            {
                var function = new Value("inner", model.OutputType, ValueKind.Local);
                var call = Code.Of($"{function}()");
                inner = [new LocalFunction(function, inner), .. step.Stmts.Select(stmt => stmt.Replace(call))];
            }
        }
        return inner;
    }

    string Name(Value value)
    {
        var name = value.Hint;
        for (var number = 2; taken.Contains(name); number++)
        {
            name = value.Hint + number;
        }
        taken.Add(name);
        names[value] = name;
        return name;
    }

    void NameLocals(IEnumerable<Stmt> stmts)
    {
        foreach (var stmt in stmts)
        {
            switch (stmt)
            {
                case Let let:
                    NameIn(let.Value);
                    NameLocal(let.Local);
                    break;
                case LocalFunction function:
                    NameLocal(function.Name);
                    NameLocals(function.Body);
                    break;
                case If branch:
                    NameIn(branch.Condition);
                    NameLocals(branch.Then);
                    break;
                default:
                    foreach (var code in stmt.Codes)
                    {
                        NameIn(code);
                    }
                    break;
            }
        }
    }

    void NameIn(Code code)
    {
        foreach (var value in code.Leaves().OfType<Value>())
        {
            NameLocal(value);
        }
    }

    void NameLocal(Value value)
    {
        if (names.ContainsKey(value))
        {
            return;
        }
        if (value.Kind != ValueKind.Local)
        {
            throw new InvalidOperationException($"The value '{value.Hint}' is not a need or the input of this operation.");
        }
        Name(value);
    }

    void CheckFields()
    {
        foreach (var construct in AllCodes().SelectMany(code => code.Leaves()).OfType<Construct>())
        {
            var output = model.OutputRecord
                ?? throw new InvalidOperationException($"Pattern '{construct.Pattern}' builds the output, but '{construct.Type}' is not a record of the spec.");
            var given = construct.Fields.Select(field => field.Name).ToList();
            var expected = output.Fields.Select(field => field.Name).ToList();
            var duplicate = given.GroupBy(name => name).FirstOrDefault(group => group.Count() > 1);
            if (duplicate is not null)
            {
                throw new InvalidOperationException($"Pattern '{construct.Pattern}' gives the output field '{duplicate.Key}' more than one time.");
            }
            var missing = expected.Except(given).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException($"Pattern '{construct.Pattern}' builds '{output.Type}' with {string.Join(", ", given)}, but the record also needs {string.Join(", ", missing)}. Add a FieldValue for each of them to NewOutput, and list its 'output.<Field>' port in Needs.");
            }
        }
        foreach (var read in AllCodes().SelectMany(code => code.Leaves()).OfType<FieldRef>())
        {
            var record = read.OfOutput ? model.OutputRecord! : model.InputRecord!;
            var field = record.Fields.FirstOrDefault(candidate => candidate.Name == read.Name)
                ?? throw new InvalidOperationException($"Pattern '{read.Pattern}' reads '{read.Name}' of a value, but '{record.Type}' has no such field.");
            if (field.Type.Key != read.Type.Key)
            {
                throw new InvalidOperationException($"Pattern '{read.Pattern}' reads '{read.Name}' as {read.Type}, but '{record.Type}' declares it as {field.Type}.");
            }
        }
    }

    void CheckTextNames()
    {
        var known = names.GroupBy(entry => entry.Value).ToDictionary(group => group.Key, group => Source(group.First().Key));
        foreach (var owned in steps.Select(step => new OwnedCodes(step.Pattern, step.Stmts.SelectMany(stmt => stmt.Codes)))
            .Concat(model.Result is null ? [] : [new OwnedCodes(model.Result.Pattern, [model.Result.Value])]))
        {
            foreach (var text in owned.Codes.SelectMany(code => code.Leaves()).OfType<string>())
            {
                var name = Identifier().Matches(text).Select(match => match.Value).FirstOrDefault(known.ContainsKey);
                if (name is not null)
                {
                    throw new InvalidOperationException($"Pattern '{owned.Pattern}' writes the name '{name}' as text. Put {known[name]} in a hole of Code.Of instead.");
                }
            }
        }
    }

    static string Source(Value value) => value.Kind switch
    {
        ValueKind.Input => "operation.Input",
        ValueKind.Need => $"the value of operation.Need(..., '{value.Hint}')",
        _ => $"the value of operation.Local(..., '{value.Hint}')",
    };

    IEnumerable<Code> AllCodes() =>
        steps.SelectMany(step => step.Stmts).SelectMany(stmt => stmt.Codes).Concat(model.Result is null ? [] : [model.Result.Value]);

    void Write(Stmt stmt, string indent, List<string> lines, bool trace)
    {
        switch (stmt)
        {
            case Do action:
                lines.Add($"{indent}{Text(action.Code, trace)};");
                break;
            case Let let:
                lines.Add($"{indent}var {names[let.Local]} = {Text(let.Value, trace)};");
                break;
            case Return result:
                lines.Add($"{indent}return {Text(result.Value, trace)};");
                break;
            case If branch:
                lines.Add($"{indent}if ({Text(branch.Condition, trace)})");
                lines.Add($"{indent}{{");
                foreach (var inner in branch.Then)
                {
                    Write(inner, indent + "    ", lines, trace);
                }
                lines.Add($"{indent}}}");
                break;
            case LocalFunction function:
                lines.Add($"{indent}{Type(model.OutputType!)} {names[function.Name]}()");
                lines.Add($"{indent}{{");
                foreach (var inner in function.Body)
                {
                    Write(inner, indent + "    ", lines, trace);
                }
                lines.Add($"{indent}}}");
                lines.Add("");
                break;
        }
    }

    string Text(Code code, bool trace) => string.Concat(code.Parts.Select(part => part switch
    {
        string text => text,
        Value value => names[value],
        FieldRef field => $"{names[field.Owner]}.{field.Name}",
        TypeRef type => Type(type),
        Code inner => Text(inner, trace),
        Lit literal => literal.Render(),
        Construct construct => $"new {Type(construct.Type)}({string.Join(", ", model.OutputRecord!.Fields.Select(field => $"{field.Name}: {Text(construct.Fields.First(given => given.Name == field.Name).Value, trace)}"))})",
        NextMarker when trace => "<next>",
        NextMarker => throw new InvalidOperationException("A pattern uses 'next' outside of its Around step. Use 'next' only in the statements that the Around function returns."),
        _ => throw new InvalidOperationException($"The renderer cannot write '{part}'."),
    }));

    static string OrderName(int order) => order switch
    {
        Order.First => "First",
        Order.Normal => "Normal",
        Order.Last => "Last",
        _ => order.ToString(),
    };

    [GeneratedRegex(@"(?<![.\w@])[A-Za-z_]\w*")]
    private static partial Regex Identifier();

    sealed record OwnedCodes(string Pattern, IEnumerable<Code> Codes);
}
