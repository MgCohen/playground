namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed partial class HumanOutput(ILibrary library, IRenders renders, Resolver resolver, DocReader reader) {
    public string Render(Document doc, string format) {
        var template = library.Template(doc.Template);
        var page = renders.Render(format, library.Page(format), new Dictionary<string, object> {
            ["title"] = doc.Title,
            ["template"] = template.Name,
            ["props"] = template.Props
                .Select(p => new Dictionary<string, object> {
                    ["name"] = p.Name,
                    ["value"] = resolver.Show(reader.Prop(doc.Id, p.Id)),
                })
                .Where(p => (string)p["value"] != "").ToList(),
            ["slots"] = template.Slots
                .Where(s => doc.Slots.ContainsKey(s.Id))
                .Select(s => new Dictionary<string, object> {
                    ["id"] = s.Id,
                    ["body"] = Block(s.Block, doc.Slots[s.Id], format),
                })
                .ToList(),
        });
        return BlankLines().Replace(page, "\n\n").Trim() + "\n";
    }

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();

    string Block(string blockId, JsonNode data, string format) {
        var block = library.Block(blockId);
        var template = library.Render(blockId, format)
            ?? throw new DocKitException($"Block '{blockId}' has no '{format}' render.");
        return renders.Render(format, template, View(block.Schema, data, format));
    }

    Dictionary<string, object> View(Dictionary<string, FieldDef> schema, JsonNode item, string format) =>
        Field.In(schema, item).Where(f => f.Value is not null).ToDictionary(f => f.Name, f => f.Type switch {
            "list" => f.Value!.AsArray().Select(i => (object)View(f.Def.Of!, i!, format)).ToList(),
            "block" => Block(f.Def.Block!, f.Value!, format),
            "bool" => f.Value!.GetValue<bool>(),
            _ => (object)resolver.Show(RichText.From(f.Value)),
        });
}
