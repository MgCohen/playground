# Spike findings

The spike runs one plain library (`samples/Calculator`) on five hosts with one descriptor. 34 tests pass: each host, the lifecycle, the metadata, and each swap (container, scope, converter, stages).

## What moved, and how it changed

| Part of vsa-template | In the spike | Size (lines) |
|---|---|---|
| `AppBuilder<TApp>`, `Composer` | `AppBuilder<TApp>`, the order is fixed in one method | 134 |
| `App`, `AppStop` | Same names and stop rules; `SendAsync` added | 268 + 31 |
| `AppHost`, `LocalHost` | Abstract base with the routing; `LocalHost` has no code | 180 |
| `Operation`, `IOperationConverter` | Same; `IOperationCatalog` added for metadata | 26 |
| Bus, pipeline, hub (about 1,760) | One `Bus` with before, validation and after stages | 86 + 61 |
| `RequestBinder`, `HttpValues` | One `ValueBinder` (text and JSON) and `OperationJson` | 126 |
| `HostArguments`, `CommandLine`, tool line parse | One `CommandLine` parser | 40 |
| `AppSignals` + SIGTERM in each host | One `StopSignals` | 37 |
| Error to exit code and to HTTP status | One `Errors` map | 26 |

The core is about 1,400 lines. All source with the four host projects is about 1,740 lines.

## Not moved

- The module scan (`AppTypes`, `[AutoRegister]`, `OpenDescriptors`): modules are explicit (`WithModules`). A VSA adapter can scan.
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

- Do events and presenters need the scope router (one message to many scopes)?
- `Operation.Values` keeps text. MCP and HTTP give JSON, so the binder parses JSON text again. Is a JSON value type worth the change?
- The web host uses `UseServiceProviderFactory` for another container. Is one container hook for all hosts enough?
- Several hosts in one process (HTTP and MCP) is not in the spike.
- The name "AppHost" is the same as .NET Aspire `AppHost` projects. The spike uses the namespace `AppHosting`.
