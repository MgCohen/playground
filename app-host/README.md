# AppHost

A spike of a host-agnostic entry point for any app or library. Select a host (console, pipe, web, MCP, local), bind the operations with a descriptor, add your services, and run. The library does not change.

The plan and the design decisions: [AppHost: analysis and spike plan](https://claude.ai/artifact/Jzfr5sivM1wZuSxzEUQtQb). The source of the design is the host and app builder of `vsa-template` (`src/framework/Kernel`, `src/framework/Hosts`).

## Use

```csharp
AppHost host = args switch {
    ["pipe", ..] => new PipeHost(),
    ["mcp", ..] => new McpHost(),
    ["web", .. var rest] => new WebHost(rest),
    _ => new ConsoleHost(args),
};
return await AppBuilder<CalculatorApp>.WithHost(host)
    .WithServices(s => s.AddSingleton<Calculator>())   // custom initialization
    .WithOperations<CalculatorOperations>()             // descriptor
    .Run();
```

```csharp
// A descriptor for a library that knows nothing of AppHost
public sealed class CalculatorOperations : IOperationSource {
    public void Describe(OperationSet set) => set
        .Add("calc/add", "Adds two numbers.", (Calculator c, double a, double b) => c.Add(a, b));
}

// A holder of the app (Unity shell, test) needs only the app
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
| `AppBuilder<TApp>` | Execution root: host, kernel, modules, services, container, descriptors |
| `App` | Lifecycle (start, state, stop, exit code) and `SendAsync`, which forwards to the host |
| `AppHost` (abstract) | Services, arguments, routing, stop wait for sends |
| Host subclass | Transport only |

## Projects

| Folder | Content |
|---|---|
| `src/AppHosting/` | Core: app, builder, base host, `LocalHost`, operations, descriptors, bus, shared parser, names, binder, JSON, errors, signals |
| `src/AppHosting.Cli/` | `ConsoleHost`, `PipeHost` |
| `src/AppHosting.Web/` | `WebHost` (ASP.NET Core minimal API) |
| `src/AppHosting.Mcp/` | `McpHost` (official C# MCP SDK) |
| `samples/` | `Calculator` (plain library) and `Calculator.App` (descriptors, one `Program.cs` for all hosts) |
| `tests/` | One test class for each concern; each host runs the same sample |

## Run

```bash
dotnet test --solution AppHost.slnx
dotnet run --project samples/Calculator.App -- calc add --a 2 --b 3
echo '{"id":1,"operation":"calc/add","values":{"a":2,"b":3}}' | dotnet run --project samples/Calculator.App -- pipe
dotnet run --project samples/Calculator.App -- web --urls http://localhost:5080   # GET /api, POST /api/calc/add
dotnet run --project samples/Calculator.App -- mcp                                 # MCP over stdio
```

## Spike findings

See [docs/findings.md](docs/findings.md).
