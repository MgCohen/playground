# Request to blocks: instructions for agents

Read `README.md` first.

## Layout

| Path | Content |
|---|---|
| `split/` | Request to changes: prompt and schema (one change for each intent) |
| `clarify/` | Questions on material gaps, assumptions on minor gaps (OpenSpec rule) |
| `answer/` | The test user: answers the clarify questions from the sample answer sheet (`samples/answers.json`), one fixed model |
| `stage1/` | Request to spec: prompt, spec schema, call output schema (spec and confidence), Notes app context. From request-to-spec prompt v1 |
| `stage2/` | Spec to blocks: prompt and blocks schema (scope, choose, features, compose, drafts) |
| `apps/<app>/` | The context pack and the system catalog of another app (`blockstore`). Label field `app` selects them |
| `catalog/` | System catalog, the template of one catalog entry (`system.schema.json`), and primitive catalog |
| `samples/` | Requests (`requests/<id>.md`) and hand labels (`labels.json`), facts (`facts.json`), answer sheets (`answers.json`) |
| `run.py`, `score.py` | Runner and scorer |
| `results/<name>/` | One JSON file for each run, and `score.md` |
| `lab/` | The lab page: `index.html`, `app.js`, `build_data.py`. `data.json` is built |

## Rules

- Keep all files of this project in this folder. Do not import from `request-to-spec`: copy.
- Do not change `labels.json` to make a run pass. If a label is wrong, change it in its own commit and give the reason.
- Before a prompt change, copy the scored prompt to `prompts/<stage>-v<N>.md`. Score each prompt on the full sample set.
- Do not use an unseen sample (label `"set": "unseen"`) to tune a prompt. Score it only to compare approaches.
- Use `claude -p` with `--json-schema`. Do not parse free text.
- A rule that code can test goes in `score.py`, not only in a prompt.
