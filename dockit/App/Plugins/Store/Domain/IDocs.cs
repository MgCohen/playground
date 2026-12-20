namespace DocKit.Plugins.Store.Domain;

using DocKit.Plugins.Store.Domain.Shared;

public interface IDocs {
    IReadOnlyList<string> Find(string idOrTitle);

    string? Title(string id);

    TemplateDef? TemplateOf(string id);

    PropValue? Prop(string id, string propId);

    string One(string idOrTitle) => Find(idOrTitle) switch {
        [] => throw new DocKitException($"No document '{idOrTitle}'."),
        [var id] => id,
        var ids => throw new DocKitException($"'{idOrTitle}' is ambiguous: {string.Join(", ", ids)}. Use the id."),
    };
}
