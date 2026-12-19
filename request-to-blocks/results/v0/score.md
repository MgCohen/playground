# Score

| Model | Runs | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per run | Same levels 1-2 | Same steps | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 100% | 64% | 100% | 91% | 100% | 82% | 100% | 82% | 94% | 7.5 | - | - | 0.096 |
| sonnet | 33 | 100% | 76% | 100% | 94% | 100% | 97% | 100% | 85% | 97% | 5.8 | 7/11 | 1/11 | 0.031 |

## Runs

| Model | Sample | Change type | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|
| opus | N1 | extend | - | 5/5 (9) | - |
| opus | N2 | extend | new | 2/3 (4) | - |
| opus | N3 | bug_fix | - | 1/1 (4) | - |
| opus | N4 | change_behaviour | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| opus | N5 | new_feature | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | links, changed | 3/3 (16) | - |
| opus | N7 | refactor | new | 3/3 (6) | - |
| opus | N8 | new_feature | - | 3/3 (6) | - |
| opus | P1 | extend | - | 9/9 (14) | - |
| opus | M1 | new_feature | changed | 2/3 (6) | draft primitive (side effect, not a fault) |
| opus | M2 | new_feature | - | 1/1 (4) | - |
| sonnet | N1 | extend | - | 5/5 (8) | - |
| sonnet | N1 | extend | - | 5/5 (8) | - |
| sonnet | N1 | extend | - | 5/5 (8) | - |
| sonnet | N2 | extend | new | 2/3 (4) | - |
| sonnet | N2 | extend | new | 2/3 (5) | - |
| sonnet | N2 | extend | new | 2/3 (5) | - |
| sonnet | N3 | bug_fix | - | 1/1 (3) | - |
| sonnet | N3 | bug_fix | - | 1/1 (3) | - |
| sonnet | N3 | bug_fix | - | 1/1 (2) | - |
| sonnet | N4 | change_behaviour | - | 1/1 (5) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | - | 1/1 (3) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | - | 3/3 (5) | - |
| sonnet | N5 | new_feature | - | 3/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | links | 3/3 (10) | - |
| sonnet | N6 | extend | links | 3/3 (8) | - |
| sonnet | N6 | extend | - | 3/3 (7) | - |
| sonnet | N7 | refactor | - | 3/3 (5) | - |
| sonnet | N7 | refactor | new | 3/3 (5) | - |
| sonnet | N7 | refactor | new | 3/3 (5) | - |
| sonnet | N8 | extend | - | 3/3 (7) | - |
| sonnet | N8 | extend | - | 3/3 (6) | - |
| sonnet | N8 | extend | - | 3/3 (6) | - |
| sonnet | P1 | extend | - | 9/9 (12) | - |
| sonnet | P1 | extend | - | 9/9 (11) | - |
| sonnet | P1 | extend | - | 9/9 (11) | - |
| sonnet | M1 | new_feature | changed | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | - | 3/3 (5) | draft primitive (side effect, not a fault) |
| sonnet | M2 | new_feature | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | - | 1/1 (3) | - |
| sonnet | M2 | new_feature | - | 1/1 (2) | - |
