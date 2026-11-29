using System.Text.Json.Nodes;
using BlockStore.Features.Documents.Domain;

namespace BlockStore.Features.Documents.BlockTypes;

/// <summary>
/// A block with rich text: <c>{ "text": [span, ...] }</c>. A span is <c>{ "text": "..", "marks": ["bold"] }</c>
/// or a mention <c>{ "mention": "TASK-2" }</c>. A mention keeps only the key. The live part holds the current title.
/// </summary>
public sealed class TextBlockType(string type) : IBlockType
{
    public static readonly string[] Builtin = ["paragraph", "heading_1", "heading_2", "bullet", "todo", "quote", "callout"];

    public string Type => type;

    public IReadOnlyList<string> Validate(JsonObject data)
    {
        if (data["text"] is not JsonArray spans)
        {
            return ["'text' must be an array of spans"];
        }

        return spans.Where(s => s is not JsonObject o || (o["text"] is null && o["mention"] is null))
            .Select(_ => "each span needs 'text' or 'mention'")
            .Distinct()
            .ToList();
    }

    public async ValueTask<JsonNode?> ResolveAsync(Block block, ResolveContext context, CancellationToken ct)
    {
        if (block.Data["text"] is not JsonArray spans || !spans.Any(s => s?["mention"] is not null))
        {
            return null;
        }

        var mentions = new JsonObject();
        foreach (var key in spans.Select(s => s?["mention"]?.GetValue<string>()).OfType<string>().Distinct())
        {
            var target = (await context.Documents.ListAsync(d => d.Key == key || d.Id == key, ct)).FirstOrDefault();
            mentions[key] = target is null
                ? new JsonObject { ["missing"] = true }
                : new JsonObject { ["id"] = target.Id, ["key"] = target.Key, ["title"] = target.Title };
        }

        return new JsonObject { ["mentions"] = mentions };
    }
}
