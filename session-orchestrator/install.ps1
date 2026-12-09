# Installs or updates the orchestrator for this user: the tray and the supervisor as published copies, the orch tool and the shortcuts.
# Run it again after a merge to update. Do not run it on the real profile without the approval of the user.
#
# Usage: .\install.ps1                      Live tray on the default store root, port 7777, desktop and Startup shortcuts.
#                                           The default store root: ORCH_STORE, else %USERPROFILE%\.orch\store (the same default as orch and the plugin).
#                                           It sets the user variable ORCH_STORE to -Store, so an older plugin or orch uses the same store.
#        .\install.ps1 -Mock                The tray shows mock data. No supervisor.
#        .\install.ps1 -Root <dir> -Store <dir> -Port <port> -Shortcuts <dir> -NoTool -NoEnv    A test install (scratchpad).
#        -NoStartup: no Startup shortcut. -NoStart: do not start the tray at the end. -NoEnv: do not set the user variable ORCH_STORE.
#        The tray starts detached (WMI). Then the script waits up to -LiveWaitSeconds (30) for a live supervisor, else exit 1.
param(
    [string] $Root = (Join-Path $env:USERPROFILE 'Apps\Orchestrator'),
    [string] $Store = $(if ($env:ORCH_STORE) { $env:ORCH_STORE } else { Join-Path $env:USERPROFILE '.orch\store' }),
    [int] $Port = 7777,
    [string] $Shortcuts,
    [switch] $Mock,
    [switch] $NoStartup,
    [switch] $NoTool,
    [switch] $NoStart,
    [switch] $NoEnv,
    [int] $LiveWaitSeconds = 30
)
$ErrorActionPreference = 'Stop'
# The Umpire packages come from GitHub Packages (nuget.config): the restore reads the token from GITHUB_TOKEN.
if (-not $env:GITHUB_TOKEN) { $env:GITHUB_TOKEN = (gh auth token) }
$Root = [IO.Path]::GetFullPath($Root)
$Store = [IO.Path]::GetFullPath($Store)
foreach ($oldStore in @((Join-Path $env:LOCALAPPDATA 'orch\store'), (Join-Path $PSScriptRoot 'store'))) {
    if (-not $Mock -and -not (Test-Path $Store) -and (Test-Path (Join-Path $oldStore 'version.json'))) {
        Write-Warning "The store $Store does not exist, but the old store $oldStore does. Stop the supervisor and the tray, then run: orch store migrate --from `"$oldStore`" --to `"$Store`""
        break
    }
}
# One store for all processes (FX2): the user variable ORCH_STORE names it for each new process, also an older plugin.
if (-not $Mock -and -not $NoEnv) {
    [Environment]::SetEnvironmentVariable('ORCH_STORE', $Store, 'User')
    $env:ORCH_STORE = $Store
    Write-Host "User variable ORCH_STORE = $Store. Restart the desktop app, so that its sessions get it."
}
$staging = "$Root.new"
$commit = (git -C $PSScriptRoot rev-parse HEAD).Trim()
if (git -C $PSScriptRoot status --porcelain -- src) { Write-Warning 'src/ has changes that are not committed. The install record names the last commit only.' }

# 1. Publish to a staging folder. A failed build leaves the installed copy as it is.
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
dotnet publish (Join-Path $PSScriptRoot 'src\Orchestrator.Tray') -c Release -o "$staging\tray" --nologo -v q -r win-x64 --self-contained false -p:PublishSingleFile=true -p:ValidateExecutableReferencesMatchSelfContained=false
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish of the tray failed. The installed app did not change.' }
dotnet publish (Join-Path $PSScriptRoot 'src\Orchestrator.Web') -c Release -o "$staging\supervisor" --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish of the supervisor failed. The installed app did not change.' }

# 2. Stop the tray and the supervisor that run from the install root. Crash recovery continues a stopped turn at the next start.
$running = Get-CimInstance Win32_Process | Where-Object {
    ($_.ExecutablePath -and $_.ExecutablePath.StartsWith("$Root\", 'OrdinalIgnoreCase')) -or
    ($_.CommandLine -and $_.CommandLine.IndexOf("$Root\supervisor\", [StringComparison]::OrdinalIgnoreCase) -ge 0)
}
foreach ($process in $running) {
    Write-Host "Stop $($process.Name) (pid $($process.ProcessId))"
    # /T also stops the children (the dotnet of a cmd wrapper, the claude of a turn). A process that is already gone is not an error.
    & cmd.exe /d /c "taskkill /T /F /PID $($process.ProcessId) >nul 2>&1"
}
if ($running) { Start-Sleep -Seconds 1 }

# 3. Swap the folders and write the install record.
if (Test-Path $Root) { Remove-Item $Root -Recurse -Force }
Move-Item $staging $Root
[ordered]@{ commit = $commit; store = $Store; port = $Port; installed = (Get-Date).ToUniversalTime().ToString('o') } |
    ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $Root 'install.json')

# 4. Shortcuts: one on the desktop, one in the Startup folder (the tray starts hidden at login).
$exe = Join-Path $Root 'tray\Orchestrator.Tray.exe'
$trayArgs = if ($Mock) { '' } else { "--live `"$Store`" --port $Port" }
function New-Shortcut([string] $path, [string] $arguments, [string] $description) {
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
    $link.TargetPath = $exe
    $link.Arguments = $arguments
    $link.WorkingDirectory = Split-Path $exe
    $link.Description = $description
    $link.Save()
    Write-Host "Shortcut: $path"
}
$desktop = if ($Shortcuts) { $Shortcuts } else { [Environment]::GetFolderPath('Desktop') }
$startup = if ($Shortcuts) { $Shortcuts } else { [Environment]::GetFolderPath('Startup') }
$label = if ($Mock) { 'mock data' } else { "store $Store, port $Port" }
New-Item -ItemType Directory -Force $desktop, $startup | Out-Null
New-Shortcut (Join-Path $desktop 'Orchestrator.lnk') $trayArgs "Orchestrator tray: $label"
$startupLink = Join-Path $startup 'Orchestrator (login).lnk'
if ($NoStartup) { if (Test-Path $startupLink) { Remove-Item $startupLink } }
else { New-Shortcut $startupLink "$trayArgs --hidden".Trim() "Orchestrator tray at login: $label" }

# 5. The orch tool, from the same commit. A failure here does not stop step 6: the tray and the supervisor start.
$toolError = $null
if (-not $NoTool) {
    $pkg = Join-Path ([IO.Path]::GetTempPath()) "orch-pkg-$PID"
    try {
        dotnet pack (Join-Path $PSScriptRoot 'src\Orchestrator.Cli') -c Release -o $pkg --nologo -v q
        if ($LASTEXITCODE -ne 0) { throw 'dotnet pack of orch failed.' }
        # A NuGet config of its own: --add-source fails when the user NuGet config has package source mapping.
        $config = Join-Path $pkg 'nuget.config'
        @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="orch-local" value="$pkg" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key="orch-local"><package pattern="Orchestrator.Cli" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -Encoding utf8 $config
        # Each running orch.exe of the tool (the orch watch of a session) locks the tool folder. The plugin beat starts it again.
        $toolDir = Join-Path $env:USERPROFILE '.dotnet\tools'
        Get-CimInstance Win32_Process -Filter "Name='orch.exe'" | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith("$toolDir\", 'OrdinalIgnoreCase') } | ForEach-Object {
            Write-Host "Stop orch (pid $($_.ProcessId)): $($_.CommandLine)"
            & cmd.exe /d /c "taskkill /F /PID $($_.ProcessId) >nul 2>&1"
        }
        dotnet tool update -g Orchestrator.Cli --configfile $config
        if ($LASTEXITCODE -ne 0) { throw 'dotnet tool update of orch failed.' }
    }
    catch { $toolError = "$_ The tray and the supervisor are installed; orch did not change." }
    finally { if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force } }
}

# 6. Start the tray. In live mode it starts the supervisor if no supervisor answers on the port.
# WMI creates the process, so it is not a child of this script: a job of the caller (a terminal tool, a CI job)
# that stops its processes at the end does not stop the tray and its supervisor.
$liveError = $null
if (-not $NoStart) {
    $line = if ($Mock) { "`"$exe`"" } else { "`"$exe`" $trayArgs" }
    $created = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $line; CurrentDirectory = (Split-Path $exe) }
    if ($created.ReturnValue -ne 0) { $liveError = "The start of the tray failed (Win32_Process.Create returned $($created.ReturnValue)): $line" }
    elseif (-not $Mock) {
        # The supervisor is live when it answers on the port and writes its heartbeat to this store after a tick.
        $env:ORCH_STORE = $Store
        $orch = if ($NoTool) { $null } else { Get-Command orch -ErrorAction SilentlyContinue }
        $beat = Join-Path $Store 'supervisor\heartbeat.txt'
        $deadline = (Get-Date).AddSeconds($LiveWaitSeconds)
        $live = $false
        while (-not $live -and (Get-Date) -lt $deadline) {
            Start-Sleep -Seconds 2
            if ($orch) { & $orch.Source supervisor live --port $Port *> $null; $live = $LASTEXITCODE -eq 0 }
            else {
                $fresh = (Test-Path $beat) -and ((Get-Date) - (Get-Item $beat).LastWriteTime).TotalSeconds -lt 60
                try { $answers = (Invoke-WebRequest -UseBasicParsing -TimeoutSec 5 "http://127.0.0.1:$Port/api/sessions").StatusCode -eq 200 } catch { $answers = $false }
                $live = $fresh -and $answers
            }
        }
        if ($live) { Write-Host "The supervisor is live on port $Port with the store $Store (pid $($created.ProcessId) is the tray)." }
        else { $liveError = "The supervisor is NOT LIVE $LiveWaitSeconds s after the tray start (port $Port, store $Store). Run: orch supervisor live --port $Port. Start the tray by hand: $line" }
    }
}
if ($liveError) { Write-Error $liveError -ErrorAction Continue }
if ($toolError) {
    Write-Error $toolError -ErrorAction Continue
    exit 1
}
if ($liveError) { exit 1 }
Write-Host "Installed commit $($commit.Substring(0, 8)) in $Root ($label)."
exit 0
