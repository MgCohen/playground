namespace AppHosting.Hosts.Cli;

using System.Text.Json;
using System.Text.Json.Nodes;

// JSON lines in, JSON lines out. One input line: {"id": 1, "operation": "calc/add", "values": {"a": 1, "b": 2}}.
// One output line: {"id": 1, "ok": true, "value": 3} or {"id": 1, "ok": false, "error": {"code", "message"}}.
// The operation "$operations" lists the operations. The end of the input stops the app with exit code 0.
public class PipeHost : AppHost {
    public const string ListOperation = "$operations";

    readonly CancellationTokenSource cancel = new();
    readonly TextReader input;
    readonly TextWriter output;
    StopSignals? signals;
    Task? work;

    public PipeHost(TextReader? input = null, TextWriter? output = null) : base([]) {
        this.input = input ?? System.Console.In;
        this.output = output ?? System.Console.Out;
    }

    protected override void Start(AppStop stop) {
        signals = StopSignals.Listen(stop);
        work = Task.Run(() => ReadAsync(stop));
    }

    protected override void Stop() {
        signals?.Dispose();
        cancel.Cancel();
        try {
            work?.GetAwaiter().GetResult();
        } catch (OperationCanceledException) {
        }
    }

    async Task ReadAsync(AppStop stop) {
        while (await input.ReadLineAsync(cancel.Token).ConfigureAwait(false) is { } line) {
            if (string.IsNullOrWhiteSpace(line)) {
                continue;
            }
            var answer = await AnswerAsync(line).ConfigureAwait(false);
            await output.WriteLineAsync(answer.ToJsonString(OperationJson.Options)).ConfigureAwait(false);
            await output.FlushAsync(cancel.Token).ConfigureAwait(false);
        }
        stop.Request(0);
    }

    async Task<JsonObject> AnswerAsync(string line) {
        JsonElement? id = null;
        try {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            id = root.TryGetProperty("id", out var given) ? given.Clone() : null;
            var name = root.TryGetProperty("operation", out var operation) ? operation.GetString() ?? "" : "";
            if (name == ListOperation) {
                return Answer(id, new JsonArray([.. Operations.Select(o => (JsonNode)OperationJson.Describe(o))]));
            }
            var values = OperationJson.Values(root.TryGetProperty("values", out var given2) ? given2 : null);
            var result = await SendAsync(new Operation(name, values), cancel.Token).ConfigureAwait(false);
            return result.Error is { } error ? Failed(id, error) : Answer(id, OperationJson.Value(result.Value));
        } catch (JsonException e) {
            return Failed(id, Errors.Of(Errors.NotValid, $"The line is not a JSON object: {e.Message}"));
        }
    }

    static JsonObject Answer(JsonElement? id, JsonNode? value) =>
        new() { ["id"] = Id(id), ["ok"] = true, ["value"] = value };

    static JsonObject Failed(JsonElement? id, Error error) =>
        new() { ["id"] = Id(id), ["ok"] = false, ["error"] = OperationJson.Error(error) };

    static JsonNode? Id(JsonElement? id) => id is { } value ? JsonNode.Parse(value.GetRawText()) : null;
}
