using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Slices.SaveDocument;

// One save for a full fill or for a patch:
//   Slots  slot id -> all data of the slot (a fill)
//   Set    "slot.path" -> one value (a patch, for example "idea.topics[1].text")
//   Props  property name or id -> value; Title -> a rename
// Each slot is checked alone. A slot that passes is saved; a slot that fails keeps its old data.
public sealed record SaveDocumentRequest(string Doc, JsonObject? Slots = null, JsonObject? Set = null, JsonObject? Props = null, string? Title = null)
    : IRequest<SaveDocumentResponse>;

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
        var tpl = library.Template(Doc.Template(doc));
        var saved = new List<string>();
        var errors = new Dictionary<string, List<string>>();

        void Try(string key, Action write)
        {
            try { write(); saved.Add(key); }
            catch (DocKitException e) { errors[key] = [e.Message]; }
        }

        if (request.Title is { } title) Try("title", () => doc["title"] = title);

        foreach (var (name, value) in request.Props ?? [])
            Try("props." + name, () =>
            {
                var def = tpl.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{tpl.Id}'.");
                Doc.Props(doc)[def.Id] = props.Convert(def, value);
            });

        foreach (var (slot, data) in SlotChanges.From(doc, request.Slots, request.Set, errors))
        {
            var problems = tpl.Slot(slot) is { } def ? slots.Write(doc, def, data) : [$"'{slot}' is not a slot of '{tpl.Id}'."];
            if (problems.Count == 0) saved.Add(slot); else errors[slot] = problems;
        }

        if (saved.Count > 0) index.Update(doc, files.Save(doc));
        return new(Doc.Id(doc), saved, errors);
    }
}
