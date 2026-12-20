using System.Text.Json;
using OperationPatterns;

if (args.Length == 0)
{
    Console.WriteLine("Usage: patterns2 <spec.json> [output folder]");
    Console.WriteLine("       patterns2 --catalog");
    return 1;
}

try
{
    if (args is ["--catalog"])
    {
        var entries = Catalog.All.Values.Select(pattern => new { name = pattern.Name, summary = pattern.Summary, needs = pattern.Needs, gives = pattern.Gives });
        Console.WriteLine(JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    var spec = Spec.Load(args[0]);
    var model = new Composer(Catalog.All).Compose(spec);
    var rendered = Renderer.Render(model);

    Console.WriteLine($"Composed {spec.Feature} from {string.Join(" + ", spec.Patterns)}");
    foreach (var line in rendered.Trace)
    {
        Console.WriteLine(line);
    }

    var output = Path.GetRelativePath(".", args.Length > 1 ? args[1] : Path.Combine("out", spec.Feature));
    if (Directory.Exists(output) && Directory.GetFiles(output, "*.csproj").Any(project => Path.GetFileName(project) != "Generated.csproj"))
    {
        Console.WriteLine($"'{output}' holds another project. Use an empty folder or 'out/'.");
        return 1;
    }
    Directory.CreateDirectory(output);
    foreach (var old in Directory.GetFiles(output, "*.cs"))
    {
        File.Delete(old);
    }
    foreach (var file in rendered.Files)
    {
        File.WriteAllText(Path.Combine(output, file.Name), file.Text);
        Console.WriteLine($"Wrote {Path.Combine(output, file.Name)}");
    }
    return 0;
}
catch (InvalidOperationException error)
{
    Console.WriteLine(error.Message);
    return 1;
}
catch (Exception error)
{
    Console.WriteLine($"{error.GetType().Name}: {error.Message}");
    return 1;
}
