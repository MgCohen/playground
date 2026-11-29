# Block store

Read `README.md` first. The design page is `docs/block-store.html` (https://claude.ai/artifact/GUevjN1RzJJvnmDK2QevUZ).

## Status

Spike. Notion stays the base store. Start a real build only when Notion has a real blocker, or when the shape of documents and databases is stable.

## Rules

- Keep all files of this project in this folder.
- Follow the VSA layout: `Features/<Feature>/Slices/<Slice>/` with `<Name>Command`, `<Name>Handler` and a result type. Do not reference VSA packages.
- A slice asks for `IRepository<T>`, not a custom store interface. The backend is a DI choice.
- A document keeps references and queries, never copies of data from other documents. A computed value goes in the `Live` part of the read shape, not in the store.
- A new kind of block, property or placeholder is a new class behind its interface (`IBlockType`, `IPropertyType`, `ITemplateFunction`). Do not add a `switch` on the type name in a slice.
- Keep the values of a row by property id, not by name.

## Stack

C# on .NET 10, minimal API, Blazor static render, NUnit.

## Before you report a change

1. Run `dotnet test --solution BlockStore.slnx`. All tests must pass.
2. If the change touches the API, run `bash tools/demo.sh` against a running host and update `docs/demo/`.
3. Keep `docs/block-store.html` current and publish it again to the same artifact URL.
