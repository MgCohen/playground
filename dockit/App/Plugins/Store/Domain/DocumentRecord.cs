namespace DocKit.Plugins.Store.Domain;

using System.Text.Json.Nodes;

public sealed class DocumentRecord {
    public required string Id { get; init; }

    public required string Template { get; init; }

    public required string Title { get; set; }

    public string Context { get; set; } = "";

    public Dictionary<string, List<string>> Links { get; init; } = [];

    public Dictionary<string, PropValue> Props { get; init; } = [];

    public Dictionary<string, JsonObject> Slots { get; init; } = [];
}
