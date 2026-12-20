---
name: dockit-fill
description: Fill a DocKit document from a context dump and a template. Use when the user gives notes, a dump or a brainstorm and names a template.
---

# Fill a document

The user gives a context dump and a template. The user gets one filled document. The user never calls a command for a block.

## Steps

1. Find the template: `dockit library`. If the user does not name one, select the template whose slots fit the dump.
2. Make the document: `dockit new --template <template> --title "<title>" --context <dump file>`. Give the properties that the dump states with `--changes '{"props.<Name>": <value>}'`.
3. Get the sheet: `dockit sheet --doc <doc>`.
4. Write one JSON file with all slots: `{ "<slot>": { ... }, "props.<Name>": <value> }`.
   - Use the `shape` of each slot for the fields.
   - Use the `instructions` of the slot for what to write, and the `guide` of each field for how to write it.
   - Use the `libraryGuide` for all text.
   - Use only facts from `context`. Do not add facts.
   - To show a value of another document, write a token: `{{Title.Field}}`.
5. Save: `dockit save --doc <doc> --changes <file>`.
6. If `ok` is false, fix only the slots in `errors`, and save only those slots again. Stop after 3 tries and tell the user which slots failed.
7. Give the user the result: `dockit render --doc <doc> --format md`, or the HTML file.
