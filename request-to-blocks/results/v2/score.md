# Score

A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes (the split size is free). Split right counts X samples only.

| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 11 | 11 | 91% | 73% | 100% | 100% | 100% | 73% | 100% | 82% | 100% | 15.6 | - | - | 2.1 | - | - | 73% | 0.147 |
| sonnet | 33 | 33 | 33 | 91% | 73% | 100% | 100% | 100% | 73% | 100% | 88% | 100% | 13.9 | 6/11 | 1/11 | 1.8 | - | - | 73% | 0.059 |

## Units

| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|---|
| opus | N1 | extend | 2 | - | 5/5 (17) | - |
| opus | N2 | extend | 3 | - | 3/3 (17) | - |
| opus | N3 | bug_fix | 1 | - | 1/1 (10) | draft primitive (side effect, not a fault) |
| opus | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| opus | N5 | new_feature | 2 | changed, new (info) | 3/3 (18) | call not in catalog: smtp-mailer.send-email (on-send-failure is retry) |
| opus | N6 | extend | 3 | - | 3/3 (22) | - |
| opus | N7 | refactor | 2 | new (info) | 3/3 (13) | draft primitive (side effect, not a fault) |
| opus | N8 | new_feature | 3 | - | 3/3 (20) | - |
| opus | P1 | extend | 2 | - | 9/9 (24) | - |
| opus | M1 | new_feature | 3 | changed | 3/3 (13) | draft primitive (side effect, not a fault) |
| opus | M2 | extend | 2 | changed | 1/1 (14) | - |
| sonnet | N1 | extend | 3 | changed | 5/5 (13) | - |
| sonnet | N1 | extend | 3 | - | 5/5 (24) | - |
| sonnet | N1 | extend | 3 | changed | 5/5 (24) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (16) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (21) | - |
| sonnet | N2 | extend | 3 | - | 3/3 (16) | - |
| sonnet | N3 | bug_fix | 1 | - | 1/1 (7) | - |
| sonnet | N3 | bug_fix | 2 | - | 1/1 (8) | line not covered: R5; line not covered: R6 |
| sonnet | N3 | bug_fix | 2 | - | 1/1 (11) | draft primitive (side effect, not a fault) |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | 0 | - | 1/1 (4) | - |
| sonnet | N5 | extend | 1 | changed | 3/3 (15) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 1 | changed | 3/3 (15) | draft primitive (side effect, not a fault) |
| sonnet | N5 | extend | 1 | changed | 3/3 (13) | - |
| sonnet | N6 | extend | 3 | - | 3/3 (18) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 3 | - | 3/3 (26) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | 3 | - | 3/3 (15) | - |
| sonnet | N7 | refactor | 2 | new (info) | 3/3 (10) | - |
| sonnet | N7 | refactor | 2 | new (info) | 3/3 (12) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | 2 | new (info) | 3/3 (14) | - |
| sonnet | N8 | extend | 3 | - | 3/3 (21) | call with no link: notes.create-note |
| sonnet | N8 | extend | 3 | - | 3/3 (14) | - |
| sonnet | N8 | extend | 3 | - | 3/3 (15) | - |
| sonnet | P1 | extend | 2 | new (info) | 9/9 (21) | draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 1 | - | 9/9 (17) | on with no publisher: NoteArchived; draft primitive (side effect, not a fault) |
| sonnet | P1 | extend | 2 | - | 9/9 (18) | draft primitive (side effect, not a fault) |
| sonnet | M1 | extend | 0 | - | 3/3 (7) | - |
| sonnet | M1 | extend | 1 | changed | 3/3 (9) | - |
| sonnet | M1 | new_feature | 1 | changed | 3/3 (11) | - |
| sonnet | M2 | extend | 2 | changed | 1/1 (16) | - |
| sonnet | M2 | extend | 2 | changed | 1/1 (18) | - |
| sonnet | M2 | extend | 0 | - | 1/1 (3) | - |
