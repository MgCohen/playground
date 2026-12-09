# Wave tools

These scripts run the Phase B PR flow for `MgCohen/vsa-template` (local clone `C:\Dev\vsa-template`). Each wave keeps its logs in `C:\Dev\cleanup-review\waves\<wave>\`. All `.ps1` scripts need PowerShell 7.

This folder in `MgCohen/playground` is the source of the scripts. The waves run a copy in `C:\Dev\cleanup-review\spike-tools`. After a change to the copy, copy it back here and open a PR.

## Flow

```mermaid
flowchart LR
    P[wave-preflight.ps1] --> S[start_session: coordinator, builder]
    B[Builder: heavy-run, check, push] -->|ledger.ps1 ready| L[(pr-ledger.jsonl)]
    L -->|new line| W[wave-watch.ps1]
    B -->|push| G[(PR heads on GitHub)]
    G -->|head SHA change| W
    W -->|exits, wakes| C[Coordinator]
    L -->|no change 8 min| R[stall-watch.sh, root]
```

## Scripts

### Wave start and wake-up

| Script | Who | Purpose | Main options |
|---|---|---|---|
| `wave-preflight.ps1` | Root | Checks the supervisor, gh, lock, memory, wave folder | `-Wave`, `-MinFreeGB 8`, `-LogMaxAgeMinutes 10` |
| `wave-watch.ps1` | Coordinator | Wakes on a ledger line, head change, stall | `-Stream` or `-Prefix`, `-Wave`, `-StallMinutes 8` |
| `stall-watch.sh` | Root | Exits when the wave logs do not change | `<wave dir or name> [minutes]` |
| `wave-status.ps1` | Root | Shows each PR: head, CI, accept, fold | `-Wave`, `-Streams`, `-Record` |

### Builder

| Script | Who | Purpose | Main options |
|---|---|---|---|
| `heavy-run.ps1` | Builder | Runs one build or test in a lock slot | `-Label`, `-Wave`, `-Pr`, `-- <command>`, `-Run`, `-WhatIf` |
| `check.ps1` | Builder | G1 fast check, with warnings against the base | `-Wave`, `-Base`, `-NoWarnings`, `-KeepState`, `-DryRun` |
| `ledger.ps1` | Builder, root | Writes one PR ledger line | `ready -Pr -Sha -Note`, `-Wave`, `-Event`, `-WhatIf` |
| `state-refresh.ps1` | Builder | Makes all State files again, two builds | `-Wave`, `-Pr` |
| `chain-sync.ps1` | Builder | Merges a fix up each chain, no rebase | `-Wave`, `-Streams`, `-From`, `-WhatIf` |

### Root gates

| Script | Who | Purpose | Main options |
|---|---|---|---|
| `preview.ps1` | Root | G3: builds the preview branch, starts the gate | `-Wave`, `-Streams` or `-Heads`, `-Prs`, `-NoGate`, `-Wait`, `-WhatIf` |
| `preview-gate.ps1` | `preview.ps1` | Runs done-gate and tests at the preview SHA | `-Sha`, `-Wave`, `-Prs`, `-LimitMinutes 40` |
| `fold.ps1` | Root | G4: merges an approved PR into the base | `-Pr`, `-Wave` |
| `load-sampler.ps1` | Root | Writes one load sample each minute | `-Wave`, `-Interval 60`, `-Count` |

### Shared files

| File | Purpose |
|---|---|
| `common.ps1` | `Initialize-Wave`, log writers, `Start-Detached` |
| `heavy-lock.ps1` | The lock: 2 slots, BelowNormal priority. `-Status` lists the slots |
| `warnings.ps1` | Warning count for each project. `-SelfTest` runs a test with fake logs |
| `l7-hook.py`, `l7-settings.local.json` | Action log hook (L7) and its settings sample |

## Rules of the tools

- **Wave name.** Each script reads the wave from `-Wave <name>`, else from the variable `WAVE_NAME`. There is no default wave: with no wave, the script stops with the error "no wave". `Initialize-Wave` in `common.ps1` sets the values in the table below.
- **Streams.** `chain-sync.ps1`, `preview.ps1` and `wave-status.ps1` read the stream prefixes from `-Streams a,b`, else from `WAVE_STREAMS` (comma list). One wave can hold more than one chain `<stream>/1`, `<stream>/2`, ... With no stream, these scripts stop with the error "no stream". `preview.ps1 -Heads` needs no stream.
- **Accepted head.** For each stream, `preview.ps1` merges the highest open PR `<stream>/k` such that each open PR `<stream>/1..k` has an `accept` line in the ledger. It merges the SHA of that accept line, not the branch head. An accept line with the result refuse, reject or fail does not count.
- **Stall time.** `wave-watch.ps1` and `stall-watch.sh` read `WAVE_STALL_MINUTES`. The default is 8.
- **gh load.** `wave-watch.ps1` makes one `gh pr list` call in each poll, at most one each 60 s. It reads the ledger file every 10 s.
- **Exit codes of `wave-watch.ps1`.** 0 = ledger line or PR change, 2 = stall, 3 = gh fails 3 times.
- **Warnings in G1.** `check.ps1` compares the warning count of each built project with the merge base of HEAD and `-Base`. The base counts are cached in `waves\<wave>\warnings-base-<sha>.json`. The base is built one time for each base SHA. Each PR project build is a full build (`--no-incremental`). Use `-NoWarnings` to skip this part. If the base build fails, the part is "skip".
- **Gate start.** `preview.ps1` returns when the gate starts. It prints the PID and the log path. The result is in `waves\<wave>\preview-gate-<sha8>.json`.
- **Test values.** `SPIKE_WAVE_DIR`, `SPIKE_LOCK_DIR`, `SPIKE_WARNBASE_DIR`, `SPIKE_MAIN_CLONE`, `SPIKE_WT_ROOT` and `SPIKE_FAKE_DOTNET` replace real folders and `dotnet`. Use them for tests only.

### Values of one wave

| Value | Path or name |
|---|---|
| Base branch | `wave/<wave>` |
| Preview branch | `preview/<wave>` |
| Log folder | `C:\Dev\cleanup-review\waves\<wave>\` |
| Worktrees | `C:\Dev\vsa-template.wt\<wave>-<role>`, role `base`, `preview`, `gate`, `warnbase` |
| Worktrees of `spike-0` | `C:\Dev\vsa-template.wt\spike0-<role>` |
| Chain-sync stop point | `waves\<wave>\chain-sync-<stream>.json` |

## Wave brief block

Put this block into the coordinator brief and into the builder brief. Replace `<wave>`, `<streams>`, `<stream>` and `<base>`. `<streams>` is the comma list of all stream prefixes of the wave. `<stream>` is the stream of this builder.

```text
Wave tools: C:\Dev\cleanup-review\spike-tools (see README.md). Wave: <wave>. Streams: <streams>. Stream: <stream>. Base: <base>.

Before the wave (root):
1. Run: pwsh C:\Dev\cleanup-review\spike-tools\wave-preflight.ps1 -Wave <wave>
2. If a row is FAIL, stop. Fix the item, then run the preflight again.
3. Start each child session with start_session. Use these values:
   cwd = C:\Dev\vsa-template, use_worktree = true, source_branch = <base>.
   Do not start children from a Remote Control turn.
   Use spawn_child with inApp false only if the preflight shows a live supervisor.
4. Run in the background: sh C:/Dev/cleanup-review/spike-tools/stall-watch.sh <wave> 8
   When it exits, read the wave logs and wake the stopped session.

Builder:
1. Run each build and each test through heavy-run.ps1. Do not run dotnet build or dotnet test directly:
   pwsh C:\Dev\cleanup-review\spike-tools\heavy-run.ps1 -Label "<what>" -Wave <wave> -Pr <n> -- dotnet build <project>
2. Run the G1 check before each push: pwsh C:\Dev\cleanup-review\spike-tools\check.ps1 -Wave <wave> -Base <PR base>
3. After each push, run one command:
   pwsh C:\Dev\cleanup-review\spike-tools\ledger.ps1 ready -Pr <n> -Wave <wave> -Note "<what changed>"
   The command uses HEAD as the SHA. It fails if HEAD is not pushed.
4. To merge a fix up the chain: pwsh C:\Dev\cleanup-review\spike-tools\chain-sync.ps1 -Wave <wave> -Streams <stream>

Coordinator:
1. At the start of each turn, read the PR heads:
   gh pr list --repo MgCohen/vsa-template --state open --json number,headRefName,headRefOid
2. Never wait for a message from the builder. The PR heads and the ledger are the truth.
3. At the end of each turn, run in the background:
   pwsh C:\Dev\cleanup-review\spike-tools\wave-watch.ps1 -Wave <wave> -Stream <stream>
4. When the watch exits, read its line. LEDGER or PR: do the next gate step. STALL: examine the builder.
5. After the work for that line, start the watch again.

Root gates:
1. G3 preview: pwsh C:\Dev\cleanup-review\spike-tools\preview.ps1 -Wave <wave> -Streams <streams>
2. G4 fold: pwsh C:\Dev\cleanup-review\spike-tools\fold.ps1 -Wave <wave> -Pr <n>
3. Status: pwsh C:\Dev\cleanup-review\spike-tools\wave-status.ps1 -Wave <wave> -Streams <streams>
```
