using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace DocKit.Plugins.Schema;

// Checks the data of one slot against the JSON Schema of its block. Gives one line for each problem.
public sealed class SchemaChecker(SchemaCompiler compiler)
{
    readonly Dictionary<string, JsonSchema> schemas = new();

    public List<string> Check(string blockId, JsonNode? data)
    {
        if (!schemas.TryGetValue(blockId, out var schema))
            schemas[blockId] = schema = JsonSchema.FromText(compiler.Compile(blockId).ToJsonString());

        using var json = JsonDocument.Parse(data?.ToJsonString() ?? "null");
        var result = schema.Evaluate(json.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid) return [];
        return (result.Details ?? [result])
            .SelectMany(d => (d.Errors ?? new Dictionary<string, string>()).Select(e => (Where: d.InstanceLocation.ToString(), Error: e.Value)))
            .Where(e => !e.Error.StartsWith("Some properties"))
            .Select(e => $"{(e.Where is "" or "#" ? "(slot)" : e.Where.TrimStart('#'))}: {e.Error}")
            .Distinct()
            .ToList();
    }
}
