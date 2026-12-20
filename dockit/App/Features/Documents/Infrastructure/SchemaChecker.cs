namespace DocKit.Features.Documents.Infrastructure;

using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using Json.Schema;

public sealed class SchemaChecker(SchemaCompiler compiler) : ISchemaCheck {
    readonly Dictionary<string, JsonSchema> schemas = [];

    public List<string> Check(string blockId, JsonNode? data) {
        if (!schemas.TryGetValue(blockId, out var schema)) {
            schemas[blockId] = schema = JsonSchema.FromText(compiler.Compile(blockId).ToJsonString());
        }
        using var json = JsonDocument.Parse(data?.ToJsonString() ?? "null");
        var result = schema.Evaluate(json.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid) {
            return [];
        }
        return [.. (result.Details ?? [result])
            .Where(d => !d.EvaluationPath.ToString().Contains("/anyOf/", StringComparison.Ordinal))
            .SelectMany(d => (d.Errors ?? new Dictionary<string, string>())
                .Select(e => (Where: d.InstanceLocation.ToString(), Error: e.Value)))
            .Where(e => !e.Error.StartsWith("Some properties", StringComparison.Ordinal))
            .Select(e => $"{(e.Where is "" or "#" ? "(slot)" : e.Where.TrimStart('#'))}: {e.Error}")
            .Distinct()];
    }
}
