using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Collections.Slices.QueryRows;

/// <summary>
/// Filters and sorts the rows of a collection. All filter terms must match.
/// <paramref name="ThisId"/> replaces the value <c>$this</c> in the filter.
/// </summary>
public sealed record QueryRowsCommand(
    string Collection,
    IReadOnlyList<FilterSpec> Filter,
    IReadOnlyList<SortSpec> Sort,
    IReadOnlyList<string>? Columns = null,
    string? ThisId = null) : ICommand<RowsResult>;

public sealed record RowsResult(string Collection, IReadOnlyList<ColumnInfo> Columns, IReadOnlyList<RowView> Rows);

public sealed record ColumnInfo(string Id, string Name, string Type);

public sealed record RowView(string Id, string Key, string Title, IReadOnlyDictionary<string, JsonNode?> Cells);

public sealed class QueryRowsHandler(IRepository<Collection> collections, IRepository<Document> documents, PropertyTypeRegistry types)
    : IHandler<QueryRowsCommand, RowsResult>
{
    public const string This = "$this";

    public async Task<Result<RowsResult>> HandleAsync(QueryRowsCommand command, CancellationToken ct)
    {
        var collection = (await collections.ListAsync(c => c.Key == command.Collection || c.Id == command.Collection, ct)).FirstOrDefault();
        if (collection is null)
        {
            return new Error("not_found", $"no collection '{command.Collection}'");
        }

        var terms = new List<(PropertyDef Def, IPropertyType Type, FilterSpec Spec, JsonNode? Operand)>();
        foreach (var spec in command.Filter)
        {
            if (collection.Property(spec.Prop) is not { } def || types.Find(def.Type) is not { } type)
            {
                return new Error("invalid", $"unknown property '{spec.Prop}'");
            }

            var operand = spec.Value?.GetValueKind() == System.Text.Json.JsonValueKind.String && spec.Value.GetValue<string>() == This
                ? JsonValue.Create(command.ThisId)
                : spec.Value;
            terms.Add((def, type, spec, operand));
        }

        IEnumerable<Document> rows = (await documents.ListAsync(d => d.CollectionId == collection.Id, ct))
            .Where(row => terms.All(t => t.Type.Matches(row.Properties.GetValueOrDefault(t.Def.Id), t.Spec.Op, t.Operand)))
            .OrderBy(row => row.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var sort in command.Sort.Reverse())
        {
            if (collection.Property(sort.Prop) is { } def && types.Find(def.Type) is { } type)
            {
                var comparer = Comparer<JsonNode?>.Create(type.Compare);
                rows = sort.Descending
                    ? rows.OrderByDescending(r => r.Properties.GetValueOrDefault(def.Id), comparer)
                    : rows.OrderBy(r => r.Properties.GetValueOrDefault(def.Id), comparer);
            }
        }

        var columns = (command.Columns is { Count: > 0 } names ? names.Select(collection.Property).OfType<PropertyDef>() : collection.Schema)
            .Select(p => new ColumnInfo(p.Id, p.Name, p.Type))
            .ToList();
        var views = new List<RowView>();
        foreach (var row in rows)
        {
            var display = await types.DisplayAsync(collection, row.Properties, documents, ct);
            views.Add(new RowView(row.Id, row.Key, row.Title, columns.ToDictionary(c => c.Name, c => display.GetValueOrDefault(c.Name))));
        }

        return new RowsResult(collection.Key, columns, views);
    }
}
