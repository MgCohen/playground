# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes (the split size is free). Split right counts X samples only.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 11 | 11 | 100% | 91% | 100% | 100% | 100% | 91% | 100% | 100% | 94% | 7.5 | - | - | 0.0 | - | - | 91% | 0.096 |
| sonnet | 33 | 33 | 33 | 100% | 97% | 100% | 100% | 100% | 97% | 100% | 100% | 97% | 5.8 | 7/11 | 1/11 | 0.0 | - | - | 97% | 0.031 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 0 | - | 5/5 (9) | - |
| opus | N2 | extend | 0 | - | 2/3 (4) | - |
| opus | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| opus | N4 | change_behaviour | 0 | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | 0 | - | 3/3 (16) | - |
| opus | N7 | refactor | 0 | - | 3/3 (6) | - |
| opus | N8 | new_feature | 0 | - | 3/3 (6) | - |
| opus | P1 | extend | 0 | - | 9/9 (14) | - |
| opus | M1 | new_feature | 0 | changed | 2/3 (6) | draft primitive (side effect, not a fault) |
| opus | M2 | new_feature | 0 | - | 1/1 (4) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (8) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (8) | - |
| sonnet | N1 | extend | 0 | - | 5/5 (8) | - |
| sonnet | N2 | extend | 0 | - | 2/3 (4) | - |
| sonnet | N2 | extend | 0 | - | 2/3 (5) | - |
| sonnet | N2 | extend | 0 | - | 2/3 (5) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| sonnet | N3 | bug_fix | 0 | - | 1/1 (2) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (3) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 0 | - | 3/3 (5) | - |
| sonnet | N5 | new_feature | 0 | - | 3/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 0 | - | 3/3 (10) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (8) | - |
| sonnet | N6 | extend | 0 | - | 3/3 (7) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (5) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (5) | - |
| sonnet | N7 | refactor | 0 | - | 3/3 (5) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (7) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (6) | - |
| sonnet | N8 | extend | 0 | - | 3/3 (6) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (12) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (11) | - |
| sonnet | P1 | extend | 0 | - | 9/9 (11) | - |
| sonnet | M1 | new_feature | 0 | changed | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | 0 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | 0 | - | 3/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M2 | new_feature | 0 | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | 0 | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | 0 | - | 1/1 (2) | - |
