namespace AppHosting.Hosts.Mcp;

using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

// MCP over stdio (or over two streams, for tests). Each operation is one MCP tool: the tool name is the operation
// name with '_' for '/', and the input schema comes from the operation metadata. The end of the session stops the app.
public class McpHost : AppHost {
    readonly CancellationTokenSource cancel = new();
    readonly Stream? input;
    readonly Stream? output;
    McpServer? server;
    StopSignals? signals;
    Task? work;

    public McpHost(Stream? input = null, Stream? output = null) : base([]) {
        this.input = input;
        this.output = output;
    }

    protected virtual string ServerName => "apphost";

    protected override void Start(AppStop stop) {
        var services = Services!;
        var logs = services.GetService<ILoggerFactory>();
        ITransport transport = input is not null && output is not null
            ? new StreamServerTransport(input, output, ServerName, logs)
            : new StdioServerTransport(ServerName, logs);
        var options = new McpServerOptions {
            ServerInfo = new Implementation { Name = ServerName, Version = "0.1.0" },
            Handlers = new McpServerHandlers {
                ListToolsHandler = (_, _) => ValueTask.FromResult(new ListToolsResult { Tools = [.. Operations.Select(ToolOf)] }),
                CallToolHandler = (request, ct) => CallAsync(request.Params, ct),
            },
        };
        server = McpServer.Create(transport, options, logs, services);
        signals = input is null ? StopSignals.Listen(stop) : null;
        work = Task.Run(async () => {
            try {
                await server.RunAsync(cancel.Token).ConfigureAwait(false);
            } catch (OperationCanceledException) when (cancel.IsCancellationRequested) {
                return;
            }
            stop.Request(0);
        });
    }

    protected override void Stop() {
        signals?.Dispose();
        cancel.Cancel();
        try {
            work?.GetAwaiter().GetResult();
        } catch (OperationCanceledException) {
        }
        server?.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    static Tool ToolOf(OperationInfo operation) => new() {
        Name = AppHosting.OperationNames.Tool(operation.Name),
        Description = operation.Description,
        InputSchema = JsonSerializer.SerializeToElement(OperationJson.Schema(operation)),
    };

    async ValueTask<CallToolResult> CallAsync(CallToolRequestParams? request, CancellationToken ct) {
        var name = AppHosting.OperationNames.FromTool(OperationNames, request?.Name ?? "");
        var arguments = request?.Arguments is { } given ? JsonSerializer.SerializeToElement(given) : (JsonElement?)null;
        var result = await SendAsync(new Operation(name, OperationJson.Values(arguments)), ct).ConfigureAwait(false);
        if (result.Error is { } error) {
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = $"{error.Code}: {error.Message}" }] };
        }
        var value = OperationJson.Value(result.Value);
        return new CallToolResult {
            Content = [new TextContentBlock { Text = value?.ToJsonString(OperationJson.Options) ?? "" }],
            StructuredContent = value is System.Text.Json.Nodes.JsonObject ? JsonSerializer.SerializeToElement(value) : null,
        };
    }
}
