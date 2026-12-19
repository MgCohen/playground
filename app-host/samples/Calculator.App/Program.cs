using AppHosting;
using AppHosting.Hosts.Cli;
using AppHosting.Hosts.Mcp;
using AppHosting.Hosts.Web;
using Calculator.App;

// Pick the host: "pipe", "mcp", "web [--urls ...]", else the console host with the operation words.
AppHost host = args switch {
    ["pipe", ..] => new PipeHost(),
    ["mcp", ..] => new McpHost(),
    ["web", .. var rest] => new WebHost(rest),
    _ => new ConsoleHost(args),
};
return await CalculatorApp.Builder(host).Run();
