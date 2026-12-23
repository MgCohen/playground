# Request to blocks

A spike of the full playbook flow: one change request in, three levels out. The levels are the systems that the change touches, the features of each system, and the primitive steps of each new or changed feature. On 11 Notes app samples, all 44 runs pass the code checks, and Sonnet matches the hand labels in 97% of runs.

## Flow

```
request text
  → split: claude -p, split/prompt.md → changes, one for each intent, each with its own facts
  → for each change:
      → clarify: clarify/prompt.md → questions (material gaps only) and assumptions (minor gaps)
      → answers: the test user (answer/prompt.md, one fixed model) answers from samples/answers.json
      → stage 1: stage1/prompt.md, stage1/output.schema.json → spec: capabilities, EARS lines R1..Rn
      → stage 2: stage2/prompt.md, stage2/blocks.schema.json + catalog/systems.yaml + catalog/primitives.yaml
      → blocks: scope, choose, features, compose, drafts
  → score.py: code checks (no labels), then gold tests (samples/labels.json)
```

The shapes come from the "Prompt to blocks: target shapes" page (https://claude.ai/artifact/EY9oj6z4LbZy4QpHvWmMCY). Stage 2 gives all levels in one JSON object.

## Output: blocks v0

| Field | Content |
|---|---|
| `scope` | Change type, systems (role, change), links (`from`, `to`, `uses`) |
| `choose` | One provider for each needed feature with two or more providers |
| `features` | Features of each system: `new`, `changed` or `reused`, with EARS line IDs |
| `compose` | Steps of each new or changed feature: one primitive and an argument |
| `drafts` | Draft primitives and missing systems (the side effects) |
| `open_questions` | 3 maximum |

Side effects: none outside the result file. A draft primitive or a missing system is a proposal for a human. The flow never changes a catalog.

## Catalogs

- `catalog/systems.yaml`: 6 systems. `notes` is the app (`tests/Fixtures/Notes` of vsa-template). Two email providers (`smtp-mailer` in use, `notify-hub` not in use), `scheduler`, `file-store` and `search-index` test the provider rule and the scope rule.
- `catalog/primitives.yaml`: the 10 primitives of the shapes page. Stage 2 can also give the op `draft`.

## Checks and gold tests

Code checks need no label:

- Each system, changed feature, reused feature and call is in the catalog.
- Each EARS line goes to a new or changed feature.
- Each new or changed feature has steps. A reused feature has none.
- Each call has a link, and each link has a call.
- Each `on` step has an event that a step or a catalog system publishes.
- Each provider choice obeys the rules `forced_by`, `in_use`, `preference`. Code calculates `in_use` and `preference` again.
- Each spec capability with status `modified` is a changed feature in the blocks (from v7).

Gold tests use `samples/labels.json`: systems, links, provider, changed features, reused features, count of new features, and step recall. "All gold" uses the first five tests. The count of new features is shown for information only (user decision, 2026-12-19): the number of new features follows how finely the model cuts them, as the number of changes does. A gold step can accept alternatives (`move|transform`).

## Samples

| ID | Request | Tests |
|---|---|---|
| N1 to N8 | Made requests of the request-to-spec spike | Extend, bug fix, change, refactor |
| P1 | The sample of the shapes page | Four new features, one changed, one link |
| M1 | Push notification on delete | `forced_by`: only `notify-hub` sends push |
| M2 | Count of notes for each author | One system, one step |
| B1 to B16, BX1, BX2 | Block store app (`apps/blockstore/`), drafts for review | Larger and vague requests, no new feature, changes to existing features, two or three intents |

Each label has `app` (`notes` or `blockstore`) and `set` (`seen` or `unseen`). The 6 unseen samples (B5, B10, B12, B14, B16, BX2) are never used to tune a prompt. A block-store label also lists the user-visible behaviors; the scorer does not test them yet.

Labels N2, N6 and N7 accept more than one reading: tags can be a change of `create-note`, a reminder can cancel its job on delete, and a read model can have one projection for each event.

## Results (v0)

Sonnet: 3 runs for each sample. Opus: 1 run.

| Test | Opus | Sonnet |
|---|---|---|
| Code checks pass | 100% | 100% |
| All gold tests pass | 91% | 97% |
| Systems, links, provider, reused | 100% | 100% |
| Step recall | 94% | 97% |
| Steps for each run | 7.5 | 5.8 |
| Same levels 1 and 2 in all runs | - | 7/11 |
| Same steps in all runs | - | 1/11 |
| Cost for each run (USD) | 0.096 | 0.031 |

`results/v0/score.md` gives each run.

## Results (v11: Opus 5.6, Sonnet 5.6 and Fable 5.2)

The same flow and prompts as v10, with new models. The full flow runs again (split to blocks). Opus and Sonnet: 3 runs for each sample. Fable: 1 run. The test user is fixed to `claude-sonnet-5-6`. From v11, each result file records the model IDs that answered (`models_seen`). The CLI names `opus` and `sonnet` now point to 5.6; the earlier batches used those names and did not record the ID (most likely 5.5).

| Test | Opus 5.6 | Sonnet 5.6 | Fable 5.2 |
|---|---|---|---|
| Checks pass | 100% | 100% | 100% |
| All gold tests pass | 100% | 100% | 100% |
| Step recall | 96% | 96% | 98% |
| Changes that ask | 14 of 54 | 14 of 54 | 2 of 18 |
| Cost for each run (USD) | 0.164 | 0.095 | 0.391 |

- All three models pass all checks and all gold tests in all runs (98 runs, no errors).
- Sonnet 5.6 asks as often as Opus (14 of 54). Sonnet 5.5 asked in 0 or 1 change.
- The 14 samples do not separate the models now. More and harder samples are necessary.

## Results (v10: a note field in each step)

The v9 check fails came from notes in `arg`, for example `notify-hub.send-push (AuthorId on event...)`. The code compares `arg` to the catalog, so the extra text failed the check. Change: each step has an optional `note` field (blocks schema v2), and the stage 2 prompt says that `arg` of publish, on and call is only the name. `run.py --stage2-from results/v9` keeps the v9 specs and runs stage 2 only.

| Test | Opus | Sonnet |
|---|---|---|
| Checks pass | 100% (v9: 96%) | 98% (v9: 100%) |
| All gold tests pass | 100% | 93% (v9: 100%) |

- No `arg` has extra text now (0 of 166 publish, on and call steps). The models use `note` often (about 250 steps).
- Sonnet stage 2 varies from run to run on the same specs: a link from `notes` to its own `create-note` (N8, 2 runs), `list-notes` changed in M2 (1 run), an invented feature `notebook` (N2, 1 run). These are not about the note field.

## Results (v9: a called provider feature is not modified)

One rule in stage 1: a feature of another system that the change only calls is not modified, also when the call carries new content. This fixes the v8 Sonnet misses on M1 and N5.

| Test | Opus | Sonnet |
|---|---|---|
| All gold tests pass (54 units each) | 100% | 100% |
| Checks pass | 96% | 100% |
| Runs where all parts pass | 100% | 100% |
| Changes that ask (answered by the test user) | 15 of 54 | 0 of 54 |
| Cost for each run (USD) | 0.149 | 0.064 |

- First batch with all gold tests passed in all runs of both models.
- The labels are small (14 samples, one app). The next step is more samples, not more prompt rules.

## Results (v8: one change for each intent, behaviours in the spec)

User decision (2026-12-20): one change for each intent (one goal). The behaviours that the user sees stay in that change: the spec gives one requirement (behaviour) for each, as OpenSpec does ("state one behavior per requirement"). Changes: the split prompt no longer has my example "archive and email is one change", and the spec has a new level `behaviors` (B1, B2, ...). Each EARS line names its behaviour. Two new code checks: each behaviour has a line, and each line names a behaviour.

| Test | Opus | Sonnet |
|---|---|---|
| All gold tests pass (54 units each) | 96% | 81% |
| Split right (X samples) | 100% | 100% |
| Changes that ask (answered by the test user) | 16 of 54 | 1 of 54 |
| Cost for each run (USD) | 0.172 | 0.072 |

- The split is now stable: each sample gives the same number of changes in all runs of both models (1, or the number of parts).
- About 3 behaviours for each change. P1 gives 4 to 5 (archive, leave the list, archive list, email, undo).
- Sonnet misses M1 (3 runs) and N5 (1 run): stage 1 marks the provider feature (`notify-hub.send-push`, `smtp-mailer.send-email`) as a modified capability, but the change only calls it. The v7 rule then makes it a changed feature.

## Results (v7: stage 2 reads the spec capabilities)

One change: stage 2 starts from the spec capabilities. A `modified` capability becomes a changed feature, not a new one. A new code check finds a `modified` capability that is not changed. To isolate the change, `run.py --stage2-from results/v6` keeps the v6 splits, answers and specs, and runs stage 2 only.

| Test | Opus | Sonnet |
|---|---|---|
| All gold tests pass (54 units each) | 98% (v6: 91%) | 96% (v6: 87%) |
| Checks pass | 93% (v6: 91%) | 94% (v6: 89%) |
| Runs where all parts pass | 98% | 95% |

- N3 now passes in all runs of both models.
- The new check also fails v6 runs: 5 of the v6 gold misses had a `modified` capability that stage 2 did not change.
- A stage 1 error now goes into the blocks. Sonnet N6: the spec marks `scheduler.schedule-at` as modified, so stage 2 marks it changed, with no steps.
- Opus writes notes in a `call` argument (`smtp-mailer.send-email (right away)`), and the check fails. Cost in `score.md` is for stage 2 only.

## Results (v6: test user, same run count for each model)

A fair comparison. No prompt change. (1) Opus also does 3 runs for each sample. (2) A test user answers the clarify questions: one fixed model (Sonnet) and a hand-written answer sheet for each sample (`samples/answers.json`, from the facts and the labels). So no change stops, and each model gets the same answers. (3) The split size is free in X samples too: each change goes to the part where it fits best.

| Test | Opus | Sonnet |
|---|---|---|
| All gold tests pass (54 units each) | 91% | 87% |
| Runs where all parts pass | 88% | 83% |
| Changes that ask (answered by the test user) | 22 of 66 | 1 of 55 |
| Split right (X samples) | 100% | 100% |
| Cost for each run (USD) | 0.189 | 0.075 |

- The v5 gap between the models came from the setup: Opus did 1 run for each sample, and its asked changes were not scored.
- The test user answered 29 questions: 24 from the sheet, 5 with the recommended option.
- Opus misses: N3 (4 runs) and P1. Sonnet misses: N8 links (2), M1 (2), N1, N3, N5.
- N3: the spec says `list-notes` is modified, but stage 2 makes a new feature. Stage 2 does not read the spec capabilities.
- Opus splits finer: 66 changes against 55.
- With the new X scorer, v4 is Opus 91% / Sonnet 78%, and v5 is Opus 73% / Sonnet 92%.

## Results (v5: material gaps only, facts for each change, free split size)

Three user decisions on v4. (1) A gap is material only if it changes the scope or the main behaviour; each edge case becomes a recorded assumption. (2) The split step gives each change only its own facts. (3) The split size is free: it follows the size of the request. A sample with one intent is scored on the merged output of all its changes. X1 to X3 still need one change for each part.

| Test | Opus | Sonnet |
|---|---|---|
| Changes that ask the user | 10 of 23 | 2 of 55 |
| All gold tests pass, units that went through | 64% (11 units) | 92% (52 units) |
| Systems | 91% | 100% |
| Runs where all parts pass | 29% | 86% |
| Split right (X samples) | 93% | 100% |
| Cost for each run (USD) | 0.161 | 0.069 |

- Sonnet: almost no questions, and the gold result is near v0 again.
- Opus still asks in 43% of its changes, about real but small scope points ("does the list show the tags?").
- The count of new features is now for information only (user decision). Before that change: Opus 45%, Sonnet 81%. 8 of 15 misses were N7, with a third new feature.
- Asking does not make a unit fail: a change that asks is not scored. Opus has 11 scored units only, so one miss is 9 points.
- N3 misses (3 runs): stage 1 marks `list-notes` as modified, but stage 2 makes a new feature with the same steps. Stage 2 does not read the spec capabilities.
- P1 gives 1, 2 or 3 changes. Its merged output passes.

## Results (v4: split, and the OpenSpec rules)

The "All gold" figures in the sections for v0 to v4 include the count of new features. `results/<name>/score.md` has the figures without it: v0 91/97%, v1 64/73%, v2 73/73%, v3 82/79%, v4 82/68% (Opus/Sonnet).

The flow now starts with a split step: one change for each intent (`split/`). The clarify step uses the OpenSpec rule: it asks about each material gap before the spec, and records an assumption for a minor gap. It never keeps a question open. The spec lists the capabilities (new or modified) before the EARS lines. Three new samples (X1 to X3) have more than one intent. Their labels are the labels of their parts. A change that asks stops: the runner has no user.

| Test | Opus | Sonnet |
|---|---|---|
| Split right | 86% | 93% |
| Changes that ask the user | 8 of 20 | 13 of 57 |
| All gold tests pass, changes that went through | 73% | 61% |
| Step recall | 100% | 95% |
| Cost for each run (USD) | 0.152 | 0.064 |

- The split is right for X1 to X3 in all runs. P1 splits into "archive" and "undo" in all runs. The label expects one change.
- The clarify step asks about edge cases (time zone, a title that is too long, upper or lower case). OpenSpec counts acceptance criteria as material, so these become questions.
- The facts are for the full request. In X2, 2 of 4 runs add the email to the delete change.
- The new facts for N7 add a third new feature. M1 marks `send-push` as changed.

## Results (v3: confidence out of the spec)

The spec holds only the change. The stage 1 call returns `{spec, confidence}` (`stage1/output.schema.json`). Only the spec goes to stage 2. The run record keeps the confidence in `stage1`. A catalog entry also has a template now: `catalog/system.schema.json`.

| Test | Opus | Sonnet |
|---|---|---|
| Code checks pass | 100% | 97% |
| All gold tests pass | 64% | 67% |
| Systems and links | 100% | 100% |
| Step recall | 100% | 100% |
| Cost for each run (USD) | 0.121 | 0.053 |

- No loss against v2: the move of the confidence does not change the output.

## Results (v2: facts, and open points)

The flow never answers a question itself. The clarify step gets the facts of the sample (`samples/facts.json`) and gives options for each question. A question with no answer stays open: the spec writes one "Where <option>" line for each option, and the blocks support each option with a setting.

| Test | Opus | Sonnet |
|---|---|---|
| Code checks pass | 91% | 91% |
| All gold tests pass | 64% | 61% |
| Systems and links | 100% | 100% |
| Step recall | 100% | 100% |
| Steps for each run | 15.6 | 13.9 |
| Questions for each run | 2.1 | 1.8 |
| Cost for each run (USD) | 0.147 | 0.059 |

- The facts fix the scope: systems and links are correct in all runs.
- An open question makes the output wider: each option adds features and steps. Steps for each run go from about 7 to about 14. Most gold misses are extra changed features from an option, for example "a user must unarchive a note before a delete" changes `delete-note`.
- The open questions are real gaps, for example "where does the email address of the author come from?".

## Results (v1: with the clarify step and default answers)

The spec has no questions: the clarify step asks them first, and the spec waits for the answers. `run.py` uses the default answers. The clarify step and stage 1 also read the system catalog.

| Test | Opus | Sonnet |
|---|---|---|
| Code checks pass | 100% | 94% |
| All gold tests pass | 64% | 70% |
| Step recall | 97% | 97% |
| Cost for each run (USD) | 0.116 | 0.048 |

- The default answers make the scope wider than the labels. Example: P1 asks "send the email at once, or after the 10 seconds of undo?", and the default answer "after" adds the `scheduler`.
- Without the system catalog (`results/v1-no-catalog`), the default answers add a new email port in place of `smtp-mailer`.
- Next: give each sample fixed answers (facts), so that the labels and the answers agree.

## Findings (v0)

1. **The levels 1 and 2 are reliable.** Systems, links and the provider are correct in all runs. Code can check the provider rule, so the model only reads the catalog.
2. **The variance is in side effects.** In 4 of 11 samples, Sonnet does not always give the same features. Example: N6 cancels the reminder job on delete in 3 of 4 runs. The model decides how far to follow a consequence.
3. **One fault type:** in M1, Opus and 1 Sonnet run mark `delete-note` as changed. `delete-note` already publishes `NoteDeleted`, so no change is necessary.
4. **Steps are correct but not repeatable.** Step recall is 94% to 97%, but the steps are the same in all runs for 1 sample only. Arguments are free text, and extra `check` steps vary. A comparison of steps needs a normal form for arguments.
5. **The primitive list misses `log`.** 7 runs ask for a `log` or `log-error` primitive. 3 runs ask for `confirm` (N4), which is a user interaction.
6. **Stage 2 does not depend on the change type.** N8 is `new_feature` on Opus and `extend` on Sonnet, but both give the same scope and features.
7. **Sonnet is sufficient for stage 2.** It has more gold passes than Opus at one third of the cost. Opus gives more steps.

## Open questions

- Add `log` as primitive 11? Is `confirm` a primitive, or a part of the UI that is out of scope?
- Must a changed feature have a step that the catalog feature does not have? A code check can find the M1 fault if the catalog lists the steps of each feature.
- Next samples: block-store and session-orchestrator, with their own system catalogs.
- Normal form for step arguments: entity, set and filter as fields, not free text?

## Run

```
python run.py --model sonnet --repeats 3 --out results/v0
python run.py --model opus --out results/v0
python score.py results/v0
```

`run.py` skips a result file that exists. Delete it to run that sample again.

## Lab page

`lab/` is the source of the "Request to blocks lab" page (https://claude.ai/artifact/7gyJyavrEMRCD2yxTLTzog). The page shows the template and an instance of each shape, lets you edit the instructions and catalogs, and runs the flow in the browser. It keeps the edited config and each run in the page database, and scores each run with a port of `score.py` (`lab/app.js`).

- `python lab/build_data.py` writes `lab/data.json` from the repository files.
- A change of `score.py` needs the same change in `lab/app.js`.
