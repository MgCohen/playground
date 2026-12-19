using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Schema;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Slices.SaveDocument;

// One save for a full fill or for a patch:
//   Slots  slot id -> all data of the slot (a fill)
//   Set    "slot.path" -> one value (a patch, for example "idea.topics[1].text")
//   Props  property name or id -> value; Title -> a rename
// Each slot is checked alone. A slot that passes is saved; a slot that fails is kept as it was.
public sealed record SaveDocumentRequest(string Doc, JsonObject? Slots = null, JsonObject? Set = null, JsonObject? Props = null, string? Title = null)
    : IRequest<SaveDocumentResponse>;

public sealed record SaveDocumentResponse(string Doc, List<string> Saved, Dictionary<string, List<string>> Errors)
{
    public bool Ok => Errors.Count == 0;
}

public sealed class SaveDocumentHandler(FileStore store, SqliteIndex index, SchemaChecker schema, DocumentEdits edits)
    : IHandler<SaveDocumentRequest, SaveDocumentResponse>
{
    public SaveDocumentResponse Handle(SaveDocumentRequest request)
    {
        var doc = store.Get(edits.Resolve(request.Doc));
        var tpl = store.Template(Doc.Template(doc));
        var saved = new List<string>();
        var errors = new Dictionary<string, List<string>>();

        if (request.Title is { } title) { doc["title"] = title; saved.Add("title"); }

        foreach (var (name, value) in request.Props ?? [])
        {
            var key = "props." + name;
            try
            {
                var def = tpl.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{tpl.Id}'.");
                Doc.Props(doc)[def.Id] = edits.Prop(def, value);
                saved.Add("props." + def.Name);
            }
            catch (DocKitException e) { errors[key] = [e.Message]; }
        }

        var changed = new Dictionary<string, JsonNode?>();
        foreach (var (slot, data) in request.Slots ?? [])
            changed[slot] = data?.DeepClone();
        foreach (var (address, value) in request.Set ?? [])
        {
            var dot = address.IndexOfAny(['.', '[']);
            var slot = dot < 0 ? address : address[..dot];
            var path = dot < 0 ? "" : address[dot..].TrimStart('.');
            if (path == "") { changed[slot] = value?.DeepClone(); continue; }
            var data = changed.GetValueOrDefault(slot) as JsonObject ?? Doc.Slots(doc)[slot]?.DeepClone() as JsonObject ?? new JsonObject();
            try { JsonPaths.Set(data, path, value?.DeepClone()); changed[slot] = data; }
            catch (DocKitException e) { errors[address] = [e.Message]; }
        }

        foreach (var (slot, data) in changed)
        {
            try
            {
                var def = tpl.Slot(slot) ?? throw new DocKitException($"'{slot}' is not a slot of '{tpl.Id}'.");
                var parsed = edits.ParseTokens(def.Block, data);
                var problems = schema.Check(def.Block, parsed);
                if (problems.Count > 0) { errors[slot] = problems; continue; }
                Doc.Slots(doc)[slot] = parsed;
                saved.Add(slot);
            }
            catch (DocKitException e) { errors[slot] = [e.Message]; }
        }

        if (saved.Count > 0) index.Upsert(doc, store.Save(doc));
        return new(Doc.Id(doc), saved, errors);
    }
}
