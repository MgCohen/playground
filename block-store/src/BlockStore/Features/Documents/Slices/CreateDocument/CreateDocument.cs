using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Slices.CreateDocument;

/// <summary>Makes a page. With <paramref name="Collection"/>, the page is a row and gets a key of that collection (TASK-3).</summary>
public sealed record CreateDocumentCommand(
    string Title,
    string? Collection = null,
    IReadOnlyDictionary<string, JsonNode?>? Properties = null,
    IReadOnlyList<BlockInput>? Content = null) : ICommand<DocumentRef>;

public sealed class CreateDocumentHandler(
    IRepository<Document> documents,
    IRepository<Collection> collections,
    PropertyTypeRegistry propertyTypes,
    BlockTree tree,
    KeyAllocator keys,
    ChangeFeed changes) : IHandler<CreateDocumentCommand, DocumentRef>
{
    public async Task<Result<DocumentRef>> HandleAsync(CreateDocumentCommand command, CancellationToken ct)
    {
        Collection? collection = null;
        if (command.Collection is { } name)
        {
            collection = (await collections.ListAsync(c => c.Key == name || c.Id == name, ct)).FirstOrDefault();
            if (collection is null)
            {
                return new Error("not_found", $"no collection '{name}'");
            }
        }

        var input = command.Properties ?? new Dictionary<string, JsonNode?>();
        var problems = (collection is null
                ? input.Count > 0 ? ["a page outside a collection has no properties"] : []
                : propertyTypes.Validate(collection, input))
            .Concat(tree.Validate(command.Content ?? []))
            .ToList();
        if (problems.Count > 0)
        {
            return new Error("invalid", string.Join("; ", problems));
        }

        var properties = collection is null ? [] : await propertyTypes.NormalizeAsync(collection, input, documents, ct);
        var document = Document.New(keys.Next(collection?.KeyPrefix ?? "DOC"), command.Title, collection?.Id, properties);
        var content = await tree.AddAsync(document.Id, null, command.Content ?? [], ct);
        var saved = (await documents.SaveAsync(document with { Content = content }, null, (d, v) => d with { Version = v }, ct)).Saved!;
        await changes.PublishAsync(new Change(saved.Id, saved.Key, "created", saved.Version, DateTimeOffset.UtcNow), ct);
        return DocumentRef.Of(saved);
    }
}
