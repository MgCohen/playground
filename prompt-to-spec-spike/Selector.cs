using System.Diagnostics;
using System.Text.Json;

namespace PromptToSpec;

public sealed record Selection(string Name, IReadOnlyList<string> Patterns, string Reply, IReadOnlyList<string> Unmatched);

public static class Selector
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static Selection Select(string feature, string catalog)
    {
        var answer = Ask(Prompt(feature, catalog));
        var json = answer[answer.IndexOf('{')..(answer.LastIndexOf('}') + 1)];
        return JsonSerializer.Deserialize<Selection>(json, Json)!;
    }

    static string Prompt(string feature, string catalog) => $$"""
        You select code patterns for a feature. Each pattern says what it needs and what it gives.

        Patterns:
        {{catalog}}

        Feature:
        {{feature}}

        Select only patterns from the list, in an order where each pattern comes after what it needs.
        Select a pattern only if the feature asks for what it gives. Do not invent patterns.
        "name" is a short name for the feature, for example "Ping".
        "reply" is the short text that the feature returns, for example "Pong".
        "unmatched" lists each part of the feature that no pattern gives.
        Answer with JSON only: {"name": "...", "patterns": [...], "reply": "...", "unmatched": [...]}
        """;

    static string Ask(string prompt)
    {
        var start = new ProcessStartInfo("claude", ["-p", "--output-format", "json"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
        };
        using var process = Process.Start(start)!;
        process.StandardInput.Write(prompt);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return JsonDocument.Parse(output).RootElement.GetProperty("result").GetString()!;
    }
}
