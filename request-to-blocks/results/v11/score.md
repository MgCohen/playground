# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| claude-fable-5-2 | 14 | 18 | 18 | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 98% | 7.2 | - | - | 0.1 | 100% | 2/18 | 100% | 0.391 |
| claude-opus-5-6 | 42 | 54 | 54 | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 96% | 7.9 | 11/14 | 1/14 | 0.4 | 100% | 14/54 | 100% | 0.164 |
| claude-sonnet-5-6 | 42 | 54 | 54 | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 100% | 96% | 7.5 | 10/14 | 4/14 | 0.4 | 100% | 14/54 | 100% | 0.095 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| claude-fable-5-2 | N1 | extend | 0 | - | 5/5 (11) | - |
| claude-fable-5-2 | N2 | extend | 0 | - | 3/3 (10) | - |
| claude-fable-5-2 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-fable-5-2 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-fable-5-2 | N5 | new_feature | 0 | - | 3/3 (6) | - |
| claude-fable-5-2 | N6 | extend | 0 | - | 3/3 (13) | - |
| claude-fable-5-2 | N7 | refactor | 0 | - | 3/3 (10) | draft primitive (side effect, not a fault) |
| claude-fable-5-2 | N8 | new_feature | 0 | - | 3/3 (9) | - |
| claude-fable-5-2 | P1 | new_feature | 0 | - | 9/9 (13) | - |
| claude-fable-5-2 | M1 | new_feature | 0 | - | 2/3 (3) | - |
| claude-fable-5-2 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-fable-5-2 | N2 | extend | 1 | - | 3/3 (12) | - |
| claude-fable-5-2 | N7 | refactor | 0 | - | 3/3 (9) | - |
| claude-fable-5-2 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-fable-5-2 | N5 | new_feature | 0 | - | 3/3 (6) | - |
| claude-fable-5-2 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-fable-5-2 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-fable-5-2 | N8 | new_feature | 1 | - | 3/3 (8) | - |
| claude-opus-5-6 | N1 | extend | 0 | - | 4/5 (9) | - |
| claude-opus-5-6 | N1 | extend | 0 | - | 4/5 (11) | - |
| claude-opus-5-6 | N1 | extend | 0 | - | 4/5 (9) | - |
| claude-opus-5-6 | N2 | extend | 2 | - | 3/3 (11) | - |
| claude-opus-5-6 | N2 | extend | 2 | - | 3/3 (11) | - |
| claude-opus-5-6 | N2 | extend | 0 | - | 3/3 (11) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (7) | - |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (7) | - |
| claude-opus-5-6 | N6 | extend | 1 | - | 3/3 (14) | - |
| claude-opus-5-6 | N6 | extend | 1 | - | 3/3 (15) | - |
| claude-opus-5-6 | N6 | extend | 1 | - | 3/3 (15) | - |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (10) | - |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (10) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (9) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (8) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (8) | - |
| claude-opus-5-6 | P1 | extend | 0 | - | 9/9 (14) | draft primitive (side effect, not a fault) |
| claude-opus-5-6 | P1 | extend | 0 | - | 9/9 (15) | - |
| claude-opus-5-6 | P1 | extend | 0 | - | 9/9 (14) | - |
| claude-opus-5-6 | M1 | new_feature | 0 | - | 2/3 (4) | - |
| claude-opus-5-6 | M1 | new_feature | 0 | - | 2/3 (5) | - |
| claude-opus-5-6 | M1 | new_feature | 0 | - | 2/3 (4) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N2 | extend | 2 | - | 3/3 (12) | - |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (11) | - |
| claude-opus-5-6 | N2 | extend | 2 | - | 3/3 (10) | - |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-opus-5-6 | N2 | extend | 2 | - | 3/3 (11) | - |
| claude-opus-5-6 | N7 | refactor | 0 | - | 3/3 (10) | - |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (8) | - |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (7) | draft primitive (side effect, not a fault) |
| claude-opus-5-6 | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N5 | new_feature | 0 | - | 3/3 (8) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (5) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (9) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (10) | - |
| claude-opus-5-6 | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | M2 | new_feature | 0 | - | 1/1 (4) | - |
| claude-opus-5-6 | N8 | new_feature | 1 | - | 3/3 (10) | - |
| claude-sonnet-5-6 | N1 | extend | 0 | - | 4/5 (11) | - |
| claude-sonnet-5-6 | N1 | extend | 0 | - | 4/5 (11) | - |
| claude-sonnet-5-6 | N1 | extend | 0 | - | 4/5 (11) | - |
| claude-sonnet-5-6 | N2 | extend | 2 | - | 3/3 (10) | - |
| claude-sonnet-5-6 | N2 | extend | 2 | - | 3/3 (11) | - |
| claude-sonnet-5-6 | N2 | extend | 2 | - | 3/3 (12) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (4) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N5 | new_feature | 0 | - | 3/3 (7) | - |
| claude-sonnet-5-6 | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N5 | new_feature | 0 | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N6 | extend | 2 | - | 3/3 (15) | - |
| claude-sonnet-5-6 | N6 | extend | 1 | - | 3/3 (16) | - |
| claude-sonnet-5-6 | N6 | extend | 1 | - | 3/3 (15) | - |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (13) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N8 | new_feature | 2 | - | 3/3 (8) | - |
| claude-sonnet-5-6 | N8 | new_feature | 1 | - | 3/3 (10) | - |
| claude-sonnet-5-6 | N8 | new_feature | 0 | - | 3/3 (9) | - |
| claude-sonnet-5-6 | P1 | extend | 0 | - | 9/9 (12) | - |
| claude-sonnet-5-6 | P1 | extend | 0 | - | 9/9 (13) | - |
| claude-sonnet-5-6 | P1 | extend | 0 | - | 9/9 (15) | - |
| claude-sonnet-5-6 | M1 | new_feature | 0 | - | 2/3 (5) | - |
| claude-sonnet-5-6 | M1 | new_feature | 0 | - | 2/3 (5) | - |
| claude-sonnet-5-6 | M1 | new_feature | 0 | - | 2/3 (5) | - |
| claude-sonnet-5-6 | M2 | extend | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N2 | extend | 2 | - | 3/3 (11) | - |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (10) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N2 | extend | 3 | - | 3/3 (7) | - |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N2 | extend | 2 | - | 3/3 (8) | - |
| claude-sonnet-5-6 | N7 | refactor | 0 | - | 3/3 (11) | draft primitive (side effect, not a fault) |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N5 | new_feature | 0 | - | 3/3 (9) | - |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N5 | new_feature | 0 | - | 3/3 (8) | - |
| claude-sonnet-5-6 | N4 | change_behaviour | 0 | - | 1/1 (1) | - |
| claude-sonnet-5-6 | N5 | extend | 0 | - | 3/3 (7) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N8 | new_feature | 1 | - | 3/3 (9) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N8 | new_feature | 1 | - | 3/3 (10) | - |
| claude-sonnet-5-6 | N3 | bug_fix | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | M2 | new_feature | 0 | - | 1/1 (3) | - |
| claude-sonnet-5-6 | N8 | new_feature | 1 | - | 3/3 (8) | - |
