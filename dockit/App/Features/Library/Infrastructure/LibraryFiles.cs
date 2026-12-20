namespace DocKit.Features.Library.Infrastructure;

using DocKit.Features.Library.Domain.Shared;
using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Infrastructure;

public sealed class LibraryFiles {
    public LibraryFiles(StoreFolder folder) {
        var root = folder.Path;
        var guide = Path.Combine(root, "library.json");
        var blocks = Directory.EnumerateFiles(Path.Combine(root, "blocks"), "block.json", SearchOption.AllDirectories)
            .ToDictionary(f => JsonText.Read<BlockDef>(File.ReadAllText(f)), f => Path.GetDirectoryName(f)!);
        Snapshot = new LibrarySnapshot(
            File.Exists(guide) ? JsonText.Read<LibraryRecord>(File.ReadAllText(guide)).Guide : "",
            blocks.Keys.ToDictionary(b => b.Id),
            Directory.EnumerateFiles(Path.Combine(root, "templates"), "*.json")
                .Select(f => JsonText.Read<TemplateDef>(File.ReadAllText(f))).ToDictionary(t => t.Id),
            blocks.SelectMany(kv => Renders(kv.Key.Id, kv.Value)).ToDictionary(),
            Pages(Path.Combine(root, "formats")));
    }

    public LibrarySnapshot Snapshot { get; }

    static IEnumerable<KeyValuePair<string, string>> Renders(string blockId, string folder) =>
        Directory.EnumerateFiles(folder, "*.mustache")
            .Select(f => KeyValuePair.Create($"{blockId}/{Path.GetFileNameWithoutExtension(f)}", File.ReadAllText(f)));

    static Dictionary<string, string> Pages(string formats) => Directory.Exists(formats)
        ? Directory.EnumerateDirectories(formats)
            .Where(d => File.Exists(Path.Combine(d, "page.mustache")))
            .ToDictionary(d => Path.GetFileName(d), d => File.ReadAllText(Path.Combine(d, "page.mustache")))
        : [];
}
