# Score

| Model | Runs | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per run | Same levels 1-2 | Same steps | Cost/run |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| opus | 11 | 100% | 64% | 91% | 91% | 100% | 82% | 100% | 82% | 97% | 7.3 | - | - | 0.118 |
| sonnet | 33 | 88% | 64% | 85% | 88% | 97% | 76% | 94% | 85% | 93% | 8.8 | 3/11 | 1/11 | 0.049 |

## Runs

| Model | Sample | Change type | Gold misses | Steps hit/gold (out) | Checks failed |
|---|---|---|---|---|---|
| opus | N1 | extend | - | 5/5 (11) | - |
| opus | N2 | extend | - | 3/3 (6) | - |
| opus | N3 | bug_fix | changed | 1/1 (3) | - |
| opus | N4 | change_behaviour | - | 1/1 (5) | - |
| opus | N5 | new_feature | new | 3/3 (7) | draft primitive (side effect, not a fault) |
| opus | N6 | extend | - | 2/3 (10) | - |
| opus | N7 | refactor | - | 3/3 (6) | - |
| opus | N8 | new_feature | - | 3/3 (7) | - |
| opus | P1 | extend | systems, links, new | 9/9 (15) | - |
| opus | M1 | new_feature | changed | 3/3 (6) | draft primitive (side effect, not a fault) |
| opus | M2 | new_feature | - | 1/1 (4) | - |
| sonnet | N1 | extend | changed | 5/5 (10) | - |
| sonnet | N1 | extend | changed | 5/5 (13) | - |
| sonnet | N1 | extend | changed | 5/5 (15) | - |
| sonnet | N2 | extend | - | 2/3 (5) | - |
| sonnet | N2 | extend | - | 3/3 (16) | - |
| sonnet | N2 | extend | - | 3/3 (11) | - |
| sonnet | N3 | bug_fix | new | 1/1 (6) | - |
| sonnet | N3 | bug_fix | systems, changed | 0/1 (0) | line not covered: R1; line not covered: R2; line not covered: R3; line not covered: R4 |
| sonnet | N3 | bug_fix | - | 1/1 (5) | - |
| sonnet | N4 | change_behaviour | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | - | 1/1 (4) | - |
| sonnet | N4 | change_behaviour | - | 1/1 (4) | - |
| sonnet | N5 | new_feature | - | 2/3 (9) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | - | 3/3 (8) | draft primitive (side effect, not a fault) |
| sonnet | N5 | new_feature | systems, links, provider, reused | 1/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | - | 2/3 (9) | - |
| sonnet | N6 | extend | - | 3/3 (15) | draft primitive (side effect, not a fault) |
| sonnet | N6 | extend | - | 3/3 (14) | draft primitive (side effect, not a fault) |
| sonnet | N7 | refactor | - | 3/3 (5) | - |
| sonnet | N7 | refactor | changed | 3/3 (7) | - |
| sonnet | N7 | refactor | - | 3/3 (6) | draft primitive (side effect, not a fault) |
| sonnet | N8 | new_feature | - | 3/3 (10) | call with no link: notes.create-note |
| sonnet | N8 | new_feature | - | 3/3 (10) | draft primitive (side effect, not a fault) |
| sonnet | N8 | extend | - | 3/3 (11) | - |
| sonnet | P1 | extend | systems, links, new | 9/9 (16) | - |
| sonnet | P1 | extend | - | 9/9 (11) | - |
| sonnet | P1 | extend | systems, links, new | 9/9 (19) | - |
| sonnet | M1 | new_feature | changed | 2/3 (7) | draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | systems, links, changed, reused, new | 3/3 (11) | call not in catalog: notes.send-notification; draft primitive (side effect, not a fault) |
| sonnet | M1 | new_feature | changed, new | 3/3 (9) | call not in catalog: notes.get-device-token; draft primitive (side effect, not a fault) |
| sonnet | M2 | new_feature | - | 1/1 (4) | draft primitive (side effect, not a fault) |
| sonnet | M2 | new_feature | - | 1/1 (5) | - |
| sonnet | M2 | new_feature | - | 1/1 (5) | - |
