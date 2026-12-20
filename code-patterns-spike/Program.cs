using CodePatterns;

if (args.Length == 0)
{
    Console.WriteLine("Usage: patterns <spec.json> [output folder]");
    return 1;
}

Spec spec;
Draft draft;
IReadOnlyList<GeneratedFile> files;
try
{
    spec = Spec.Load(args[0]);
    draft = new Composer(Catalog.All).Compose(spec);
    files = Renderer.Render(spec, draft);
}
catch (InvalidOperationException error)
{
    Console.WriteLine(error.Message);
    return 1;
}

Console.WriteLine($"Composed {spec.Feature} from {string.Join(" + ", spec.Patterns)}");
foreach (var line in draft.Lines)
{
    Console.WriteLine($"  {line.Pattern,-8} -> {line.Part + "." + line.Slot,-15} {line.Text}");
}

var output = args.Length > 1 ? args[1] : Path.Combine("out", spec.Feature);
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
foreach (var file in files)
{
    File.WriteAllText(Path.Combine(output, file.Name), file.Text);
    Console.WriteLine($"Wrote {Path.Combine(output, file.Name)}");
}
return 0;
