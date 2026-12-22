# Operation strategies

An operation is a call that each host can make by name: `calc/add` on the console, `POST /api/calc/add` on the web, the MCP tool `calc_add`. AppHost gets its operations from three strategies. An app can use one, two or all three.

| Strategy | You write | For |
|---|---|---|
| Message integration | A command type and its handler | An architecture with its own request types (VSA) |
| Manual definition | A descriptor: names, descriptions and delegates | An app that wants full control of the names |
| Expose | Nothing. Each public method of a type is an operation | A plain library |

## Routing

```text
host ── Operation(name, values) ──► base AppHost routing
                                     ├─ find the name in all converters (full name, or a unique short name)
                                     ├─ that converter makes the message
                                     └─ Bus.PublishObject ─► stages ─► handler
```

Each strategy is an `IOperationConverter`. The app can register more than one; the routing reads all of them. A converter that is also an `IMessageDispatcher` sends its messages itself; the others use the bus of the app container.

```csharp
public interface IOperationConverter {
    IReadOnlyList<OperationInfo> Operations { get; }   // name, description, values, result type
    bool Accepts(Type message);                        // for a typed send from code
    Result<object> Convert(Operation operation);       // the operation, with its full name, to a message
}
```

| Converter | Strategy | Message |
|---|---|---|
| `MessageConverter` | Message integration | The command, bound by the serializer |
| `DescriptorConverter` | Manual definition and expose | `OperationCall`: the bound method and its values |
| `GatewayConverter` | Message integration, app with its own container | The command, sent to the bus of that container |
| Your own class | Any | Any message that has a handler |

## Message integration

The command type is the one definition for all hosts and for the local send:

```csharp
[Description("Answers with pong and the name.")]
public sealed record Ping(string Name) : ICommand<Pong>;
public sealed record Pong(string Text) : IResponse;

public sealed class PingHandler : IHandler<Ping, Pong> { ... }
```

- **Discovery:** each `ICommand` type of the type scan that has a handler is an operation. The default scan is the assembly of the app class and the entry assembly. Each `ScanTypes(...)` call adds assemblies and turns off the default.
- **Effect:** a static `Effect` on the type (`Read`, `Write`, `Delete`). Without one, the command writes.
- **Name:** the serializer key: `group/name` in kebab case. The name is the type name without the base suffix. The group is the last part of the namespace. A static `Name` or `Group` on the type overrides them. `Ping` in `AppHosting.Tests` is `tests/ping`.
- **Values:** the serializer binds the values from JSON. Text values (command line, query) are read as numbers or booleans when the type needs it. Enums bind by name only.
- **Result:** a command gives an `IResponse` type, as in VSA.
- **Local send:** `Result<Pong> pong = await app.SendAsync(new Ping("ann"))`. The result is typed from `ICommand<Pong>`.
- **Stages:** the type scan finds each `Validator<T>`, `BeforeHook<T>` and `AfterHook<T>`.

## Descriptors and expose

Both use `OperationSet` and become `OperationCall` messages, so the same stages run on them. An exposed method gives its plain value; it needs no `IResponse`.

| Place | Expose | Descriptor | One operation | Type scan |
|---|---|---|---|---|
| Manifest | `"expose": { "calc": "T" }` | `"descriptors": ["T"]` | none | `"scan": ["Assembly"]` |
| `App.Compose` and builder | `Expose<T>("calc")` | `AddDescriptor<T>()` | `AddOperation(name, delegate)` | `ScanTypes(assembly)` |

- **Expose rule:** if `T` has no `[Operation]` method, each public method that it declares is an operation. If it has some, only those are operations, with the name, description and effect of the attribute. The group is the given name, else `[Operations("group")]`, else the type name.
- **Descriptor:** an `IOperationSource` class that adds operations in code (`set.Add(name, description, delegate, effect)`).
- **Binding:** a parameter of a service type comes from the scope, a `CancellationToken` is the cancel of the call, and each other parameter is an operation value. The values bind with the serializer options, the same as the values of a command.

Each default strategy is a choice: `WithoutMessageIntegration()` and `WithoutDescriptors()` remove one. If the app adds its own `OperationCall` pipeline, AppHost does not add one.

## Key and effect on each host

The key and the effect are host-neutral. Each host maps them to its own form:

| Host | Key `calc/add` | Effect |
|---|---|---|
| Web | `/api/calc/add` | `Read` is GET, `Write` is POST, `Delete` is DELETE; another method gives 405 |
| MCP | tool `calc_add` | `Read` sets `readOnlyHint`, `Delete` sets `destructiveHint` |
| Console | `calc add` | none |
| Pipe | `"operation": "calc/add"` | none |

## An app with its own container

A VSA app can compose in the AppHost container (one container, one bus). It can also keep its own container and ignore the host. For that case, the plumbing stays in AppHost: the app gives only its service provider.

```csharp
// The app container: the shared libraries only, no AppHost code
services.AddSerializer(new TypesOf(new TypeScope([assembly], [rootNamespace], [])));
services.AddBus();
var inner = services.BuildServiceProvider();

// Program.cs
return await AppBuilder.Create(args).WithStep(app => app.AddGateway(inner)).Run();
```

```text
host → Operation → AppHost routing → gateway → serializer and bus of the app → handler
```

- `GatewayConverter` is an AppHost class. It reads `ISerializer`, `TypesOf` and `Pipelines` from the given provider, and lists each handled command of that container.
- It is also an `IMessageDispatcher`, so the routing sends its messages to the bus of the app container, in a new scope of that container.
- A command that the gateway accepts belongs to the gateway, so `MessageConverter` skips it. Each command has one owner.
- The AppHost type scan stays, so the stages of the app still run on its other operations (for example `Expose`).
- At the start, AppHost runs the checks of the bus of each container (`Pipelines.CheckStart`).
- The app owns its container: AppHost does not dispose it.
- The stages of the app run. The AppHost stages do not run for these calls.
- The app container must have the type scan, the serializer and the bus. If not, `Run` stops with an error that names the missing service.

## Non-goals

- No custom routes (for example `users/{id}`). Reason: the key is the one route rule, and no app needs another one yet.
