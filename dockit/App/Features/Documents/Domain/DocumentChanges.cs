namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Domain.Shared;

public sealed class DocumentChanges(ILibrary library, PropValues props, SlotWriter slots) {
    public static PropDef PropOf(TemplateDef template, string name) =>
        template.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{template.Id}'.");

    public SaveResult Apply(DocumentRecord doc, ChangeSet changes) {
        var template = library.Template(doc.Template);
        var result = new SaveResult([], []);
        if (changes.Title is { } title) {
            doc.Title = title;
            result.Saved.Add("title");
        }
        foreach (var (name, values) in changes.Props ?? []) {
            Try(result, "props." + name, () => props.Set(doc, PropOf(template, name), values));
        }
        foreach (var (slot, content) in SlotContents(doc, changes, result.Errors)) {
            var problems = template.Slot(slot) is { } def
                ? slots.Write(doc, def, content)
                : [$"'{slot}' is not a slot of '{template.Id}'."];
            if (problems.Count == 0) {
                result.Saved.Add(slot);
            } else {
                result.Errors[slot] = problems;
            }
        }
        return result;
    }

    static void Try(SaveResult result, string key, Action change) {
        try {
            change();
            result.Saved.Add(key);
        } catch (DocKitException e) {
            result.Errors[key] = [e.Message];
        }
    }

    static Dictionary<string, JsonObject> SlotContents(
        DocumentRecord doc, ChangeSet changes, Dictionary<string, List<string>> errors) {
        var contents = (changes.Slots ?? []).ToDictionary(kv => kv.Key, kv => kv.Value.DeepClone().AsObject());
        foreach (var (address, value) in changes.Set ?? []) {
            var split = address.IndexOfAny(['.', '[']);
            if (split < 0) {
                errors[address] = ["A patch needs a field path, for example idea.title."];
                continue;
            }
            var slot = address[..split];
            var content = contents.GetValueOrDefault(slot)
                ?? doc.Slots.GetValueOrDefault(slot)?.DeepClone().AsObject()
                ?? [];
            try {
                JsonPaths.Set(content, address[split..].TrimStart('.'), value?.DeepClone());
                contents[slot] = content;
            } catch (DocKitException e) {
                errors[address] = [e.Message];
            }
        }
        return contents;
    }
}
