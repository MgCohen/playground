namespace DocKit.Plugins.Store.Infrastructure;

using DocKit.Plugins.Store.Domain;

public sealed class DocumentFiles {
    readonly string folder;
    readonly Dictionary<string, string> paths = [];

    public DocumentFiles(StoreFolder store) {
        folder = Path.Combine(store.Path, "docs");
        Directory.CreateDirectory(folder);
    }

    public static DocumentRecord Read(string path) => JsonText.Read<DocumentRecord>(File.ReadAllText(path));

    public IEnumerable<string> Files() => Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories);

    public bool Exists(string id) => PathOf(id) is not null;

    public DocumentRecord? Load(string id) => PathOf(id) is { } path ? Read(path) : null;

    public DocumentRecord Get(string id) => Load(id) ?? throw new DocKitException($"No document '{id}'.");

    public string Save(DocumentRecord doc) {
        var path = PathOf(doc.Id) ?? Path.Combine(folder, doc.Id + ".json");
        File.WriteAllText(path + ".tmp", JsonText.Write(doc) + "\n");
        File.Move(path + ".tmp", path, overwrite: true);
        paths[doc.Id] = path;
        return path;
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
