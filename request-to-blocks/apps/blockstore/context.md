# App: Block store (playground/block-store)

A Notion-like store with no editor. Pages are trees of blocks. A collection is a typed database: its rows are pages with property values. A template makes new pages. An HTTP API maps each route to one slice. Storage is in memory (`IRepository<T>`), one host.

Each write slice publishes a change (document id, key, kind, version) to the change feed. Observers (`IChangeObserver`) react to each change: today only the change log (last 100 changes, in memory).

## Capability catalog

| ID | Kind | Content |
|---|---|---|
| documents | capability | Document (Id, Key, Title, CollectionId, Properties, Content, Version), Block (Type, Data, Content), DocumentResolver |
| create-document | command slice | CreateDocumentCommand(Title, Collection?, Properties?, Content?) -> DocumentRef; a row gets a key of its collection (TASK-3) |
| get-document | view slice | GetDocumentCommand(KeyOrId) -> DocumentView with the live part of each block |
| write-blocks | command slice | WriteBlocksCommand(Document, ExpectedVersion, Ops: insert, update, move, delete) -> all or none; version conflict error |
| set-properties | command slice | SetPropertiesCommand(Document, Title?, Properties, ExpectedVersion?) -> validates against the schema; unknown property error |
| change-log | automation | Observer: keeps the last 100 changes in memory; GET /api/changes |
| text-block-type | block type | paragraph, heading, bullet, todo, quote, callout; spans with marks or a mention (key); a mention resolves to the current title, or "missing" |
| view-block-type | block type | A live query of a collection: collection, filter ($this), sort, columns |
| collections | capability | Collection (Key, Name, KeyPrefix, Schema of PropertyDef), FilterSpec, SortSpec |
| define-collection | command slice | DefineCollectionCommand(Key, Name, KeyPrefix, Schema) -> makes or replaces a collection |
| query-rows | view slice | QueryRowsCommand(Collection, Filter, Sort, Columns?) -> rows; filter ops eq, neq, contains, gt, lt, empty, not_empty |
| text-property, number-property, checkbox-property, select-property | property types | Validate, match, compare; select sorts by option order |
| relation-property | property type | Links rows to pages of a target collection; shows the current key and title; sorts by the number of links |
| templates | capability | Template (Key, Name, Collection?, TitleFormat, Defaults, Content) |
| define-template | command slice | DefineTemplateCommand(Key, Name, Collection?, TitleFormat, Defaults?, Content) |
| instantiate | command slice | InstantiateCommand(Template, Title, Inputs?, Properties?) -> a new page or row; placeholders {{title}}, {{today}}, {{input:x}} |

Extension points: a new block type (IBlockType), a new property type (IPropertyType), a new placeholder function (ITemplateFunction), a new change observer (IChangeObserver).
No other capability exists in the app. Other systems (search, email, push, scheduler, files, identity, Notion mirror, webhooks) are in the system catalog below.
