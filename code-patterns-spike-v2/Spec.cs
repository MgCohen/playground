using System.Text.Json;

namespace OperationPatterns;

public sealed record Spec(string Feature, string Namespace, string? Reply, IReadOnlyList<string> Patterns)
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    public static Spec Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Spec file '{path}' does not exist.");
        }
        Spec? read;
        try
        {
            read = JsonSerializer.Deserialize<Spec>(File.ReadAllText(path), Json);
        }
        catch (JsonException error)
        {
            throw new InvalidOperationException($"'{path}' is not a valid spec: {error.Message}");
        }
        var spec = read ?? throw new InvalidOperationException($"'{path}' has no spec.");
        if (!IsName(spec.Feature, allowDots: false))
        {
            throw new InvalidOperationException($"Feature '{spec.Feature}' is not a C# name.");
        }
        if (!IsName(spec.Namespace, allowDots: true))
        {
            throw new InvalidOperationException($"Namespace '{spec.Namespace}' is not a C# namespace.");
        }
        if (spec.Patterns is null || spec.Patterns.Count == 0 || spec.Patterns.Any(string.IsNullOrEmpty))
        {
            throw new InvalidOperationException("The spec needs a 'patterns' list with one or more pattern names.");
        }
        return spec;
    }

    static bool IsName(string? text, bool allowDots) =>
        !string.IsNullOrEmpty(text)
        && (allowDots ? text.Split('.') : [text]).All(part =>
            part.Length > 0 && (char.IsLetter(part[0]) || part[0] == '_') && part.All(c => char.IsLetterOrDigit(c) || c == '_') && !Names.IsKeyword(part));
}
