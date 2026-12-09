#Requires -Version 7
<#
Checks before a wave starts (fault I1). Prints one table row for each check. Exit 1 if a row is FAIL.
  pwsh wave-preflight.ps1 -Wave spike-1 [-LogMaxAgeMinutes 10] [-MinFreeGB 8]

| Check              | PASS when                                                                        |
|--------------------|----------------------------------------------------------------------------------|
| supervisor process | a dotnet process has Orchestrator.Web.dll in its command line                    |
| supervisor API     | GET http://127.0.0.1:<port>/api/sessions gives 200                               |
| supervisor log     | the newest supervisor log file changed in the last -LogMaxAgeMinutes             |
| gh auth            | gh auth status gives exit 0                                                      |
| lock folder        | the heavy-lock folder exists and has a free slot                                 |
| free memory        | free physical memory is more than -MinFreeGB                                     |
| wave folder        | waves\<wave> exists                                                              |
| wave base          | wave/<wave> is on origin; the script makes the local branch and the base worktree |

Supervisor log rule: the log gets a line only when the supervisor does work. So, if the log is old, the script
sends one API request (the supervisor logs each request) and reads the log again.
If the log is still old but the API answers, the row is WARN, not FAIL: the API answer shows a live supervisor.
Log folders that the script reads: the ">>" target in the command line of the supervisor parent (cmd.exe),
%LOCALAPPDATA%\Orchestrator, and C:\Users\mtgco\Apps\Orchestrator\supervisor.
#>
param(
    [string]$Wave = $env:WAVE_NAME,
    [double]$LogMaxAgeMinutes = 10,
    [double]$MinFreeGB = 8
)

if (-not $Wave) { Write-Error 'wave-preflight: give -Wave <name>.'; exit 2 }
$env:WAVE_NAME = $Wave
$NoFolderCreate = $true
. "$PSScriptRoot/heavy-lock.ps1"

$rows = [System.Collections.Generic.List[object]]::new()
function Add-Row([string]$check, [string]$result, [string]$detail) { $rows.Add([pscustomobject]@{ Check = $check; Result = $result; Detail = $detail }) }

# 1. Supervisor process.
$sup = @(Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object CommandLine -match 'Orchestrator\.Web\.dll')
if ($sup) { Add-Row 'supervisor process' 'PASS' "PID $(($sup.ProcessId) -join ', ')" }
else { Add-Row 'supervisor process' 'FAIL' 'no dotnet process with Orchestrator.Web.dll' }

# 2. Supervisor API. The port comes from supervisor-<port>.json, else 7777.
$stateFile = Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Orchestrator') -Filter 'supervisor-*.json' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$port = 7777
if ($stateFile) { try { $port = (Get-Content $stateFile.FullName -Raw | ConvertFrom-Json).port ?? 7777 } catch { } }
function Test-Api {
    try { return (Invoke-WebRequest "http://127.0.0.1:$port/api/sessions" -TimeoutSec 5 -SkipHttpErrorCheck).StatusCode -eq 200 } catch { return $false }
}
$apiOk = Test-Api
Add-Row 'supervisor API' ($apiOk ? 'PASS' : 'FAIL') "http://127.0.0.1:$port/api/sessions $($apiOk ? 'gives 200' : 'does not answer')"

# 3. Supervisor log.
function Get-NewestLog {
    $folders = [System.Collections.Generic.List[string]]::new()
    foreach ($s in $sup) {
        $parent = Get-CimInstance Win32_Process -Filter "ProcessId=$($s.ParentProcessId)" -ErrorAction SilentlyContinue
        if ($parent.CommandLine -match '>>\s*"?(?<log>[^"]+?\.log)') { $folders.Add((Split-Path $Matches.log)) }
    }
    $folders.Add((Join-Path $env:LOCALAPPDATA 'Orchestrator'))
    $folders.Add('C:\Users\mtgco\Apps\Orchestrator\supervisor')
    $folders | Select-Object -Unique | Where-Object { Test-Path $_ } |
        ForEach-Object { Get-ChildItem $_ -Filter '*.log' -Recurse -File -ErrorAction SilentlyContinue } |
        ForEach-Object { $_.Refresh(); $_ } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
}
$log = Get-NewestLog
$age = $log ? ((Get-Date) - $log.LastWriteTime).TotalMinutes : $null
if ($log -and $age -gt $LogMaxAgeMinutes -and $apiOk) {
    # The API request of step 2 makes a log line. Wait a moment and read the log again.
    Start-Sleep -Seconds 2
    $log = Get-NewestLog
    $age = ((Get-Date) - $log.LastWriteTime).TotalMinutes
}
if (-not $log) { Add-Row 'supervisor log' ($apiOk ? 'WARN' : 'FAIL') 'no supervisor log file found' }
elseif ($age -le $LogMaxAgeMinutes) { Add-Row 'supervisor log' 'PASS' "$($log.FullName), $([math]::Round($age, 1)) min old" }
else {
    $note = $apiOk ? 'old, but the API answers' : 'old, and the API does not answer'
    Add-Row 'supervisor log' ($apiOk ? 'WARN' : 'FAIL') "$($log.FullName), $([int]$age) min old ($note)"
}

# 4. gh auth.
$ghText = (gh auth status 2>&1 | Out-String)
$ghOk = $LASTEXITCODE -eq 0
$account = if ($ghText -match 'account (?<a>\S+)') { $Matches.a } else { '' }
Add-Row 'gh auth' ($ghOk ? 'PASS' : 'FAIL') ($ghOk ? "logged in $account" : (($ghText -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 1) ?? 'gh auth status failed').Trim())

# 5. Lock folder and free slots.
if (-not (Test-Path $LockDir)) { Add-Row 'lock folder' 'FAIL' "no folder $LockDir" }
else {
    $slots = @(Get-HeavySlots)
    $free = @($slots | Where-Object State -ne 'held')
    $held = @($slots | Where-Object State -eq 'held' | ForEach-Object { "slot $($_.Slot): $($_.Label) (PID $($_.Pid))" })
    $detail = "$($free.Count) of $($slots.Count) free" + ($held ? "; held: $($held -join ', ')" : '')
    Add-Row 'lock folder' ($free ? 'PASS' : 'FAIL') $detail
}

# 6. Free memory.
$os = Get-CimInstance Win32_OperatingSystem
$freeGB = [math]::Round($os.FreePhysicalMemory / 1MB, 1)
Add-Row 'free memory' (($freeGB -gt $MinFreeGB) ? 'PASS' : 'FAIL') "$freeGB GB free of $([math]::Round($os.TotalVisibleMemorySize / 1MB, 1)) GB (minimum $MinFreeGB)"

# 7. Wave folder.
Add-Row 'wave folder' ((Test-Path $WaveDir) ? 'PASS' : 'FAIL') $WaveDir

# 8. Wave base: the local branch wave/<wave> tracks origin, and the base worktree of fold.ps1 exists on it.
Initialize-Wave -Wave $Wave -Tool 'wave-preflight'
$waveBranch = "wave/$Wave"
git -C $MainClone fetch --quiet origin $waveBranch 2>$null
if ($LASTEXITCODE -ne 0) { Add-Row 'wave base' 'FAIL' "no branch $waveBranch on origin: push it from the trunk first" }
else {
    git -C $MainClone show-ref --verify --quiet "refs/heads/$waveBranch"
    if ($LASTEXITCODE -ne 0) { git -C $MainClone branch --quiet --track $waveBranch "origin/$waveBranch" }
    if (-not (Test-Path $BaseWorktree)) { git -C $MainClone worktree add --quiet $BaseWorktree $waveBranch 2>$null }
    $ok = Test-Path $BaseWorktree
    Add-Row 'wave base' ($ok ? 'PASS' : 'FAIL') "$waveBranch, worktree $BaseWorktree$($ok ? '' : ' could not be made')"
}

$rows | Format-Table -AutoSize -Wrap | Out-String -Width 200 | Write-Host
$fails = @($rows | Where-Object Result -eq 'FAIL')
Write-Host ($fails ? "wave-preflight: FAIL ($($fails.Check -join ', '))" : "wave-preflight: PASS for wave $Wave")
exit ($fails ? 1 : 0)
