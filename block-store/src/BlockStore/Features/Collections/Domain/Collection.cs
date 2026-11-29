using System.Text.Json.Nodes;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Collections.Domain;

/// <summary>
/// A database. Its rows are documents with <c>CollectionId</c> = this id.
/// A row keeps its values by property id, so a rename of a property changes no row.
/// </summary>
public sealed record Collection(
    string Id,
    string Key,
    string Name,
    string KeyPrefix,
    IReadOnlyList<PropertyDef> Schema,
    long Version) : IEntity
{
    public PropertyDef? Property(string idOrName) =>
        Schema.FirstOrDefault(p => p.Id == idOrName)
        ?? Schema.FirstOrDefault(p => string.Equals(p.Name, idOrName, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// One column. <see cref="Type"/> selects the <see cref="IPropertyType"/>.
/// <see cref="Config"/> is free JSON for the type: the options of a select, the target collection of a relation.
/// </summary>
public sealed record PropertyDef(string Id, string Name, string Type, JsonObject? Config = null);

/// <summary>One filter term. <c>Value</c> can be <c>$this</c>: the id of the document that runs the query.</summary>
public sealed record FilterSpec(string Prop, string Op, JsonNode? Value);

public sealed record SortSpec(string Prop, bool Descending = false);
