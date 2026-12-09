#Requires -Version 7
<#
Wake-up watch for the coordinator (fault F1). Run it in the background. It prints one line and stops when:
  LEDGER  a new line is in <wave>\pr-ledger.jsonl                         exit 0
  PR      the head SHA of an open PR with the branch prefix changes,
          or such a PR opens or closes                                   exit 0
  STALL   no change for -StallMinutes                                    exit 2
  GH      three gh calls in a row fail                                   exit 3

  pwsh wave-watch.ps1 -Stream state-format [-Wave spike-1] [-Prefix state-format/] [-StallMinutes 8]

- The script reads the ledger file every 10 s. This is a local file read.
- The script calls gh one time in each poll (-PollSeconds, minimum 60):
  gh pr list --state open --json number,headRefName,headRefOid
- The stall default comes from WAVE_STALL_MINUTES, else 8. stall-watch.sh uses the same variable.
- Test input: -FakePrFile <json file> replaces the gh call. The file holds the same JSON as gh.
  With -FakePrFile, -PollSeconds can be less than 60.
After the wake-up, read the PR heads with gh, do the work, then start the watch again.
#>
param(
    [string]$Stream,
    [string]$Prefix,
    [string]$Wave,
    [double]$StallMinutes = ($env:WAVE_STALL_MINUTES ? [double]$env:WAVE_STALL_MINUTES : 8),
    [int]$PollSeconds = 60,
    [string]$FakePrFile
)

. "$PSScriptRoot/common.ps1"
Initialize-Wave $Wave -Tool 'wave-watch'

if (-not $Prefix) {
    if (-not $Stream) { Write-Error 'wave-watch: give -Stream <name> or -Prefix <branch prefix>.'; exit 4 }
    $Prefix = "$Stream/"
}
if (-not $FakePrFile -and $PollSeconds -lt 60) { $PollSeconds = 60 }

$ledger = Join-Path $WaveDir 'pr-ledger.jsonl'
function Get-LedgerLength { if (Test-Path $ledger) { (Get-Item $ledger).Length } else { 0 } }

function Get-PrHeads {
    $json = if ($FakePrFile) { Get-Content $FakePrFile -Raw }
        else { gh pr list --repo $RepoSlug --state open --limit 100 --json number,headRefName,headRefOid 2>$null }
    if ($LASTEXITCODE -and -not $FakePrFile) { return $null }
    $map = @{}
    foreach ($p in @($json | ConvertFrom-Json)) {
        if ($p.headRefName.StartsWith($Prefix)) { $map["$($p.number)"] = [pscustomobject]@{ Branch = $p.headRefName; Sha = $p.headRefOid } }
    }
    return $map
}

function Stop-Watch([string]$line, [int]$code) {
    Write-Output "$((Get-Date).ToUniversalTime().ToString('HH:mm:ss'))Z $line"
    exit $code
}

$start = Get-Date
$ledgerLength = Get-LedgerLength
$ledgerLines = if (Test-Path $ledger) { @(Get-Content $ledger).Count } else { 0 }
$RootEvents = @('accept', 'approval', 'fold', 'ci', 'note', 'preview', 'preview-built', 'preview-gate', 'retarget', 'merge-up')   # lines that the root writes: no wake-up
$heads = Get-PrHeads
if ($null -eq $heads) { Stop-Watch 'GH: the first gh pr list call failed' 3 }
$ghFailures = 0
$nextPoll = $start.AddSeconds($PollSeconds)
# The start line goes to stderr. Stdout gets only the one wake-up line.
[Console]::Error.WriteLine("wave-watch: $WaveName, prefix $Prefix, $($heads.Count) open PRs, poll $PollSeconds s, stall $StallMinutes min")

while ($true) {
    Start-Sleep -Seconds ([Math]::Min(10, $PollSeconds))

    $length = Get-LedgerLength
    if ($length -gt $ledgerLength) {
        $new = @(Get-Content $ledger -Tail 50 | Where-Object { $_ } | Select-Object -Last ([Math]::Max(1, @(Get-Content $ledger).Count - $ledgerLines)))
        $ledgerLength = $length; $ledgerLines = @(Get-Content $ledger).Count
        $wake = @($new | Where-Object { try { ($_ | ConvertFrom-Json).event -notin $RootEvents } catch { $true } })
        if ($wake) { Stop-Watch "LEDGER: $($wake[-1])" 0 }
    }
    if ($length -lt $ledgerLength) { $ledgerLength = $length }

    if ((Get-Date) -ge $nextPoll) {
        $nextPoll = (Get-Date).AddSeconds($PollSeconds)
        $now = Get-PrHeads
        if ($null -eq $now) {
            $ghFailures++
            if ($ghFailures -ge 3) { Stop-Watch 'GH: gh pr list failed 3 times in a row' 3 }
        }
        else {
            $ghFailures = 0
            $changes = @()
            foreach ($pr in $now.Keys) {
                if (-not $heads.ContainsKey($pr)) { $changes += "#$pr $($now[$pr].Branch) opened at $($now[$pr].Sha.Substring(0, 8))" }
                elseif ($heads[$pr].Sha -ne $now[$pr].Sha) { $changes += "#$pr $($now[$pr].Branch) $($heads[$pr].Sha.Substring(0, 8)) -> $($now[$pr].Sha.Substring(0, 8))" }
            }
            foreach ($pr in $heads.Keys) {
                if (-not $now.ContainsKey($pr)) { $changes += "#$pr $($heads[$pr].Branch) is not open" }
            }
            if ($changes) { Stop-Watch "PR: $($changes -join '; ')" 0 }
        }
    }

    $idle = ((Get-Date) - $start).TotalMinutes
    if ($idle -ge $StallMinutes) { Stop-Watch "STALL: no ledger line and no PR head change for $([math]::Round($idle, 1)) min (limit $StallMinutes)" 2 }
}
