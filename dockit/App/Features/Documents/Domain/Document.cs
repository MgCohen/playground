namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Umpire.Vsa.Domain;

public sealed partial class Document : Entity<string> {
    [JsonConstructor]
    public Document(
        string id,
        string template,
        string title,
        string? context = null,
        Dictionary<string, List<string>>? links = null,
        Dictionary<string, PropValue>? props = null,
        Dictionary<string, JsonObject>? slots = null) {
        Id = id;
        Template = template;
        Title = title;
        Context = context ?? "";
        Links = links ?? [];
        Props = props ?? [];
        Slots = slots ?? [];
    }

    public string Template { get; }

    public string Title { get; private set; }

    public string Context { get; }

    public Dictionary<string, List<string>> Links { get; }

    public Dictionary<string, PropValue> Props { get; }

    public Dictionary<string, JsonObject> Slots { get; }

    public static string NewId(string title, Func<string, bool> taken) {
        var slug = NotSlug().Replace(title.ToLowerInvariant(), "-").Trim('-');
        var id = slug;
        for (var n = 2; taken(id); n++) {
            id = $"{slug}-{n}";
        }
        return id;
    }

    public void Rename(string title) => Title = title;

    public JsonObject Draft(string slot) => Slots.GetValueOrDefault(slot)?.DeepClone().AsObject() ?? [];

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlug();
}
