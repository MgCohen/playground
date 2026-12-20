using System.Text.Json.Nodes;

namespace DocKit.Features.Documents.Slices.SaveDocument;

// Reads the JSON that the agent writes ({ title?, props?, slots?, set? }) into one request, at the edge.
// A property value is a string, a number, or a list of titles (for a link).
public static class SaveDocumentInput
{
    public static SaveDocumentRequest Parse(string doc, string json)
    {
        var o = JsonNode.Parse(json)!.AsObject();
        return new SaveDocumentRequest(doc,
            o["slots"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value!.AsObject().DeepClone().AsObject()),
            o["set"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value?.DeepClone()),
            Props(o["props"]),
            o["title"]?.GetValue<string>());
    }

    public static Dictionary<string, List<string>>? Props(JsonNode? props) =>
        props?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value is JsonArray a ? a.Select(x => x!.ToString()).ToList() : [kv.Value!.ToString()]);
}
