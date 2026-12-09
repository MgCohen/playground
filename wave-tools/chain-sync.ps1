#Requires -Version 7
<#
Merges a fix up each chain, bottom-up (plan O6). Run it in the builder worktree.
For each stream prefix, and for k = From+1 .. top: switch to <stream>/k, merge <stream>/(k-1) into it (merge commit),
push with no force. The streams come from -Streams (or -Stream), else from WAVE_STREAMS.
At the first conflict it stops, leaves the merge open, writes the stop point (L2 and <wave>\chain-sync-<stream>.json),
and exits 2. Resolve the conflict, commit the merge, and run the script again: it continues from the stop point,
then syncs the remaining streams.
It never rebases and never force pushes. A merge with no change ("Already up to date") pushes nothing.
  pwsh chain-sync.ps1 -Wave spike-0 -Streams state-format -From 1
  pwsh chain-sync.ps1 -Wave stop-2 -Streams state-format,lane-a
-WhatIf prints the merges and pushes for each stream. It does not switch, merge or push.
#>
param(
    [Alias('Stream')][string[]]$Streams,
    [string]$Wave,
    [int]$From = 1,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
Initialize-Wave $Wave -Streams $Streams -NeedStreams -Tool 'chain-sync'

$root = (git rev-parse --show-toplevel).Trim()
Set-Location $root
function Get-StopFile([string]$stream) { Join-Path $WaveDir "chain-sync-$($stream -replace '\W', '-').json" }

if (Test-Path (Join-Path (git rev-parse --git-dir) 'MERGE_HEAD')) {
    Write-Host 'chain-sync: a merge is still open. Resolve it and commit, then run again.'
    exit 2
}
# Only one stop point can be open: the run stops at the first conflict.
$open = @($WaveStreams | Where-Object { Test-Path (Get-StopFile $_) })
if ($open.Count -gt 1) { throw "chain-sync: more than one stop point is open: $($open -join ', '). Remove the stale stop files in $WaveDir." }
git fetch --quiet origin

# Syncs one chain. Returns 0 when done, 2 at a conflict.
function Sync-Chain([string]$Stream) {
    $stopFile = Get-StopFile $Stream
    $tops = Get-ChainSteps $Stream $root
    if (-not $tops) { throw "chain-sync: no branch $Stream/<k> on origin." }
    $top = $tops[-1]

    $start = $From + 1
    if (Test-Path $stopFile) {
        $stop = Get-Content $stopFile -Raw | ConvertFrom-Json
        $branch = Get-ChainBranch $Stream $stop.step $root
        if ($WhatIf) { Write-Host "chain-sync (WhatIf): continue at stop point $branch, push it" }
        else {
            if ((git branch --show-current) -ne $branch) { throw "The stop point is on $branch. Switch to it first." }
            if (git status --porcelain --untracked-files=no) { throw "The work tree has changes. Commit the conflict resolution first." }
            git push origin $branch | Out-Host
            Write-L2 @{ pr = $stop.pr; event = 'merge-up'; branch = $branch; sha = (git rev-parse HEAD).Trim(); result = 'resolved'; note = "continued from stop point $($stop.step)" }
            Remove-Item $stopFile
        }
        $start = $stop.step + 1
    }

    for ($k = $start; $k -le $top; $k++) {
        $branch = Get-ChainBranch $Stream $k $root; $lower = Get-ChainBranch $Stream ($k - 1) $root
        if (-not (git ls-remote --heads origin "refs/heads/$lower")) { Write-Host "chain-sync: $lower is gone (folded and deleted?), skip"; continue }
        if ($WhatIf) {
            $behind = git rev-list --count "origin/$branch..origin/$lower"
            Write-Host "chain-sync (WhatIf): merge $lower into $branch ($behind commits), push $branch"
            continue
        }
        git switch --quiet $branch 2>$null
        if ($LASTEXITCODE -ne 0) { git switch --quiet -c $branch --track "origin/$branch" }
        git merge --quiet --ff-only "origin/$branch" 2>$null
        $pr = (gh pr list --repo $RepoSlug --head $branch --state open --json number --jq '.[0].number')
        $before = (git rev-parse HEAD).Trim()
        git merge --no-ff --no-edit "origin/$lower" -m "Merge $lower into $branch (chain-sync)" | Out-Host
        if ($LASTEXITCODE -ne 0) {
            $files = git diff --name-only --diff-filter=U
            [ordered]@{ stream = $Stream; step = $k; pr = $pr; branch = $branch; lower = $lower; files = @($files); time = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json | Set-Content $stopFile
            Write-L2 @{ pr = $pr; event = 'stop-point'; branch = $branch; sha = $before; result = 'conflict'; note = "merge of ${lower}: $($files -join ', ')" }
            Write-Host "chain-sync: conflict at $branch. Resolve, commit, and run again."
            return 2
        }
        $after = (git rev-parse HEAD).Trim()
        if ($after -eq $before) { Write-Host "chain-sync: $branch already holds $lower"; continue }
        git push origin $branch | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Push of $branch failed." }
        Write-L2 @{ pr = $pr; event = 'merge-up'; branch = $branch; sha = $after; result = 'clean'; note = "merged $lower" }
    }
    Write-Host "chain-sync: done up to $Stream/$top"
    return 0
}

# The stream with an open stop point goes first.
$order = @($open) + @($WaveStreams | Where-Object { $_ -notin $open })
foreach ($s in $order) {
    $code = Sync-Chain $s | Select-Object -Last 1
    if ($code -ne 0) { exit $code }
}
Write-Host "chain-sync: all streams done ($($order -join ', '))"
