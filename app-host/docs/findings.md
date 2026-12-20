# Spike findings

The spike runs one plain library (`samples/Calculator`) on five hosts with one descriptor. 44 tests pass: each host, the host selection, the lifecycle, the metadata, and each swap (container, scope, converter, stages).

## What moved, and how it changed

| Part of vsa-template | In the spike | Size (lines) |
|---|---|---|
| `AppBuilder<TApp>`, `Composer` | `AppBuilder<TApp>`; order: host, `App.Compose`, steps, defaults | 112 |
| `App`, `AppStop` | Same names and stop rules; `SendAsync` added | 268 + 31 |
| `AppHost`, `LocalHost` | Abstract base with the routing, seen as `IOperationChannel`; `LocalHost` has no code | 185 |
| `HostWork` | `SendFlow`: is the current flow inside a send | 14 |
| Task, cancel and signals in each host | One `HostLoop` | 40 |
| `Operation`, `IOperationConverter` | Same; `IOperationCatalog` added for metadata | 26 |
| Bus, pipeline, hub (about 1,760) | One `Bus` with before, validation and after stages | 86 + 61 |
| `RequestBinder`, `HttpValues` | One `ValueBinder` (text and JSON) and `OperationJson` | 126 |
| `HostArguments`, `CommandLine`, tool line parse | One `CommandLine` parser | 40 |
| `AppSignals` + SIGTERM in each host | One `StopSignals` | 37 |
| Error to exit code and to HTTP status | One `Errors` map | 26 |

The core is about 1,500 lines. Each host class is 30 to 60 lines; all source with the host projects is about 1,860 lines.

## Not moved

- `Kernel`, `App<TKernel>`, modules and the module scan (`AppTypes`, `[AutoRegister]`, `OpenDescriptors`): they are architecture concerns. An architecture package (for example VSA) adds them in `App.Compose` or with a builder step.
- Settings from `.umpireconfig`: the app registers its own settings.
- Razor views in `WebHost`: UI is out of scope.
- The scope router and the hub steps of the bus: no test needed them. Events across scopes (VSA presenters) need a decision.
- `IAppEntry<TKernel>`: an engine concern.

## Behavior that differs

- Each send gets its own scope. `LocalHost` in vsa-template had one app scope for all sends.
- Ctrl+C in `ConsoleHost` cancels the operation and gives exit code 130 (was 0).
- `--flag` with no value gives `"true"`.
- An unknown or ambiguous operation gives exit code 2; a failed one gives 1.

## Problems found

- `Result<object?>` takes an `Error` as a value when the error is in a conditional expression with an `object?` (`cond ? error : value`). The binder had this bug. The domain model must make a failed result explicit (for example `Result.Fail(error)`).
- A stop inside a send must only request the stop. The stop runs on the thread pool without the execution context of the send; else it does not wait for the send.

## Open questions for the domain model

- `AppStop` is not a good form for the stop path of app code. It stays as it is until the domain model.
- Do events and presenters need the scope router (one message to many scopes)?
- `Operation.Values` keeps text. MCP and HTTP give JSON, so the binder parses JSON text again. Is a JSON value type worth the change?
- The web host uses `UseServiceProviderFactory` for another container. Is one container hook for all hosts enough?
- Several hosts in one process (HTTP and MCP) is not in the spike.
- The name "AppHost" is the same as .NET Aspire `AppHost` projects. The spike uses the namespace `AppHosting`.

## Host integration

The host is selected in three layers. This follows prior art: Microsoft's MCP sample (one entry, `--http` or the `UseHttp` variable), AWS Lambda hosting (one app, the host comes from the environment) and ASP.NET Core hosting startup assemblies (a variable at deploy time).

- Build: the manifest `apphost.json` gives the hosts of the artifact. `build/AppHosting.Entry.targets` reads it at evaluation (so restore sees the host references), references only those host projects, and writes a module initializer into `obj` that registers them in `AppEntry`. `-p:AppHostTargets=Console` overrides it. A console-only artifact has no ASP.NET Core or MCP files.
- Run: `APPHOST_HOST` selects the host. It is set one time in the deploy (Dockerfile, MCP client config, launch profile), not on each command.
- Entry: `Program.cs` is one line, `AppEntry.Run<TApp>(args)`. It selects and runs. It does not infer the host from the input. Several hosts and no variable, or an unknown name, is an error with exit code 2.
- A holder of the app (Unity shell, test) uses `LocalHost` in code.

Rejected: a flag on each command, an inference from the input, and one entry project for each host.

An app is one project with a manifest and a one-line `Program.cs`. Three levels of use, each on the same library (`samples/Calculator/Core/`, its own project so the three samples share it):

- Default: no class. The manifest exposes library types (`"expose"`: each public method is an operation), and can list `"services"` and `"operations"` (descriptor types). `AppEntry.Run(args)` runs `AppEntry.DefaultApp`.
- Minimal: the same, plus one tweak: `AppEntry.Run(args, app => ...)`. No class.
- Full: your `App` class, descriptors and handlers. `AppEntry.Run<TApp>(args, builder => ...)` changes the builder.

There is one builder. A consumer changes it with steps (`WithStep`) and `With...` calls, not with a subclass of `AppBuilder`.

The build writes typed code from the manifest (a module initializer that calls `AppEntry.Register` and `AppEntry.Compose`), so nothing reads the manifest at run time. The registry in `AppEntry` is static: one app for each process.

Spike limit: MSBuild reads the `"hosts"` list with a regular expression at evaluation (restore must see the host references). An inline build task reads the rest. The own repository can use a source generator on `apphost.json` (it also gives the SDK-integrated level: find handler types at build), and ship the import as an MSBuild SDK (`<Project Sdk="AppHosting.Sdk">`).

Open: in the own repository, ship the targets file in a NuGet package (`build/` folder) or as a `dotnet new` template.
