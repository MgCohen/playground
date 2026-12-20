using PromptToSpec;

if (args.Length == 0)
{
    Console.WriteLine("Usage: prompt-to-spec <intent.json | \"free text prompt\"> [spec.json] [namespace]");
    return 1;
}

var isIntentFile = args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase);
var intent = isIntentFile ? Intent.Load(args[0]) : null;
var feature = intent?.Describe() ?? $"- request: {args[0]}";
var space = args.Length > 2 ? args[2] : "Demo";

var catalog = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "patterns.json"));
var selection = Selector.Select(feature, catalog);
var name = intent?.Name ?? selection.Name;
var words = name.Split(name.Where(c => !char.IsLetterOrDigit(c)).ToArray(), StringSplitOptions.RemoveEmptyEntries);
var featureName = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
var output = args.Length > 1 ? args[1] : Path.Combine("specs", isIntentFile ? Path.GetFileName(args[0]) : featureName.ToLowerInvariant() + ".json");
var spec = new Spec(featureName, space, selection.Reply, selection.Patterns);

foreach (var gap in selection.Unmatched)
{
    Console.WriteLine($"  unmatched: {gap}");
}
if (spec.Patterns.Count == 0)
{
    Console.WriteLine($"{featureName}: no pattern fits. Wrote no spec.");
    return 1;
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
spec.Save(output);

Console.WriteLine($"{featureName}: {string.Join(" + ", spec.Patterns)}, reply \"{spec.Reply}\"");
Console.WriteLine($"Wrote {output}");
return 0;
