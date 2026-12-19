# Request to spec

A spike of the front end of the playbook flow: one change request in, one structured spec out. The spec has a change type, a target from the catalog, and EARS requirement lines. With prompt v1, Opus gets the change type and the target correct on 21 of 23 samples, with the same answer in each run.

## Flow

```
request (prompt or issue) + context pack (catalog with IDs)
  → claude -p, prompt.md, --json-schema spec.schema.json
  → spec v0 (JSON)
  → score.py: schema, change type, target, EARS lint, stability
```

## Spec v0

| Field | Content |
|---|---|
| `change_type` | `new_feature`, `extend`, `change_behaviour`, `bug_fix`, `refactor`, `chore`, `decision` |
| `target` | One catalog ID, or `new` with `new_name` |
| `status` | `ready` or `needs_answers` |
| `requirements` | EARS lines: `pattern`, `subject`, `text`, `source` (`request` or `inferred`) |
| `open_questions` | 3 maximum |

Side effects: none. The front end reads the request and the context pack, and writes one spec.

## Samples

23 samples in `samples/labels.json`:

- R1 to R15: real issues of vsa-template, vsa-design, playground and claude-plugins.
- N1 to N8: made requests on the Notes app (`tests/Fixtures/Notes` of vsa-template).

A label can accept more than one value when two readings are correct.

## Results

Each Sonnet run is repeated 3 times. "Stable" counts the samples with the same change type and target in all runs.

| Prompt | Model | Type and target | Stable | EARS faults |
|---|---|---|---|---|
| v0 | Opus | 78% | 23/23 | 8/131 lines |
| v0 | Sonnet | 75% | 21/23 | 40/344 lines |
| v1 | Opus | 91% | 23/23 | 4/132 lines |
| v1 | Sonnet | 87% | 20/23 | 33/351 lines |

Schema: 100% valid in all runs. Cost: about 0.04 USD for each Opus run and 0.015 USD for each Sonnet run.

Prompt v1 changes one rule: `decision` only when the goal is a choice. Ideas keep their work type with `status: needs_answers`.

## Findings

1. **Change type is learnable with ordered rules.** The v0 misses were rule gaps (an idea or a list of options became `decision`). One rule fixed them.
2. **extend or new_feature is a definition question.** N5 (email the author) and N6 (due date reminder) fail in all runs: the model says `new_feature` for email and `extend` for reminders. The labels say the opposite. A rule must say what makes a capability new.
3. **The catalog IDs make the target easy.** With a closed list of IDs, the target is correct in 91% of runs.
4. **Subjects name new parts.** The EARS subjects often name new handlers ("ArchiveNote handler"). This is design, not spec. Spec to block graph must decide if it uses these names.
5. **EARS faults are mostly two behaviours in one line** ("shall X and publish Y"). Opus has few faults; Sonnet has more.
6. **Mixed requests stay open.** R8 ("decide, then add a release workflow") is unstable on Sonnet. Mixed requests are out of scope for v0.

## Run

```
python run.py --model sonnet --repeats 3 --out results/v1
python run.py --model opus --out results/v1
python score.py results/v1
```

## Open questions

- What makes a capability new: a new entity, a new external system, or a new module folder?
- Do EARS subjects name existing catalog parts only, or can they name new parts?
- Which model for the front end: Opus (stable, fewer EARS faults) or Sonnet (lower cost)?
