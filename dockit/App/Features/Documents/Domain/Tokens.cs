namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;
using System.Text.RegularExpressions;

public sealed partial class Tokens(DocReader reader) {
    public RichText Parse(string text) {
        var parts = new List<TextPart>();
        var at = 0;
        foreach (Match match in Token().Matches(text)) {
            if (match.Index > at) {
                parts.Add(new TextPart(text[at..match.Index]));
            }
            var id = reader.Docs.One(match.Groups[1].Value.Trim());
            parts.Add(new TextPart(Ref: id, Prop: PropId(id, match.Groups[2].Value.Trim())));
            at = match.Index + match.Length;
        }
        if (at < text.Length || parts.Count == 0) {
            parts.Add(new TextPart(text[at..]));
        }
        return new RichText(parts);
    }

    public string Unparse(RichText text) =>
        string.Concat(text.Parts.Select(p => p.IsRef ? Shown(p.Ref!, p.Prop!) : p.Literal));

    [GeneratedRegex(@"\{\{([^{}]+)\.([^{}.]+)\}\}")]
    private static partial Regex Token();

    string Shown(string id, string prop) {
        if (reader.Title(id) is not { } title) {
            return $"{{{{{id}.{prop}}}}}";
        }
        var name = prop == "title" ? "title" : reader.TemplateOf(id)?.Prop(prop)?.Name ?? prop;
        return $"{{{{{(reader.Docs.Find(title).Count == 1 ? title : id)}.{name}}}}}";
    }

    string PropId(string id, string field) {
        if (field.Equals("title", StringComparison.OrdinalIgnoreCase)) {
            return "title";
        }
        var template = reader.TemplateOf(id)!;
        return template.Prop(field)?.Id
            ?? throw new DocKitException($"'{field}' is not a property of template '{template.Id}'.");
    }
}
