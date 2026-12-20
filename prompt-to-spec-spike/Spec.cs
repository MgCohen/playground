using System.Text.Json;

namespace PromptToSpec;

public sealed record Spec(string Feature, string Namespace, string Reply, IReadOnlyList<string> Patterns)
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public void Save(string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json) + "\n");
}
