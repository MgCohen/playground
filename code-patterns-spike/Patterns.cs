namespace CodePatterns;

public sealed class RequestPattern : IPattern
{
    public string Name => "Request";

    public IReadOnlyList<string> Requires => [];

    public void Apply(Spec spec, Slots slots)
    {
        slots.Add("Request", "types", $"public sealed record {spec.Feature}Request(string Text);");
        slots.Add("Request", "types", $"public sealed record {spec.Feature}Response(string Text);");
    }
}

public sealed class HandlerPattern : IPattern
{
    public string Name => "Handler";

    public IReadOnlyList<string> Requires => ["Request"];

    public void Apply(Spec spec, Slots slots) =>
        slots.Add("Handler", "method", $"public {spec.Feature}Response Handle({spec.Feature}Request request)");
}

public sealed class LogPattern : IPattern
{
    public string Name => "Log";

    public IReadOnlyList<string> Requires => ["Handler"];

    public void Apply(Spec spec, Slots slots)
    {
        slots.Add("Handler", "usings", "using System.IO;");
        slots.Add("Handler", "ctor", "TextWriter log");
        slots.Add("Handler", "body", $"log.WriteLine(request);");
    }
}

public sealed class ReplyPattern : IPattern
{
    public string Name => "Reply";

    public IReadOnlyList<string> Requires => ["Request", "Handler"];

    public void Apply(Spec spec, Slots slots)
    {
        if (string.IsNullOrEmpty(spec.Reply) || spec.Reply.IndexOfAny(['"', '{', '}', '\\']) >= 0)
        {
            throw new InvalidOperationException("Pattern 'Reply' needs a 'reply' text with no quotes, braces or backslashes.");
        }
        slots.Add("Handler", "return", $"return new {spec.Feature}Response($\"{spec.Reply}: {{request.Text}}\");");
    }
}

public sealed class EventPattern : IPattern
{
    public string Name => "Event";

    public IReadOnlyList<string> Requires => ["Request", "Handler"];

    public void Apply(Spec spec, Slots slots)
    {
        slots.Add("Event", "types", $"public sealed record {spec.Feature}Happened(string Text);");
        slots.Add("Handler", "usings", "using System;");
        slots.Add("Handler", "ctor", $"Action<{spec.Feature}Happened> publish");
        slots.Add("Handler", "body", $"publish(new {spec.Feature}Happened(request.Text));");
    }
}

public sealed class ValidatePattern : IPattern
{
    public string Name => "Validate";

    public IReadOnlyList<string> Requires => ["Request", "Handler"];

    public void Apply(Spec spec, Slots slots)
    {
        slots.Add("Handler", "usings", "using System;");
        slots.Add("Handler", "body", $"if (request.Text.Length == 0) throw new ArgumentException(\"{spec.Feature} needs a text.\");", Order.First);
    }
}

public static class Catalog
{
    public static IReadOnlyDictionary<string, IPattern> All { get; } =
        new IPattern[] { new RequestPattern(), new HandlerPattern(), new LogPattern(), new ReplyPattern(), new EventPattern(), new ValidatePattern() }
            .ToDictionary(pattern => pattern.Name);
}
