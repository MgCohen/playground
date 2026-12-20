# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 42 | 54 | 54 | 98% | 96% | 100% | 100% | 100% | 96% | 100% | 98% | 99% | 8.7 | 8/14 | 2/14 | 0.3 | 100% | 16/54 | 95% | 0.172 |
| sonnet | 42 | 54 | 54 | 94% | 81% | 91% | 96% | 100% | 85% | 91% | 96% | 99% | 7.5 | 7/14 | 1/14 | 0.0 | 100% | 1/54 | 76% | 0.072 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 0 | - | 5/5 (13) | - |
| opus | N1 | extend | 0 | changed | 5/5 (12) | - |
| opus | N1 | extend | 0 | changed | 5/5 (12) | - |
| opus | N2 | extend | 1 | - | 3/3 (14) | - |
| opus | N2 | extend | 1 | - | 3/3 (13) | - |
| opus | N2 | extend | 1 | - | 3/3 (11) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| opus | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (3) | on with no publisher: NoteDeleted (published only after a successful delete; a not found error sends no event) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | 0 | - | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | 1 | - | 3/3 (13) | - |
| opus | N6 | extend | 0 | - | 3/3 (16) | - |
| opus | N6 | extend | 2 | - | 3/3 (13) | - |
| opus | N7 | refactor | 0 | new (info) | 3/3 (10) | draft primitive (side effect, not a fault) |
| opus | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| opus | N7 | refactor | 0 | - | 3/3 (12) | draft primitive (side effect, not a fault) |
| opus | N8 | new_feature | 1 | - | 3/3 (11) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (8) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (10) | - |
| opus | P1 | new_feature | 1 | - | 9/9 (16) | draft primitive (side effect, not a fault) |
| opus | P1 | extend | 0 | - | 9/9 (20) | draft primitive (side effect, not a fault) |
| opus | P1 | extend | 0 | - | 9/9 (15) | - |
| opus | M1 | new_feature | 1 | - | 3/3 (9) | - |
| opus | M1 | new_feature | 0 | - | 2/3 (8) | draft primitive (side effect, not a fault) |
| opus | M1 | new_feature | 0 | - | 3/3 (9) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | N2 | extend | 1 | - | 3/3 (14) | - |
| opus | N7 | refactor | 0 | - | 3/3 (12) | draft primitive (side effect, not a fault) |
| opus | N2 | extend | 1 | - | 3/3 (12) | - |
| opus | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| opus | N2 | extend | 1 | - | 3/3 (12) | - |
| opus | N7 | refactor | 0 | - | 3/3 (9) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (9) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (7) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (9) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| opus | N8 | new_feature | 1 | - | 3/3 (8) | - |
| sonnet | N1 | extend | 0 | changed | 5/5 (12) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (11) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (11) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (12) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 0 | systems, changed, reused | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (11) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | - | 3/3 (12) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N8 | extend | 0 | links | 3/3 (9) | link with no call: notes.create-note |
| sonnet | N8 | new_feature | 0 | changed | 3/3 (10) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (9) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (13) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 0 | - | 9/9 (13) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (12) | - |
| sonnet | M1 | extend | 0 | systems, changed, reused | 2/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | systems, changed, reused | 2/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | systems, changed, reused | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | M2 | new_feature | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (5) | - |
| sonnet | N2 | extend | 0 | - | 3/3 (12) | - |
| sonnet | N7 | refactor | 0 | new (info) | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N2 | extend | 0 | - | 3/3 (9) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N2 | extend | 0 | - | 3/3 (12) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (9) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | - | 3/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 0 | systems, changed, reused | 3/3 (7) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (5) | - |
| sonnet | N8 | new_feature | 0 | links | 3/3 (8) | link with no call: notes.create-note |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (4) | - |
| sonnet | N8 | new_feature | 0 | - | 3/3 (8) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | M2 | extend | 0 | changed | 1/1 (4) | no steps: list-notes |
| sonnet | N8 | new_feature | 1 | - | 3/3 (7) | - |
