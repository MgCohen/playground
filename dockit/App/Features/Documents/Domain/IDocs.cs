namespace DocKit.Features.Documents.Domain;

using DocKit.Plugins.Cli.Domain;

public interface IDocs {
    IReadOnlyList<string> Find(string idOrTitle);

    Document? Get(string id);

    double? Rollup(string id, string template, string propId);

    string One(string idOrTitle) => Find(idOrTitle) switch {
        [] => throw new DocKitException($"No document '{idOrTitle}'."),
        [var id] => id,
        var ids => throw new DocKitException($"'{idOrTitle}' is ambiguous: {string.Join(", ", ids)}. Use the id."),
    };
}
