# Operation providers: design for review

Status: proposal. Nothing in this file is built yet, except the section "Today".

## Today

An operation provider tells the app which operations exist and which code each one calls. The spike has six providers. Each one adds an `IOperationSource` service, or replaces the converter. The default converter (`DescriptorConverter`) reads all sources into one catalog.

| Provider | What you write | Manifest | `App.Compose` | Builder |
|---|---|---|---|---|
| Exposed type | Nothing. Each public method is an operation. | `"expose"` | `app.Expose<T>("calc")` | none |
| Descriptor class | An `IOperationSource` with names, descriptions and delegates | `"operations"` | `app.AddOperations<T>()` | `WithOperations<T>()` |
| Attribute class | `[Operations("notes")]` on a class, `[Operation]` on its methods | `"operations"` | `app.AddOperations<T>()` | `WithOperations<T>()` |
| Inline set | Delegates in code | none | `app.AddOperations(set => ...)` | `WithOperations(set => ...)` |
| Typed message | `IMessage<T>` and `IHandler<,>` | none | `app.Services.AddHandler<T>()` | `WithServices(...)` |
| Converter | Your own `IOperationConverter` | none | `app.Services.AddSingleton<IOperationConverter, ...>()` | `WithServices(...)` |

The binding is the same for each provider: a parameter of a service type comes from the scope, a `CancellationToken` is the cancel of the call, and each other parameter is an operation value.

## Problems

1. The three places use different words: `"operations"`, `AddOperations`, `WithOperations`. The builder has no `Expose`.
2. `AddOperations<T>()` does two different things: a descriptor class, or an attribute class.
3. The attribute class and the exposed type are almost the same: a class whose methods are operations.
4. A typed message has no name, so a host cannot call it. Only code that holds the app can send it.

## Proposal

One word for each provider, the same in the manifest, in `App.Compose` and on the builder. A builder call is a composition step, so it uses the same verb.

| Provider | Manifest | `App.Compose` and builder |
|---|---|---|
| Exposed type, with optional attributes | `"expose": { "calc": "T" }` | `Expose<T>("calc")` |
| Descriptor class | `"descriptors": ["T"]` | `AddDescriptor<T>()` |
| One inline operation | none | `AddOperation("calc/add", "Adds two numbers.", (Calculator c, double a, double b) => c.Add(a, b))` |
| Typed message | `"messages": ["T"]` | `AddMessage<TMessage, THandler>("calc/add")` |
| Converter | none | `UseConverter<T>()` |

- **Expose with attributes.** `Expose<T>` replaces the attribute class. If `T` has no `[Operation]` methods, each public method is an operation. If it has some, only those are operations, with the names and descriptions of the attributes. `[Operations("group")]` gives the group when the call gives none.
- **Builder sugar.** `AppBuilder` gets the same methods, so the minimal level needs no lambda: `AppBuilder.Create(args).Expose<Calculator>("calc").Run()`.
- **Typed messages by name.** `AddMessage` gives a message type an operation name. The binder fills the message from the values by property name. Then each host can call it, and code that holds the app can still send it typed.
- **Later: the SDK level.** The generator finds the handler types in the project and writes the same `AddMessage` calls. No manifest entry is necessary.

## Questions for review

1. Do we merge the attribute class into `Expose<T>`?
2. Do we give typed messages an operation name (`AddMessage`)?
3. Do the builder methods use the same verbs as `App.Compose` (`Expose`, `AddDescriptor`), or keep `With...`?
4. Are the manifest keys right: `"expose"`, `"descriptors"`, `"messages"`?
