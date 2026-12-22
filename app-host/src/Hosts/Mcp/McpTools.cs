namespace AppHosting.Hosts;

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

// Operations as MCP tools: the tool name is the operation name with '_' for '/', and the input schema comes
// from the operation metadata, and the effect gives the tool hints (read only, destructive). A failed operation gives a tool result with IsError.
static class McpTools {
    public static McpServerOptions Options(string name, IOperationChannel channel) => new() {
        ServerInfo = new Implementation { Name = name, Version = "0.1.0" },
        Handlers = new McpServerHandlers {
            ListToolsHandler = (_, _) => ValueTask.FromResult(new ListToolsResult { Tools = [.. channel.Operations.Select(ToolOf)] }),
            CallToolHandler = (request, ct) => CallAsync(request.Params, channel, ct),
        },
    };

    static Tool ToolOf(OperationInfo operation) => new() {
        Name = OperationNames.Tool(operation.Name),
        Description = operation.Description,
        InputSchema = JsonSerializer.SerializeToElement(OperationJson.Schema(operation)),
        Annotations = new ToolAnnotations {
            ReadOnlyHint = operation.Effect == Effect.Read,
            DestructiveHint = operation.Effect == Effect.Delete,
        },
    };

    static async ValueTask<CallToolResult> CallAsync(CallToolRequestParams? request, IOperationChannel channel, CancellationToken ct) {
        var name = OperationNames.FromTool(channel.Names, request?.Name ?? "");
        var arguments = request?.Arguments is { } given ? JsonSerializer.SerializeToElement(given) : (JsonElement?)null;
        var result = await channel.SendAsync(new Operation(name, OperationJson.Values(arguments)), ct).ConfigureAwait(false);
        if (result.Error is { } error) {
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = $"{error.Code}: {error.Message}" }] };
        }
        var value = OperationJson.Value(result.Value);
        return new CallToolResult {
            Content = [new TextContentBlock { Text = value?.ToJsonString(OperationJson.Options) ?? "" }],
            StructuredContent = value is JsonObject ? JsonSerializer.SerializeToElement(value) : null,
        };
    }
}
