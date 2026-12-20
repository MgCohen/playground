using System.Text.RegularExpressions;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Text;

// The agent writes {{Title.Field}} or {{id.Field}}. The file keeps a reference with ids.
// So a rename of a document or a field changes no file.
public sealed partial class Tokens(IDocs docs)
{
    [GeneratedRegex(@"\{\{([^{}]+)\.([^{}.]+)\}\}")]
    private static partial Regex Token();

    public RichText Parse(string text)
    {
        var parts = new List<TextPart>();
        int at = 0;
        foreach (Match m in Token().Matches(text))
        {
            if (m.Index > at) parts.Add(new TextPart(text[at..m.Index]));
            var id = docs.One(m.Groups[1].Value.Trim());
            parts.Add(new TextPart(Ref: id, Prop: PropId(id, m.Groups[2].Value.Trim())));
            at = m.Index + m.Length;
        }
        if (at < text.Length || parts.Count == 0) parts.Add(new TextPart(text[at..]));
        return new RichText(parts);
    }

    // Back to tokens, with the current titles and field names, for an agent that edits the text.
    public string Unparse(RichText text) => string.Concat(text.Parts.Select(p => p.IsRef ? Token(p.Ref!, p.Prop!) : p.Literal));

    string Token(string id, string prop)
    {
        var title = docs.Title(id);
        if (title is null) return $"{{{{{id}.{prop}}}}}";
        var name = prop == "title" ? "title" : docs.TemplateOf(id)?.Prop(prop)?.Name ?? prop;
        return $"{{{{{(docs.Find(title).Count == 1 ? title : id)}.{name}}}}}";
    }

    string PropId(string id, string field)
    {
        if (field.Equals("title", StringComparison.OrdinalIgnoreCase)) return "title";
        var tpl = docs.TemplateOf(id)!;
        return tpl.Prop(field)?.Id ?? throw new DocKitException($"'{field}' is not a property of template '{tpl.Id}'.");
    }
}
