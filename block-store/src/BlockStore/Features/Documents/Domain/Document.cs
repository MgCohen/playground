using System.Text.Json.Nodes;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Domain;

/// <summary>
/// A page. A row of a collection is also a document: it has a <see cref="CollectionId"/> and typed properties.
/// The document holds only the ids of its top blocks. The blocks are separate entities.
/// </summary>
public sealed record Document(
    string Id,
    string Key,
    string Title,
    string? CollectionId,
    IReadOnlyDictionary<string, JsonNode?> Properties,
    IReadOnlyList<string> Content,
    long Version) : IEntity
{
    public static Document New(string key, string title, string? collectionId, IReadOnlyDictionary<string, JsonNode?>? properties) =>
        new(Ids.New("doc"), key, title, collectionId, properties ?? new Dictionary<string, JsonNode?>(), [], 0);
}

/// <summary>
/// One block. <see cref="Type"/> selects the <see cref="IBlockType"/>. <see cref="Data"/> is free JSON that the block type validates.
/// <see cref="Content"/> holds the ids of the child blocks, in order.
/// </summary>
public sealed record Block(
    string Id,
    string DocumentId,
    string? ParentId,
    string Type,
    JsonObject Data,
    IReadOnlyList<string> Content,
    long Version) : IEntity;

/// <summary>The input shape of a new block, with its children. Templates and the API use it.</summary>
public sealed record BlockInput(string Type, JsonObject Data, IReadOnlyList<BlockInput>? Content = null);

/// <summary>A short reference to a document, the result of each write.</summary>
public sealed record DocumentRef(string Id, string Key, string Title, long Version)
{
    public static DocumentRef Of(Document d) => new(d.Id, d.Key, d.Title, d.Version);
}
