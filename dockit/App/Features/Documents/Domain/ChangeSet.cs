namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;

public sealed record ChangeSet(
    string? Title = null,
    Dictionary<string, List<string>>? Props = null,
    Dictionary<string, JsonObject>? Slots = null,
    Dictionary<string, JsonNode?>? Set = null) {
    public static ChangeSet FromJson(string json) {
        var root = JsonNode.Parse(json)!.AsObject();
        return new(
            root["title"]?.GetValue<string>(),
            PropsOf(root["props"]),
            root["slots"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value!.DeepClone().AsObject()),
            root["set"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value?.DeepClone()));
    }

    public static ChangeSet FromField(string field, string text) {
        var value = Value(text);
        return field switch {
            "title" => new(Title: text),
            _ when field.StartsWith("props.", StringComparison.Ordinal) =>
                new(Props: PropsOf(new JsonObject { [field["props.".Length..]] = value })),
            _ => new(Set: new() { [field] = value }),
        };
    }

    public static Dictionary<string, List<string>> PropsFromText(string? text) =>
        (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(pair => pair.Split('=', 2, StringSplitOptions.TrimEntries))
            .Where(pair => pair.Length == 2)
            .GroupBy(pair => pair[0])
            .ToDictionary(g => g.Key, g => g.Select(pair => pair[1]).ToList());

    static Dictionary<string, List<string>>? PropsOf(JsonNode? props) => props?.AsObject().ToDictionary(
        kv => kv.Key,
        kv => kv.Value is JsonArray list
            ? [.. list.Select(x => x!.ToString())]
            : new List<string> { kv.Value!.ToString() });

    static JsonNode Value(string text) {
        try {
            return JsonNode.Parse(text) ?? JsonValue.Create(text);
        } catch (System.Text.Json.JsonException) {
            return JsonValue.Create(text);
        }
    }
}
