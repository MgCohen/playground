#Requires -Version 7
<#
The heavy-run lock: $LockSlots slots (common.ps1) for the machine, outside the worktrees (%LOCALAPPDATA%\umpire-heavy-lock).
A slot is a file made with FileMode.CreateNew. It holds the PID and the start time of the owner process.
A slot frees itself: a slot whose process is gone (or has another start time) is deleted by the next caller.

Use as a library:   . heavy-lock.ps1; $slot = Enter-HeavyLock 'check'; try { ... } finally { Exit-HeavyLock $slot }
Use as a command:   heavy-lock.ps1 -Status     (lists the slots)
                    heavy-lock.ps1 -Hold 30    (holds one slot for 30 s, for tests)
#>
param([switch]$Status, [int]$Hold = 0)

. "$PSScriptRoot/common.ps1"
if (-not $NoFolderCreate) { New-Item -ItemType Directory -Force $LockDir | Out-Null }

function Get-ProcessStart([int]$id) {
    try { return [string](Get-Process -Id $id -ErrorAction Stop).StartTime.ToUniversalTime().Ticks } catch { return $null }
}

function Get-HeavySlots {
    foreach ($i in 1..$LockSlots) {
        $file = Join-Path $LockDir "slot-$i.json"
        if (-not (Test-Path $file)) { [pscustomobject]@{ Slot = $i; State = 'free' }; continue }
        try { $data = Get-Content $file -Raw | ConvertFrom-Json } catch { $data = $null }
        $alive = $data -and ((Get-ProcessStart $data.pid) -eq [string]$data.processStart)
        # A slot file that another process has just made can be empty for a moment: it is not stale.
        if (-not $data -and ((Get-Date) - (Get-Item $file).LastWriteTime).TotalSeconds -lt 10) { $alive = $true }
        [pscustomobject]@{ Slot = $i; State = ($alive ? 'held' : 'stale'); Pid = $data.pid; Label = $data.label; Since = $data.since; File = $file }
    }
}

function Enter-HeavyLock([string]$label, [int]$pollMs = 2000) {
    $me = Get-Process -Id $PID
    # Heavy runs use low CPU priority. Child processes (dotnet, testhost) inherit it.
    try { $me.PriorityClass = [System.Diagnostics.ProcessPriorityClass]::BelowNormal } catch { }
    $body = [ordered]@{ pid = $PID; processStart = [string]$me.StartTime.ToUniversalTime().Ticks; label = $label; since = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json -Compress
    $waited = [System.Diagnostics.Stopwatch]::StartNew()
    while ($true) {
        foreach ($slot in Get-HeavySlots) {
            if ($slot.State -eq 'stale') { Remove-Item $slot.File -ErrorAction SilentlyContinue }
        }
        foreach ($i in 1..$LockSlots) {
            $file = Join-Path $LockDir "slot-$i.json"
            try {
                $stream = [System.IO.File]::Open($file, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
                $bytes = [System.Text.Encoding]::UTF8.GetBytes($body)
                $stream.Write($bytes, 0, $bytes.Length)
                $stream.Dispose()
                return [pscustomobject]@{ File = $file; Slot = $i; WaitSeconds = [math]::Round($waited.Elapsed.TotalSeconds, 1) }
            }
            catch [System.IO.IOException] { }
        }
        Start-Sleep -Milliseconds $pollMs
    }
}

function Exit-HeavyLock($slot) {
    if ($slot -and (Test-Path $slot.File)) { Remove-Item $slot.File -ErrorAction SilentlyContinue }
}

if ($MyInvocation.InvocationName -ne '.') {
    if ($Status) { Get-HeavySlots | Format-Table Slot, State, Pid, Label, Since -AutoSize; return }
    if ($Hold -gt 0) {
        $slot = Enter-HeavyLock "hold-test"
        Write-Host "slot $($slot.Slot) after $($slot.WaitSeconds) s wait"
        try { Start-Sleep -Seconds $Hold } finally { Exit-HeavyLock $slot }
    }
}
