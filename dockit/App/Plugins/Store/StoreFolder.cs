using DocKit.Host;

namespace DocKit.Plugins.Store;

// The root folder of one store.
public sealed record StoreFolder
{
    public string Path { get; }

    public StoreFolder(string path)
    {
        Path = System.IO.Path.GetFullPath(path);
        if (!Directory.Exists(Path)) throw new DocKitException($"No store folder '{Path}'.");
    }
}
