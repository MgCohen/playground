using BlockStore.Features.Collections.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Collections.Slices.DefineCollection;

/// <summary>Makes a collection or replaces its schema. A property without an id gets a new id.</summary>
public sealed record DefineCollectionCommand(string Key, string Name, string KeyPrefix, IReadOnlyList<PropertyDef> Schema)
    : ICommand<Collection>;

public sealed class DefineCollectionHandler(IRepository<Collection> collections, PropertyTypeRegistry types)
    : IHandler<DefineCollectionCommand, Collection>
{
    public async Task<Result<Collection>> HandleAsync(DefineCollectionCommand command, CancellationToken ct)
    {
        var unknown = command.Schema.Where(p => types.Find(p.Type) is null).Select(p => $"{p.Name}: unknown type '{p.Type}'").ToList();
        if (unknown.Count > 0)
        {
            return new Error("invalid", string.Join("; ", unknown));
        }

        var existing = (await collections.ListAsync(c => c.Key == command.Key, ct)).FirstOrDefault();
        var schema = command.Schema.Select(p => p with { Id = string.IsNullOrEmpty(p.Id) ? Ids.New("prop") : p.Id }).ToList();
        var collection = new Collection(existing?.Id ?? Ids.New("col"), command.Key, command.Name, command.KeyPrefix, schema, 0);
        var saved = await collections.SaveAsync(collection, null, (c, v) => c with { Version = v }, ct);
        return saved.Saved!;
    }
}
