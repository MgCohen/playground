namespace DocKit.Plugins.Store.Infrastructure;

using DocKit.Plugins.Store.Domain;

public sealed record StoreFolder {
    public StoreFolder(string path) {
        Path = System.IO.Path.GetFullPath(path);
        if (!Directory.Exists(Path)) {
            throw new DocKitException($"No store folder '{Path}'.");
        }
    }

    public string Path { get; }

    public static StoreFolder Of(string? option) =>
        new(option ?? Environment.GetEnvironmentVariable("DOCKIT_STORE") ?? "store");
}
