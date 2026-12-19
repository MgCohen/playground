using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Renders;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Domain;

// HTML or Markdown for people: content only. Guides and slot instructions never go here.
public sealed class HumanOutput(FileStore store, Mustache mustache, Resolver resolver, IDocs docs)
{
    public string Render(JsonObject doc, string format)
    {
        var tpl = store.Template(Doc.Template(doc));
        var slots = new List<object>();
        foreach (var slot in tpl.Slots)
            if (Doc.Slots(doc)[slot.Id] is JsonObject data)
                slots.Add(new Dictionary<string, object> { ["id"] = slot.Id, ["body"] = Block(slot.Block, data, format) });

        var props = tpl.Props
            .Select(p => (p.Name, Value: resolver.Show(docs.Prop(Doc.Id(doc), p.Id))))
            .Where(p => p.Value != "")
            .Select(p => (object)new Dictionary<string, object> { ["name"] = p.Name, ["value"] = p.Value })
            .ToList();

        var page = mustache.Render(format, store.Format(format), new Dictionary<string, object>
        {
            ["title"] = Doc.Title(doc),
            ["template"] = tpl.Name,
            ["props"] = props,
            ["slots"] = slots,
        });
        return System.Text.RegularExpressions.Regex.Replace(page, @"\n{3,}", "\n\n").Trim() + "\n";
    }

    string Block(string blockId, JsonObject data, string format)
    {
        var block = store.Block(blockId);
        var template = block.Render(format) ?? throw new DocKitException($"Block '{blockId}' has no '{format}' render.");
        return mustache.Render(format, template, View(block.Schema, data, format));
    }

    // The values that a render file reads: text with its $ref values, lists, and child blocks as finished output.
    Dictionary<string, object> View(JsonObject fields, JsonObject data, string format)
    {
        var view = new Dictionary<string, object>();
        foreach (var (name, def) in fields)
        {
            var value = data[name];
            if (value is null) continue;
            view[name] = def!["type"]!.GetValue<string>() switch
            {
                "list" => value.AsArray().Select(i => (object)View(def["of"]!.AsObject(), i!.AsObject(), format)).ToList(),
                "block" => Block(def["block"]!.GetValue<string>(), value.AsObject(), format),
                "bool" => value.GetValue<bool>(),
                _ => resolver.Show(value),
            };
        }
        return view;
    }
}
