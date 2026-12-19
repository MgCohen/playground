using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Host;

namespace DocKit.Plugins.Store;

// The JSON files are the source of truth. Layout of the store folder:
//   library.json, blocks/<id>/block.json + <format>.mustache, templates/<id>.json,
//   formats/<format>/page.mustache, docs/**/<id>.json
public sealed class FileStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    readonly Dictionary<string, string> paths = new();

    public string Root { get; }
    public string LibraryGuide { get; }
    public Dictionary<string, BlockDef> Blocks { get; } = new();
    public Dictionary<string, TemplateDef> Templates { get; } = new();

    public FileStore(string root)
    {
        Root = Path.GetFullPath(root);
        if (!Directory.Exists(Root)) throw new DocKitException($"No store folder '{Root}'.");
        Directory.CreateDirectory(DocsDir);

        var lib = Path.Combine(Root, "library.json");
        LibraryGuide = File.Exists(lib) ? JsonNode.Parse(File.ReadAllText(lib))?["guide"]?.GetValue<string>() ?? "" : "";

        foreach (var f in Directory.EnumerateFiles(Path.Combine(Root, "blocks"), "block.json", SearchOption.AllDirectories))
        {
            var o = JsonNode.Parse(File.ReadAllText(f))!.AsObject();
            var id = o["id"]!.GetValue<string>();
            Blocks[id] = new BlockDef(id, o["schema"]!.AsObject(), o["guide"]?.AsObject() ?? new JsonObject(), Path.GetDirectoryName(f)!);
        }
        foreach (var f in Directory.EnumerateFiles(Path.Combine(Root, "templates"), "*.json"))
        {
            var t = JsonSerializer.Deserialize<TemplateDef>(File.ReadAllText(f), Json)!;
            Templates[t.Id] = t;
        }
    }

    public string DocsDir => Path.Combine(Root, "docs");

    public TemplateDef Template(string id) =>
        Templates.TryGetValue(id, out var t) ? t : throw new DocKitException($"No template '{id}'.");

    public BlockDef Block(string id) =>
        Blocks.TryGetValue(id, out var b) ? b : throw new DocKitException($"No block '{id}'.");

    public string Format(string format)
    {
        var path = Path.Combine(Root, "formats", format, "page.mustache");
        return File.Exists(path) ? File.ReadAllText(path) : throw new DocKitException($"No format '{format}'.");
    }

    // The file name is the id. A file can move to any folder under docs/.
    public IEnumerable<string> DocFiles() =>
        Directory.EnumerateFiles(DocsDir, "*.json", SearchOption.AllDirectories);

    public string? PathOf(string id)
    {
        if (paths.TryGetValue(id, out var p) && File.Exists(p)) return p;
        paths.Clear();
        foreach (var f in DocFiles()) paths[Path.GetFileNameWithoutExtension(f)] = f;
        return paths.GetValueOrDefault(id);
    }

    public bool Exists(string id) => PathOf(id) is not null;

    public JsonObject? Load(string id)
    {
        var path = PathOf(id);
        return path is null ? null : JsonNode.Parse(File.ReadAllText(path))!.AsObject();
    }

    public JsonObject Get(string id) => Load(id) ?? throw new DocKitException($"No document '{id}'.");

    public IEnumerable<JsonObject> All() => DocFiles().Select(f => JsonNode.Parse(File.ReadAllText(f))!.AsObject());

    public string Save(JsonObject doc)
    {
        var id = Doc.Id(doc);
        var path = PathOf(id) ?? Path.Combine(DocsDir, id + ".json");
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, doc.ToJsonString(Json) + "\n");
        File.Move(tmp, path, overwrite: true);
        paths[id] = path;
        return path;
    }
}
