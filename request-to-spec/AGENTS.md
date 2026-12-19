# Request to spec: instructions for agents

Read `README.md` first.

## Layout

| Path | Content |
|---|---|
| `prompt.md` | The current prompt. `prompts/` keeps each scored version |
| `spec.schema.json` | Spec v0, the output shape. Draft-07, for `claude -p --json-schema` |
| `context/` | One context pack for each repository or app: the catalog with IDs |
| `samples/` | Requests (`requests/<id>.md`) and hand labels (`labels.json`) |
| `run.py`, `score.py` | Runner and scorer |
| `results/<name>/` | One JSON file for each run, and `score.md` |

## Rules

- Keep all files of this project in this folder.
- Do not change `labels.json` to make a run pass. If a label is wrong, change it in its own commit and give the reason.
- Before a prompt change, copy the scored prompt to `prompts/v<N>.md`. Score each prompt on the full sample set.
- Use `claude -p` with `--json-schema`. Do not parse free text.
- The spec is the input of two other flows (spec to block graph, intent to workflow). A change of `spec.schema.json` is a change of their input: give it a new version.
