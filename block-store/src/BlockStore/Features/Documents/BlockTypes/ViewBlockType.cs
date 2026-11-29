using System.Text.Json;
using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Collections.Slices.QueryRows;
using BlockStore.Features.Documents.Domain;

namespace BlockStore.Features.Documents.BlockTypes;

/// <summary>
/// A live view of a collection inside a document. The block keeps the query, never the rows:
/// <code>{ "collection": "tasks", "filter": [{ "prop": "Spec", "op": "contains", "value": "$this" }], "sort": [...], "columns": [...] }</code>
/// <c>$this</c> is the id of the document that holds the block. Thus a template can make a self-referencing view.
/// </summary>
public sealed class ViewBlockType : IBlockType
{
    public string Type => "view";

    public IReadOnlyList<string> Validate(JsonObject data)
    {
        var problems = new List<string>();
        if (data["collection"]?.GetValue<string>() is not { Length: > 0 })
        {
            problems.Add("'collection' is required");
        }

        if (data["filter"] is { } f && f is not JsonArray)
        {
            problems.Add("'filter' must be an array");
        }

        return problems;
    }

    public async ValueTask<JsonNode?> ResolveAsync(Block block, ResolveContext context, CancellationToken ct)
    {
        var query = new QueryRowsCommand(
            block.Data["collection"]!.GetValue<string>(),
            block.Data["filter"]?.Deserialize<List<FilterSpec>>(Json.Options) ?? [],
            block.Data["sort"]?.Deserialize<List<SortSpec>>(Json.Options) ?? [],
            block.Data["columns"]?.Deserialize<List<string>>(Json.Options),
            context.Document.Id);
        var result = await context.Sender.SendAsync(query, ct);
        return result.IsSuccess
            ? JsonSerializer.SerializeToNode(result.Value, Json.Options)
            : new JsonObject { ["error"] = result.Error!.ToString() };
    }
}
