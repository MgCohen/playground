#Requires -Version 7
<#
Regenerates all State files of the worktree for the State format chain (the exception to "no State in lane PRs").
Holds one heavy-lock slot. Runs solution.cs, then two builds of Umpire.slnx (the second build must not change State),
and prints the changed State files. One L1 line. The builder commits the result.
  pwsh C:\Dev\cleanup-review\spike-tools\state-refresh.ps1 -Wave <wave> [-Pr <n>]     (or set WAVE_NAME)
Exit 0: State is stable after build 2. Exit 1: a build failed or build 2 changed State again.
#>
param(
    [string]$Pr = $env:UMPIRE_PR,
    [string]$Wave
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Tool 'state-refresh'

$root = (git rev-parse --show-toplevel).Trim()
Set-Location $root
$hash = [System.BitConverter]::ToString([System.Security.Cryptography.SHA1]::HashData([System.Text.Encoding]::UTF8.GetBytes($root.ToLowerInvariant()))).Replace('-', '').Substring(0, 8)
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) "umpire-wt\$hash"
New-Item -ItemType Directory -Force $tempRoot | Out-Null
$env:TEMP = $tempRoot; $env:TMP = $tempRoot
$env:MSBUILDDISABLENODEREUSE = '1'

$started = Get-Date
$slot = Enter-HeavyLock "state-refresh $([System.IO.Path]::GetFileName($root))"
$result = 'pass'; $detail = $null
try {
    if (-not (Test-Path 'artifacts/obj')) { dotnet restore src/packages/VsaDefinition/Umpire.Vsa.Definition.csproj -nologo | Out-Null }
    dotnet run solution.cs | Out-Host
    dotnet build Umpire.slnx -nologo -m:2 -nodeReuse:false -p:SharedCompilationId=umpire-state -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE -ne 0) { $result = 'fail'; $detail = 'build 1 failed' }
    else {
        $after1 = git status --porcelain -- ':(glob)**/State/**'
        git add -- ':(glob)**/State/**'
        dotnet build Umpire.slnx -nologo -m:2 -nodeReuse:false -p:SharedCompilationId=umpire-state -clp:ErrorsOnly | Out-Host
        if ($LASTEXITCODE -ne 0) { $result = 'fail'; $detail = 'build 2 failed' }
        $after2 = git status --porcelain -- ':(glob)**/State/**' | Where-Object { $_ -match '^.[MD?]' }
        git reset --quiet -- ':(glob)**/State/**'
        if ($after2) { $result = 'fail'; $detail = "build 2 changed State again: $(($after2 | ForEach-Object { $_.Substring(3) }) -join ', ')" }
        else { $detail = "$(@($after1).Count) State files changed by build 1, none by build 2" }
    }
}
finally { Exit-HeavyLock $slot }

Write-L1 @{ script = 'state-refresh'; pr = $Pr; sha = (git rev-parse HEAD).Trim(); worktree = $root; seconds = [int]((Get-Date) - $started).TotalSeconds; lockWaitSeconds = $slot.WaitSeconds; result = $result; detail = $detail }
Write-Host "state-refresh: $result - $detail"
exit ($result -eq 'pass' ? 0 : 1)
