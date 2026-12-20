namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Domain;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;

public sealed class LibraryFiles : ILibrary {
    readonly string root;
    readonly Dictionary<string, string> folders = [];

    public LibraryFiles(StoreFolder folder) {
        root = folder.Path;
        var guide = Path.Combine(root, "library.json");
        Guide = File.Exists(guide) ? JsonText.Read<LibraryRecord>(File.ReadAllText(guide)).Guide : "";
        var blocks = Directory.EnumerateFiles(Path.Combine(root, "blocks"), "block.json", SearchOption.AllDirectories);
        Blocks = blocks.Select(ReadBlock).ToDictionary(b => b.Id);
        Templates = Directory.EnumerateFiles(Path.Combine(root, "templates"), "*.json")
            .Select(f => JsonText.Read<TemplateDef>(File.ReadAllText(f))).ToDictionary(t => t.Id);
    }

    public string Guide { get; }

    public IReadOnlyDictionary<string, BlockDef> Blocks { get; }

    public IReadOnlyDictionary<string, TemplateDef> Templates { get; }

    public BlockDef Block(string id) =>
        Blocks.TryGetValue(id, out var block) ? block : throw new DocKitException($"No block '{id}'.");

    public TemplateDef Template(string id) =>
        Templates.TryGetValue(id, out var template) ? template : throw new DocKitException($"No template '{id}'.");

    public string Page(string format) =>
        TextOf(Path.Combine(root, "formats", format, "page.mustache"))
        ?? throw new DocKitException($"No format '{format}'.");

    public string? Render(string blockId, string format) =>
        folders.TryGetValue(blockId, out var folder) ? TextOf(Path.Combine(folder, format + ".mustache")) : null;

    static string? TextOf(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

    BlockDef ReadBlock(string file) {
        var block = JsonText.Read<BlockDef>(File.ReadAllText(file));
        folders[block.Id] = Path.GetDirectoryName(file)!;
        return block;
    }
}
