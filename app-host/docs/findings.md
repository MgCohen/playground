# Spike findings

The spike runs one plain library (`samples/Calculator`) on five hosts with one descriptor. 63 tests pass: each host, the host selection, the lifecycle, the metadata, the message integration, the gateway, and each swap (container, scope, converter, stages).

## What moved, and how it changed

| Part of vsa-template | In the spike | Size (lines) |
|---|---|---|
| `AppBuilder<TApp>`, `Composer` | `AppBuilder<TApp>`; order: host, `App.Compose`, steps, defaults | 112 |
| `App`, `AppStop` | Same names and stop rules; `SendAsync` added | 268 + 31 |
| `AppHost`, `LocalHost` | Abstract base with the routing, seen as `IOperationChannel`; `LocalHost` has no code | 185 |
| `HostWork` | `SendFlow`: is the current flow inside a send | 14 |
| Task, cancel and signals in each host | One `HostLoop` | 40 |
| `Operation`, `IOperationConverter` | One converter for each operation strategy; the routing reads all of them | 30 |
| `RequestConverter` (PR 681: `ISerializer`) | `MessageConverter` on the shared serializer | 60 |
| Bus, pipeline, contracts, serializer, type scan | Copied to `libraries/` (see `libraries/README.md`) | about 3,500 |
| `RequestBinder`, `HttpValues` | The serializer binds all values; `OperationJson` has the JSON forms | 90 |
| `HostArguments`, `CommandLine`, tool line parse | One `CommandLine` parser | 40 |
| `AppSignals` + SIGTERM in each host | One `StopSignals` | 37 |
| Error to exit code and to HTTP status | One `Errors` map | 26 |

The core is about 1,500 lines. Each host class is 30 to 60 lines; all source with the host projects is about 1,860 lines.

## Not moved

- `Kernel`, `App<TKernel>`, modules and the module scan (`AppTypes`, `[AutoRegister]`, `OpenDescriptors`): they are architecture concerns. An architecture package (for example VSA) adds them in `App.Compose` or with a builder step.
- Settings from `.umpireconfig`: the app registers its own settings.
- Razor views in `WebHost`: UI is out of scope.
- `IAppEntry<TKernel>`: an engine concern.

## Behavior that differs

- Each send gets its own scope. `LocalHost` in vsa-template had one app scope for all sends.
- The bus throws the exception of a handler to the caller. The routing catches it and gives the error `operation.failed`.
- The bus runs the after stages on a rejected message too.
- Ctrl+C in `ConsoleHost` cancels the operation and gives exit code 130 (was 0).
- `--flag` with no value gives `"true"`.
- An unknown or ambiguous operation gives exit code 2; a failed one gives 1.

## Problems found

- `Result<object?>` takes an `Error` as a value when the error is in a conditional expression with an `object?` (`cond ? error : value`). The binder and the message converter had this bug. The domain model must make a failed result explicit (for example `Result.Fail(error)`).
- A stop inside a send must only request the stop. The stop runs on the thread pool without the execution context of the send; else it does not wait for the send.

## Open questions for the domain model

- `AppStop` is not a good form for the stop path of app code. It stays as it is until the domain model.
- Do events and presenters need the scope router (one message to many scopes)?
- `Operation.Values` keeps text. MCP and HTTP give JSON; the message converter makes JSON again for the serializer. Is a JSON value type worth the change?
- The web host uses `UseServiceProviderFactory` for another container. Is one container hook for all hosts enough?
- Several hosts in one process (HTTP and MCP) is not in the spike.
- The name "AppHost" is the same as .NET Aspire `AppHost` projects. The spike uses the namespace `AppHosting`.

## Host integration

The host is selected in three layers. This follows prior art: Microsoft's MCP sample (one entry, `--http` or the `UseHttp` variable), AWS Lambda hosting (one app, the host comes from the environment) and ASP.NET Core hosting startup assemblies (a variable at deploy time).

- Build: the manifest `apphost.json` gives the hosts of the artifact. `build/AppHosting.Entry.targets` reads only the `"hosts"` list at evaluation (restore must see the references) and references those host projects by the convention `src/Hosts/<Name>/<Name>.csproj`. It names no host. `-p:AppHostTargets=Console` overrides the list. A console-only artifact has no ASP.NET Core or MCP files.
- Run: `APPHOST_HOST` selects the host. It is set one time in the deploy (Dockerfile, MCP client config, launch profile), not on each command.
- Entry: `Program.cs` is one line, `AppBuilder<TApp>.Create(args).Run()`. `Create` selects the host. It does not infer the host from the input. Several hosts and no variable, or an unknown name, is an error with exit code 2.
- A holder of the app (Unity shell, test) uses `LocalHost` in code.

Rejected: a flag on each command, an inference from the input, and one entry project for each host.

An app is one project with a manifest and a one-line `Program.cs`. Three levels of use, each on the same library source (`samples/Calculator/Core/`; each sample is one project that compiles it):

- Default: no class. The manifest exposes library types (`"expose"`: each public method is an operation), and can list `"services"`, `"descriptors"` and `"scan"`. `AppBuilder.Create(args).Run()` runs `DefaultApp`.
- Minimal: the same, plus one change to the builder: `AppBuilder.Create(args).WithServices(...)`. No class.
- Full: your `App` class (composition and lifecycle hooks), descriptors, and infrastructure such as a pipeline stage. `AppBuilder<TApp>.Create(args)`.

The samples add no behavior to the library: an operation is a library method. Extra parts are infrastructure (logs, stages), not new operations. A typed message (`Ping`) is only in the tests.

The API stays `AppBuilder`, `App` and `AppHost`. An earlier step added a static `AppEntry` for the host selection; it moved into `AppBuilder.Create`, because the builder is the execution root. `AppHosting` is only the namespace: `AppHost` is the class name, and also the name of .NET Aspire projects.

There is one builder. A consumer changes it with steps (`WithStep`) and `With...` calls, not with a subclass of `AppBuilder`.

The source generator (`src/Generators/`, assembly `AppHosting.Generators`) writes typed code from the manifest (a module initializer that calls `AppBuilder.Register` and `AppBuilder.AddComposition`). It finds the hosts in the referenced assemblies that reference AppHosting: each public, concrete `AppHost` subclass, named by its class name without `Host`. So a new host changes no build file and needs no attribute. The command line goes to the abstract `AppHost.Configure(string[] args)`, which the compiler requires, so the constructor is free for the parts of the host. C# cannot require a constructor in a subclass: the generator writes `new T()` and reports a host with no public constructor without required parameters (`APPHOST006`). The core assembly is not read, so `LocalHost` is never a deploy host. A host or a type that it cannot find, or two hosts with one name, is a build error (`APPHOST001` to `APPHOST006`), so nothing reads the manifest at run time. The registry in the static `AppBuilder` is static: one app for each process.

Spike limits: MSBuild reads the `"hosts"` list with a regular expression, because only MSBuild can add references. The generator reads the JSON with a small reader, because a `netstandard2.0` generator has no JSON library. The `-p:AppHostTargets` list reaches the generator as `AppHostTargetList`, with commas: a semicolon starts a comment in `.editorconfig`.

Open: in the own repository, ship the targets file in the `build/` folder of a NuGet package (or as an MSBuild SDK), with package references in place of project paths, and the generator in its `analyzers/` folder.
