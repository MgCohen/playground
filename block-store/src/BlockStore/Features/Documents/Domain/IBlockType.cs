using System.Text.Json.Nodes;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Domain;

/// <summary>
/// Extension point: a kind of block. Register one in DI to add a new block (code, embed, chart, kanban view).
/// The store keeps only <c>Data</c>. <see cref="ResolveAsync"/> computes the live part at each read,
/// so a document never keeps a copy of data that lives elsewhere.
/// </summary>
public interface IBlockType
{
    string Type { get; }

    /// <summary>Returns the problems of the data. An empty list means the data is valid.</summary>
    IReadOnlyList<string> Validate(JsonObject data);

    /// <summary>Returns the live part of the block (rows of a view, current titles of mentions), or null.</summary>
    ValueTask<JsonNode?> ResolveAsync(Block block, ResolveContext context, CancellationToken ct);
}

/// <summary>What a block type can use at read time.</summary>
public sealed record ResolveContext(Document Document, ISender Sender, IRepository<Document> Documents);

public sealed class BlockTypeRegistry(IEnumerable<IBlockType> types)
{
    private readonly Dictionary<string, IBlockType> byType = types.ToDictionary(t => t.Type);

    public IReadOnlyCollection<string> Names => byType.Keys;

    public IBlockType? Find(string type) => byType.GetValueOrDefault(type);

    public IReadOnlyList<string> Validate(string type, JsonObject data) =>
        Find(type) is { } t ? t.Validate(data) : [$"unknown block type '{type}'"];
}
