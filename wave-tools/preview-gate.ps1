#Requires -Version 7
<#
The preview gate of G3. preview.ps1 starts it as a separate process; it can also run by hand:
  pwsh preview-gate.ps1 -Sha <sha> -Wave <wave> [-Prs 701,702] [-LimitMinutes 40]     (or set WAVE_NAME)
1. Makes or moves the detached worktree <wave>-gate to -Sha.
2. Holds one heavy-lock slot for all parts.
3. Runs scripts/done-gate.ps1 of that SHA (parts a, c, d). One L1 line for each part.
4. The trunk done-gate.ps1 has no -Tests option yet (plan R2 is not built). So this script runs the tests as part t:
   dotnet test Umpire.slnx --no-build, without the category Browser (no Chromium install in the gate worktree).
5. Writes <wave>\preview-gate-<sha8>.json and one L2 line "preview-gate".
#>
param(
    [Parameter(Mandatory)][string]$Sha,
    [string]$Prs = 'none',
    [int]$LimitMinutes = 40,
    [string]$Wave
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Tool 'preview-gate'

$short = $Sha.Substring(0, 8)
git -C $MainClone fetch --quiet origin
if (Test-Path $GateWorktree) {
    git -C $GateWorktree checkout --quiet --force --detach $Sha
    git -C $GateWorktree clean -fdq -e artifacts
}
else { git -C $MainClone worktree add --quiet --detach $GateWorktree $Sha }
Set-Location $GateWorktree

$hash = [System.BitConverter]::ToString([System.Security.Cryptography.SHA1]::HashData([System.Text.Encoding]::UTF8.GetBytes($GateWorktree.ToLowerInvariant()))).Replace('-', '').Substring(0, 8)
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) "umpire-wt\$hash"
New-Item -ItemType Directory -Force $tempRoot | Out-Null
$env:TEMP = $tempRoot; $env:TMP = $tempRoot
$env:MSBUILDDISABLENODEREUSE = '1'
$env:UMPIRE_SESSION = 'preview-gate'

# The main warnings cache of done-gate part c: copy one from another worktree when the gate worktree has none.
git fetch --quiet origin main
$mainBase = (git merge-base HEAD origin/main).Trim()
$cacheName = "main-$mainBase.warnings.json"
New-Item -ItemType Directory -Force 'artifacts/done-gate' | Out-Null
if (-not (Test-Path "artifacts/done-gate/$cacheName")) {
    $found = Get-ChildItem (Join-Path $WorktreeRoot '*\artifacts\done-gate'), (Join-Path $MainClone 'artifacts\done-gate') -Filter $cacheName -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { Copy-Item $found.FullName "artifacts/done-gate/$cacheName" }
}

$parts = [ordered]@{}
$slot = Enter-HeavyLock "preview-gate $short"
$deadline = (Get-Date).AddMinutes($LimitMinutes)
function Invoke-Part([string]$part, [string]$file, [string[]]$arguments) {
    $t0 = Get-Date
    $remaining = [int]($deadline - (Get-Date)).TotalMilliseconds
    $log = Join-Path $WaveDir "preview-gate-$short-$($part -replace '\W', '-').log"
    $proc = Start-Process $file -ArgumentList $arguments -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $code = if ($proc.WaitForExit([Math]::Max($remaining, 1000))) { $proc.ExitCode } else { $proc.Kill($true); 'killed' }
    return [pscustomobject]@{ Code = $code; Seconds = [int]((Get-Date) - $t0).TotalSeconds; Log = $log }
}
try {
    $r = Invoke-Part 'prepare' 'dotnet' @('restore', 'src/packages/VsaDefinition/Umpire.Vsa.Definition.csproj', '-nologo')
    $g = Invoke-Part 'done-gate' 'pwsh' @('-NoProfile', '-File', 'scripts/done-gate.ps1')
    $lines = Get-Content $g.Log | Where-Object { $_ -match '^done-gate (?<p>[a-z] \w+): (?<r>PASS|FAIL)(?<t>.*)$' }
    foreach ($line in $lines) {
        $null = $line -match '^done-gate (?<p>[a-z] \w+): (?<r>PASS|FAIL)(?<t>.*)$'
        $parts[$Matches.p] = $Matches.r
        Write-L1 @{ script = 'done-gate'; part = $Matches.p; sha = $Sha; pr = $Prs; result = $Matches.r; detail = $Matches.t.Trim(); seconds = $g.Seconds; lockWaitSeconds = $slot.WaitSeconds; exit = $g.Code }
    }
    if (-not $lines) {
        $parts['done-gate'] = 'FAIL'
        Write-L1 @{ script = 'done-gate'; part = 'all'; sha = $Sha; pr = $Prs; result = 'FAIL'; detail = 'no result lines'; seconds = $g.Seconds; exit = $g.Code }
    }
    if ($parts['a build'] -eq 'PASS') {
        $t = Invoke-Part 't tests' 'dotnet' @('test', 'Umpire.slnx', '--no-build', '--filter', 'TestCategory!=Browser')
        $first = Get-Content $t.Log, "$($t.Log).err" -ErrorAction SilentlyContinue | Where-Object { $_ -match '(failed |Failed |error)' } | Select-Object -First 1
        # Exit 8 means "zero tests ran" in one module (Browser.Tests under the Browser filter). It is a pass when no test failed.
        $noFailure = [bool](Select-String -Path $t.Log -Pattern '^\s*failed: 0\s*$' -Quiet)
        $parts['t tests'] = ($t.Code -eq 0 -or ($t.Code -eq 8 -and $noFailure)) ? 'PASS' : 'FAIL'
        Write-L1 @{ script = 'preview-gate'; part = 't tests'; sha = $Sha; pr = $Prs; result = $parts['t tests']; firstFailure = $first; seconds = $t.Seconds; exit = $t.Code }
    }
    else { $parts['t tests'] = 'FAIL'; }
}
finally { Exit-HeavyLock $slot }

$result = ($parts.Values -contains 'FAIL') ? 'red' : 'green'
[ordered]@{ sha = $Sha; prs = $Prs; result = $result; parts = $parts; end = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json | Set-Content (Join-Path $WaveDir "preview-gate-$short.json")
Write-L2 @{ pr = $Prs; event = 'preview-gate'; sha = $Sha; result = $result; note = (($parts.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; ') }
Write-Host "preview-gate: $result $(($parts.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; ')"
