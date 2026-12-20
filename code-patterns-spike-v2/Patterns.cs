namespace OperationPatterns;

public sealed class RequestPattern : Pattern
{
    public override string Name => "Request";

    public override string Summary => "A request record with a Text field as the input, and a response record as the output.";

    public override IReadOnlyList<string> Gives => [Ports.Input, Ports.InputField("Text"), Ports.Output, Ports.OutputField("Text")];

    public override void Contract(Spec spec, Contract contract)
    {
        var request = contract.Record($"{spec.Feature}Request", new Field("Text", TypeRef.String));
        var response = contract.Record($"{spec.Feature}Response", new Field("Text", TypeRef.String));
        contract.Accepts(request, "request");
        contract.Returns(response);
    }
}

public sealed class HandlerPattern : Pattern
{
    public override string Name => "Handler";

    public override string Summary => "Hosts the operation as a class. Each need is a constructor parameter.";

    public override IReadOnlyList<string> Needs => [Ports.Input, Ports.Output];

    public override IReadOnlyList<string> Gives => [Ports.Host];

    public override void Contract(Spec spec, Contract contract) =>
        contract.Host(view => $$"""
            {{view.UsingBlock}}namespace {{view.Namespace}};

            public sealed class {{view.Feature}}Handler{{(view.Needs.Count == 0 ? "" : $"({string.Join(", ", view.Needs)})")}}
            {
                public {{view.Output}} Handle({{view.Input}})
                {
                    {{view.BodyAt("        ")}}
                }
            }

            """);
}

public sealed class FunctionPattern : Pattern
{
    public override string Name => "Function";

    public override string Summary => "Hosts the operation as one static method. Each need is a method parameter.";

    public override IReadOnlyList<string> Needs => [Ports.Input, Ports.Output];

    public override IReadOnlyList<string> Gives => [Ports.Host];

    public override void Contract(Spec spec, Contract contract) =>
        contract.Host(view => $$"""
            {{view.UsingBlock}}namespace {{view.Namespace}};

            public static class {{view.Feature}}Function
            {
                public static {{view.Output}} Handle({{string.Join(", ", view.Needs.Prepend(view.Input))}})
                {
                    {{view.BodyAt("        ")}}
                }
            }

            """);
}

public sealed class LogPattern : Pattern
{
    public override string Name => "Log";

    public override string Summary => "Writes the input of each call to a TextWriter.";

    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.Input];

    public override void Apply(Spec spec, Operation operation)
    {
        var log = operation.Need(TypeRef.Of<TextWriter>(), "log");
        operation.Before([new Do(Code.Of($"{log}.WriteLine({operation.Input})"))]);
    }
}

public sealed class ReplyPattern : Pattern
{
    public override string Name => "Reply";

    public override string Summary => "Returns the output with the reply text of the spec and the input text.";

    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.InputField("Text"), Ports.Output, Ports.OutputField("Text")];

    public override IReadOnlyList<string> Gives => [Ports.Result];

    public override void Apply(Spec spec, Operation operation)
    {
        if (string.IsNullOrEmpty(spec.Reply))
        {
            throw new InvalidOperationException("Pattern 'Reply' needs a 'reply' text in the spec.");
        }
        var text = operation.InputField("Text", TypeRef.String);
        operation.Result(operation.NewOutput(new FieldValue("Text", Code.Of($"{Lit.Of(spec.Reply + ": ")} + {text}"))));
    }
}

public sealed class EventPattern : Pattern
{
    public override string Name => "Event";

    public override string Summary => "Declares an event record and publishes one event with the input text for each call.";

    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.InputField("Text")];

    public override void Apply(Spec spec, Operation operation)
    {
        var happened = operation.Record($"{spec.Feature}Happened", new Field("Text", TypeRef.String));
        var publish = operation.Need(TypeRef.Of(typeof(Action<>), happened), "publish");
        var text = operation.InputField("Text", TypeRef.String);
        operation.Before([new Do(Code.Of($"{publish}(new {happened}({text}))"))]);
    }
}

public sealed class ValidatePattern : Pattern
{
    public override string Name => "Validate";

    public override string Summary => "Rejects an empty input text before all other steps.";

    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.InputField("Text")];

    public override void Apply(Spec spec, Operation operation)
    {
        var text = operation.InputField("Text", TypeRef.String);
        var error = TypeRef.Of<ArgumentException>();
        operation.Before(
            [new If(Code.Of($"{text}.Length == 0"), [new Do(Code.Of($"throw new {error}({Lit.Of($"{spec.Feature} needs a text.")})"))])],
            Order.First);
    }
}

public sealed class CachePattern : Pattern
{
    public override string Name => "Cache";

    public override string Summary => "Keeps the output of each input. The same input again returns the kept output and skips the inner steps.";

    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.Input, Ports.Output];

    public override void Apply(Spec spec, Operation operation)
    {
        var input = operation.Input;
        var output = operation.Output;
        var cache = operation.Need(TypeRef.Of(typeof(Dictionary<,>), operation.InputType, output), "cache");
        operation.Around(next =>
        {
            var hit = operation.Local(output, "hit");
            var result = operation.Local(output, "result");
            return
            [
                new If(Code.Of($"{cache}.TryGetValue({input}, out var {hit})"), [new Return(Code.Of($"{hit}"))]),
                new Let(result, next),
                new Do(Code.Of($"{cache}[{input}] = {result}")),
                new Return(Code.Of($"{result}")),
            ];
        }, Order.Last);
    }
}

public static class Catalog
{
    public static IReadOnlyDictionary<string, Pattern> All => Build(
        new RequestPattern(), new HandlerPattern(), new FunctionPattern(), new LogPattern(),
        new ReplyPattern(), new EventPattern(), new ValidatePattern(), new CachePattern());

    static Dictionary<string, Pattern> Build(params Pattern[] patterns)
    {
        foreach (var pattern in patterns)
        {
            Names.Check(pattern.Name ?? "", pattern.GetType().Name);
        }
        var twice = patterns.GroupBy(pattern => pattern.Name).FirstOrDefault(group => group.Count() > 1);
        if (twice is not null)
        {
            throw new InvalidOperationException($"Two catalog patterns have the name '{twice.Key}': {string.Join(", ", twice.Select(pattern => pattern.GetType().Name))}. Give each pattern its own name.");
        }
        return patterns.ToDictionary(pattern => pattern.Name);
    }
}
