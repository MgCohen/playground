using System.Text.Json;

namespace PromptToSpec;

public sealed record Intent(string Name, string Gives, string Returns, string Direction)
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public string Describe() => $"""
        - name: {Name}
        - the user gives: {Gives}
        - it returns: {Returns}
        - direction: {Direction}
        """;

    public static Intent Load(string path) =>
        JsonSerializer.Deserialize<Intent>(File.ReadAllText(path), Json)!;
}
