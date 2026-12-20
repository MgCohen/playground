# Spike findings

The spike runs one plain library (`samples/Calculator`) on five hosts with one descriptor. 37 tests pass: each host, the host selector, the lifecycle, the metadata, and each swap (container, scope, converter, stages).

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

The host is selected at build time, not at run time. A selection at run time needs a flag or an inference from the input, and the user rejected both.

- Each target has one entry project with no code: `AppHostApp` names the app class, `AppHostTarget` names the host.
- `src/AppHosting/build/AppHosting.Entry.targets` adds the reference to the host project and writes the entry into `obj`.
- Each entry gives one artifact. A deploy uses only the artifact of its target. The console artifact has no ASP.NET Core files.
- A holder of the app (Unity shell, test) uses `LocalHost` in code.

Open: in the own repository, ship the targets file in a NuGet package (`build/` folder) or as a `dotnet new` template.
