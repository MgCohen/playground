#Requires -Version 7
<#
Wave status (plan O8). One row for each open or merged PR of the wave: head, CI, accept, preview, approval, fold.
It reads last-state.json (not the full ledger) and one gh call. It also shows the heavy-lock slots and port 7777.
  pwsh wave-status.ps1 -Wave <wave> -Streams a,b [-Record]     (or set WAVE_NAME and WAVE_STREAMS)
  (-Record also writes one L2 line "status" for each PR whose CI state changed)
The rows are the PRs with a head on one of the stream prefixes, on wave/<wave> or on preview/<wave>.
#>
param(
    [string]$Wave,
    [string[]]$Streams,
    [switch]$Record
)

. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Streams $Streams -NeedStreams -Tool 'wave-status'

$stateFile = Join-Path $WaveDir 'last-state.json'
$state = if (Test-Path $stateFile) { Get-Content $stateFile -Raw | ConvertFrom-Json -AsHashtable } else { @{} }

$search = (@("base:$BaseBranch", "head:$BaseBranch", "head:$PreviewBranch") + @($WaveStreams | ForEach-Object { "$_ in:head" })) -join ' OR '
$headPattern = '^(' + ((@($WaveStreams | ForEach-Object { [regex]::Escape("$_/") }) + @(([regex]::Escape($BaseBranch) + '$'), ([regex]::Escape($PreviewBranch) + '$'))) -join '|') + ')'
$prs = gh pr list --repo $RepoSlug --state all --limit 50 --search $search --json number,headRefName,baseRefName,state,headRefOid,isDraft,statusCheckRollup | ConvertFrom-Json
$prs = $prs | Where-Object { $_.headRefName -match $headPattern } | Sort-Object headRefName

$rows = foreach ($p in $prs) {
    $checks = @($p.statusCheckRollup)
    $ci = if (-not $checks) { 'none' }
        elseif ($checks | Where-Object { $_.status -and $_.status -ne 'COMPLETED' }) { 'running' }
        elseif ($checks | Where-Object { $_.conclusion -and $_.conclusion -notin 'SUCCESS', 'SKIPPED', 'NEUTRAL' }) { 'red' }
        else { 'green' }
    $s = $state["$($p.number)"] ?? @{}
    if ($Record -and $s['ci']?.result -ne $ci -and $ci -in 'green', 'red') {
        Write-L2 @{ pr = "$($p.number)"; event = 'ci'; sha = $p.headRefOid; result = $ci; note = 'PR CI' }
    }
    [pscustomobject]@{
        PR = $p.number; Head = $p.headRefName; Base = $p.baseRefName; State = $p.state; Sha = $p.headRefOid.Substring(0, 8); CI = $ci
        Accept = $s['accept']?.result; Preview = $s['preview-gate']?.result; Approval = ($s['approval'] ? 'yes' : ''); Fold = ($s['fold'] ? 'yes' : '')
    }
}
Write-Host "wave $WaveName, streams $($WaveStreams -join ', ')"
$rows | Format-Table -AutoSize
$wave = $state['wave'] ?? @{}
if ($wave['preview-gate']) { Write-Host "last preview gate: $($wave['preview-gate'].result) at $($wave['preview-gate'].sha)" }
Get-HeavySlots | ForEach-Object { "slot $($_.Slot): $($_.State) $($_.Label)" } | Write-Host
$port = Test-Connection -TargetName localhost -TcpPort 7777 -TimeoutSeconds 1 -ErrorAction SilentlyContinue
Write-Host "port 7777: $($port ? 'open' : 'closed')"
