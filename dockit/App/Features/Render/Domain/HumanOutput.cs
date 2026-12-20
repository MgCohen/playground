using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocKit.Host;
using DocKit.Plugins.Renders;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Domain;

// HTML or Markdown for people: content only. Guides and slot instructions never go here.
// Each block renders with its own file; the page render of the format puts the blocks together.
public sealed partial class HumanOutput(LibraryFiles library, Mustache mustache, Resolver resolver, IDocs docs)
{
    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();

    public string Render(JsonObject doc, string format)
    {
        var tpl = library.Template(Doc.Template(doc));
        var page = mustache.Render(format, library.Format(format), new Dictionary<string, object>
        {
            ["title"] = Doc.Title(doc),
            ["template"] = tpl.Name,
            ["props"] = tpl.Props
                .Select(p => new Dictionary<string, object> { ["name"] = p.Name, ["value"] = resolver.Show(docs.Prop(Doc.Id(doc), p.Id)) })
                .Where(p => (string)p["value"] != "").ToList(),
            ["slots"] = tpl.Slots
                .Where(s => Doc.Slots(doc)[s.Id] is JsonObject)
                .Select(s => new Dictionary<string, object> { ["id"] = s.Id, ["body"] = Block(s.Block, Doc.Slots(doc)[s.Id]!, format) }).ToList(),
        });
        return BlankLines().Replace(page, "\n\n").Trim() + "\n";
    }

    string Block(string blockId, JsonNode data, string format)
    {
        var block = library.Block(blockId);
        var template = block.Render(format) ?? throw new DocKitException($"Block '{blockId}' has no '{format}' render.");
        return mustache.Render(format, template, View(block.Schema, data));

        // The values that a render file reads: text with its $ref values, lists, and child blocks as finished output.
        Dictionary<string, object> View(JsonObject schema, JsonNode item) =>
            Field.In(schema, item).Where(f => f.Value is not null).ToDictionary(f => f.Name, f => f.Type switch
            {
                "list" => f.Value!.AsArray().Select(i => (object)View(f.Of, i!)).ToList(),
                "block" => Block(f.Block, f.Value!, format),
                "bool" => f.Value!.GetValue<bool>(),
                _ => (object)resolver.Show(f.Value),
            });
    }
}
