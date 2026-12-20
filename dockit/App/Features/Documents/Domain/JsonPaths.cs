namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

public static partial class JsonPaths {
    public static List<object> Parse(string path) =>
        [.. Step().Matches(path).Select(m => m.Groups[2].Success
            ? (object)int.Parse(m.Groups[2].Value)
            : m.Groups[1].Value)];

    public static void Set(JsonObject root, string path, JsonNode? value) {
        var steps = Parse(path);
        if (steps.Count == 0) {
            throw new DocKitException("Empty path.");
        }
        JsonNode node = root;
        for (var k = 0; k < steps.Count - 1; k++) {
            node = Child(node, steps[k], steps[k + 1] is int ? new JsonArray() : new JsonObject());
        }
        switch (steps[^1]) {
            case string key:
                ((JsonObject)node)[key] = value;
                break;
            case int i when node is JsonArray list && i < list.Count:
                list[i] = value;
                break;
            case int i when node is JsonArray list && i == list.Count:
                list.Add(value);
                break;
            default:
                throw new DocKitException($"No item at '{path}'.");
        }
    }

    [GeneratedRegex(@"([^.\[\]]+)|\[(\d+)\]")]
    private static partial Regex Step();

    static JsonNode Child(JsonNode node, object step, JsonNode empty) => step switch {
        string key => ((JsonObject)node)[key] ??= empty,
        int i when node is JsonArray list && i < list.Count => list[i] ??= empty,
        int i when node is JsonArray list && i == list.Count => Added(list, empty),
        int i when node is JsonArray list => throw new DocKitException(
            $"Index {i} is after the end of the list ({list.Count} items)."),
        _ => throw new DocKitException($"No list at step {step}."),
    };

    static JsonNode Added(JsonArray list, JsonNode item) {
        list.Add(item);
        return item;
    }
}
