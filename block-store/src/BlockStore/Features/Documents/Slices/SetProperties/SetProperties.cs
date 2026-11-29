using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Slices.SetProperties;

/// <summary>Changes the title and some property values of a page. Values that are not in the command stay.</summary>
public sealed record SetPropertiesCommand(
    string Document,
    long ExpectedVersion,
    string? Title = null,
    IReadOnlyDictionary<string, JsonNode?>? Properties = null) : ICommand<DocumentRef>;

public sealed class SetPropertiesHandler(
    DocumentResolver resolver,
    IRepository<Document> documents,
    IRepository<Collection> collections,
    PropertyTypeRegistry types,
    ChangeFeed changes) : IHandler<SetPropertiesCommand, DocumentRef>
{
    public async Task<Result<DocumentRef>> HandleAsync(SetPropertiesCommand command, CancellationToken ct)
    {
        var document = await resolver.FindAsync(command.Document, ct);
        if (document is null)
        {
            return new Error("not_found", $"no document '{command.Document}'");
        }

        var input = command.Properties ?? new Dictionary<string, JsonNode?>();
        var properties = new Dictionary<string, JsonNode?>(document.Properties);
        if (input.Count > 0)
        {
            var collection = document.CollectionId is { } id ? await collections.GetAsync(id, ct) : null;
            if (collection is null)
            {
                return new Error("invalid", "a page outside a collection has no properties");
            }

            var problems = types.Validate(collection, input);
            if (problems.Count > 0)
            {
                return new Error("invalid", string.Join("; ", problems));
            }

            foreach (var (prop, value) in await types.NormalizeAsync(collection, input, documents, ct))
            {
                properties[prop] = value;
            }
        }

        var changed = document with { Title = command.Title ?? document.Title, Properties = properties };
        var saved = await documents.SaveAsync(changed, command.ExpectedVersion, (d, v) => d with { Version = v }, ct);
        if (saved.Conflict)
        {
            return new Error("conflict", $"version is {saved.ActualVersion}, not {command.ExpectedVersion}: read the document again");
        }

        await changes.PublishAsync(new Change(document.Id, document.Key, "properties", saved.Saved!.Version, DateTimeOffset.UtcNow), ct);
        return DocumentRef.Of(saved.Saved);
    }
}
