# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 14 | 18 | 11 | 82% | 73% | 100% | 100% | 100% | 73% | 100% | 82% | 100% | 6.0 | - | - | 0.0 | 86% | 10/23 | 36% | 0.161 |
| sonnet | 42 | 54 | 52 | 83% | 92% | 100% | 98% | 100% | 94% | 100% | 88% | 97% | 7.4 | 9/14 | 2/14 | 0.0 | 98% | 2/55 | 86% | 0.069 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 0 | - | 5/5 (11) | - |
| opus | N2 | asks the user | | | | |
| opus | N3 | bug_fix | 0 | changed | 1/1 (3) | modified capability not changed: notes.list-notes |
| opus | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| opus | N5 | asks the user | | | | |
| opus | N6 | asks the user | | | | |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N8 | asks the user | | | | |
| opus | P1 | asks the user | | | | |
| opus | M1 | new_feature | 0 | changed | 3/3 (10) | draft primitive (side effect, not a fault) |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | N2 | extend | 0 | - | 3/3 (4) | - |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N4 | asks the user | | | | |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N3 | bug_fix | 0 | changed | 1/1 (4) | modified capability not changed: notes.list-notes |
| opus | M2 | new_feature | 0 | - | 1/1 (3) | - |
| opus | N8 | asks the user | | | | |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (12) | line not covered: R4; line not covered: R6 |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | N3 | bug_fix | 0 | changed | 1/1 (3) | modified capability not changed: notes.list-notes |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (9) | modified capability not changed: smtp-mailer.send-email; draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (13) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (11) | modified capability not changed: scheduler.schedule-at |
| sonnet | N6 | extend | 0 | - | 3/3 (14) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (11) | on with no publisher: AppStarted |
| sonnet | N8 | new_feature | 0 | - | 3/3 (10) | call with no link: notes.create-note |
| sonnet | N8 | new_feature | 0 | links | 2/3 (9) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (8) | - |
| sonnet | P1 | asks the user | | | | |
| sonnet | P1 | extend | 0 | - | 9/9 (12) | modified capability not changed: smtp-mailer.send-email |
| sonnet | P1 | extend | 0 | - | 9/9 (13) | - |
| sonnet | M1 | extend | 0 | - | 2/3 (4) | - |
| sonnet | M1 | new_feature | 0 | - | 2/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | - | 2/3 (5) | modified capability not changed: notify-hub.send-push |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (3) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (8) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (12) | draft primitive (side effect, not a fault) |
| sonnet | N2 | extend | 0 | - | 3/3 (10) | call not in catalog: notes.normalize-tag; call not in catalog: notes.normalize-tag |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (8) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | - |
| sonnet | N5 | extend | 0 | changed | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | changed | 3/3 (7) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | N8 | asks the user | | | | |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (5) | - |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (5) | - |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
