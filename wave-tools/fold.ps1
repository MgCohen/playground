#Requires -Version 7
<#
Folds one approved PR into the base wave/<wave> (plan O5, G4). The only merge path of the root.
  pwsh fold.ps1 -Pr 701 -Wave <wave>        (or set WAVE_NAME and give -Pr only)
Refuses: a PR whose base is not wave/<wave>, a PR with an open lower PR in its chain, a PR with no approval line
in the ledger, a head that is not the approved SHA (or a descendant of it).
Steps, each with an intent line in <wave>\fold-intents.jsonl before it runs, so a stopped run continues from the last line:
  1 merge   git merge --no-ff <head SHA> in the base worktree <wave>-base
  2 push    git push origin wave/<wave> (GitHub then marks the PR merged)
  3 retarget gh pr edit <next PR> --base wave/<wave>
  4 done    L2 line "fold"
Never deletes a branch. Never force pushes.
#>
param(
    [Parameter(Mandatory)][int]$Pr,
    [string]$Wave
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
Initialize-Wave $Wave -Tool 'fold'
if (-not (Test-Path $BaseWorktree)) { throw "fold: the base worktree $BaseWorktree is missing. Make it: git -C $MainClone worktree add $BaseWorktree $BaseBranch" }

$intentFile = Join-Path $WaveDir 'fold-intents.jsonl'
function Write-Intent([string]$step, [hashtable]$extra = @{}) { Add-JsonLine $intentFile (@{ pr = $Pr; step = $step } + $extra) }
function Get-LastIntent {
    if (-not (Test-Path $intentFile)) { return $null }
    Get-Content $intentFile | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object pr -eq $Pr | Select-Object -Last 1
}
function Stop-Fold([string]$why) {
    Write-L2 @{ pr = $Pr; event = 'fold-refused'; result = 'refused'; note = $why }
    Write-Host "fold: REFUSED #$Pr - $why"
    exit 1
}

$info = gh pr view $Pr --repo $RepoSlug --json number,title,state,baseRefName,headRefName,headRefOid | ConvertFrom-Json
$last = Get-LastIntent
$resume = $last -and $last.step -ne 'done'

if ($info.state -eq 'MERGED' -and -not $resume) { Write-Host "fold: #$Pr is already merged"; exit 0 }
if (-not $resume) {
    if ($info.baseRefName -ne $BaseBranch) { Stop-Fold "base is $($info.baseRefName), not $BaseBranch" }
    if ($info.state -ne 'OPEN') { Stop-Fold "state is $($info.state)" }
    if ($info.headRefName -match '^(?<stream>.+)/(?<k>\d+)(-[^/]+)?$') {
        $stream = $Matches.stream; $k = [int]$Matches.k
        $open = gh pr list --repo $RepoSlug --state open --json number,headRefName,headRefOid | ConvertFrom-Json
        $lower = $open | Where-Object { $_.headRefName -match "^$([regex]::Escape($stream))/(\d+)(-[^/]+)?$" -and [int]$Matches[1] -lt $k }
        git -C $MainClone fetch --quiet origin $BaseBranch
        $lower = @($lower | Where-Object { git -C $MainClone merge-base --is-ancestor $_.headRefOid "origin/$BaseBranch" 2>$null; $LASTEXITCODE -ne 0 })
        if ($lower) { Stop-Fold "open lower PR: $(($lower | ForEach-Object { "#$($_.number) $($_.headRefName)" }) -join ', ')" }
    }
    $approval = Read-Ledger | Where-Object { $_.pr -eq "$Pr" -and $_.event -eq 'approval' } | Select-Object -Last 1
    if (-not $approval) { Stop-Fold 'no approval line in the ledger' }
    $head = $info.headRefOid
    if ($head -ne $approval.sha) {
        git -C $BaseWorktree fetch --quiet origin $head
        git -C $BaseWorktree merge-base --is-ancestor $approval.sha $head
        if ($LASTEXITCODE -ne 0) { Stop-Fold "head $head is not the approved SHA $($approval.sha) or a descendant of it" }
        Write-Host "fold: head $($head.Substring(0, 8)) is a descendant of the approved $($approval.sha.Substring(0, 8))"
    }
    Write-Intent 'merge' @{ sha = $head; head = $info.headRefName }
    $last = Get-LastIntent
}

$head = $last.sha
Set-Location $BaseWorktree
if ((git branch --show-current) -ne $BaseBranch) { throw "The base worktree is not on $BaseBranch." }

if ($last.step -eq 'merge') {
    git fetch --quiet origin
    git merge --quiet --ff-only "origin/$BaseBranch"
    git merge-base --is-ancestor $head HEAD
    if ($LASTEXITCODE -ne 0) {
        git merge --no-ff $head -m "Merge pull request #$Pr from $($last.head)`n`n$($info.title)"
        if ($LASTEXITCODE -ne 0) { git merge --abort; Stop-Fold "merge of $head into $BaseBranch conflicts" }
    }
    Write-Intent 'push' @{ sha = $head; head = $last.head }
    $last = Get-LastIntent
}

if ($last.step -eq 'push') {
    git push origin $BaseBranch
    if ($LASTEXITCODE -ne 0) { throw "Push of $BaseBranch failed. Run fold.ps1 -Pr $Pr again." }
    Write-Intent 'retarget' @{ sha = $head; head = $last.head; base = (git rev-parse HEAD).Trim() }
    $last = Get-LastIntent
}

if ($last.step -eq 'retarget') {
    $next = gh pr list --repo $RepoSlug --state open --base $last.head --json number --jq '.[].number'
    foreach ($n in $next) {
        gh pr edit $n --repo $RepoSlug --base $BaseBranch | Out-Null
        Write-L2 @{ pr = "$n"; event = 'retarget'; result = $BaseBranch; note = "after fold of #$Pr" }
    }
    Write-L2 @{ pr = "$Pr"; event = 'fold'; sha = $head; result = 'folded'; note = "base now $($last.base)" }
    Write-Intent 'done' @{ sha = $head; base = $last.base }
}

Start-Sleep -Seconds 3
$state = gh pr view $Pr --repo $RepoSlug --json state --jq .state
Write-Host "fold: #$Pr folded, GitHub state $state"
