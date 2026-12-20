namespace DocKit.Plugins.Cli.Infrastructure;

using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Plugins.Cli.Domain;

public static class TextInput {
    public static string Read(string? value) => value switch {
        null => Console.In.ReadToEnd(),
        _ when File.Exists(value) => File.ReadAllText(value),
        _ => value,
    };

    public static JsonObject ReadObject(string? value) {
        try {
            return JsonNode.Parse(Read(value)) as JsonObject
                ?? throw new DocKitException("The changes must be a JSON object.");
        } catch (JsonException e) {
            throw new DocKitException($"The changes are not valid JSON: {e.Message}");
        }
    }
}
