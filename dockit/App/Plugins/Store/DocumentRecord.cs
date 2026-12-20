using System.Text.Json.Nodes;

namespace DocKit.Plugins.Store;

// One document file. The envelope is typed; only the slot content is JSON, because its shape comes from a block.
//   { id, template, title, context, links: { propId: [ids] }, props: { propId: value }, slots: { slotId: {...} } }
public sealed class DocumentRecord
{
    public required string Id { get; init; }
    public required string Template { get; init; }
    public required string Title { get; set; }
    public string Context { get; set; } = "";
    public Dictionary<string, List<string>> Links { get; init; } = [];
    public Dictionary<string, PropValue> Props { get; init; } = [];
    public Dictionary<string, JsonObject> Slots { get; init; } = [];
}
