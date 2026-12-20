using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Documents.Slices.GetField;

// Reads one field by its address "doc#slot.path", "doc#props.Name" or "doc#title". "doc" alone gives the file.
// Text comes back in token form, so the agent can edit it and save it again. Shows is what a reader sees.
public sealed record GetFieldRequest(string Address) : IRequest<GetFieldResponse>;

public sealed record GetFieldResponse(string Address, JsonNode? Value, string? Shows);

public sealed class GetFieldHandler(LibraryFiles library, DocumentFiles files, Tokens tokens, Resolver resolver, IDocs docs)
    : IHandler<GetFieldRequest, GetFieldResponse>
{
    public GetFieldResponse Handle(GetFieldRequest request)
    {
        var (docRef, path) = JsonPaths.Address(request.Address);
        var doc = files.Get(docs.One(docRef));
        if (path == "") return new(request.Address, JsonSerializer.SerializeToNode(doc, JsonText.Options), null);
        if (path == "title") return new(request.Address, doc.Title, null);
        if (path.StartsWith("props.")) return Prop(request.Address, doc, path[6..]);

        var content = JsonPaths.Get(JsonSerializer.SerializeToNode(doc.Slots), path);
        return content is JsonObject || content is null || content is JsonArray a && a.Any(x => x is JsonObject o && o["$ref"] is null)
            ? new(request.Address, content?.DeepClone(), null)
            : Text(request.Address, RichText.From(content)!);
    }

    GetFieldResponse Prop(string address, DocumentRecord doc, string name)
    {
        var def = library.Template(doc.Template).Prop(name) ?? throw new DocKitException($"No property '{name}'.");
        var value = docs.Prop(doc.Id, def.Id);
        if (value?.Number is { } n) return new(address, n.ToString(CultureInfo.InvariantCulture), null);
        if (def.Type == "link") return new(address, resolver.Show(value), null);
        return value?.Text is { } text ? Text(address, text) : new(address, null, null);
    }

    GetFieldResponse Text(string address, RichText text)
    {
        var value = tokens.Unparse(text);
        var shows = resolver.Show(text);
        return new(address, value, shows == value ? null : shows);
    }
}
