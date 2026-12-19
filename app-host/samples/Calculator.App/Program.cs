using AppHosting;
using AppHosting.Hosts;
using Calculator.App;

// The entry selects the host at run time: "--host <name>" or APPHOST_HOST, else the first host (console).
// An entry with one host gives it directly: AppBuilder<CalculatorApp>.WithHost(new McpHost()).Run().
var host = new HostSelector(args)
    .Add("console", rest => new ConsoleHost(rest))
    .Add("pipe", _ => new PipeHost())
    .Add("web", rest => new WebHost(rest))
    .Add("mcp", _ => new McpHost())
    .Select();
return await AppBuilder<CalculatorApp>.WithHost(host).Run();
