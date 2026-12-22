namespace AppHosting.Hosts;

using System.Text.Json;
using System.Text.Json.Nodes;

// One input line: {"id": 1, "operation": "calc/add", "values": {"a": 1, "b": 2}}.
// One output line: {"id": 1, "ok": true, "value": 3} or {"id": 1, "ok": false, "error": {"code", "message"}}.
// The operation "$operations" lists the operations.
static class PipeProtocol {
    public const string ListOperation = "$operations";

    public static async Task<string> AnswerAsync(string line, IOperationChannel channel, CancellationToken ct) {
        JsonElement? id = null;
        JsonObject answer;
        try {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            id = root.TryGetProperty("id", out var given) ? given.Clone() : null;
            var name = root.TryGetProperty("operation", out var operation) ? operation.GetString() ?? "" : "";
            if (name == ListOperation) {
                answer = Ok(id, new JsonArray([.. channel.Operations.Select(o => (JsonNode)OperationJson.Describe(o))]));
            } else {
                var values = OperationJson.Values(root.TryGetProperty("values", out var found) ? found : null);
                var result = await channel.SendAsync(new Operation(name, values), ct).ConfigureAwait(false);
                answer = result.Error is { } error ? Failed(id, error) : Ok(id, OperationJson.Value(result.Value));
            }
        } catch (JsonException e) {
            answer = Failed(id, Errors.Of(Errors.NotValid, $"The line is not a JSON object: {e.Message}"));
        }
        return answer.ToJsonString(OperationJson.Options);
    }

    static JsonObject Ok(JsonElement? id, JsonNode? value) => new() { ["id"] = Id(id), ["ok"] = true, ["value"] = value };

    static JsonObject Failed(JsonElement? id, Error error) =>
        new() { ["id"] = Id(id), ["ok"] = false, ["error"] = OperationJson.Error(error) };

    static JsonNode? Id(JsonElement? id) => id is { } value ? JsonNode.Parse(value.GetRawText()) : null;
}
