# DocKit spike

A minimal C# spike of DocKit: each document is data, a list of filled blocks. One JSON source gives the human output (HTML, Markdown) and the agent output. The spike checks the shape of the code before the full version in its own repository.

- **Source:** the DocKit spec (capabilities C1 to C24, use cases E1 to E6) and the DocKit relations spike.
- **Result:** the two user flows work: fill a document from a dump, and adjust parts of it. 23 NUnit tests pass: one for each use case or relation rule, and one architecture test.
- **Engine:** the app runs on the Umpire engine of vsa-template (`App<VsaKernel>`, `ConsoleHost`), version 0.2.0-preview.42. The rule engine checks each build, with `umpire.check.mode = "Error"`.
- **Size:** about 1,570 lines of C# in 78 source files, 1 root project, 1 test project. The engine rules give one type in each file and three files in each slice.

## Two user flows

The user never calls a command for a block. The user asks the agent. The agent skills in `agent/` call the `dockit` commands.

```mermaid
flowchart LR
    U[User: dump and template] --> F[Agent: fill skill]
    F -->|new, sheet| K[dockit]
    F -->|save all slots| K
    K -->|errors for each slot| F
    A[User: change in words] --> J[Agent: adjust skill]
    J -->|sheet, save patch| K
    K --> S[(JSON files)]
    K --> I[(SQLite index)]
```

| Flow | Commands of the agent |
|---|---|
| Fill a document | `new`, `sheet`, `save --data` (all slots), `save --data` (failed slots only) |
| Adjust a document | `sheet`, `save --data` (patch with `set`) or `save --field <path> --value <value>` |

Each command is one request. The console host of Umpire selects the request by its name, and gives each `--option` to the request parameter with the same name. Example: `dockit render --doc dockit-brief --format md --store store`. The store folder comes from `--store`, else `$DOCKIT_STORE`, else `./store`.

Run both flows on a copy of the sample store: `./demo.sh`. Run the tests: `dotnet test DocKit.slnx`.

## Layout

The spike is an Umpire app with the VSA pack: one root project, one folder for each module, one folder for each slice. A slice has three files: request, response and handler. The handlers derive from `DocKitHandler`, which prints the response and changes a `DocKitException` into an error result. The plugin module `Store` holds the shared domain and the infrastructure. Each feature module uses it.

```
dockit/
├─ DocKit.csproj            root project: Umpire.Console, Umpire.Vsa, Umpire.Engine
├─ .umpireconfig            rule values of the engine (check mode Error)
├─ State/                   state of the architecture check (written by the build, keep in git)
├─ App/
│  ├─ Program.cs            AppBuilder<DocKitApp>.WithHost(new ConsoleHost(args)).Run()
│  ├─ DocKitApp.cs          App<VsaKernel>
│  ├─ Features/
│  │  ├─ Library/           Slices: ListLibrary (library)
│  │  ├─ Documents/         Domain: ChangeSet, DocumentChanges, PropValues, SlotWriter
│  │  │                     Slices: NewDocument (new), SaveDocument (save)
│  │  ├─ Render/            Domain: HumanOutput, AgentOutput; Domain/Shared: AgentDoc and its parts
│  │  │                     Slices: RenderDocument (render), FillSheet (sheet)
│  │  └─ Relations/         Slices: Backlinks (backlinks), View (view)
│  ├─ Plugins/Store/
│  │  ├─ Domain/Shared/     TemplateDef, PropDef, SlotDef, BlockDef, FieldDef, ...
│  │  ├─ Domain/            DocumentRecord, RichText, PropValue, Tokens, Resolver, JsonPaths,
│  │  │                     ILibrary, IDocs, ISchemaCheck, IRenders
│  │  ├─ Infrastructure/    files, SQLite index, schema check, Mustache renders
│  │  └─ Handlers/Requests/ DocKitHandler (base of each handler)
│  └─ Tests/                DocKit.Tests.csproj (NUnit, Umpire.Testing)
├─ agent/                   skills: fill.md, adjust.md
├─ store/                   sample library, templates, formats, documents
└─ examples/                a dump and the agent files of the demo
```

| Class | One job |
|---|---|
| `SaveDocumentHandler` | Reads the change set, applies it, saves the file and the index |
| `ChangeSet` | Reads the JSON of the agent, or one field and value |
| `DocumentChanges` | Applies title, properties, slots and patches. Gives errors for each slot |
| `SlotWriter` | Parses tokens and checks one slot |
| `PropValues` | Converts one property value (link, number, text) |
| `SqliteIndex` | Keeps the index in step with the files |
| `IndexWriter` | Writes the rows and refs of one document |
| `Rollups` | Calculates the stored rollups of one document |
| `IndexQueries` | All reads of the index |

The rules of the engine that shape the code:

- A Domain class does not use Infrastructure. So the feature domains use interfaces of the plugin domain (`ILibrary`, `ISchemaCheck`, `IRenders`, `IDocs`), and the plugin infrastructure gives the implementations.
- A response uses only the published domain (`Domain/Shared/`). So the definitions and the agent output are in `Domain/Shared/`.
- No comments in C# code, one type in each file, 120 characters in a line, 40 lines in a method.

## Build

The Umpire packages come from the GitHub Packages feed in `nuget.config`. Set `GITHUB_TOKEN` before a restore, for example to the output of `gh auth token`. If the feed is not available, make a local feed from the vsa-template repository at tag `v0.2.0-preview.42`:

```bash
dotnet pack pack.slnx -c Release -o <feed folder> -p:Version=0.2.0-preview.42
dotnet restore DocKit.slnx --configfile <config with the feed folder and nuget.org>
```

`pack.slnx` lists each project under `src/`, as the publish workflow of vsa-template makes it.

## Data model

| Record | File | Holds |
|---|---|---|
| Library | `store/library.json` | Library guide (house style) |
| Block | `store/blocks/<id>/` | Schema, guide, one render for each format |
| Template | `store/templates/<id>.json` | Typed properties and slots |
| Slot | in the template | Block and one slot instruction |
| Format | `store/formats/<f>/page.mustache` | Page render of a format |
| Document | `store/docs/<id>.json` | Title, context, properties, slot data |

```json
{ "id": "dockit-brief", "template": "concept-brief", "title": "DocKit brief",
  "context": "DocKit keeps documents as data...",
  "links": { "b_project": ["dockit"] },
  "props": { "b_status": "draft", "b_effort": 5 },
  "slots": { "idea": { "title": "Block documents with live relations",
    "topics": [ { "subtitle": "Owner",
      "text": [ "The lead of ", { "$ref": "dockit", "prop": "title" }, " is ", { "$ref": "dockit", "prop": "j_lead" }, "." ] } ] } } }
```

- **Typed records** hold each shape that the code knows: `TemplateDef`, `BlockDef`, `FieldDef`, `DocumentRecord`, `PropValue`, `RichText`. The JSON reader makes them one time, at the edge.
- **JSON nodes** hold only slot content, because a block gives its shape at run time. Only `SlotWriter`, `DocumentChanges`, `ChangeSet`, `SchemaChecker`, the two outputs and `IndexWriter` read slot content.
- A **property** has a fixed id. The index has one column for each property id. Views, rollups and `$ref` read properties.
- A **slot** holds block data. A text field is a string, or a list of parts with `$ref`.
- A **block schema** uses a short form: `line`, `text`, `number`, `bool`, `list`, `block`. The `block` type puts a child block in a field. The checker compiles the short form to JSON Schema.
- The agent writes tokens `{{Title.Field}}`. The save changes each token to a `$ref` with ids. The agent output gives the tokens back with the current names.

## Checks of the spec

| Use case | Test | Result |
|---|---|---|
| E1 Fill from a dump | `E1_FillAllSlotsFromADumpInOneSave` | Pass |
| E1 Failed slot only | `E1_ASlotThatFailsTheCheckIsNotSavedAndTheOthersAre` | Pass |
| E2 Values of another document | `E2_AValueChange…`, `E2_ARename…` | Pass |
| E3 Same render in each document | `E3_EachDocument…`, `E3_AChildBlock…` | Pass |
| E4 Change data, not code | `E4_APatch…` (2 tests) | Pass |
| E5 Clear instructions | `E5_TheSheetGives…` | Pass |
| E6 No instructions in output | `E6_HumanOutputHasNoInstructions…` | Pass |
| Relations | `RelationTests` (11 tests) | Pass |

## Findings: the features that the system needs

1. **One save for many slots, with errors for each slot.** The fill flow needs this. A slot that fails stays as it was, and the agent sends only that slot again.
2. **A patch by field path** (`idea.topics[1].text`). The adjust flow needs this, with the same token parse and schema check as a full fill.
3. **Typed properties beside slots.** Slots hold content. Views, rollups and links need typed properties with fixed ids. The spec does not have this split yet.
4. **The sheet is the agent output.** One builder gives the fill sheet and the agent output: slot instruction, block guide, field guides, shape, values in token form.
5. **A page render for each format.** A format folder holds the page shell. Blocks hold only their own render. A new output format is data only.
6. **Child blocks in the schema.** The `block` field type gives composition (C2) with no extra record type.
7. **A check of file times at start.** An edit outside DocKit, a file move or a template change makes the index stale. The index finds this and rebuilds (about 1 ms for the sample).

## Limits of the spike

- The console host reads `--name value` only. A value that starts with `-` is lost, so `save` reads stdin when it has no `--data` and no `--field`. A flag needs a value, for example `--desc true`.
- A command line with no command name stops with a stack trace from the console host.
- A slot cannot change its block yet. A block change (E4) needs a refill command that reads the kept context.
- A rollup of a rollup is not calculated. A rollup updates one level only.
- A link column in the index keeps the first id only. A lookup through many links reads the `refs` table.
- No block versions: `panel` has one version.
- No `ask` command and no queries with tags (V2).
- A field path that the agent writes must match the agent output. A wrong path gives an error for that path only.

## Non-goals

- No LLM call inside DocKit. Reason: the agent writes the content, DocKit gives the sheet and checks the result.
- No editor or front end. Reason: the spike checks the core and the agent layer.

## Open questions

- Q2 to Q9 of the spec: the spike uses each default.
- Umpire 0.2.0-preview.42 is old. The vsa-template refactor can change the host, the test base and the rules. Must the full version wait for the refactor?
- Must a slot change its block with a refill command in V0, or only in V1?
- Must the typed properties and the slots of a template go into the spec as two parts?
