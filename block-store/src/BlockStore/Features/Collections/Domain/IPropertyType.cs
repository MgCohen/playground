using System.Text.Json.Nodes;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Collections.Domain;

/// <summary>
/// Extension point: a kind of property (text, number, select, relation, date, person, formula, rollup).
/// Register one in DI. The query engine and the read shape use only this interface.
/// </summary>
public interface IPropertyType
{
    string Type { get; }

    /// <summary>Returns a problem, or null if the value is valid for this definition.</summary>
    string? Validate(JsonNode? value, PropertyDef def);

    /// <summary>Filter operators: eq, neq, contains, gt, lt, empty, not_empty. A type can add its own.</summary>
    bool Matches(JsonNode? value, string op, JsonNode? operand);

    int Compare(JsonNode? a, JsonNode? b);

    /// <summary>The stored shape of an input value. A relation changes keys (TASK-2) to ids.</summary>
    ValueTask<JsonNode?> NormalizeAsync(JsonNode? value, PropertyDef def, IRepository<Document> documents, CancellationToken ct) =>
        ValueTask.FromResult(value?.DeepClone());

    /// <summary>The read shape of a value. A relation returns the current key and title of each target.</summary>
    ValueTask<JsonNode?> DisplayAsync(JsonNode? value, PropertyDef def, IRepository<Document> documents, CancellationToken ct);
}

public sealed class PropertyTypeRegistry(IEnumerable<IPropertyType> types)
{
    private readonly Dictionary<string, IPropertyType> byType = types.ToDictionary(t => t.Type);

    public IReadOnlyCollection<string> Names => byType.Keys;

    public IPropertyType? Find(string type) => byType.GetValueOrDefault(type);

    /// <summary>Checks a set of values against the schema. Unknown property names are problems.</summary>
    public IReadOnlyList<string> Validate(Collection collection, IReadOnlyDictionary<string, JsonNode?> values)
    {
        var problems = new List<string>();
        foreach (var (name, value) in values)
        {
            if (collection.Property(name) is not { } def)
            {
                problems.Add($"unknown property '{name}'");
            }
            else if (Find(def.Type)?.Validate(value, def) is { } problem)
            {
                problems.Add($"{def.Name}: {problem}");
            }
        }

        return problems;
    }

    /// <summary>Gives the stored values by property id. The input can use names or ids.</summary>
    public async Task<Dictionary<string, JsonNode?>> NormalizeAsync(
        Collection collection, IReadOnlyDictionary<string, JsonNode?> values, IRepository<Document> documents, CancellationToken ct)
    {
        var result = new Dictionary<string, JsonNode?>();
        foreach (var (name, value) in values)
        {
            var def = collection.Property(name)!;
            result[def.Id] = Find(def.Type) is { } type ? await type.NormalizeAsync(value, def, documents, ct) : value?.DeepClone();
        }

        return result;
    }

    /// <summary>The read shape of all values, by property name.</summary>
    public async Task<IReadOnlyDictionary<string, JsonNode?>> DisplayAsync(
        Collection collection, IReadOnlyDictionary<string, JsonNode?> values, IRepository<Document> documents, CancellationToken ct)
    {
        var result = new Dictionary<string, JsonNode?>();
        foreach (var def in collection.Schema)
        {
            var value = values.GetValueOrDefault(def.Id);
            result[def.Name] = Find(def.Type) is { } type ? await type.DisplayAsync(value, def, documents, ct) : value;
        }

        return result;
    }
}
