# AppHost

**This spike is a record. The maintained code is in [ABox-labs/apphost](https://github.com/ABox-labs/apphost), and the shared libraries are in [ABox-labs/core](https://github.com/ABox-labs/core).** Make each change there.

A spike of a host-agnostic entry point for any app or library. Select a host (console, pipe, web, MCP, local), bind the operations with a descriptor, add your services, and run. The library does not change.

The plan and the design decisions: [AppHost: analysis and spike plan](https://claude.ai/artifact/Jzfr5sivM1wZuSxzEUQtQb). The source of the design is the host and app builder of `vsa-template` (`src/framework/Kernel`, `src/framework/Hosts`).

## Use

An app is one project: a manifest, one line in `Program.cs`, and the classes that it needs. Three levels use the same library source, `samples/Calculator/Core/`. Each sample is one project that compiles it:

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
return await AppBuilder.Create(args).Run();
```

Each public method of an exposed type is an operation: `calc/add`, `notes/all`. The manifest can also list `"services"` (singletons), `"descriptors"` (descriptor types) and `"scan"` (assemblies with commands). The build writes typed code from the manifest, so nothing reads the manifest at run time.

**Minimal** (`samples/Calculator/Minimal/`): the same manifest, and one change to the builder (here: the logs go to the standard error):

```csharp
return await AppBuilder.Create(args)
    .WithServices(services => services.AddLogging(logs => logs.AddConsole(...)))
    .Run();
```

**Full** (`samples/Calculator/Full/`): your app class composes in its one hook and uses the lifecycle hooks. It adds infrastructure (a stage that logs each call), not behavior:

```csharp
public class CalculatorApp : App {
    protected override void Compose(AppComposition app) {
        app.Services.AddSingleton<Calculator>().AddSingleton<NoteBook>();
        app.AddDescriptor<CalculatorOperations>()   // a descriptor: it maps library methods to operations
            .Expose<NotesOperations>();             // the [Operation] methods of an app class
    }
    protected override void OnStart() => ...;
}

return await AppBuilder<CalculatorApp>.Create(args).WithServices(...).Run();
```

The API is `AppBuilder`, `App` and `AppHost`. `AppBuilder.Create(args)` selects the host (below) and adds the composition of the manifest. There is one builder: change it with steps and `With...` calls, not with a subclass. The builder has the same operation verbs as `App.Compose`, so `AppBuilder.Create(args).Expose<Calculator>("calc").Run()` needs no lambda. AppHost adds no behavior to the library: the operations are the library methods.

The host is selected in three layers:

1. **Build:** the manifest `apphost.json` gives the hosts in the artifact. `build/AppHosting.Entry.targets` references only those host projects. The source generator (`src/Generators/`) reads the manifest and writes typed code that registers the hosts and the composition. No manifest: all hosts. A publish can override it: `-p:AppHostTargets=Console`.
2. **Run:** the environment variable `APPHOST_HOST` selects the host to start. Set it one time in the deploy (Dockerfile, MCP client config, launch profile), not on each command. With one host in the artifact, it is optional.
3. **Entry:** `AppBuilder.Create(args)` (the default app) or `AppBuilder<TApp>.Create(args)` selects the host. The app and the library do not know which host runs.

The builder does not guess. If the artifact has several hosts and `APPHOST_HOST` is missing, or names a host that is not in the artifact, the app writes the hosts that it has and exits with code 2.

The build files name no host. The generator finds each host in the referenced assemblies: each public, concrete subclass of `AppHost`. Its name is the class name without `Host`: `WebHost` is `Web`. A host reads the command line in one abstract method, so its constructor stays free for its own parts:

```csharp
public class WebHost : AppHost {
    protected override void Configure(string[] args) => builder = WebApplication.CreateBuilder(args);
    ...
}
```

The compiler requires `Configure`. The generator writes `new WebHost()`, so a host needs a public constructor with no required parameter; if it has none, the generator stops the build (`APPHOST006`). `LocalHost` is in the core assembly, so it is never a deploy host. In code, give the command line to the builder: `AppBuilder<MyApp>.WithHost(new WebHost(), args)`.

A new host is a new project `src/Hosts/<Name>/<Name>.csproj` with such a class. Nothing else changes. If the manifest names a host or a type that the build cannot find, the generator stops the build with an error (`APPHOST002`, `APPHOST003`).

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
          → IOperationConverter (Operation → message) → Bus → stages → handler
```

| Layer | Has |
|---|---|
| `AppBuilder<TApp>` | Execution root: host, container, extra steps; calls the composition hook of the app |
| `App` | Lifecycle (start, state, stop, exit code), the composition hook `Compose`, and `SendAsync`, which forwards to the host |
| `AppHost` (abstract) | Services, arguments, routing; gives `IOperationChannel` to its subclass |
| Host subclass | Transport only; its parts are internal services of its project |

## Projects

Folders have short names. Each assembly keeps the prefix `AppHosting.`, because a package needs a unique name.

```text
libraries/              Shared with an architecture package; see libraries/README.md
  TypeScan/             Type scope and type scan
  Messages/             Contracts (IMessage<T>, ICommand<T>, Result) and the bus
  Serialization/        ISerializer: type by key, values from JSON
src/
  Core/                 AppHosting.dll
    Apps/               App, AppState, IApp, DefaultApp, AppStop
    Builder/            AppBuilder<TApp>, AppBuilder (registry), AppComposition, ICompositionStep, HostOption
    Hosting/            AppHost (base + routing), LocalHost, IOperationChannel, HostLoop, StopSignals, CommandLine
    Operations/         Operation, IOperationConverter, OperationInfo, names, JSON, Errors
      Commands/         MessageConverter (message integration)
      Gateways/         GatewayConverter (an app with its own container)
      Descriptors/      IOperationSource, OperationSet, attributes, OperationCall, DescriptorConverter
    build/              AppHosting.Entry.targets (MSBuild: the host references)
  Generators/           AppHosting.Generators.dll: apphost.json to typed code
  Hosts/
    Console/            AppHosting.Console.dll: ConsoleHost, ConsoleCommand, ConsoleOutput
    Pipe/               AppHosting.Pipe.dll: PipeHost, PipeProtocol
    Web/                AppHosting.Web.dll: WebHost, OperationEndpoints
    Mcp/                AppHosting.Mcp.dll: McpHost, McpTools
samples/Calculator/     Core/ (library source) and three apps: Default/, Minimal/, Full/
tests/                  One test class for each concern; each host runs the same sample
```

The builder folder is `Builder/`, not `Build/`: on Windows and macOS, `Build/` and the MSBuild folder `build/` are the same folder.

## Run

```bash
dotnet test --solution AppHost.slnx
dotnet run --project samples/Calculator/Default -- calc add --a 2 --b 3   # error: several hosts, no APPHOST_HOST
APPHOST_HOST=console dotnet run --project samples/Calculator/Default -- calc add --a 2 --b 3
APPHOST_HOST=console dotnet run --project samples/Calculator/Full -- calc add --a 2 --b 3   # logs on the standard error
echo '{"id":1,"operation":"calc/add","values":{"a":2,"b":3}}' | APPHOST_HOST=pipe dotnet run --project samples/Calculator/Full
APPHOST_HOST=web dotnet run --project samples/Calculator/Full -- --urls http://localhost:5080   # GET /api, POST /api/calc/add
APPHOST_HOST=mcp dotnet run --project samples/Calculator/Full                                   # MCP over stdio
dotnet publish samples/Calculator/Default -o out/console -p:AppHostTargets=Console            # a console-only artifact
```

## Operation strategies

Three strategies give operations to the hosts: message integration (a command type and its handler), manual definition (a descriptor) and expose (the public methods of a type). See [docs/operations.md](docs/operations.md).

## Spike findings

See [docs/findings.md](docs/findings.md).
