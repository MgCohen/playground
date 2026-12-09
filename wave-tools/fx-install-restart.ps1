# Closes the Claude desktop app, moves the orch store out of the app's MSIX copy, starts the tray,
# merges the orch plugin PR, and opens the app again. Runs as a scheduled task, outside the app package.
# Log: C:\Dev\cleanup-review\waves\fx-install.log
$ErrorActionPreference = 'Continue'
$log = 'C:\Dev\cleanup-review\waves\fx-install.log'
function Write-Log([string]$text) { "$((Get-Date).ToUniversalTime().ToString('HH:mm:ss')) $text" | Tee-Object -FilePath $log -Append | Out-Null }

$cache = "$env:LOCALAPPDATA\Packages\Claude_pzs8sxrjxfjjc\LocalCache\Local\orch"
$store = "$env:USERPROFILE\.orch\store"
$env:ORCH_STORE = $store
Write-Log 'start'

# 1. Close the app: first the main window, then a stop after 30 s.
$pkg = (Get-AppxPackage Claude).InstallLocation
function Get-AppProcess { Get-Process | Where-Object { $_.Path -and ($_.Path.StartsWith($pkg) -or $_.Path -like '*\Claude-Data\claude_pzs8sxrjxfjjc\*') } }
Get-AppProcess | ForEach-Object { [void]$_.CloseMainWindow() }
$end = (Get-Date).AddSeconds(30)
while ((Get-AppProcess) -and (Get-Date) -lt $end) { Start-Sleep 2 }
Get-AppProcess | Stop-Process -Force -ErrorAction SilentlyContinue
Get-Process orch -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep 30
Write-Log "app closed; left: $(@(Get-AppProcess).Count)"

# 2. Stop the old tray and supervisor, if they run.
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match 'Orchestrator\.(Tray|Web)' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }

# 3. Copy the store and the archive (migrate refuses if a session still writes; no --force).
$out = orch store migrate --from "$cache\store" --to $store 2>&1
Write-Log "migrate exit $LASTEXITCODE`: $($out -join ' | ')"
if (Test-Path "$cache\store-archive") {
    robocopy "$cache\store-archive" "$env:USERPROFILE\.orch\store-archive" /E /NFL /NDL /NJH /NJS | Out-Null
    Write-Log "robocopy archive exit $LASTEXITCODE"
}

# 4. Start the tray (it starts the supervisor) on the new store.
Start-Process "$env:USERPROFILE\Apps\Orchestrator\tray\Orchestrator.Tray.exe" -ArgumentList '--live', $store, '--port', '7777'
Start-Sleep 20
$live = orch supervisor live 2>&1
Write-Log "supervisor live exit $LASTEXITCODE`: $($live -join ' | ')"
$t = Measure-Command { orch tree | Out-Null }
Write-Log ("orch tree {0:N2} s" -f $t.TotalSeconds)

# 5. Merge the orch plugin PR in the marketplace.
Push-Location 'C:\Dev\claude-plugins'
$m = orch merge 47 2>&1
Write-Log "orch merge 47 exit $LASTEXITCODE`: $($m -join ' | ')"
Pop-Location

# 6. Open the app again.
Start-Process 'explorer.exe' 'shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude'
Write-Log 'app started; done'
