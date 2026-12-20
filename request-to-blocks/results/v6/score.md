# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 42 | 54 | 54 | 91% | 91% | 100% | 100% | 100% | 91% | 100% | 87% | 98% | 8.9 | 9/14 | 1/14 | 0.4 | 100% | 22/66 | 88% | 0.189 |
| sonnet | 42 | 54 | 54 | 89% | 87% | 98% | 96% | 100% | 93% | 98% | 87% | 96% | 7.4 | 4/14 | 2/14 | 0.0 | 100% | 1/55 | 83% | 0.075 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 0 | - | 5/5 (11) | - |
| opus | N1 | extend | 0 | - | 5/5 (11) | - |
| opus | N1 | extend | 0 | - | 5/5 (11) | - |
| opus | N2 | extend | 2 | - | 3/3 (15) | - |
| opus | N2 | extend | 2 | - | 3/3 (15) | - |
| opus | N2 | extend | 2 | - | 3/3 (12) | - |
| opus | N3 | bug_fix | 0 | changed | 1/1 (3) | modified capability not changed: notes.list-notes |
| opus | N3 | bug_fix | 0 | changed | 1/1 (3) | modified capability not changed: notes.list-notes |
| opus | N3 | bug_fix | 0 | changed | 1/1 (4) | modified capability not changed: notes.list-notes |
| opus | N4 | change_behaviour | 0 | - | 1/1 (3) | - |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | 1 | - | 3/3 (16) | - |
| opus | N6 | extend | 1 | - | 3/3 (17) | - |
| opus | N6 | extend | 1 | new (info) | 3/3 (29) | draft primitive (side effect, not a fault) |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N7 | refactor | 0 | new (info) | 3/3 (10) | draft primitive (side effect, not a fault) |
| opus | N7 | refactor | 0 | new (info) | 3/3 (11) | draft primitive (side effect, not a fault) |
| opus | N8 | new_feature | 1 | - | 3/3 (8) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (7) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (8) | - |
| opus | P1 | new_feature | 1 | - | 9/9 (18) | - |
| opus | P1 | extend | 0 | - | 9/9 (19) | - |
| opus | P1 | new_feature | 1 | changed | 9/9 (24) | on with no publisher: NoteArchived; draft primitive (side effect, not a fault) |
| opus | M1 | new_feature | 0 | - | 2/3 (7) | draft primitive (side effect, not a fault) |
| opus | M1 | new_feature | 0 | - | 2/3 (5) | draft primitive (side effect, not a fault) |
| opus | M1 | new_feature | 0 | - | 2/3 (7) | draft primitive (side effect, not a fault) |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | M2 | extend | 0 | - | 1/1 (3) | - |
| opus | N2 | extend | 2 | - | 3/3 (13) | - |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N2 | extend | 2 | - | 3/3 (16) | - |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N2 | extend | 2 | - | 3/3 (16) | - |
| opus | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N3 | bug_fix | 0 | changed | 1/1 (4) | modified capability not changed: notes.list-notes |
| opus | M2 | new_feature | 0 | - | 1/1 (6) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (10) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (3) | - |
| opus | N8 | new_feature | 0 | - | 3/3 (8) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (3) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (9) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (13) | - |
| sonnet | N1 | extend | 0 | - | 4/5 (11) | - |
| sonnet | N1 | extend | 0 | changed | 5/5 (15) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (8) | line not covered: R4 |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 0 | changed | 3/3 (7) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 0 | - | 3/3 (13) | modified capability not changed: scheduler.schedule-at; modified capability not changed: scheduler.cancel-job; modified capability not changed: smtp-mailer.send-email |
| sonnet | N6 | extend | 0 | - | 3/3 (11) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N8 | new_feature | 0 | links | 2/3 (10) | - |
| sonnet | N8 | new_feature | 0 | links | 2/3 (11) | - |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
| sonnet | P1 | extend | 0 | - | 8/9 (11) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (15) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 0 | - | 9/9 (15) | - |
| sonnet | M1 | extend | 0 | changed | 2/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | systems, reused, new (info) | 3/3 (8) | new feature is in catalog: send-push |
| sonnet | M1 | new_feature | 0 | - | 2/3 (5) | line not covered: R5; draft primitive (side effect, not a fault) |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | M2 | new_feature | 0 | - | 1/1 (3) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | line not covered: R7 |
| sonnet | N2 | extend | 0 | - | 3/3 (8) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N2 | extend | 0 | - | 3/3 (8) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N2 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | 0 | - | 1/1 (4) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (8) | - |
| sonnet | N3 | bug_fix | 0 | changed | 1/1 (4) | modified capability not changed: notes.list-notes |
| sonnet | M2 | extend | 0 | - | 1/1 (5) | - |
| sonnet | N8 | new_feature | 1 | - | 3/3 (9) | - |
