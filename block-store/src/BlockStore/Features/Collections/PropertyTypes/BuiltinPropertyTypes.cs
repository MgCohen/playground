using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Collections.PropertyTypes;

/// <summary>Shared logic for scalar types: eq, neq, empty, not_empty, contains on the text form.</summary>
public abstract class ScalarPropertyType : IPropertyType
{
    public abstract string Type { get; }

    public abstract string? Validate(JsonNode? value, PropertyDef def);

    public virtual bool Matches(JsonNode? value, string op, JsonNode? operand) => op switch
    {
        "eq" => Text(value) == Text(operand),
        "neq" => Text(value) != Text(operand),
        "empty" => value is null || Text(value) == "",
        "not_empty" => value is not null && Text(value) != "",
        "contains" => Text(value).Contains(Text(operand), StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    public virtual int Compare(JsonNode? a, JsonNode? b) => string.Compare(Text(a), Text(b), StringComparison.OrdinalIgnoreCase);

    public ValueTask<JsonNode?> DisplayAsync(JsonNode? value, PropertyDef def, IRepository<Document> documents, CancellationToken ct) =>
        ValueTask.FromResult(value?.DeepClone());

    protected static string Text(JsonNode? node) => node is JsonValue v ? v.ToString() : node?.ToJsonString() ?? "";
}

public sealed class TextPropertyType : ScalarPropertyType
{
    public override string Type => "text";

    public override string? Validate(JsonNode? value, PropertyDef def) =>
        value is null || value.GetValueKind() == System.Text.Json.JsonValueKind.String ? null : "must be a string";
}

public sealed class NumberPropertyType : ScalarPropertyType
{
    public override string Type => "number";

    public override string? Validate(JsonNode? value, PropertyDef def) =>
        value is null || value.GetValueKind() == System.Text.Json.JsonValueKind.Number ? null : "must be a number";

    public override bool Matches(JsonNode? value, string op, JsonNode? operand) => op switch
    {
        "gt" => Num(value) > Num(operand),
        "lt" => Num(value) < Num(operand),
        _ => base.Matches(value, op, operand),
    };

    public override int Compare(JsonNode? a, JsonNode? b) => Num(a).CompareTo(Num(b));

    private static double Num(JsonNode? n) =>
        n is JsonValue v && double.TryParse(v.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : double.NaN;
}

public sealed class CheckboxPropertyType : ScalarPropertyType
{
    public override string Type => "checkbox";

    public override string? Validate(JsonNode? value, PropertyDef def) =>
        value is null || value.GetValueKind() is System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False ? null : "must be true or false";
}

/// <summary>Config: <c>{ "options": ["Todo", "Doing", "Done"] }</c>. Sort follows the order of the options.</summary>
public sealed class SelectPropertyType : ScalarPropertyType
{
    public override string Type => "select";

    public override string? Validate(JsonNode? value, PropertyDef def)
    {
        if (value is null)
        {
            return null;
        }

        var options = Options(def);
        return options.Contains(Text(value)) ? null : $"must be one of {string.Join(", ", options)}";
    }

    private static List<string> Options(PropertyDef def) =>
        def.Config?["options"]?.AsArray().Select(o => o!.GetValue<string>()).ToList() ?? [];
}

/// <summary>
/// Config: <c>{ "collection": "specs" }</c>. The value is an array of document ids.
/// The read shape gets the current key and title of each target, so a rename shows at the next read.
/// </summary>
public sealed class RelationPropertyType : IPropertyType
{
    public string Type => "relation";

    public string? Validate(JsonNode? value, PropertyDef def) =>
        value is null || (value is JsonArray a && a.All(i => i?.GetValueKind() == System.Text.Json.JsonValueKind.String)) ? null : "must be an array of ids or keys";

    public bool Matches(JsonNode? value, string op, JsonNode? operand)
    {
        var ids = Ids(value);
        return op switch
        {
            "contains" => operand is not null && ids.Contains(operand.GetValue<string>()),
            "empty" => ids.Count == 0,
            "not_empty" => ids.Count > 0,
            _ => false,
        };
    }

    public int Compare(JsonNode? a, JsonNode? b) => Ids(a).Count.CompareTo(Ids(b).Count);

    public async ValueTask<JsonNode?> NormalizeAsync(JsonNode? value, PropertyDef def, IRepository<Document> documents, CancellationToken ct)
    {
        var result = new JsonArray();
        foreach (var idOrKey in Ids(value))
        {
            var target = await documents.GetAsync(idOrKey, ct) ?? (await documents.ListAsync(d => d.Key == idOrKey, ct)).FirstOrDefault();
            result.Add(target?.Id ?? idOrKey);
        }

        return result;
    }

    public async ValueTask<JsonNode?> DisplayAsync(JsonNode? value, PropertyDef def, IRepository<Document> documents, CancellationToken ct)
    {
        var result = new JsonArray();
        foreach (var id in Ids(value))
        {
            var target = await documents.GetAsync(id, ct);
            result.Add(target is null
                ? new JsonObject { ["id"] = id, ["missing"] = true }
                : new JsonObject { ["id"] = id, ["key"] = target.Key, ["title"] = target.Title });
        }

        return result;
    }

    private static List<string> Ids(JsonNode? value) =>
        value is JsonArray a ? a.Select(i => i!.GetValue<string>()).ToList() : [];
}
