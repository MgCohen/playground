# AppHost

Read `README.md` first. The plan is the Claude Doc "AppHost: analysis and spike plan" (https://claude.ai/artifact/Jzfr5sivM1wZuSxzEUQtQb). The findings are in `docs/findings.md`.

## Status

A record. Do not change this folder. The maintained code is in `ABox-labs/apphost`, and the shared libraries are in `ABox-labs/core`.

## Rules

- AppHost is a generic entry point. It knows no architecture: no kernel, no modules, nothing of Umpire or VSA.
- `AppBuilder<TApp>` is the one builder. Do not subclass it: change it with steps and `With...` calls.
- Three levels of use: default (manifest and one line, no class), minimal (one tweak in `Program.cs`), full (your `App` class with its one hook, `App.Compose`).
- `App` has the lifecycle and one `SendAsync` that forwards to the host. It has no routing.
- The base `AppHost` holds all routing. A host subclass adds only its transport, through `Channel`: it never calls the converter or the bus.
- The host is selected in three layers: the manifest `apphost.json` at build time (the hosts in the artifact), `APPHOST_HOST` at run time (the host to start), and `AppBuilder.Create(args)` (the agnostic entry). `Program.cs` is one line. The API is `AppBuilder`, `App`, `AppHost`: do not add a new entry type. Do not infer the host from the input.
- A host is a public, concrete `AppHost` subclass; its name is the class name without `Host`. The generator finds it. It reads the command line in `Configure(string[] args)` (abstract); its constructor is free for its own parts and needs no required parameter. Do not name a host in the build files or the generator.
- Generate code with the source generator (`src/Generators/`), not with MSBuild tasks. The targets file only adds references.
- Each host has its own folder and project. Its parts are internal services of that project, so the host class stays small.
- A library needs no reference to AppHost. A descriptor or `Expose` binds it. A command type references only `libraries/Messages`.
- Operations come from three strategies, each an `IOperationConverter`: message integration (`MessageConverter`), manual definition and expose (`DescriptorConverter`). An app with its own container uses `GatewayConverter`, which is also an `IMessageDispatcher` (it sends to the bus of that container). Each operation and each typed message has one owner; two owners give `Ambiguous`. See `docs/operations.md`.
- `libraries/` holds the code shared with an architecture package: `TypeScan`, `Messages`, `Serialization`. They know nothing of AppHost or Umpire. Keep them close to vsa-template PR 681; write each change in `libraries/README.md`. The samples share the library source `samples/Calculator/Core/`; each sample is one project.
- Keep each library and app as independent of AppHost as possible. Put the communication plumbing in AppHost, so the library stays self-contained.
- AppHost adds no behavior to a library. A sample exposes only library methods; its extra parts are infrastructure.
- Each default is a choice: register it with `TryAdd` after the app steps. The container (`WithContainer`) and the scope (`SendAsync(..., scope)`) are choices too.
- Layout: `src/Core/` (folders by concern: `Apps/`, `Builder/`, `Hosting/`, `Operations/`), `src/Hosts/<Name>/`, `src/Generators/`. Short folder and project names; assembly names keep the prefix `AppHosting.`. One type for each file; split a big class into partial files by concern.
- One copy of each shared piece in `src/Core/`: the command line parser, the name rule, the JSON forms, the error map, the stop signals. A host does not repeat them.
- One verb for each operation strategy, the same in the manifest, `App.Compose` and the builder: `Expose` (`"expose"`), `AddDescriptor` (`"descriptors"`), `AddOperation`, `ScanTypes` (`"scan"`).
- All values bind with the serializer options. The key and the effect of an operation are host-neutral; each host maps them (route, CLI words, tool name; HTTP method, MCP hints).
- Keep the concepts and names of `vsa-template` unless the findings say why.

## Stack

C# on .NET 10, Microsoft.Extensions.DependencyInjection abstractions, ASP.NET Core minimal API, ModelContextProtocol 2.x, NUnit.

## Before you report a change

1. Run `dotnet test --solution AppHost.slnx`. All tests must pass.
2. Keep `README.md` and `docs/findings.md` current.
