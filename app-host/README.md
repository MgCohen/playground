# AppHost

A spike of a host-agnostic entry point for any app or library. Select a host (console, pipe, web, MCP, local), bind the operations with a descriptor, add your services, and run. The library does not change.

The plan and the design decisions: [AppHost: analysis and spike plan](https://claude.ai/artifact/Jzfr5sivM1wZuSxzEUQtQb). The source of the design is the host and app builder of `vsa-template` (`src/framework/Kernel`, `src/framework/Hosts`).

## Use

An app is one project: a manifest, one line in `Program.cs`, and the classes that it needs. Three levels use the same library, `samples/Calculator/Core/`:

| Level | You write |
|---|---|
| Default | `apphost.json` and one line. No class. |
| Minimal | The same, plus one tweak in `Program.cs`. No class. |
| Full | Your `App` class, descriptors, handlers, and changes to the builder. |

**Default** (`samples/Calculator/Default/`):

```json
// apphost.json
{
  "hosts": ["Console", "Pipe", "Web", "Mcp"],
  "expose": { "calc": "Calculator.Core.Calculator", "notes": "Calculator.Core.NoteBook" }
}
```

```csharp
// Program.cs
return await AppEntry.Run(args);
```

Each public method of an exposed type is an operation: `calc/add`, `notes/all`. The manifest can also list `"services"` (singletons) and `"operations"` (descriptor types). The build writes typed code from the manifest, so nothing reads the manifest at run time.

**Minimal** (`samples/Calculator/Minimal/`): the same manifest, and one tweak:

```csharp
return await AppEntry.Run(args, app => app.AddOperations(set => set
    .Add("calc/twice", "Adds a number to itself.", (Calculator calculator, double a) => calculator.Add(a, a))));
```

**Full** (`samples/Calculator/Full/`): your app class composes in its one hook, and the entry changes the builder:

```csharp
public class CalculatorApp : App {
    protected override void Compose(AppComposition app) {
        app.Services.AddSingleton<Calculator>().AddHandler<PingHandler>();
        app.AddOperations<CalculatorOperations>();   // a hand-written descriptor
    }
}

return await AppEntry.Run<CalculatorApp>(args, builder => builder.WithServices(services => services.AddAudit()));
```

There is one builder, `AppBuilder<TApp>`. Change it with steps and `With...` calls, not with a subclass.

The host is selected in three layers:

1. **Build:** the manifest `apphost.json` gives the hosts in the artifact. The build references only those host projects and writes one file into `obj` that registers them and the composition of the manifest. No manifest: all hosts. A publish can override it: `-p:AppHostTargets=Console`.
2. **Run:** the environment variable `APPHOST_HOST` selects the host to start. Set it one time in the deploy (Dockerfile, MCP client config, launch profile), not on each command. With one host in the artifact, it is optional.
3. **Entry:** `AppEntry.Run(args)` or `AppEntry.Run<TApp>(args)` selects the host and runs `AppBuilder<TApp>`. The app and the library do not know which host runs.

`AppEntry` does not guess. If the artifact has several hosts and `APPHOST_HOST` is missing, or names a host that is not in the artifact, the app writes the hosts that it has and exits with code 2.

A holder of the app (Unity shell, test) uses `LocalHost` in code and needs only the app:

```csharp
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
| `src/AppHosting/` | Core: app, builder, base host, `LocalHost`, `HostLoop`, `AppEntry`, the entry build file `build/AppHosting.Entry.targets`, operations, descriptors, bus, and the shared parser, names, binder, JSON, errors, signals |
| `src/AppHosting.Console/` | `ConsoleHost`: `ConsoleCommand` (parse), `ConsoleOutput` (write) |
| `src/AppHosting.Pipe/` | `PipeHost`: `PipeProtocol` (JSON lines) |
| `src/AppHosting.Web/` | `WebHost`: `OperationEndpoints` (minimal API) |
| `src/AppHosting.Mcp/` | `McpHost`: `McpTools` (official C# MCP SDK) |
| `samples/Calculator/` | `Core/` (the library, no AppHost) and three apps on it: `Default/`, `Minimal/`, `Full/` |
| `tests/` | One test class for each concern; each host runs the same sample |

## Run

```bash
dotnet test --solution AppHost.slnx
dotnet run --project samples/Calculator/Default -- calc add --a 2 --b 3   # error: several hosts, no APPHOST_HOST
APPHOST_HOST=console dotnet run --project samples/Calculator/Default -- calc add --a 2 --b 3
APPHOST_HOST=console dotnet run --project samples/Calculator/Minimal -- calc twice --a 4
echo '{"id":1,"operation":"calc/add","values":{"a":2,"b":3}}' | APPHOST_HOST=pipe dotnet run --project samples/Calculator/Full
APPHOST_HOST=web dotnet run --project samples/Calculator/Full -- --urls http://localhost:5080   # GET /api, POST /api/calc/add
APPHOST_HOST=mcp dotnet run --project samples/Calculator/Full                                   # MCP over stdio
dotnet publish samples/Calculator/Default -o out/console -p:AppHostTargets=Console            # a console-only artifact
```

## Spike findings

See [docs/findings.md](docs/findings.md).
