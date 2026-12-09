#Requires -Version 7
<#
Writes one L2 line to <wave>\pr-ledger.jsonl. A new ledger line wakes wave-watch.ps1 of the coordinator.

Builder, after each push (one command):
  pwsh ledger.ps1 ready -Pr 701 [-Sha <sha>] [-Note "fix for RV item 2"] [-Wave spike-1]
  - The event is "ready". If -Sha is not given, the script uses HEAD of the current worktree.
  - The script stops with exit 1 if the SHA is not on the upstream branch. Push first.

Root, for events that no script sees (accept, fixes, approval, ci, note):
  pwsh ledger.ps1 -Pr 701 -Event accept -Sha <sha> [-Result ACCEPT] [-Note "RV verdict"]

-WhatIf prints the line and does not write it.
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][ValidateSet('ready')][string]$Command,
    [Parameter(Mandatory)][string]$Pr,
    [string]$Event,
    [string]$Sha,
    [string]$Result,
    [string]$Note,
    [string]$Wave,
    [switch]$WhatIf
)
. "$PSScriptRoot/common.ps1"
Initialize-Wave $Wave -Tool 'ledger'

if ($Command -eq 'ready') {
    if ($Event -and $Event -ne 'ready') { Write-Error "ledger: 'ready' writes the event ready, not $Event."; exit 2 }
    $Event = 'ready'
    if (-not $Sha) {
        $Sha = (git rev-parse HEAD 2>$null)
        if (-not $Sha) { Write-Error 'ledger: no -Sha and no git worktree here.'; exit 2 }
        $Sha = $Sha.Trim()
    }
    # The coordinator reads the PR head from GitHub. A SHA that is not pushed gives a false wake-up.
    $upstream = git rev-parse '@{u}' 2>$null
    if ($upstream -and $upstream.Trim() -ne $Sha) {
        git fetch --quiet 2>$null
        $upstream = (git rev-parse '@{u}' 2>$null)
    }
    if ($upstream -and $upstream.Trim() -ne $Sha) {
        Write-Error "ledger: $($Sha.Substring(0, 8)) is not the upstream head $($upstream.Trim().Substring(0, 8)). Push first."
        exit 1
    }
}
if (-not $Event) { Write-Error 'ledger: give "ready" or -Event <name>.'; exit 2 }

$record = @{ pr = $Pr; event = $Event; sha = $Sha; result = $Result; note = $Note }
if ($WhatIf) {
    Write-Host "ledger (WhatIf): $(Join-Path $WaveDir 'pr-ledger.jsonl') <- $($record | ConvertTo-Json -Compress)"
    exit 0
}
Write-L2 $record
Write-Host "ledger: #$Pr $Event $Result $Sha"
