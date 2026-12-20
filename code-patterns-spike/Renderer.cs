namespace CodePatterns;

public sealed record GeneratedFile(string Name, string Text);

public sealed record Template(IReadOnlyList<string> Slots, IReadOnlyList<string> SingleSlots, IReadOnlyList<string> RequiredSlots, Func<Spec, Draft, string> Render);

public static class Renderer
{
    static readonly Dictionary<string, Template> Templates = new()
    {
        ["Request"] = new(["types"], [], ["types"], (spec, draft) => Types(spec, draft, "Request")),
        ["Event"] = new(["types"], [], ["types"], (spec, draft) => Types(spec, draft, "Event")),
        ["Handler"] = new(["usings", "ctor", "method", "body", "return"], ["method", "return"], ["method"], Handler),
    };

    public static IReadOnlyList<GeneratedFile> Render(Spec spec, Draft draft)
    {
        foreach (var slot in draft.Lines.GroupBy(line => (line.Part, line.Slot)))
        {
            Check(slot.Key.Part, slot.Key.Slot, slot.Select(line => line.Pattern).ToList());
        }
        var parts = draft.Lines.Select(line => line.Part).Distinct().ToList();
        foreach (var part in parts)
        {
            CheckRequired(part, draft);
        }
        return [new GeneratedFile("Generated.csproj", Project), .. parts.Select(part => RenderPart(spec, draft, part))];
    }

    static GeneratedFile RenderPart(Spec spec, Draft draft, string part)
    {
        var text = Templates[part].Render(spec, draft);
        var lost = draft.Lines.FirstOrDefault(line => line.Part == part && !text.Contains(line.Text));
        if (lost is not null)
        {
            throw new InvalidOperationException($"The template of '{part}' does not print the line of pattern '{lost.Pattern}' in '{part}.{lost.Slot}'.");
        }
        return new GeneratedFile($"{spec.Feature}{part}.cs", text);
    }

    static void Check(string part, string slot, IReadOnlyList<string> patterns)
    {
        if (!Templates.TryGetValue(part, out var template))
        {
            throw new InvalidOperationException($"Pattern '{patterns[0]}' writes part '{part}', which has no template. Known parts: {string.Join(", ", Templates.Keys)}.");
        }
        if (!template.Slots.Contains(slot))
        {
            throw new InvalidOperationException($"Pattern '{patterns[0]}' writes unknown slot '{part}.{slot}'. Known slots: {string.Join(", ", template.Slots)}.");
        }
        if (template.SingleSlots.Contains(slot) && patterns.Count > 1)
        {
            throw new InvalidOperationException($"Only one pattern can write '{part}.{slot}'. These patterns write it: {string.Join(", ", patterns)}.");
        }
    }

    static void CheckRequired(string part, Draft draft)
    {
        foreach (var slot in Templates[part].RequiredSlots.Where(slot => !draft.Slot(part, slot).Any()))
        {
            var writers = draft.Lines.Where(line => line.Part == part).Select(line => line.Pattern).Distinct();
            throw new InvalidOperationException($"Part '{part}' needs a line in '{part}.{slot}', but no pattern writes it. Patterns that write '{part}': {string.Join(", ", writers)}.");
        }
    }

    static string Types(Spec spec, Draft draft, string part) => $$"""
        namespace {{spec.Namespace}};

        {{Join(draft.Slot(part, "types"), "\n\n")}}

        """;

    static string Handler(Spec spec, Draft draft)
    {
        var result = draft.Slot("Handler", "return").SingleOrDefault() ?? "throw new System.NotImplementedException();";
        var body = draft.Slot("Handler", "body").Append(result);
        var parameters = draft.Slot("Handler", "ctor").Distinct().ToList();
        var clash = parameters.GroupBy(parameter => parameter.Split(' ')[^1]).FirstOrDefault(group => group.Count() > 1);
        if (clash is not null)
        {
            throw new InvalidOperationException($"Two constructor parameters have the name '{clash.Key}': {string.Join(", ", clash)}.");
        }
        var constructor = parameters.Count == 0 ? "" : $"({Join(parameters, ", ")})";
        var usings = draft.Slot("Handler", "usings").Distinct().Order().ToList();
        var header = usings.Count == 0 ? "" : Join(usings, "\n") + "\n\n";
        return $$"""
            {{header}}namespace {{spec.Namespace}};

            public sealed class {{spec.Feature}}Handler{{constructor}}
            {
                {{draft.Slot("Handler", "method").Single()}}
                {
                    {{Join(body, "\n        ")}}
                }
            }

            """;
    }

    static string Join(IEnumerable<string> lines, string separator) => string.Join(separator, lines);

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
