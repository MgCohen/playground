#Requires -Version 7
<#
G1 PR check of the spike (plan R1, root copy outside the repo).
1. Finds the changed paths since -Base (default origin/wave/<wave>) plus the uncommitted changes.
2. Maps them to test projects (project map). Builds each project, runs the fast set.
3. Warnings (fault F3, on by default): compares the warning count of each built project with the base.
   A project with more warnings than the base fails the check. See "Warnings part" below.
4. Restores State/ from HEAD (skip with -KeepState, for the State format chain only).
5. Writes one L1 line to waves\<wave>\runs.jsonl.
Fast set: no categories Package, Build, Browser, and no engine-run classes of Engine.Tests (class-name filter).
Holds one heavy-lock slot. Time limit -LimitMinutes (10) for the PR part after the lock is taken.
Exit 0 pass, 1 fail, 3 time limit.
Run it from the worktree:  pwsh C:\Dev\cleanup-review\spike-tools\check.ps1 -Base origin/state-format/1 [-KeepState]
Options: -NoWarnings, -BaseLimitMinutes 25, -Wave <name>, -Pr <n>, -DryRun (prints the plan, builds nothing).

Warnings part:
- The base SHA is the merge base of HEAD and -Base.
- The base counts are in waves\<wave>\warnings-base-<sha>.json. The first check for a base SHA builds the base
  in the worktree $WarnBaseWorktree (common.ps1) and writes the file. Later checks read the file.
  A project that the file does not have yet is built on the base one time and added to the file.
- Time: each PR project build is a full build (--no-incremental), because an incremental build shows no
  warnings for code that it does not compile. The first check for a base SHA also builds the same projects
  on the base. The L1 parts "build <name>" and "base build <name>" give the real seconds.
- If the base build fails or passes its time limit, the warnings part is "skip". It does not fail the check.
- The parse rule is the same as part c of scripts/done-gate.ps1, but the count is for each project (warnings.ps1).
#>
param(
    [string]$Base,
    [switch]$KeepState,
    [int]$LimitMinutes = 10,
    [int]$BaseLimitMinutes = 25,
    [switch]$NoWarnings,
    [switch]$DryRun,
    [string]$Wave,
    [string]$Pr = $env:UMPIRE_PR
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Tool 'check'
. "$PSScriptRoot/warnings.ps1"
if (-not $Base) { $Base = "origin/$BaseBranch" }

$root = (git rev-parse --show-toplevel).Trim()
Set-Location $root
$sha = (git rev-parse HEAD).Trim()
$started = (Get-Date).ToUniversalTime()

$engineRunClasses = 'DefinitionFindingTests', 'BlockStampTests', 'RunEngineTests', 'JobTests', 'ChangesTests', 'SpikeRunTests', 'Net8EngineTests'
$fastFilter = (@('TestCategory!=Package', 'TestCategory!=Build', 'TestCategory!=Browser') + ($engineRunClasses | ForEach-Object { "FullyQualifiedName!~.$_." })) -join '&'
$codeFilter = 'FullyQualifiedName~.CodeTests.'

# Changed paths: commits since the base, plus the work tree. State files do not select tests.
$paths = @(git diff --name-only "$Base...HEAD") + @(git status --porcelain | ForEach-Object { $_.Substring(3) -replace '^.* -> ', '' })
$paths = $paths | Where-Object { $_ -and $_ -notmatch '(^|/)State/' } | Sort-Object -Unique

$projects = [ordered]@{}   # project -> 'fast' or 'code'
function Add-Project([string]$name, [string]$kind) {
    if ($projects[$name] -ne 'fast') { $projects[$name] = $kind }
}
foreach ($p in $paths) {
    switch -Regex ($p) {
        '^src/engine/' { 'Engine.Tests', 'Architecture.Tests', 'Rules.Tests' | ForEach-Object { Add-Project $_ 'fast' }; break }
        '^src/(framework|packs)/' { 'Framework.Tests', 'Composition.Tests' | ForEach-Object { Add-Project $_ 'fast' }; break }
        '^src/tooling/' { Add-Project 'Cli' 'fast'; break }
        '^src/architecture/' { 'Architecture.Tests', 'Engine.Tests' | ForEach-Object { Add-Project $_ 'fast' }; break }
        # tests/Shared is a library (Tests.Shared.csproj), not a test project: check the projects that use it most.
        '^tests/Shared/' { 'Cli', 'Rules.Tests', 'Engine.Tests' | ForEach-Object { Add-Project $_ 'fast' }; break }
        '^tests/(?<p>[^/]+)/' {
            $name = $Matches.p
            if (Test-Path "tests/$name/*.csproj") { if ($name -notin 'Browser.Tests', 'Release.Tests', 'Consumer.Tests') { Add-Project $name 'fast' } }
            else { Add-Project 'Engine.Tests' 'fast' }
            break
        }
        '\.md$' { 'Engine.Tests', 'Rules.Tests' | ForEach-Object { Add-Project $_ 'code' }; break }
        default { Add-Project 'Engine.Tests' 'fast' }
    }
}

$warningsOn = -not $NoWarnings -and $projects.Count -gt 0
$baseSha = $warningsOn ? (git merge-base HEAD $Base).Trim() : $null
$cacheFile = $baseSha ? (Join-Path $WaveDir "warnings-base-v2-$baseSha.json") : $null
function Read-BaseCache {
    if (-not (Test-Path $cacheFile)) { return @{ sha = $baseSha; built = @(); Counts = @{}; Items = @{} } }
    $c = Get-Content $cacheFile -Raw | ConvertFrom-Json -AsHashtable
    return @{ sha = $c.sha; built = @($c.built); Counts = ($c.counts ?? @{}); Items = ($c.items ?? @{}) }
}

# A new worktree has no restore: make the solution file and restore all projects one time.
# On this machine, solution.cs fails in a new worktree until the definition package is restored.
function Get-PrepareSteps([string]$dir) {
    if (Test-Path (Join-Path $dir 'artifacts/obj')) { return @() }
    return @(
        @{ part = 'prepare package restore'; args = @('restore', 'src/packages/VsaDefinition/Umpire.Vsa.Definition.csproj', '-nologo') },
        @{ part = 'prepare solution'; args = @('run', 'solution.cs') },
        @{ part = 'prepare restore'; args = @('restore', 'Umpire.slnx', '-nologo') }
    )
}
function Get-BuildArgs([string]$proj, [string]$warnLog) {
    $a = @('build', $proj, '-nologo', '-m:2', '-nodeReuse:false', '-p:SharedCompilationId=umpire-check', '-clp:ErrorsOnly')
    if ($warnLog) { $a += @('--no-incremental', "-flp:LogFile=$warnLog;WarningsOnly;Verbosity=minimal") }
    return $a
}

if ($DryRun) {
    Write-Host "check (DryRun): worktree $root, sha $($sha.Substring(0, 8)), base $Base"
    Write-Host "check (DryRun): changed paths: $($paths.Count)"
    $paths | Select-Object -First 20 | ForEach-Object { Write-Host "  $_" }
    Write-Host "check (DryRun): projects: $(($projects.Keys | ForEach-Object { "$_ ($($projects[$_]))" }) -join ', ')"
    if ($warningsOn) {
        $cache = Read-BaseCache
        $need = @($projects.Keys | Where-Object { $_ -notin $cache.built })
        Write-Host "check (DryRun): warnings base $($baseSha.Substring(0, 8)), cache $cacheFile ($((Test-Path $cacheFile) ? 'exists' : 'missing'))"
        Write-Host "check (DryRun): base builds needed: $($need ? ($need -join ', ') : 'none'), in $WarnBaseWorktree"
    }
    else { Write-Host 'check (DryRun): warnings part off' }
    foreach ($name in $projects.Keys) {
        $warnLog = $warningsOn ? "artifacts/check/warn-$name.log" : $null
        Write-Host "  dotnet $((Get-BuildArgs "tests/$name/$name.csproj" $warnLog) -join ' ')"
    }
    exit 0
}

# A temp folder for each worktree (plan R5, #636), so two worktrees do not share %TEMP%\umpire.
$hash = [System.BitConverter]::ToString([System.Security.Cryptography.SHA1]::HashData([System.Text.Encoding]::UTF8.GetBytes($root.ToLowerInvariant()))).Replace('-', '').Substring(0, 8)
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) "umpire-wt\$hash"
New-Item -ItemType Directory -Force $tempRoot | Out-Null
$env:TEMP = $tempRoot; $env:TMP = $tempRoot
$env:MSBUILDDISABLENODEREUSE = '1'
$logDir = Join-Path $root 'artifacts/check'
New-Item -ItemType Directory -Force $logDir | Out-Null

$result = 'pass'; $firstFailure = $null; $exit = 0; $parts = @()
$warnResult = $warningsOn ? 'not run' : 'off'; $warnRows = @()

# Runs one dotnet step in $dir. Returns the exit code, or 'killed' after the deadline.
function Invoke-Step($step, [string]$dir, [datetime]$deadline) {
    $remaining = [int]($deadline - (Get-Date)).TotalMilliseconds
    if ($remaining -le 0) { return [pscustomobject]@{ Code = 'killed'; Log = $null } }
    $log = Join-Path $logDir (($step.part -replace '\W', '-') + '.log')
    $t0 = Get-Date
    # SPIKE_FAKE_DOTNET (tests only): a .ps1 file that pwsh runs in place of dotnet, with the same arguments.
    $file = 'dotnet'; $stepArgs = $step.args
    if ($env:SPIKE_FAKE_DOTNET) { $file = 'pwsh'; $stepArgs = @('-NoProfile', '-File', $env:SPIKE_FAKE_DOTNET) + $step.args }
    $proc = Start-Process $file -ArgumentList $stepArgs -WorkingDirectory $dir -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $code = if ($proc.WaitForExit($remaining)) { $proc.ExitCode } else { $proc.Kill($true); 'killed' }
    $seconds = [int]((Get-Date) - $t0).TotalSeconds
    $script:parts += @{ part = $step.part; seconds = $seconds; exit = $code }
    Write-Host "check: $($step.part) exit $code in $seconds s"
    return [pscustomobject]@{ Code = $code; Log = $log }
}

# Builds the base projects that the cache does not have. A file lock keeps two checks out of the base worktree.
function Update-BaseCache([string[]]$names) {
    $lockFile = Join-Path $WaveDir 'warnings-base.lock'
    $lock = $null
    while (-not $lock) {
        try { $lock = [System.IO.File]::Open($lockFile, 'OpenOrCreate', 'ReadWrite', 'None') } catch { Start-Sleep -Seconds 5 }
    }
    try {
        $cache = Read-BaseCache
        $need = @($names | Where-Object { $_ -notin $cache.built })
        if (-not $need) { return $cache }
        if (Test-Path $WarnBaseWorktree) {
            git -C $WarnBaseWorktree checkout --quiet --force --detach $baseSha
            git -C $WarnBaseWorktree clean -fdq -e artifacts
        }
        else { git -C $root worktree add --quiet --detach $WarnBaseWorktree $baseSha }
        $deadline = (Get-Date).AddMinutes($BaseLimitMinutes)
        foreach ($step in (Get-PrepareSteps $WarnBaseWorktree)) {
            $r = Invoke-Step @{ part = "base $($step.part)"; args = $step.args } $WarnBaseWorktree $deadline
            if ($r.Code -ne 0) { throw "base $($step.part) exit $($r.Code)" }
        }
        foreach ($name in $need) {
            $proj = Get-ChildItem (Join-Path $WarnBaseWorktree "tests/$name/*.csproj") -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($proj) {
                $warnLog = Join-Path $logDir "base-warn-$name.log"
                Remove-Item $warnLog -ErrorAction SilentlyContinue
                $r = Invoke-Step @{ part = "base build $name"; args = (Get-BuildArgs $proj.FullName $warnLog) } $WarnBaseWorktree $deadline
                if ($r.Code -ne 0) { throw "base build $name exit $($r.Code)" }
                Merge-ProjectWarnings $cache (Get-ProjectWarnings -Logs $warnLog -Root $WarnBaseWorktree)
            }
            # A project that the base does not have counts as built, with no warnings.
            $cache.built = @($cache.built) + $name
        }
        [ordered]@{ sha = $baseSha; built = $cache.built; counts = $cache.Counts; items = $cache.Items } | ConvertTo-Json -Depth 5 | Set-Content $cacheFile
        return $cache
    }
    finally { $lock.Dispose() }
}

$slot = $null
if ($projects.Count -eq 0) { Write-Host 'check: no test project for the changed paths' }
else {
    $slot = Enter-HeavyLock "check $([System.IO.Path]::GetFileName($root))"
    Write-Host "check: heavy-lock slot $($slot.Slot), wait $($slot.WaitSeconds) s"
    $deadline = (Get-Date).AddMinutes($LimitMinutes)
    $warnLogs = @()
    try {
        $prepare = Get-PrepareSteps $root
        $first = $true
        foreach ($name in $projects.Keys) {
            $proj = (Get-ChildItem "tests/$name/*.csproj" | Select-Object -First 1).FullName
            $filter = if ($projects[$name] -eq 'fast') { $fastFilter } else { $codeFilter }
            $warnLog = $null
            if ($warningsOn) { $warnLog = Join-Path $logDir "warn-$name.log"; Remove-Item $warnLog -ErrorAction SilentlyContinue; $warnLogs += $warnLog }
            $steps = @()
            if ($first) { $steps += $prepare; $first = $false }
            $steps += @(
                @{ part = "build $name"; args = (Get-BuildArgs $proj $warnLog) },
                @{ part = "test $name"; args = @('test', '--project', $proj, '--no-build', '--filter', $filter, '--ignore-exit-code', '8') }
            )
            foreach ($step in $steps) {
                $r = Invoke-Step $step $root $deadline
                if ($r.Code -eq 'killed') {
                    $result = 'timeout'; $exit = 3; $firstFailure = "time limit in $($step.part)"
                    break
                }
                if ($r.Code -ne 0) {
                    $result = 'fail'; $exit = 1
                    $text = @(Get-Content $r.Log, "$($r.Log).err" -ErrorAction SilentlyContinue)
                    $hit = $text | Where-Object { $_ -match '(error [A-Z]+\d+|failed |Failed |\bFAIL\b|error:)' } | Select-Object -First 1
                    $firstFailure = ($hit ?? ($text | Select-Object -Last 1)).Trim()
                    $text | Select-Object -Last 40 | Write-Host
                    break
                }
            }
            if ($exit -ne 0) { break }
        }

        if ($warningsOn -and $exit -eq 0) {
            try {
                $baseCounts = Update-BaseCache @($projects.Keys)
                $now = Get-ProjectWarnings -Logs $warnLogs -Root $root
                $warnRows = @(Compare-ProjectWarnings -Now $now -Base $baseCounts)
                if ($warnRows) {
                    $warnResult = 'fail'; $result = 'fail'; $exit = 1
                    $firstFailure = 'new warnings vs base ' + $baseSha.Substring(0, 8) + ': ' + (($warnRows | ForEach-Object { "$($_.Project) $($_.Base) -> $($_.Now)" }) -join '; ')
                    foreach ($row in $warnRows) { Write-Host "check: warnings $($row.Project) $($row.Base) -> $($row.Now)"; $row.Sample | ForEach-Object { Write-Host "  $_" } }
                }
                else { $warnResult = 'pass'; Write-Host "check: warnings pass, no project above base $($baseSha.Substring(0, 8))" }
            }
            catch {
                $warnResult = "skip: $($_.Exception.Message)"
                Write-Host "check: warnings skip, the base build did not complete ($($_.Exception.Message))"
            }
        }
    }
    finally { Exit-HeavyLock $slot }
}

if (-not $KeepState) { git restore --source=HEAD --staged --worktree -- ':(glob)**/State/**' 2>$null }
$stateNote = if ($KeepState) { (git status --porcelain -- ':(glob)**/State/**' | Measure-Object).Count } else { 'restored' }

Write-L1 @{
    script = 'check'; pr = $Pr; sha = $sha; worktree = $root; base = $Base
    start = $started.ToString('o'); seconds = [int]((Get-Date).ToUniversalTime() - $started).TotalSeconds
    lockWaitSeconds = $slot.WaitSeconds; exit = $exit; result = $result; firstFailure = $firstFailure
    projects = @($projects.Keys | ForEach-Object { "$_ ($($projects[$_]))" }); parts = $parts; state = $stateNote
    warnings = @{ result = $warnResult; baseSha = $baseSha; higher = @($warnRows | ForEach-Object { "$($_.Project) $($_.Base) -> $($_.Now)" }) }
}
Write-Host "check: $result ($($projects.Count) projects, sha $($sha.Substring(0, 8)), warnings: $warnResult, state: $stateNote)"
exit $exit
