#Requires -Version 7
<#
G3 preview (plan O7). Rebuilds preview/<wave> from the base wave/<wave> and the accepted head of each chain, pushes it
(the only force push), makes sure the draft PR preview/<wave> -> wave/<wave> exists (so ci.yml runs CI on it), and
starts preview-gate.ps1 in a detached worktree at the preview SHA, as a separate process.
  pwsh preview.ps1 -Wave stop-2 -Streams state-format,lane-a [-NoGate] [-Wait] [-WhatIf]
  pwsh preview.ps1 -Wave spike-0 -Heads state-format/2 [-Prs 701,702] [-NoGate] [-Wait]
-Streams: the stream prefixes (else WAVE_STREAMS). For each stream, the script finds the accepted head of the chain:
          the highest open PR <stream>/k such that each open PR <stream>/1..k has an "accept" line in the ledger.
          It merges the SHA of the last accept line of that PR. A stream with no accepted PR adds nothing.
-Heads:   branch names to merge at their origin head, in the given order. -Heads replaces the stream search.
-Prs:     the PR numbers that the preview holds (for the ledger). With -Streams and no -Prs, the script uses the
          accepted PRs of all chains.
-Wait:    waits until the gate stops and prints its result. Without -Wait, the script returns at once after the gate
          starts. It prints the PID and the log path. The gate result is in <wave>\preview-gate-<sha8>.json.
-WhatIf:  prints the merge plan. It does not change a worktree, a branch or a PR, and does not start the gate.
#>
param(
    [string[]]$Heads = @(),
    [string[]]$Prs = @(),
    [string]$Wave,
    [string[]]$Streams,
    [switch]$NoGate,
    [switch]$Wait,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$Heads = ConvertTo-StreamList $Heads
$Prs = @($Prs | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
Initialize-Wave $Wave -Streams $Streams -NeedStreams:(-not $Heads) -Tool 'preview'

git -C $MainClone fetch --quiet origin

# The merge list: one item for each head, with the branch name, the SHA and the PR numbers that it holds.
$plan = @()
if ($Heads) {
    foreach ($head in $Heads) {
        $sha = Get-RemoteSha $head
        if (-not $sha) { throw "No branch $head on origin." }
        $plan += [pscustomobject]@{ Name = $head; Sha = $sha; Prs = @() }
    }
}
else {
    $open = @(gh pr list --repo $RepoSlug --state open --limit 200 --json number,headRefName,headRefOid | ConvertFrom-Json)
    $accepts = @{}
    foreach ($line in (Read-Ledger | Where-Object { $_.event -eq 'accept' -and "$($_.result)" -notmatch '(?i)refuse|reject|fail' })) { $accepts["$($line.pr)"] = $line }
    foreach ($stream in $WaveStreams) {
        $pattern = "^$([regex]::Escape($stream))/(\d+)(-[^/]+)?$"   # stream/<k> or stream/<k>-<slug>
        $chain = @($open | Where-Object { $_.headRefName -match $pattern } | Sort-Object { [int](($_.headRefName -replace '^.*/', '') -replace '-.*$', '') })
        $held = @()
        foreach ($p in $chain) {
            if (-not $accepts.ContainsKey("$($p.number)")) { break }
            $held += $p
        }
        if (-not $held) { Write-Host "preview: stream $stream has no accepted head ($($chain.Count) open PRs), skip"; continue }
        $top = $held[-1]
        $sha = $accepts["$($top.number)"].sha
        if (-not $sha) { throw "The accept line of #$($top.number) has no SHA." }
        git -C $MainClone cat-file -e "$sha^{commit}" 2>$null
        if ($LASTEXITCODE -ne 0) { throw "The accepted SHA $sha of #$($top.number) is not in $MainClone." }
        $note = ($top.headRefOid -ne $sha) ? " (head $($top.headRefOid.Substring(0, 8)) is newer)" : ''
        Write-Host "preview: stream $stream, accepted head $($top.headRefName) #$($top.number) at $($sha.Substring(0, 8))$note"
        $plan += [pscustomobject]@{ Name = "$($top.headRefName) #$($top.number)"; Sha = $sha; Prs = @($held | ForEach-Object { "$($_.number)" }) }
    }
    if (-not $plan) { throw "preview: no stream has an accepted head ($($WaveStreams -join ', '))." }
    if (-not $Prs) { $Prs = @($plan | ForEach-Object { $_.Prs }) }
}

if ($WhatIf) {
    $baseSha = Get-RemoteSha $BaseBranch
    Write-Host "preview (WhatIf): wave $WaveName, worktree $PreviewWorktree"
    Write-Host "preview (WhatIf): reset $PreviewBranch to $BaseBranch $($baseSha ? $baseSha.Substring(0, 8) : '(missing)')"
    foreach ($item in $plan) { Write-Host "preview (WhatIf): merge $($item.Name) $($item.Sha.Substring(0, 8))" }
    Write-Host "preview (WhatIf): force push $PreviewBranch, draft PR to $BaseBranch, PRs $($Prs ? ($Prs -join ',') : 'none'), gate $(-not $NoGate)"
    exit 0
}

if (-not (Test-Path $PreviewWorktree)) { git -C $MainClone worktree add --quiet --detach $PreviewWorktree "origin/$BaseBranch" }
Set-Location $PreviewWorktree
git fetch --quiet origin
git switch --quiet -C $PreviewBranch "origin/$BaseBranch"
$baseSha = (git rev-parse HEAD).Trim()

$merged = @()
foreach ($item in $plan) {
    git merge --no-ff --no-edit $item.Sha -m "Preview: merge $($item.Name) $($item.Sha.Substring(0, 8))" | Out-Host
    if ($LASTEXITCODE -ne 0) {
        $files = git diff --name-only --diff-filter=U
        git merge --abort
        Write-L2 @{ pr = ($Prs -join ','); event = 'preview-conflict'; branch = $item.Name; sha = $item.Sha; result = 'conflict'; note = ($files -join ', ') }
        throw "Preview merge of $($item.Name) conflicts: $($files -join ', ')"
    }
    $merged += "$($item.Name)@$($item.Sha.Substring(0, 8))"
}
$previewSha = (git rev-parse HEAD).Trim()
git push --force origin $PreviewBranch
if ($LASTEXITCODE -ne 0) { throw 'Push of the preview failed.' }

$prNumber = gh pr list --repo $RepoSlug --head $PreviewBranch --state open --json number --jq '.[0].number'
if (-not $prNumber) {
    $body = "The preview of wave $WaveName (plan G3): the base plus the accepted chain heads. CI runs here. Never reviewed, never merged.`n`n🤖 Generated with [Claude Code](https://claude.com/claude-code)"
    $url = gh pr create --repo $RepoSlug --draft --base $BaseBranch --head $PreviewBranch --title "Preview $WaveName (do not merge)" --body $body
    $prNumber = ($url -split '/')[-1]
}
Write-L2 @{ pr = ($Prs -join ','); event = 'preview-built'; sha = $previewSha; result = "PR #$prNumber"; note = "base $($baseSha.Substring(0, 8)) + $($merged -join ' + ')" }
Write-Host "preview: $previewSha pushed, PR #$prNumber, holds $($merged -join ', ')"

if (-not $NoGate) {
    $log = Join-Path $WaveDir "preview-gate-$($previewSha.Substring(0, 8)).log"
    $gateArgs = @('-Sha', $previewSha, '-Prs', ($Prs ? ($Prs -join ',') : 'none'), '-Wave', $WaveName)
    $p = Start-Detached (Join-Path $PSScriptRoot 'preview-gate.ps1') $gateArgs $log
    Write-Host "preview: gate started, PID $($p.Id), log $log"
    if ($Wait) {
        $p.WaitForExit()
        $resultFile = Join-Path $WaveDir "preview-gate-$($previewSha.Substring(0, 8)).json"
        if (Test-Path $resultFile) { Get-Content $resultFile | Write-Host } else { Write-Host "preview: gate stopped with no result file, see $log" }
    }
}
