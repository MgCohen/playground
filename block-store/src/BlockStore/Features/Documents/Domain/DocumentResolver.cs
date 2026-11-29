using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Domain;

/// <summary>The read shape of a document: the stored data plus the live part of each block.</summary>
public sealed record DocumentView(
    string Id,
    string Key,
    string Title,
    string? Collection,
    IReadOnlyDictionary<string, JsonNode?> Properties,
    IReadOnlyList<BlockView> Content,
    long Version);

/// <summary><c>Data</c> is what the store keeps. <c>Live</c> is what the block type computed at this read.</summary>
public sealed record BlockView(string Id, string Type, JsonObject Data, JsonNode? Live, IReadOnlyList<BlockView> Content);

/// <summary>Service: makes the read shape. Each read resolves views, mentions and relations again.</summary>
public sealed class DocumentResolver(
    IRepository<Document> documents,
    IRepository<Block> blocks,
    IRepository<Collection> collections,
    BlockTypeRegistry types,
    PropertyTypeRegistry propertyTypes,
    ISender sender)
{
    public async Task<Document?> FindAsync(string keyOrId, CancellationToken ct)
    {
        return await documents.GetAsync(keyOrId, ct)
            ?? (await documents.ListAsync(d => string.Equals(d.Key, keyOrId, StringComparison.OrdinalIgnoreCase), ct)).FirstOrDefault();
    }

    public async Task<DocumentView> ResolveAsync(Document document, CancellationToken ct)
    {
        var all = (await blocks.ListAsync(b => b.DocumentId == document.Id, ct)).ToDictionary(b => b.Id);
        var context = new ResolveContext(document, sender, documents);
        var content = new List<BlockView>();
        foreach (var id in document.Content)
        {
            content.Add(await ResolveBlockAsync(all, id, context, ct));
        }

        var collection = document.CollectionId is { } cid ? await collections.GetAsync(cid, ct) : null;
        var properties = collection is null
            ? document.Properties
            : await propertyTypes.DisplayAsync(collection, document.Properties, documents, ct);
        return new DocumentView(document.Id, document.Key, document.Title, collection?.Key, properties, content, document.Version);
    }

    private async Task<BlockView> ResolveBlockAsync(Dictionary<string, Block> all, string id, ResolveContext context, CancellationToken ct)
    {
        var block = all[id];
        var live = types.Find(block.Type) is { } type ? await type.ResolveAsync(block, context, ct) : null;
        var children = new List<BlockView>();
        foreach (var child in block.Content)
        {
            children.Add(await ResolveBlockAsync(all, child, context, ct));
        }

        return new BlockView(block.Id, block.Type, block.Data, live, children);
    }
}
