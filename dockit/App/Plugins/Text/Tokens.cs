using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocKit.Host;

namespace DocKit.Plugins.Text;

// The agent writes {{Title.Field}} or {{id.Field}}. The file keeps {"$ref": id, "prop": propId}.
// So a rename of a document or a field changes no file.
public sealed partial class Tokens(IDocs docs)
{
    [GeneratedRegex(@"\{\{([^{}]+)\.([^{}.]+)\}\}")]
    private static partial Regex Token();

    public static bool Has(string text) => Token().IsMatch(text);

    // Plain text stays a string. Text with tokens becomes a list of parts.
    public JsonNode Parse(string text)
    {
        if (!Has(text)) return JsonValue.Create(text);
        var parts = new JsonArray();
        int at = 0;
        foreach (Match m in Token().Matches(text))
        {
            if (m.Index > at) parts.Add(text[at..m.Index]);
            var id = Target(m.Groups[1].Value.Trim());
            parts.Add(new JsonObject { ["$ref"] = id, ["prop"] = PropId(id, m.Groups[2].Value.Trim()) });
            at = m.Index + m.Length;
        }
        if (at < text.Length) parts.Add(text[at..]);
        return parts;
    }

    // Back to tokens, with the current titles and field names, for an agent that edits the text.
    public string Unparse(JsonNode? text) => text switch
    {
        null => "",
        JsonArray parts => string.Concat(parts.Select(Unparse)),
        JsonObject r when r["$ref"] is not null => Token(r["$ref"]!.GetValue<string>(), r["prop"]!.GetValue<string>()),
        JsonValue v => v.ToString(),
        _ => text.ToJsonString(),
    };

    string Token(string id, string prop)
    {
        var title = docs.Title(id);
        if (title is null) return $"{{{{{id}.{prop}}}}}";
        var name = prop == "title" ? "title" : docs.TemplateOf(id)?.Prop(prop)?.Name ?? prop;
        var target = docs.Find(title).Count == 1 ? title : id;
        return $"{{{{{target}.{name}}}}}";
    }

    string Target(string target)
    {
        var hits = docs.Find(target);
        return hits.Count switch
        {
            0 => throw new DocKitException($"No document '{target}'."),
            1 => hits[0],
            _ => throw new DocKitException($"'{target}' is ambiguous: {string.Join(", ", hits)}. Use the id."),
        };
    }

    string PropId(string id, string field)
    {
        if (field.Equals("title", StringComparison.OrdinalIgnoreCase)) return "title";
        var tpl = docs.TemplateOf(id)!;
        return tpl.Prop(field)?.Id ?? throw new DocKitException($"'{field}' is not a property of template '{tpl.Id}'.");
    }
}
