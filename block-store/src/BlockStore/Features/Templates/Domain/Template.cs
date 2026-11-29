using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Templates.Domain;

/// <summary>
/// A template copies structure, not data. Placeholders <c>{{name}}</c> or <c>{{name:arg}}</c> in any string
/// change at instantiation. A view with <c>$this</c> stays a query, so each new page gets its own live view.
/// </summary>
public sealed record Template(
    string Id,
    string Key,
    string Name,
    string? Collection,
    string TitleFormat,
    IReadOnlyDictionary<string, JsonNode?> Defaults,
    IReadOnlyList<Documents.Domain.BlockInput> Content,
    long Version) : IEntity;

public sealed record TemplateContext(string Title, IReadOnlyDictionary<string, string> Inputs, DateTimeOffset Now);

/// <summary>Extension point: a placeholder function. Built-in: <c>title</c>, <c>today</c>, <c>input</c>.</summary>
public interface ITemplateFunction
{
    string Name { get; }

    string Evaluate(string? arg, TemplateContext context);
}

public sealed class TitleFunction : ITemplateFunction
{
    public string Name => "title";

    public string Evaluate(string? arg, TemplateContext context) => context.Title;
}

public sealed class TodayFunction : ITemplateFunction
{
    public string Name => "today";

    public string Evaluate(string? arg, TemplateContext context) => context.Now.ToString(arg ?? "yyyy-MM-dd");
}

public sealed class InputFunction : ITemplateFunction
{
    public string Name => "input";

    public string Evaluate(string? arg, TemplateContext context) => context.Inputs.GetValueOrDefault(arg ?? "", "");
}

/// <summary>Service: replaces the placeholders in a JSON tree.</summary>
public sealed partial class Placeholders(IEnumerable<ITemplateFunction> functions)
{
    private readonly Dictionary<string, ITemplateFunction> byName = functions.ToDictionary(f => f.Name);

    public string Apply(string text, TemplateContext context) =>
        Pattern().Replace(text, m => byName.TryGetValue(m.Groups[1].Value, out var f)
            ? f.Evaluate(m.Groups[2].Success ? m.Groups[2].Value : null, context)
            : m.Value);

    public JsonNode? Apply(JsonNode? node, TemplateContext context) => node switch
    {
        JsonObject o => new JsonObject(o.Select(kv => KeyValuePair.Create(kv.Key, Apply(kv.Value, context)))),
        JsonArray a => new JsonArray(a.Select(i => Apply(i, context)).ToArray()),
        JsonValue v when v.GetValueKind() == System.Text.Json.JsonValueKind.String => JsonValue.Create(Apply(v.GetValue<string>(), context)),
        _ => node?.DeepClone(),
    };

    [GeneratedRegex(@"\{\{(\w+)(?::([^}]*))?\}\}")]
    private static partial Regex Pattern();
}
