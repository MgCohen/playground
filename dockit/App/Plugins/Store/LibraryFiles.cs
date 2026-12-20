using System.Text.Json;
using DocKit.Host;

namespace DocKit.Plugins.Store;

// The records that describe documents: library guide, blocks, templates and page formats.
// Layout: library.json, blocks/<id>/block.json + <format>.mustache, templates/<id>.json, formats/<f>/page.mustache
public sealed class LibraryFiles
{
    readonly string root;

    public string Guide { get; }
    public IReadOnlyDictionary<string, BlockDef> Blocks { get; }
    public IReadOnlyDictionary<string, TemplateDef> Templates { get; }

    public LibraryFiles(StoreFolder folder)
    {
        root = folder.Path;
        var guide = System.IO.Path.Combine(root, "library.json");
        Guide = File.Exists(guide) ? JsonSerializer.Deserialize<LibraryRecord>(File.ReadAllText(guide), JsonText.Options)!.Guide : "";
        Blocks = Directory.EnumerateFiles(System.IO.Path.Combine(root, "blocks"), "block.json", SearchOption.AllDirectories)
            .Select(ReadBlock).ToDictionary(b => b.Id);
        Templates = Directory.EnumerateFiles(System.IO.Path.Combine(root, "templates"), "*.json")
            .Select(f => JsonSerializer.Deserialize<TemplateDef>(File.ReadAllText(f), JsonText.Options)!).ToDictionary(t => t.Id);
    }

    public BlockDef Block(string id) =>
        Blocks.TryGetValue(id, out var b) ? b : throw new DocKitException($"No block '{id}'.");

    public TemplateDef Template(string id) =>
        Templates.TryGetValue(id, out var t) ? t : throw new DocKitException($"No template '{id}'.");

    public string Format(string format)
    {
        var path = System.IO.Path.Combine(root, "formats", format, "page.mustache");
        return File.Exists(path) ? File.ReadAllText(path) : throw new DocKitException($"No format '{format}'.");
    }

    static BlockDef ReadBlock(string file) =>
        JsonSerializer.Deserialize<BlockDef>(File.ReadAllText(file), JsonText.Options)! with { Folder = System.IO.Path.GetDirectoryName(file)! };
}

// library.json: the library guide (the house style for all text).
public sealed record LibraryRecord(string Guide);
