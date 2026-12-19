# AppHost

A spike of a host-agnostic entry point for any app or library. Select a host (console, pipe, web, MCP, local), bind the operations with a descriptor, add your services, and run. The library does not change.

The plan and the design decisions: [AppHost: analysis and spike plan](https://claude.ai/artifact/Jzfr5sivM1wZuSxzEUQtQb). The source of the design is the host and app builder of `vsa-template` (`src/framework/Kernel`, `src/framework/Hosts`).

## Use

```csharp
// The app: one composition hook, the same on each host
public class CalculatorApp : App {
    protected override void Compose(AppComposition app) {
        app.Services.AddSingleton<Calculator>();          // custom initialization
        app.AddOperations<CalculatorOperations>();        // descriptor
    }
}

// A descriptor for a library that knows nothing of AppHost
public sealed class CalculatorOperations : IOperationSource {
    public void Describe(OperationSet set) => set
        .Add("calc/add", "Adds two numbers.", (Calculator c, double a, double b) => c.Add(a, b));
}
```

The entry selects the host. Three ways to integrate it:

```csharp
// 1. One host, fixed in the entry (for example an MCP server, or a Unity shell with LocalHost)
return await AppBuilder<CalculatorApp>.WithHost(new McpHost()).Run();

// 2. The host at run time: "--host <name>", else APPHOST_HOST, else the first host
var host = new HostSelector(args)
    .Add("console", rest => new ConsoleHost(rest))
    .Add("mcp", _ => new McpHost())
    .Select();
return await AppBuilder<CalculatorApp>.WithHost(host).Run();

// 3. A holder of the app (Unity shell, test) needs only the app
var app = AppBuilder<CalculatorApp>.WithHost(new LocalHost()).Run();
var result = await app.SendAsync(Operation.Of("calc/add", ("a", "2"), ("b", "3")));
app.Stop();
```

## Message path

```text
holder of App ── app.SendAsync ──┐
transport → host subclass ───────┤
                                 ▼
          base AppHost routing: state check, scope, send count
          → IOperationConverter (Operation → message) → Bus → stages → handler → library
```

| Layer | Has |
|---|---|
| `AppBuilder<TApp>` | Execution root: host, container, extra steps; calls the composition hook of the app |
| `App` | Lifecycle (start, state, stop, exit code), the composition hook `Compose`, and `SendAsync`, which forwards to the host |
| `AppHost` (abstract) | Services, arguments, routing; gives `IOperationChannel` to its subclass |
| Host subclass | Transport only; its parts are internal services of its project |

## Projects

| Folder | Content |
|---|---|
| `src/AppHosting/` | Core: app, builder, base host, `LocalHost`, `HostSelector`, `HostLoop`, operations, descriptors, bus, and the shared parser, names, binder, JSON, errors, signals |
| `src/AppHosting.Console/` | `ConsoleHost`: `ConsoleCommand` (parse), `ConsoleOutput` (write) |
| `src/AppHosting.Pipe/` | `PipeHost`: `PipeProtocol` (JSON lines) |
| `src/AppHosting.Web/` | `WebHost`: `OperationEndpoints` (minimal API) |
| `src/AppHosting.Mcp/` | `McpHost`: `McpTools` (official C# MCP SDK) |
| `samples/` | `Calculator` (plain library) and `Calculator.App` (app, descriptors, one `Program.cs` with `HostSelector`) |
| `tests/` | One test class for each concern; each host runs the same sample |

## Run

```bash
dotnet test --solution AppHost.slnx
dotnet run --project samples/Calculator.App -- calc add --a 2 --b 3
echo '{"id":1,"operation":"calc/add","values":{"a":2,"b":3}}' | dotnet run --project samples/Calculator.App -- --host pipe
dotnet run --project samples/Calculator.App -- --host web --urls http://localhost:5080   # GET /api, POST /api/calc/add
dotnet run --project samples/Calculator.App -- --host mcp                                 # MCP over stdio
```

## Spike findings

See [docs/findings.md](docs/findings.md).
