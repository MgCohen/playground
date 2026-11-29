# Block store

A spike of a Notion-like store with no editor: block documents, typed collections, templates and an HTTP API. A document keeps references and queries, never copies, so its data cannot become stale. Notion stays the base store; this spike shows the shapes for a later build.

## Read model

```
Document ──Content──► Block ──Content──► Block ...
   │                    │
   │                    └─ type "view": { collection, filter: [Spec contains $this] }  → live rows at each read
   │                    └─ text span:   { mention: "TASK-2" }                          → live title at each read
   └─ CollectionId + Properties (by property id)  → the document is a row
```

## Layout

| Path | Content |
|---|---|
| `src/BlockStore/Plugins/` | Messages (`ICommand`, `IHandler`, `ISender`), storage (`IRepository<T>`), JSON options |
| `src/BlockStore/Features/Documents/` | Document and block model, block types, resolver, slices `CreateDocument`, `GetDocument`, `WriteBlocks`, `SetProperties` |
| `src/BlockStore/Features/Collections/` | Collection model, property types, slices `DefineCollection`, `QueryRows` |
| `src/BlockStore/Features/Templates/` | Template model, placeholder functions, slices `DefineTemplate`, `Instantiate` |
| `src/BlockStore/App/` | DI registration (`AddBlockStore`) and demo data |
| `src/BlockStore.Web/` | HTTP API (`Api/StoreApi.cs`) and a Blazor static render of each page |
| `tests/BlockStore.Tests/` | NUnit tests of the main rules |
| `tools/demo.sh` | Demo calls. Writes each response to `docs/demo/` |
| `docs/` | The design page, demo responses and screens |

## Commands

| Job | Command |
|---|---|
| Build and test | `dotnet test --solution BlockStore.slnx` |
| Start the host | `dotnet run --project src/BlockStore.Web` (http://127.0.0.1:7790, set `BLOCKSTORE_URL` to change) |
| Run the demo calls | `bash tools/demo.sh` (the host must run) |

## Design page

`docs/block-store.html`, published at https://claude.ai/artifact/GUevjN1RzJJvnmDK2QevUZ
