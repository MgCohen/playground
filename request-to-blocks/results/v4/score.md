# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 14 | 18 | 11 | 91% | 91% | 100% | 100% | 100% | 91% | 100% | 82% | 100% | 6.6 | - | - | 0.0 | 86% | 8/20 | 43% | 0.152 |
| sonnet | 42 | 54 | 41 | 80% | 78% | 90% | 93% | 100% | 85% | 95% | 85% | 98% | 7.5 | 4/14 | 0/14 | 0.0 | 86% | 13/57 | 55% | 0.064 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 0 | - | 5/5 (15) | - |
| opus | N2 | asks the user | | | | |
| opus | N3 | bug_fix | 0 | changed | 1/1 (3) | modified capability not changed: notes.list-notes |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N6 | asks the user | | | | |
| opus | N7 | refactor | 0 | new (info) | 3/3 (10) | draft primitive (side effect, not a fault) |
| opus | N8 | asks the user | | | | |
| opus | P1 | asks the user | | | | |
| opus | M1 | asks the user | | | | |
| opus | M2 | new_feature | 0 | - | 1/1 (3) | - |
| opus | N2 | asks the user | | | | |
| opus | N7 | refactor | 0 | new (info) | 3/3 (11) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| opus | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | N8 | asks the user | | | | |
| sonnet | N1 | extend | 0 | changed | 5/5 (12) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (10) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (12) | call not in catalog: notes.validate-tag; call not in catalog: notes.validate-tag |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N3 | bug_fix | 0 | changed | 1/1 (5) | modified capability not changed: notes.list-notes |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N6 | asks the user | | | | |
| sonnet | N6 | asks the user | | | | |
| sonnet | N6 | asks the user | | | | |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (10) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N8 | asks the user | | | | |
| sonnet | N8 | asks the user | | | | |
| sonnet | N8 | asks the user | | | | |
| sonnet | P1 | asks the user | | | | |
| sonnet | P1 | extend | 0 | - | 9/9 (16) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 0 | - | 9/9 (18) | modified capability not changed: smtp-mailer.send-email; draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | systems, changed, reused | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | 0 | - | 2/3 (4) | - |
| sonnet | M1 | extend | 0 | systems, changed, reused | 3/3 (7) | draft primitive (side effect, not a fault) |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | line not covered: R6 |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | line not covered: R7 |
| sonnet | N2 | asks the user | | | | |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | - |
| sonnet | N2 | asks the user | | | | |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N2 | asks the user | | | | |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (10) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | systems, links | 1/1 (8) | modified capability not changed: smtp-mailer.send-email |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | - |
| sonnet | N4 | change_behaviour | 0 | systems, links | 1/1 (9) | modified capability not changed: smtp-mailer.send-email; draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 0 | changed | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| sonnet | M2 | asks the user | | | | |
| sonnet | N8 | extend | 0 | links | 2/3 (9) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | changed | 1/1 (4) | no steps: list-notes |
| sonnet | N8 | asks the user | | | | |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | asks the user | | | | |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
