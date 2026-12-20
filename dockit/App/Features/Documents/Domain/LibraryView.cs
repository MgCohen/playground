namespace DocKit.Features.Documents.Domain;

using DocKit.Features.Library.Domain.Shared;
using DocKit.Plugins.Cli.Domain;

public sealed class LibraryView : ILibrary {
    LibrarySnapshot? snapshot;

    public string Guide => Snapshot.Guide;

    public IReadOnlyDictionary<string, BlockDef> Blocks => Snapshot.Blocks;

    public IReadOnlyDictionary<string, TemplateDef> Templates => Snapshot.Templates;

    LibrarySnapshot Snapshot => snapshot ?? throw new InvalidOperationException("The library is not loaded.");

    public void Load(LibrarySnapshot library) => snapshot = library;

    public BlockDef Block(string id) =>
        Blocks.TryGetValue(id, out var block) ? block : throw new DocKitException($"No block '{id}'.");

    public TemplateDef Template(string id) =>
        Templates.TryGetValue(id, out var template) ? template : throw new DocKitException($"No template '{id}'.");

    public string Page(string format) =>
        Snapshot.Pages.GetValueOrDefault(format) ?? throw new DocKitException($"No format '{format}'.");

    public string? Render(string blockId, string format) => Snapshot.Renders.GetValueOrDefault($"{blockId}/{format}");
}
