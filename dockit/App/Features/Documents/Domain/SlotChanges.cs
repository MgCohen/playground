using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Domain;

// The new data of each changed slot, from full slots ("idea": {...}) and from patches ("idea.topics[1].text": "...").
public static class SlotChanges
{
    public static Dictionary<string, JsonNode?> From(JsonObject doc, JsonObject? slots, JsonObject? set, Dictionary<string, List<string>> errors)
    {
        var changes = (slots ?? []).ToDictionary(kv => kv.Key, kv => kv.Value?.DeepClone());
        foreach (var (address, value) in set ?? [])
        {
            var split = address.IndexOfAny(['.', '[']);
            if (split < 0) { changes[address] = value?.DeepClone(); continue; }
            var slot = address[..split];
            var data = changes.GetValueOrDefault(slot) as JsonObject ?? Doc.Slots(doc)[slot]?.DeepClone() as JsonObject ?? [];
            try { JsonPaths.Set(data, address[split..].TrimStart('.'), value?.DeepClone()); changes[slot] = data; }
            catch (DocKitException e) { errors[address] = [e.Message]; }
        }
        return changes;
    }
}
