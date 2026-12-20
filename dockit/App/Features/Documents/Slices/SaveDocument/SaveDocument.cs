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
