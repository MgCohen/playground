#Requires -Version 7
# Shared values and log writers of the wave tools. Dot-source it: . "$PSScriptRoot/common.ps1"
# Then call Initialize-Wave $Wave [-Streams $Streams] [-NeedStreams]. It sets the wave values below.

$script:Trunk = 'integration/stop-1'
$script:RepoSlug = 'MgCohen/vsa-template'
$script:MainClone = $env:SPIKE_MAIN_CLONE ? $env:SPIKE_MAIN_CLONE : 'C:\Dev\vsa-template'   # SPIKE_MAIN_CLONE: tests only
$script:WorktreeRoot = $env:SPIKE_WT_ROOT ? $env:SPIKE_WT_ROOT : 'C:\Dev\vsa-template.wt'   # SPIKE_WT_ROOT: tests only
$script:LockDir = $env:SPIKE_LOCK_DIR ? $env:SPIKE_LOCK_DIR : (Join-Path $env:USERPROFILE '.umpire/heavy-lock')   # outside AppData: the app and outside processes see one folder   # SPIKE_LOCK_DIR: tests only
$script:LockSlots = 2

# The wave values. They stay empty until Initialize-Wave runs.
$script:WaveName = $null
$script:WaveDir = $null
$script:BaseBranch = $null
$script:PreviewBranch = $null
$script:BaseWorktree = $null
$script:PreviewWorktree = $null
$script:GateWorktree = $null
$script:WarnBaseWorktree = $null
$script:WaveStreams = @()

# Splits "a,b" and "a/" values into a clean list of stream prefixes, with no "/" at the end.
function ConvertTo-StreamList([string[]]$values) {
    @($values | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim().TrimEnd('/') } | Where-Object { $_ } | Select-Object -Unique)
}

# Sets the wave values from -Wave, else from WAVE_NAME. Stops with an error if there is no wave.
# Streams come from -Streams, else from WAVE_STREAMS (comma list). -NeedStreams stops with an error if there is no stream.
# -Tool gives the script name for the error text.
function Initialize-Wave {
    param([string]$Wave, [string[]]$Streams, [switch]$NeedStreams, [string]$Tool = 'wave tools')
    $name = $Wave ? $Wave : $env:WAVE_NAME
    if (-not $name) { throw "${Tool}: no wave. Give -Wave <name> or set WAVE_NAME. There is no default wave." }
    if ($name -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') { throw "${Tool}: the wave name '$name' is not valid. Use letters, digits, '.', '_' and '-'." }

    $list = ConvertTo-StreamList ($Streams ? $Streams : $env:WAVE_STREAMS)
    foreach ($s in $list) {
        if ($s -notmatch '^[A-Za-z0-9._-]+(/[A-Za-z0-9._-]+)*$') { throw "${Tool}: the stream prefix '$s' is not valid." }
    }
    if ($NeedStreams -and -not $list) { throw "${Tool}: no stream. Give -Streams <a,b> or set WAVE_STREAMS." }

    # The worktrees of spike-0 have the name spike0-<role>. All other waves use <wave>-<role>.
    $token = ($name -eq 'spike-0') ? 'spike0' : $name
    $script:WaveName = $name
    $script:WaveDir = $env:SPIKE_WAVE_DIR ? $env:SPIKE_WAVE_DIR : "C:\Dev\cleanup-review\waves\$name"   # SPIKE_WAVE_DIR: tests only
    $script:BaseBranch = "wave/$name"
    $script:PreviewBranch = "preview/$name"
    $script:BaseWorktree = Join-Path $WorktreeRoot "$token-base"
    $script:PreviewWorktree = Join-Path $WorktreeRoot "$token-preview"
    $script:GateWorktree = Join-Path $WorktreeRoot "$token-gate"
    # check.ps1 builds the base SHA here for the warnings baseline. One folder for each wave.
    $script:WarnBaseWorktree = $env:SPIKE_WARNBASE_DIR ? $env:SPIKE_WARNBASE_DIR : (Join-Path $WorktreeRoot "$token-warnbase")   # SPIKE_WARNBASE_DIR: tests only
    $script:WaveStreams = $list
    # Child processes (for example the preview gate) get the same wave.
    $env:WAVE_NAME = $name
    if ($list) { $env:WAVE_STREAMS = $list -join ',' }

    # wave-preflight.ps1 sets $NoFolderCreate. It must see the folders as they are, not make them.
    if (-not $NoFolderCreate) { New-Item -ItemType Directory -Force $WaveDir | Out-Null }
}

# Stops with an error if Initialize-Wave did not run.
function Assert-Wave {
    if (-not $WaveDir) { throw 'No wave. Give -Wave <name> or set WAVE_NAME. There is no default wave.' }
}

# If WAVE_NAME is set, the wave values are ready after the dot-source. The scripts also call Initialize-Wave for their -Wave option.
if ($env:WAVE_NAME) { Initialize-Wave }

function Get-SessionTag {
    if ($env:UMPIRE_SESSION) { return $env:UMPIRE_SESSION }
    if ($env:CLAUDE_SESSION_ID) { return $env:CLAUDE_SESSION_ID.Substring(0, 8) }
    return "pid$PID"
}

function Add-JsonLine([string]$file, [hashtable]$record) {
    $record = [ordered]@{ time = (Get-Date).ToUniversalTime().ToString('o'); session = (Get-SessionTag) } + $record
    $line = $record | ConvertTo-Json -Compress -Depth 6
    # Append with a retry: two writers can hold the file for a moment.
    for ($i = 0; $i -lt 20; $i++) {
        try { [System.IO.File]::AppendAllText($file, $line + "`n"); return }
        catch { Start-Sleep -Milliseconds 100 }
    }
}

# L1 run log: one line for each check run or gate part.
function Write-L1([hashtable]$record) { Assert-Wave; Add-JsonLine (Join-Path $WaveDir 'runs.jsonl') $record }

# L2 PR ledger: one line for each PR state change. last-state.json keeps the last value of each field for each PR.
function Write-L2([hashtable]$record) {
    Assert-Wave
    Add-JsonLine (Join-Path $WaveDir 'pr-ledger.jsonl') $record
    $stateFile = Join-Path $WaveDir 'last-state.json'
    $state = if (Test-Path $stateFile) { Get-Content $stateFile -Raw | ConvertFrom-Json -AsHashtable } else { @{} }
    $key = if ($record.pr) { "$($record.pr)" } else { 'wave' }
    if (-not $state.ContainsKey($key)) { $state[$key] = [ordered]@{} }
    $state[$key][$record.event] = [ordered]@{ time = (Get-Date).ToUniversalTime().ToString('o'); sha = $record.sha; result = $record.result; note = $record.note }
    $state[$key]['last'] = $record.event
    $state | ConvertTo-Json -Depth 6 | Set-Content $stateFile
}

function Read-Ledger {
    Assert-Wave
    $file = Join-Path $WaveDir 'pr-ledger.jsonl'
    if (-not (Test-Path $file)) { return @() }
    Get-Content $file | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json }
}

function Get-RemoteSha([string]$branch) {
    $line = git -C $MainClone ls-remote origin "refs/heads/$branch"
    if (-not $line) { return $null }
    return ($line -split '\s+')[0]
}

# Returns the branch numbers k of the chain <stream>/k on origin, low to high.
# The branch of step <k> of a chain on origin: stream/<k> or stream/<k>-<slug>. If no branch has that step: stream/<k>.
function Get-ChainBranch([string]$stream, [int]$k, [string]$repo = $MainClone) {
    $pattern = "^refs/heads/$([regex]::Escape($stream))/$k(-[^/]+)?$"
    $ref = @(git -C $repo ls-remote --heads origin "refs/heads/$stream/*" | ForEach-Object { ($_ -split '\s+')[1] } | Where-Object { $_ -match $pattern }) | Select-Object -First 1
    if ($ref) { $ref -replace '^refs/heads/', '' } else { "$stream/$k" }
}

function Get-ChainSteps([string]$stream, [string]$repo = $MainClone) {
    $pattern = "^refs/heads/$([regex]::Escape($stream))/(\d+)(-[^/]+)?$"   # stream/<k> or stream/<k>-<slug>
    @(git -C $repo ls-remote --heads origin "refs/heads/$stream/*" | ForEach-Object { (($_ -split '\s+')[1] -match $pattern) ? [int]$Matches[1] : $null } | Where-Object { $null -ne $_ } | Sort-Object)
}

# Starts a pwsh script as a separate process and returns at once. The process writes its output to $log and $log.err.
# Do not use Start-Process -RedirectStandardOutput here. That start gives the child the handles of the caller,
# and the caller then waits until the child stops (fault T1). This start has no shared handles.
function Start-Detached([string]$script, [string[]]$arguments, [string]$log, [string]$workDir = (Get-Location).Path) {
    $quote = { param($s) "'" + ($s -replace "'", "''") + "'" }
    # A parameter name (-Sha) stays bare. Each value goes in single quotes.
    $call = "& $(& $quote $script) " + (($arguments | ForEach-Object { $_ -match '^-[A-Za-z]\w*$' ? $_ : (& $quote $_) }) -join ' ')
    $command = "Set-Location $(& $quote $workDir); $call 1> $(& $quote $log) 2> $(& $quote "$log.err"); exit `$LASTEXITCODE"
    $encoded = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($command))
    return Start-Process pwsh -ArgumentList '-NoProfile', '-EncodedCommand', $encoded -WindowStyle Hidden -PassThru
}
