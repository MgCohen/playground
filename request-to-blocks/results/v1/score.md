# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes (the split size is free). Split right counts X samples only.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 11 | 11 | 100% | 64% | 91% | 91% | 100% | 73% | 100% | 91% | 97% | 8.2 | - | - | 2.7 | - | - | 64% | 0.116 |
| sonnet | 33 | 33 | 33 | 94% | 73% | 91% | 88% | 100% | 85% | 100% | 97% | 97% | 7.6 | 6/11 | 1/11 | 2.7 | - | - | 73% | 0.048 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 3 | changed | 5/5 (14) | - |
| opus | N2 | extend | 3 | - | 2/3 (4) | - |
| opus | N3 | bug_fix | 3 | changed | 1/1 (3) | - |
| opus | N4 | change_behaviour | 2 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 3 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | 3 | - | 3/3 (16) | - |
| opus | N7 | refactor | 2 | - | 3/3 (5) | - |
| opus | N8 | new_feature | 3 | - | 3/3 (11) | - |
| opus | P1 | extend | 3 | systems, links, new (info) | 9/9 (19) | - |
| opus | M1 | new_feature | 3 | changed | 3/3 (6) | draft primitive (side effect, not a fault) |
| opus | M2 | extend | 2 | - | 1/1 (2) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (11) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (9) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (11) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (7) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (6) | - |
| sonnet | N2 | extend | 3 | - | 2/3 (6) | - |
| sonnet | N3 | bug_fix | 2 | - | 1/1 (6) | - |
| sonnet | N3 | bug_fix | 3 | changed | 1/1 (4) | draft primitive (side effect, not a fault) |
| sonnet | N3 | bug_fix | 2 | - | 1/1 (2) | - |
| sonnet | N4 | change_behaviour | 2 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 2 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 2 | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | 2 | new (info) | 3/3 (5) | - |
| sonnet | N5 | new_feature | 3 | - | 3/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | 2 | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 3 | - | 3/3 (10) | - |
| sonnet | N6 | extend | 3 | - | 3/3 (16) | - |
| sonnet | N6 | extend | 3 | - | 3/3 (17) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 3 | - | 3/3 (5) | - |
| sonnet | N7 | refactor | 3 | - | 3/3 (6) | - |
| sonnet | N7 | refactor | 3 | - | 3/3 (5) | - |
| sonnet | N8 | extend | 3 | - | 3/3 (9) | on with no publisher: ImportNotesRequest |
| sonnet | N8 | extend | 3 | - | 3/3 (9) | - |
| sonnet | N8 | extend | 3 | links | 1/3 (8) | - |
| sonnet | P1 | extend | 3 | systems, links | 9/9 (14) | - |
| sonnet | P1 | extend | 3 | systems, links | 9/9 (15) | - |
| sonnet | P1 | extend | 3 | systems, links | 9/9 (16) | - |
| sonnet | M1 | new_feature | 3 | changed | 3/3 (8) | - |
| sonnet | M1 | new_feature | 3 | changed | 3/3 (6) | - |
| sonnet | M1 | new_feature | 3 | changed | 3/3 (7) | - |
| sonnet | M2 | extend | 2 | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | 2 | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| sonnet | M2 | extend | 2 | changed | 1/1 (3) | no steps: list-notes |
