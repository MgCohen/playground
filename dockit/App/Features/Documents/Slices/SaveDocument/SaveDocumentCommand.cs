using System.CommandLine;
using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Slices.SaveDocument;

// "save" takes a JSON file. "set" is the short form for one field. Exit code 2 when a slot fails its check.
public static class SaveDocumentCommand
{
    public static Command[] Create(Cli cli) => [Save(cli), Set(cli)];

    static Command Save(Cli cli)
    {
        var doc = new Argument<string>("doc") { Description = "Document id or title" };
        var data = new Option<string>("--data") { Required = true, Description = "JSON file or '-': { title?, props?, slots?, set? }" };
        var c = new Command("save", "Save a fill (all slots) or a patch (some fields). Each slot is checked.") { doc, data };
        c.SetAction(p => cli.Send(p, () =>
        {
            var json = JsonNode.Parse(Cli.ReadText(p.GetValue(data)!))!.AsObject();
            return new SaveDocumentRequest(p.GetValue(doc)!, json["slots"]?.AsObject(), json["set"]?.AsObject(), json["props"]?.AsObject(), json["title"]?.GetValue<string>());
        }, code: r => r.Ok ? 0 : 2));
        return c;
    }

    static Command Set(Cli cli)
    {
        var address = new Argument<string>("address") { Description = "doc#slot.path, doc#props.Name or doc#title" };
        var value = new Argument<string>("value") { Description = "JSON, or plain text" };
        var c = new Command("set", "Set one field. Same checks as save.") { address, value };
        c.SetAction(p => cli.Send(p, () =>
        {
            var (doc, path) = JsonPaths.Address(p.GetValue(address)!);
            var v = Cli.Value(p.GetValue(value)!);
            return path switch
            {
                "title" => new SaveDocumentRequest(doc, Title: v.ToString()),
                _ when path.StartsWith("props.") => new SaveDocumentRequest(doc, Props: new JsonObject { [path[6..]] = v }),
                _ => new SaveDocumentRequest(doc, Set: new JsonObject { [path] = v }),
            };
        }, code: r => r.Ok ? 0 : 2));
        return c;
    }
}
