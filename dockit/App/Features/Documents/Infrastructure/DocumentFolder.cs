namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Infrastructure;
using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Cli.Domain;

public sealed class DocumentFolder {
    readonly string folder;
    readonly Dictionary<string, string> paths = [];

    public DocumentFolder(StoreFolder store) {
        folder = Path.Combine(store.Path, "docs");
        Directory.CreateDirectory(folder);
    }

    public static Document Read(string path) => JsonText.Read<Document>(File.ReadAllText(path));

    public IEnumerable<string> Files() => Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories);

    public Document? Load(string id) => PathOf(id) is { } path ? Read(path) : null;

    public string Write(Document doc) {
        var path = PathOf(doc.Id) ?? Path.Combine(folder, doc.Id + ".json");
        File.WriteAllText(path + ".tmp", JsonText.Write(doc) + "\n");
        File.Move(path + ".tmp", path, overwrite: true);
        paths[doc.Id] = path;
        return path;
    }

    public void Delete(string id) {
        if (PathOf(id) is { } path) {
            File.Delete(path);
        }
    }

    string? PathOf(string id) {
        if (paths.TryGetValue(id, out var known) && File.Exists(known)) {
            return known;
        }
        paths.Clear();
        foreach (var file in Files()) {
            paths[Path.GetFileNameWithoutExtension(file)] = file;
        }
        return paths.GetValueOrDefault(id);
    }
}
