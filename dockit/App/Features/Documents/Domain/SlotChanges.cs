using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Domain;

// The new content of each changed slot, from full slots ("idea": {...}) and from patches ("idea.topics[1].text": "...").
public static class SlotChanges
{
    public static Dictionary<string, JsonObject> From(DocumentRecord doc, Dictionary<string, JsonObject>? slots,
        Dictionary<string, JsonNode?>? set, Dictionary<string, List<string>> errors)
    {
        var changes = (slots ?? []).ToDictionary(kv => kv.Key, kv => kv.Value.DeepClone().AsObject());
        foreach (var (address, value) in set ?? [])
        {
            var split = address.IndexOfAny(['.', '[']);
            if (split < 0) { errors[address] = ["A patch needs a field path, for example idea.title."]; continue; }
            var slot = address[..split];
            var content = changes.GetValueOrDefault(slot) ?? doc.Slots.GetValueOrDefault(slot)?.DeepClone().AsObject() ?? [];
            try { JsonPaths.Set(content, address[split..].TrimStart('.'), value?.DeepClone()); changes[slot] = content; }
            catch (DocKitException e) { errors[address] = [e.Message]; }
        }
        return changes;
    }
}
