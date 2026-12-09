#Requires -Version 7
<#
L8 load log (plan O11). Each -Interval seconds: CPU load, free memory, held lock slots, dotnet processes and their memory.
Stops when the file <wave>\load-sampler.stop exists, or after -Count samples (0 = no limit).
  pwsh load-sampler.ps1 -Wave <wave> [-Interval 60] [-Count 0]     (or set WAVE_NAME)
#>
param([int]$Interval = 60, [int]$Count = 0, [string]$Wave)

. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Tool 'load-sampler'
$stop = Join-Path $WaveDir 'load-sampler.stop'
$file = Join-Path $WaveDir 'load.jsonl'
$n = 0
# Keep-awake fallback (plan P8): while this process runs, Windows does not idle-sleep. No setting changes.
Add-Type -Namespace Spike -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);'
$null = [Spike.Power]::SetThreadExecutionState(0x80000001)   # ES_CONTINUOUS | ES_SYSTEM_REQUIRED
while (-not (Test-Path $stop)) {
    $cpu = (Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
    $os = Get-CimInstance Win32_OperatingSystem
    $dotnet = @(Get-Process dotnet, testhost*, VBCSCompiler -ErrorAction SilentlyContinue)
    $slots = @(Get-HeavySlots | Where-Object State -eq 'held')
    Add-JsonLine $file @{
        cpuPercent = [int]$cpu
        freeMemoryMB = [int]($os.FreePhysicalMemory / 1024)
        totalMemoryMB = [int]($os.TotalVisibleMemorySize / 1024)
        lockSlotsHeld = $slots.Count
        lockLabels = @($slots | ForEach-Object Label)
        dotnetProcesses = $dotnet.Count
        dotnetWorkingSetMB = [int](($dotnet | Measure-Object WorkingSet64 -Sum).Sum / 1MB)
    }
    $n++
    if ($Count -gt 0 -and $n -ge $Count) { break }
    Start-Sleep -Seconds $Interval
}
