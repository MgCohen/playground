using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocKit.Host;

namespace DocKit.Plugins.Store;

// Paths inside slot data, for example "topics[1].text". A field address is "doc#slot.path".
public static partial class JsonPaths
{
    [GeneratedRegex(@"([^.\[\]]+)|\[(\d+)\]")]
    private static partial Regex Step();

    public static List<object> Parse(string path) =>
        Step().Matches(path).Select(m => m.Groups[2].Success ? (object)int.Parse(m.Groups[2].Value) : m.Groups[1].Value).ToList();

    // "topics[1].text" -> "topics.text": the key of a field guide.
    public static string GuideKey(string path) => string.Join('.', Parse(path).OfType<string>());

    public static JsonNode? Get(JsonNode? node, string path)
    {
        foreach (var step in Parse(path))
            node = step is int i ? (node is JsonArray a && i < a.Count ? a[i] : null) : node is JsonObject o ? o[(string)step] : null;
        return node;
    }

    public static void Set(JsonObject root, string path, JsonNode? value)
    {
        var steps = Parse(path);
        if (steps.Count == 0) throw new DocKitException("Empty path.");
        JsonNode node = root;
        for (int k = 0; k < steps.Count - 1; k++)
        {
            var next = steps[k + 1] is int ? (JsonNode)new JsonArray() : new JsonObject();
            node = steps[k] switch
            {
                string key => ((JsonObject)node)[key] ??= next,
                int i => ((JsonArray)node).Count > i ? ((JsonArray)node)[i] ??= next : Grow((JsonArray)node, i, next),
                _ => throw new InvalidOperationException(),
            };
        }
        switch (steps[^1])
        {
            case string key: ((JsonObject)node)[key] = value; break;
            case int i when node is JsonArray a && i < a.Count: a[i] = value; break;
            case int i when node is JsonArray a && i == a.Count: a.Add(value); break;
            default: throw new DocKitException($"No item at '{path}'.");
        }
    }

    static JsonNode Grow(JsonArray a, int i, JsonNode next)
    {
        if (i != a.Count) throw new DocKitException($"Index {i} is after the end of the list ({a.Count} items).");
        a.Add(next);
        return next;
    }

    public static (string Doc, string Path) Address(string address)
    {
        var hash = address.IndexOf('#');
        return hash < 0 ? (address, "") : (address[..hash], address[(hash + 1)..]);
    }
}
