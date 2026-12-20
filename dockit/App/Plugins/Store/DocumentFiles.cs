using System.Text.Json;
using DocKit.Host;

namespace DocKit.Plugins.Store;

// The documents: one JSON file for each document, named by its id, in any folder under docs/.
public sealed class DocumentFiles
{
    readonly string dir;
    readonly Dictionary<string, string> paths = new();

    public DocumentFiles(StoreFolder folder)
    {
        dir = Path.Combine(folder.Path, "docs");
        Directory.CreateDirectory(dir);
    }

    public IEnumerable<string> Files() => Directory.EnumerateFiles(dir, "*.json", SearchOption.AllDirectories);

    public bool Exists(string id) => PathOf(id) is not null;

    public DocumentRecord? Load(string id) => PathOf(id) is { } path ? Read(path) : null;

    public DocumentRecord Get(string id) => Load(id) ?? throw new DocKitException($"No document '{id}'.");

    public static DocumentRecord Read(string path) => JsonSerializer.Deserialize<DocumentRecord>(File.ReadAllText(path), JsonText.Options)!;

    // Writes a temporary file first, so a failed write keeps the old file.
    public string Save(DocumentRecord doc)
    {
        var id = doc.Id;
        var path = PathOf(id) ?? Path.Combine(dir, id + ".json");
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(doc, JsonText.Options) + "\n");
        File.Move(path + ".tmp", path, overwrite: true);
        paths[id] = path;
        return path;
    }

    string? PathOf(string id)
    {
        if (paths.TryGetValue(id, out var p) && File.Exists(p)) return p;
        paths.Clear();
        foreach (var f in Files()) paths[Path.GetFileNameWithoutExtension(f)] = f;
        return paths.GetValueOrDefault(id);
    }
}
