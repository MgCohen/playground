# Shared libraries

AppHost and an architecture package (for example VSA) both use these libraries. They come from vsa-template PR 681 (branch `integration/stop-1`). Later, they move to their own repository.

| Library | Contains | Uses |
|---|---|---|
| `TypeScan/` | Type scope, type scan, close of open generics | DI abstractions |
| `Messages/` | Contracts (`IMessage<T>`, `ICommand<T>`, `IResponse`, `Result`, `Error`) and the bus (pipelines, stages, envelopes) | `TypeScan` |
| `Serialization/` | `ISerializer`: finds a type of a base by its key, binds its values from JSON | `Messages`, `TypeScan` |

A command type references only `Messages`. Its project needs no AppHost reference.

## Changes from the source

The code is the same as in PR 681, except for these changes:

| Change | Reason |
|---|---|
| Namespaces `Messages.*`, `Serialization`, `TypeScan`; no `Umpire` | The libraries are generic |
| `MessageChecks` is a plain record, with no config key | No dependency on `Umpire.Config` |
| The serializer reads the types from `TypesOf`, not the kernel `AppTypes` | No dependency on the kernel |
| The group of a key is the last part of the nearest scope namespace | The kernel modules are not available |
| The serializer API is public | AppHost is another assembly |
| No TOML format | It needs `Umpire.Config` |
| `HasPipeline(services, type)` added; one error text has no "Umpire" | AppHost adds a default pipeline only if the app has none |
| Target `net10.0`, not `netstandard2.0` | The spike has no polyfills. Unity needs `netstandard2.0` later |
