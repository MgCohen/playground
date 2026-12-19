using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Slices.GetField;

// Reads one field by its address "doc#slot.path", "doc#props.Name" or "doc#title". "doc" alone gives the file.
// Text comes back in token form, so the agent can edit it and save it again.
public sealed record GetFieldRequest(string Address) : IRequest<GetFieldResponse>;

public sealed record GetFieldResponse(string Address, JsonNode? Value, string? Shows);

public sealed class GetFieldHandler(FileStore store, DocumentEdits edits, Tokens tokens, Resolver resolver, IDocs docs)
    : IHandler<GetFieldRequest, GetFieldResponse>
{
    public GetFieldResponse Handle(GetFieldRequest request)
    {
        var (docRef, path) = JsonPaths.Address(request.Address);
        var id = edits.Resolve(docRef);
        var doc = store.Get(id);
        if (path == "") return new(request.Address, doc, null);

        JsonNode? raw;
        if (path == "title") raw = Doc.Title(doc);
        else if (path.StartsWith("props."))
        {
            var def = store.Template(Doc.Template(doc)).Prop(path[6..]) ?? throw new DocKitException($"No property '{path[6..]}'.");
            raw = docs.Prop(id, def.Id);
        }
        else raw = JsonPaths.Get(Doc.Slots(doc), path);

        return raw switch
        {
            JsonValue or JsonArray { Count: > 0 } when IsText(raw) => new(request.Address, tokens.Unparse(raw), resolver.Show(raw)),
            JsonObject l when l["$link"] is not null => new(request.Address, raw.DeepClone(), resolver.Show(raw)),
            _ => new(request.Address, raw?.DeepClone(), null),
        };
    }

    static bool IsText(JsonNode? n) => n is JsonValue || n is JsonArray a && a.All(p => p is JsonValue || p is JsonObject o && o["$ref"] is not null);
}
