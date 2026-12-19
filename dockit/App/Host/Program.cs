using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Slices.GetField;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Library.Slices.ListBlocks;
using DocKit.Features.Library.Slices.ListTemplates;
using DocKit.Features.Relations.Slices.Backlinks;
using DocKit.Features.Relations.Slices.Refs;
using DocKit.Features.Relations.Slices.Reindex;
using DocKit.Features.Relations.Slices.View;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Host;
using DocKit.Plugins.Store;
using Microsoft.Extensions.DependencyInjection;

// The dockit CLI. Each command makes one request and sends it to the handler of its slice.
// The agent skills in agent/ call these commands. A person asks the agent, not the CLI.

var store = new Option<string>("--store")
{
    Description = "The store folder. Default: $DOCKIT_STORE, else ./store",
    DefaultValueFactory = _ => Environment.GetEnvironmentVariable("DOCKIT_STORE") ?? "store",
    Recursive = true,
};
var root = new RootCommand("DocKit spike: documents as data, built from blocks, templates and slots.");
root.Options.Add(store);

Command Add(string name, string description, params Symbol[] symbols)
{
    var c = new Command(name, description);
    foreach (var s in symbols)
        if (s is Argument a) c.Arguments.Add(a); else c.Options.Add((Option)s);
    root.Subcommands.Add(c);
    return c;
}

int Run(ParseResult p, Func<Bus, object> send, Func<object, (string Text, int Code)>? show = null)
{
    try
    {
        using var services = Services.ForStore(p.GetValue(store)!);
        var response = send(services.GetRequiredService<Bus>());
        var (text, code) = show?.Invoke(response) ?? (JsonSerializer.Serialize(response, FileStore.Json), 0);
        Console.WriteLine(text);
        return code;
    }
    catch (DocKitException e)
    {
        Console.Error.WriteLine("error: " + e.Message);
        return 1;
    }
}

static string ReadText(string value) => value == "-" ? Console.In.ReadToEnd() : File.Exists(value) ? File.ReadAllText(value) : value;

static JsonNode Value(string text)
{
    try { return JsonNode.Parse(text) ?? JsonValue.Create(text); }
    catch (JsonException) { return JsonValue.Create(text); }
}

// Library
Add("blocks", "List the blocks of the library, with guides and schemas.")
    .SetAction(p => Run(p, bus => bus.Send(new ListBlocksRequest())));
Add("templates", "List the templates, with properties and slots.")
    .SetAction(p => Run(p, bus => bus.Send(new ListTemplatesRequest())));

// Documents
var tplArg = new Argument<string>("template");
var title = new Option<string>("--title") { Required = true };
var context = new Option<string?>("--context") { Description = "The context dump: a file, '-' for stdin, or text" };
var prop = new Option<string[]>("--prop") { Description = "Name=Value, more than one is permitted", AllowMultipleArgumentsPerToken = false };
Add("new", "Make a document from a template, with empty slots.", tplArg, title, context, prop).SetAction(p =>
{
    var props = new JsonObject();
    foreach (var kv in p.GetValue(prop) ?? [])
    {
        var eq = kv.IndexOf('=');
        if (eq > 0) props[kv[..eq]] = Value(kv[(eq + 1)..]);
    }
    var ctx = p.GetValue(context) is { } c ? ReadText(c) : null;
    return Run(p, bus => bus.Send(new NewDocumentRequest(p.GetValue(tplArg)!, p.GetValue(title)!, ctx, props)));
});

var docArg = new Argument<string>("doc") { Description = "Document id or title" };
Add("sheet", "The fill sheet: the agent output of a document, with all slots.", docArg)
    .SetAction(p => Run(p, bus => bus.Send(new RenderDocumentRequest(p.GetValue(docArg)!, "agent")), r => (((RenderDocumentResponse)r).Content, 0)));

var data = new Option<string>("--data") { Required = true, Description = "JSON file or '-': { title?, props?, slots?, set? }" };
Add("save", "Save a fill (all slots) or a patch (some fields). Each slot is checked.", docArg, data).SetAction(p =>
{
    var json = JsonNode.Parse(ReadText(p.GetValue(data)!))!.AsObject();
    return Run(p,
        bus => bus.Send(new SaveDocumentRequest(p.GetValue(docArg)!,
            json["slots"]?.AsObject(), json["set"]?.AsObject(), json["props"]?.AsObject(), json["title"]?.GetValue<string>())),
        r => (JsonSerializer.Serialize(r, FileStore.Json), ((SaveDocumentResponse)r).Ok ? 0 : 2));
});

var address = new Argument<string>("address") { Description = "doc#slot.path, doc#props.Name, doc#title or doc" };
Add("get", "Get one field, in token form.", address)
    .SetAction(p => Run(p, bus => bus.Send(new GetFieldRequest(p.GetValue(address)!))));

var value = new Argument<string>("value") { Description = "JSON, or plain text" };
Add("set", "Set one field. Same checks as save.", address, value).SetAction(p =>
{
    var (doc, path) = JsonPaths.Address(p.GetValue(address)!);
    var v = Value(p.GetValue(value)!);
    var request = path switch
    {
        "title" => new SaveDocumentRequest(doc, Title: v.ToString()),
        _ when path.StartsWith("props.") => new SaveDocumentRequest(doc, Props: new JsonObject { [path[6..]] = v }),
        _ => new SaveDocumentRequest(doc, Set: new JsonObject { [path] = v }),
    };
    return Run(p, bus => bus.Send(request), r => (JsonSerializer.Serialize(r, FileStore.Json), ((SaveDocumentResponse)r).Ok ? 0 : 2));
});

// Render
var format = new Option<string>("--format") { DefaultValueFactory = _ => "html", Description = "html, md or agent" };
var output = new Option<string?>("--out") { Description = "Write to this file" };
Add("render", "Render a document for people (html, md) or for the agent (agent).", docArg, format, output).SetAction(p =>
    Run(p, bus => bus.Send(new RenderDocumentRequest(p.GetValue(docArg)!, p.GetValue(format)!)), r =>
    {
        var content = ((RenderDocumentResponse)r).Content;
        if (p.GetValue(output) is not { } file) return (content, 0);
        File.WriteAllText(file, content);
        return ($"wrote {file}", 0);
    }));

// Relations
Add("refs", "Fields of a document that read other documents.", docArg)
    .SetAction(p => Run(p, bus => bus.Send(new RefsRequest(p.GetValue(docArg)!))));
Add("backlinks", "Documents that read this document.", docArg)
    .SetAction(p => Run(p, bus => bus.Send(new BacklinksRequest(p.GetValue(docArg)!))));

var where = new Option<string[]>("--where") { Description = "Filter, for example Status=draft or Effort>2" };
var sort = new Option<string?>("--sort");
var desc = new Option<bool>("--desc");
var limit = new Option<int>("--limit") { DefaultValueFactory = _ => 50 };
Add("view", "A table of the documents of one template.", tplArg, where, sort, desc, limit).SetAction(p =>
    Run(p, bus => bus.Send(new ViewRequest(p.GetValue(tplArg)!, p.GetValue(where), p.GetValue(sort), p.GetValue(desc), p.GetValue(limit))), r =>
    {
        var v = (ViewResponse)r;
        var lines = new[] { string.Join(" | ", v.Columns) }.Concat(v.Rows.Select(row => string.Join(" | ", row.Select(c => c ?? ""))));
        return (string.Join(Environment.NewLine, lines), 0);
    }));
Add("reindex", "Make the index again from the JSON files.")
    .SetAction(p => Run(p, bus => bus.Send(new ReindexRequest())));

return root.Parse(args).Invoke();
