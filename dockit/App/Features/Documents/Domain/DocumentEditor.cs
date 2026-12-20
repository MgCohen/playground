namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;
using DocKit.Plugins.Cli.Domain;

public sealed class DocumentEditor(ILibrary library, PropValues props, SlotWriter slots) {
    const string PropPrefix = "props.";

    public SaveResult Apply(Document doc, JsonObject changes) {
        var template = library.Template(doc.Template);
        var result = new SaveResult([], []);
        foreach (var (path, value) in changes) {
            if (path == "title") {
                doc.Rename(value?.ToString() ?? throw new DocKitException("A title needs a value."));
                result.Saved.Add(path);
            } else if (path.StartsWith(PropPrefix, StringComparison.Ordinal)) {
                result.Add(path, Errors(() => props.Set(doc, PropOf(template, path[PropPrefix.Length..]), value)));
            }
        }
        foreach (var (slot, content) in SlotContents(doc, changes, result)) {
            result.Add(slot, template.Slot(slot) is { } def
                ? slots.Write(doc, def, content)
                : [$"'{slot}' is not a slot of '{template.Id}'."]);
        }
        return result;
    }

    static PropDef PropOf(TemplateDef template, string name) =>
        template.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{template.Id}'.");

    static List<string> Errors(Action change) {
        try {
            change();
            return [];
        } catch (DocKitException e) {
            return [e.Message];
        }
    }

    static Dictionary<string, JsonObject> SlotContents(Document doc, JsonObject changes, SaveResult result) {
        var contents = new Dictionary<string, JsonObject>();
        foreach (var (path, value) in changes) {
            if (path == "title" || path.StartsWith(PropPrefix, StringComparison.Ordinal)) {
                continue;
            }
            var split = path.IndexOfAny(['.', '[']);
            var slot = split < 0 ? path : path[..split];
            if (split < 0 && value is not JsonObject) {
                result.Errors[slot] = ["A slot needs an object."];
                continue;
            }
            var content = split < 0
                ? value!.DeepClone().AsObject()
                : contents.GetValueOrDefault(slot) ?? doc.Draft(slot);
            var errors = split < 0
                ? []
                : Errors(() => JsonPaths.Set(content, path[split..].TrimStart('.'), value?.DeepClone()));
            if (errors.Count > 0) {
                result.Errors[path] = errors;
            } else {
                contents[slot] = content;
            }
        }
        return contents;
    }
}
