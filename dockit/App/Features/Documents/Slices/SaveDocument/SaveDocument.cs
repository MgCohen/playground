using System.CommandLine;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Slices.SaveDocument;

// One save for a full fill or for a patch:
//   Slots  slot id -> all content of the slot (a fill)
//   Set    "slot.path" -> one value (a patch, for example "idea.topics[1].text")
//   Props  property name -> values (one value; a link can take more), Title -> a rename
// Each slot is checked alone. A slot that passes is saved; a slot that fails keeps its old content.
public sealed record SaveDocumentRequest(string Doc, Dictionary<string, JsonObject>? Slots = null, Dictionary<string, JsonNode?>? Set = null,
    Dictionary<string, List<string>>? Props = null, string? Title = null) : IRequest<SaveDocumentResponse>;

public sealed record SaveDocumentResponse(string Doc, List<string> Saved, Dictionary<string, List<string>> Errors)
{
    public bool Ok => Errors.Count == 0;
}

public sealed class SaveDocumentHandler(LibraryFiles library, DocumentFiles files, SqliteIndex index, IDocs docs, PropValues props, SlotWriter slots)
    : IHandler<SaveDocumentRequest, SaveDocumentResponse>
{
    public SaveDocumentResponse Handle(SaveDocumentRequest request)
    {
        var doc = files.Get(docs.One(request.Doc));
        var tpl = library.Template(doc.Template);
        var saved = new List<string>();
        var errors = new Dictionary<string, List<string>>();

        if (request.Title is { } title) { doc.Title = title; saved.Add("title"); }

        foreach (var (name, values) in request.Props ?? [])
        {
            try
            {
                props.Set(doc, tpl.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{tpl.Id}'."), values);
                saved.Add("props." + name);
            }
            catch (DocKitException e) { errors["props." + name] = [e.Message]; }
        }

        foreach (var (slot, content) in SlotChanges.From(doc, request.Slots, request.Set, errors))
        {
            var problems = tpl.Slot(slot) is { } def ? slots.Write(doc, def, content) : [$"'{slot}' is not a slot of '{tpl.Id}'."];
            if (problems.Count == 0) saved.Add(slot); else errors[slot] = problems;
        }

        if (saved.Count > 0) index.Update(doc, files.Save(doc));
        return new(doc.Id, saved, errors);
    }
}

// "save" takes a JSON file. "set" is the short form for one field. Exit code 2 when a slot fails its check.
public static class SaveDocumentCommand
{
    public static Command[] Create(Cli cli) => [Save(cli), Set(cli)];

    static Command Save(Cli cli)
    {
        var doc = new Argument<string>("doc") { Description = "Document id or title" };
        var data = new Option<string>("--data") { Required = true, Description = "JSON file or '-': { title?, props?, slots?, set? }" };
        var c = new Command("save", "Save a fill (all slots) or a patch (some fields). Each slot is checked.") { doc, data };
        c.SetAction(p => cli.Send(p, () => SaveDocumentInput.Parse(p.GetValue(doc)!, Cli.ReadText(p.GetValue(data)!)), code: r => r.Ok ? 0 : 2));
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
                _ when path.StartsWith("props.") => new SaveDocumentRequest(doc, Props: SaveDocumentInput.Props(new JsonObject { [path[6..]] = v })),
                _ => new SaveDocumentRequest(doc, Set: new() { [path] = v }),
            };
        }, code: r => r.Ok ? 0 : 2));
        return c;
    }
}

// Reads the JSON that the agent writes ({ title?, props?, slots?, set? }) into one request, at the edge.
// A property value is a string, a number, or a list of titles (for a link).
public static class SaveDocumentInput
{
    public static SaveDocumentRequest Parse(string doc, string json)
    {
        var o = JsonNode.Parse(json)!.AsObject();
        return new SaveDocumentRequest(doc,
            o["slots"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value!.AsObject().DeepClone().AsObject()),
            o["set"]?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value?.DeepClone()),
            Props(o["props"]),
            o["title"]?.GetValue<string>());
    }

    public static Dictionary<string, List<string>>? Props(JsonNode? props) =>
        props?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value is JsonArray a ? a.Select(x => x!.ToString()).ToList() : [kv.Value!.ToString()]);
}
