namespace AppHosting.Hosts;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

// MCP over stdio (or over two streams, for tests). Each operation is one MCP tool (see McpTools).
// The end of the session stops the app.
public class McpHost : AppHost {
    readonly HostLoop loop = new();
    readonly Stream? input;
    readonly Stream? output;
    McpServer? server;

    public McpHost(Stream? input = null, Stream? output = null) {
        this.input = input;
        this.output = output;
    }

    // The MCP host reads no arguments.
    protected override void Configure(string[] args) {
    }

    protected virtual string ServerName => "apphost";

    protected override void Start(AppStop stop) {
        var logs = Services!.GetService<ILoggerFactory>();
        ITransport transport = input is not null && output is not null
            ? new StreamServerTransport(input, output, ServerName, logs)
            : new StdioServerTransport(ServerName, logs);
        server = McpServer.Create(transport, McpTools.Options(ServerName, Channel), logs, Services);
        if (input is null) {
            loop.ListenForSignals(() => stop.Request());
        }
        loop.Run(async ct => {
            try {
                await server.RunAsync(ct).ConfigureAwait(false);
            } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
                return;
            }
            stop.Request(0);
        });
    }

    protected override void Stop() {
        loop.Stop();
        server?.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
