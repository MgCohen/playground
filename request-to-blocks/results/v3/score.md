# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes (the split size is free). Split right counts X samples only.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 11 | 11 | 100% | 82% | 100% | 100% | 100% | 82% | 100% | 82% | 100% | 16.0 | - | - | 2.0 | - | - | 82% | 0.121 |
| sonnet | 33 | 33 | 33 | 97% | 79% | 100% | 100% | 100% | 79% | 100% | 88% | 100% | 15.6 | 4/11 | 0/11 | 1.8 | - | - | 79% | 0.053 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 2 | - | 5/5 (19) | - |
| opus | N2 | extend | 3 | - | 3/3 (21) | - |
| opus | N3 | bug_fix | 2 | - | 1/1 (14) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 1 | - | 3/3 (14) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | 3 | - | 3/3 (25) | - |
| opus | N7 | refactor | 1 | new (info) | 3/3 (11) | draft primitive (side effect, not a fault) |
| opus | N8 | extend | 3 | - | 3/3 (17) | - |
| opus | P1 | extend | 3 | new (info) | 9/9 (23) | - |
| opus | M1 | new_feature | 2 | changed | 3/3 (12) | draft primitive (side effect, not a fault) |
| opus | M2 | extend | 2 | changed | 1/1 (16) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (21) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (23) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (23) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (18) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (19) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (20) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 1 | - | 1/1 (8) | - |
| sonnet | N3 | bug_fix | 2 | - | 1/1 (12) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 2 | new (info) | 1/1 (14) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (5) | - |
| sonnet | N5 | extend | 1 | changed | 3/3 (14) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 1 | changed | 3/3 (16) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 1 | changed | 3/3 (15) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 3 | - | 3/3 (24) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 2 | - | 3/3 (23) | - |
| sonnet | N6 | extend | 3 | - | 3/3 (26) | draft primitive (side effect, not a fault) |
| sonnet | N7 | change_behaviour | 2 | - | 3/3 (13) | - |
| sonnet | N7 | refactor | 2 | new (info) | 3/3 (13) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 2 | new (info) | 3/3 (12) | - |
| sonnet | N8 | extend | 3 | - | 3/3 (21) | call not in catalog: notes.create-note for each file |
| sonnet | N8 | extend | 3 | - | 3/3 (18) | - |
| sonnet | N8 | extend | 3 | - | 3/3 (26) | - |
| sonnet | P1 | extend | 2 | new (info) | 9/9 (26) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 2 | - | 9/9 (22) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 1 | - | 9/9 (19) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 1 | changed | 3/3 (12) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | 2 | changed | 3/3 (11) | - |
| sonnet | M1 | new_feature | 1 | changed | 3/3 (14) | draft primitive (side effect, not a fault) |
| sonnet | M2 | extend | 0 | - | 1/1 (2) | - |
| sonnet | M2 | extend | 2 | changed | 1/1 (15) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (3) | - |
