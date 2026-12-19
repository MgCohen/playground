# Score

| Model | Runs | Schema | Change type | Target | Both | Stable | EARS faults | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| opus | 23 | 100% | 78% | 91% | 78% | 23/23 | 8/131 lines | 0.92 |
| sonnet | 69 | 100% | 75% | 88% | 75% | 21/23 | 40/344 lines | 0.89 |

## Runs

| Model | ID | Schema | Change type | Target | Lines / bad | Faults |
|---|---|---|---|---|---|---|
| opus | R1 | ok | bug_fix | kernel-messages | 5 / 0 |  |
| opus | R2 | ok | bug_fix | engine-build | 5 / 0 |  |
| opus | R3 | ok | bug_fix | engine-facts | 5 / 0 |  |
| opus | R4 | ok | refactor | engine-tests | 5 / 0 |  |
| opus | R5 | ok | chore | engine-state | 6 / 0 |  |
| opus | R6 | ok | bug_fix | build-scripts | 4 / 0 |  |
| opus | R7 | ok | chore | ci | 7 / 0 |  |
| opus | R8 | ok | decision | release | 6 / 0 |  |
| opus | R9 | ok | decision ✗ | vendor | 6 / 1 | shall-count |
| opus | R10 | ok | extend | orch-cli | 8 / 2 | shall-count |
| opus | R11 | ok | decision ✗ | orch-core | 7 / 0 |  |
| opus | R12 | ok | extend | agent-tools-server | 8 / 2 | shall-count |
| opus | R13 | ok | bug_fix | notion-context | 6 / 0 |  |
| opus | R14 | ok | chore | notion-workspace | 6 / 0 |  |
| opus | R15 | ok | decision ✗ | core-hooks | 5 / 0 |  |
| opus | N1 | ok | extend | notebook | 7 / 0 |  |
| opus | N2 | ok | extend | notebook | 6 / 0 |  |
| opus | N3 | ok | bug_fix | list-notes | 4 / 0 |  |
| opus | N4 | ok | change_behaviour | delete-note | 4 / 2 | shall-count |
| opus | N5 | ok | new_feature ✗ | new ✗ | 5 / 1 | shall-count |
| opus | N6 | ok | extend ✗ | notebook ✗ | 6 / 0 |  |
| opus | N7 | ok | refactor | list-notes | 5 / 0 |  |
| opus | N8 | ok | new_feature | new | 5 / 0 |  |
| sonnet | R1 | ok | bug_fix | kernel-messages | 4 / 0 |  |
| sonnet | R1 | ok | bug_fix | kernel-messages | 4 / 0 |  |
| sonnet | R1 | ok | bug_fix | kernel-messages | 4 / 0 |  |
| sonnet | R2 | ok | bug_fix | engine-build | 4 / 0 |  |
| sonnet | R2 | ok | bug_fix | engine-build | 4 / 0 |  |
| sonnet | R2 | ok | bug_fix | engine-build | 4 / 0 |  |
| sonnet | R3 | ok | bug_fix | engine-facts | 5 / 4 | form |
| sonnet | R3 | ok | bug_fix | engine-facts | 5 / 0 |  |
| sonnet | R3 | ok | bug_fix | engine-facts | 5 / 4 | form |
| sonnet | R4 | ok | chore | engine-tests | 6 / 1 | form |
| sonnet | R4 | ok | chore | engine-tests | 5 / 2 | form, shall-count |
| sonnet | R4 | ok | chore | engine-tests | 6 / 1 | form |
| sonnet | R5 | ok | chore | engine-state | 4 / 1 | subject-mismatch |
| sonnet | R5 | ok | chore | engine-state | 5 / 1 | subject-mismatch |
| sonnet | R5 | ok | chore | engine-state | 5 / 0 |  |
| sonnet | R6 | ok | bug_fix | build-scripts | 4 / 1 | form |
| sonnet | R6 | ok | bug_fix | build-scripts | 4 / 1 | form |
| sonnet | R6 | ok | bug_fix | build-scripts | 4 / 1 | form |
| sonnet | R7 | ok | chore | ci | 6 / 1 | form |
| sonnet | R7 | ok | extend ✗ | ci | 7 / 3 | form |
| sonnet | R7 | ok | extend ✗ | ci | 7 / 0 |  |
| sonnet | R8 | ok | decision | release | 6 / 1 | shall-count, subject-mismatch |
| sonnet | R8 | ok | decision | release | 6 / 2 | subject-mismatch |
| sonnet | R8 | ok | decision | release | 7 / 1 | subject-mismatch |
| sonnet | R9 | ok | decision ✗ | vendor | 5 / 1 | subject-mismatch |
| sonnet | R9 | ok | decision ✗ | decisions ✗ | 6 / 3 | shall-count, subject-mismatch |
| sonnet | R9 | ok | decision ✗ | decisions ✗ | 5 / 0 |  |
| sonnet | R10 | ok | extend | orch-supervisor | 8 / 2 | form, shall-count |
| sonnet | R10 | ok | extend | orch-supervisor | 8 / 0 |  |
| sonnet | R10 | ok | extend | orch-supervisor | 8 / 1 | shall-count |
| sonnet | R11 | ok | decision ✗ | orch-core | 6 / 0 |  |
| sonnet | R11 | ok | decision ✗ | orch-core | 6 / 0 |  |
| sonnet | R11 | ok | decision ✗ | orch-core | 5 / 0 |  |
| sonnet | R12 | ok | extend | agent-tools-server | 8 / 0 |  |
| sonnet | R12 | ok | extend | agent-tools-server | 8 / 0 |  |
| sonnet | R12 | ok | extend | agent-tools-server | 8 / 1 | shall-count |
| sonnet | R13 | ok | bug_fix | notion-context | 5 / 0 |  |
| sonnet | R13 | ok | bug_fix | notion-context | 6 / 0 |  |
| sonnet | R13 | ok | bug_fix | notion-context | 5 / 0 |  |
| sonnet | R14 | ok | chore | notion-workspace | 7 / 0 |  |
| sonnet | R14 | ok | chore | notion-workspace | 7 / 0 |  |
| sonnet | R14 | ok | chore | notion-workspace | 7 / 0 |  |
| sonnet | R15 | ok | decision ✗ | core-hooks | 4 / 0 |  |
| sonnet | R15 | ok | decision ✗ | core-hooks | 4 / 0 |  |
| sonnet | R15 | ok | decision ✗ | core-hooks | 5 / 0 |  |
| sonnet | N1 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N1 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N1 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N2 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N2 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N2 | ok | extend | notebook | 5 / 0 |  |
| sonnet | N3 | ok | bug_fix | list-notes | 3 / 0 |  |
| sonnet | N3 | ok | bug_fix | list-notes | 3 / 0 |  |
| sonnet | N3 | ok | bug_fix | list-notes | 3 / 0 |  |
| sonnet | N4 | ok | change_behaviour | delete-note | 3 / 1 | shall-count |
| sonnet | N4 | ok | change_behaviour | delete-note | 3 / 1 | shall-count |
| sonnet | N4 | ok | change_behaviour | delete-note | 3 / 2 | shall-count |
| sonnet | N5 | ok | new_feature ✗ | new ✗ | 3 / 1 | form |
| sonnet | N5 | ok | new_feature ✗ | new ✗ | 3 / 0 |  |
| sonnet | N5 | ok | new_feature ✗ | new ✗ | 3 / 1 | shall-count |
| sonnet | N6 | ok | extend ✗ | notebook ✗ | 5 / 0 |  |
| sonnet | N6 | ok | extend ✗ | notebook ✗ | 4 / 1 | shall-count |
| sonnet | N6 | ok | extend ✗ | notebook ✗ | 5 / 0 |  |
| sonnet | N7 | ok | refactor | list-notes | 4 / 0 |  |
| sonnet | N7 | ok | refactor | list-notes | 4 / 0 |  |
| sonnet | N7 | ok | refactor | list-notes | 4 / 0 |  |
| sonnet | N8 | ok | extend | notebook | 3 / 0 |  |
| sonnet | N8 | ok | extend | notebook | 3 / 0 |  |
| sonnet | N8 | ok | extend | notebook | 3 / 0 |  |
