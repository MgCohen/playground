# DocKit spike

A minimal C# spike of DocKit: each document is data, a list of filled blocks. One JSON source gives the human output (HTML, Markdown) and the agent output. The spike checks the shape of the code before the full version in its own repository.

- **Source:** the DocKit spec (capabilities C1 to C24, use cases E1 to E6) and the DocKit relations spike.
- **Result:** the two user flows work: fill a document from a dump, and adjust parts of it. 22 NUnit tests pass, one for each use case or relation rule.
- **Size:** about 1,550 lines of C# in 35 source files, 1 root project, 1 test project.

## Two user flows

The user never calls a command for a block. The user asks the agent. The agent skills in `agent/` call the `dockit` commands.

```mermaid
flowchart LR
    U[User: dump and template] --> F[Agent: fill skill]
    F -->|new, sheet| K[dockit]
    F -->|save all slots| K
    K -->|errors for each slot| F
    A[User: change in words] --> J[Agent: adjust skill]
    J -->|render agent, save patch| K
    K --> S[(JSON files)]
    K --> I[(SQLite index)]
```

| Flow | Commands of the agent |
|---|---|
| Fill a document | `new`, `sheet`, `save` (all slots), `save` (failed slots only) |
| Adjust a document | `render --format agent`, `save` (patch with `set`) |

Run both flows on a copy of the sample store: `./demo.sh`. Run the tests: `dotnet test DocKit.slnx`.

## Layout

The spike uses the VSA shape of the vsa-template repository, with no Umpire packages: one root project, one folder for each feature, one folder for each slice. A slice is one file: its request, its response, its handler and its CLI command. The slices are only the commands of the two user flows, plus `backlinks` and `view` for the relations. `Bus` sends each request to the handler of its type. Each class has one job, and no class has more than 80 lines.

```
dockit/
├─ DocKit.csproj            root project: compiles App/, except App/Tests/
├─ App/
│  ├─ Host/                 Program (CLI root), Cli (send and print), Bus, Services
│  ├─ Features/
│  │  ├─ Library/           Slices: ListLibrary (library)
│  │  ├─ Documents/         Domain: PropValues, SlotWriter, SlotChanges
│  │  │                     Slices: NewDocument (new), SaveDocument (save, set)
│  │  ├─ Render/            Domain: HumanOutput, AgentOutput.  Slices: RenderDocument (render, sheet)
│  │  └─ Relations/         Slices: Backlinks (backlinks), View (view)
│  ├─ Plugins/
│  │  ├─ Store/             StoreFolder, LibraryFiles, DocumentFiles, Definitions, DocumentRecord,
│  │  │                     Values (RichText, PropValue), JsonPaths, JsonText
│  │  ├─ Schema/            SchemaCompiler (short form to JSON Schema), SchemaChecker (JsonSchema.Net)
│  │  ├─ Text/              Tokens, Resolver, IDocs
│  │  ├─ Index/             IndexDb, SqliteIndex (tables, stale check, rebuild, update),
│  │  │                     IndexWriter, Rollups, IndexQueries, DocLookup
│  │  └─ Renders/           Mustache (Stubble)
│  └─ Tests/                DocKit.Tests.csproj (NUnit)
├─ agent/                   skills: fill.md, adjust.md
├─ store/                   sample library, templates, formats, documents
└─ examples/                a dump and the agent files of the demo
```

| Class | One job |
|---|---|
| `SaveDocumentHandler` | Coordinates a save: title, properties, slots, index |
| `SlotChanges` | Gives the new data of each slot from full slots and patches |
| `SlotWriter` | Parses tokens and checks one slot |
| `PropValues` | Converts one property value (link, number, text) |
| `SqliteIndex` | Keeps the index in step with the files |
| `IndexWriter` | Writes the rows and refs of one document |
| `Rollups` | Calculates the stored rollups of one document |
| `IndexQueries` | All reads of the index |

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
- **JSON nodes** hold only slot content, because a block gives its shape at run time. Only `SlotWriter`, `SlotChanges`, `SchemaChecker`, the two outputs and `IndexWriter` read slot content.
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

- The JSON Schema errors of a text field are long, because text has two shapes (string or parts).
- A slot cannot change its block yet. A block change (E4) needs a refill command that reads the kept context.
- A rollup of a rollup is not calculated. A rollup updates one level only.
- A link column in the index keeps the first id only. A lookup through many links reads the `refs` table.
- No block versions: `panel` has one version.
- No `ask` command and no queries with tags (V2).
- A field path that the agent writes must match the agent output. A wrong path gives an error for that path only.

## Non-goals

- No LLM call inside DocKit. Reason: the agent writes the content, DocKit gives the sheet and checks the result.
- No editor or front end. Reason: the spike checks the core and the agent layer.
- No Umpire packages or rule engine. Reason: the spike uses only the VSA shape, so it does not depend on the state of the engine.

## Open questions

- Q2 to Q9 of the spec: the spike uses each default. See the comments that name a question in the code.
- Must a slot change its block with a refill command in V0, or only in V1?
- Must the typed properties and the slots of a template go into the spec as two parts?
