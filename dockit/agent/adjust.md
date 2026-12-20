---
name: dockit-adjust
description: Change parts of a DocKit document from a request in words, for example "make the idea shorter". Use when the user asks for a change to an existing document.
---

# Adjust a document

The user asks for a change in words. The user does not name fields or blocks.

## Steps

1. Get the agent output: `dockit sheet --doc <doc>`.
2. Select the fields that the request is about. Use the slot instructions and the field values to find them.
3. Write a patch: `{ "set": { "<path>": <value> } }`. A path is a field path from the agent output, for example `idea.topics[1].text`.
   - To change a full slot, use `{ "slots": { "<slot>": { ... } } }`.
   - To change a property, use `{ "props": { "<Name>": <value> } }`. To rename, use `{ "title": "..." }`.
   - Keep each token (`{{Title.Field}}`) in the text, unless the user asks to remove it.
   - Obey the `guide` of each field and the `libraryGuide`.
4. Save: `dockit save --doc <doc> --data <file>`. For one field, use `dockit save --doc <doc> --field <path> --value <value>`. If `ok` is false, fix the slots in `errors` and save again.
5. Tell the user what changed, in one or two sentences, and show the changed part.
