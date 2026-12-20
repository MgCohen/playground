namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Features.Documents.Domain;

public sealed class DocLookup(DocumentFolder folder, IndexQueries index) : IDocs {
    public IReadOnlyList<string> Find(string idOrTitle) =>
        folder.Load(idOrTitle) is not null ? [idOrTitle] : index.FindByTitle(idOrTitle);

    public Document? Get(string id) => folder.Load(id);

    public double? Rollup(string id, string template, string propId) => index.Stored(id, template, propId) as double?;
}
