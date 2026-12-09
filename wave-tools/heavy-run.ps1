#Requires -Version 7
<#
Runs one heavy command in a heavy-lock slot (fault F4). The builder uses it for each inner-loop build and test.
  pwsh heavy-run.ps1 -Label "build Engine.Tests" -- dotnet build tests/Engine.Tests -m:2 -p:X=1
  pwsh heavy-run.ps1 -Label "test Engine.Tests" -Pr 701 -- dotnet test --project tests/Engine.Tests --no-build
  & heavy-run.ps1 -Label "build" -Run 'dotnet build tests/Engine.Tests -m:2'     (from a pwsh prompt or script)
1. Waits for a free slot of heavy-lock.ps1.
2. Runs the command at BelowNormal priority. Its child processes (dotnet, testhost) get the same priority.
3. Writes one L1 line to <wave>\runs.jsonl: script heavy-run, label, command, seconds, exit, lockWaitSeconds.
4. Frees the slot, also after an error or Ctrl+C.
The exit code is the exit code of the command.
Options: -Label <text> (mandatory), -Pr <n> (default UMPIRE_PR), -Wave <name>, -Run <command line>, -WhatIf.
-WhatIf prints the command and the log file, and does not take a slot.

Use "pwsh heavy-run.ps1 ... -- <command>" from bash. The script reads the text after "--" from the raw command
line, so options like -m:2 and -p:X=1 stay as they are. In a pwsh session, use -Run with the command in quotes.
PowerShell changes tokens like -m:2 before the script gets them.
#>

# No param block: a param block refuses "--" when pwsh starts the script with -File.
$Label = $null; $Pr = $env:UMPIRE_PR; $Wave = $null; $WhatIf = $false; $Run = $null; $afterDash = @()
for ($i = 0; $i -lt $args.Count; $i++) {
    $a = "$($args[$i])"
    switch -Regex ($a) {
        '^--$' { $afterDash = @($args | Select-Object -Skip ($i + 1)); $i = $args.Count; break }
        '^-Label:?$' { $Label = $args[++$i]; break }
        '^-Pr:?$' { $Pr = $args[++$i]; break }
        '^-Wave:?$' { $Wave = $args[++$i]; break }
        '^-Run:?$' { $Run = $args[++$i]; break }
        '^-WhatIf$' { $WhatIf = $true; break }
        default { Write-Error "heavy-run: unknown option '$a'. Put the command after --."; exit 2 }
    }
}
if (-not $Label) { Write-Error 'heavy-run: give -Label <text>.'; exit 2 }

. "$PSScriptRoot/heavy-lock.ps1"
Initialize-Wave $Wave -Tool 'heavy-run'

# The command text. First choice: -Run. Second: the raw text after " -- " in the process command line
# (a start with pwsh -File). Last: the remaining arguments, joined with quotes where they hold a space.
$text = $Run
if (-not $text -and $afterDash) {
    $raw = [Environment]::CommandLine
    $at = $raw.IndexOf([System.IO.Path]::GetFileName($PSCommandPath), [System.StringComparison]::OrdinalIgnoreCase)
    $dash = $at -ge 0 ? $raw.IndexOf(' -- ', $at) : -1
    $text = if ($dash -ge 0) { $raw.Substring($dash + 4).Trim() }
        else { ($afterDash | ForEach-Object { "$_" -match '\s' ? "`"$_`"" : "$_" }) -join ' ' }
}
if (-not $text) { Write-Error 'heavy-run: give the command after --, or -Run "<command>".'; exit 2 }
if ($text -notmatch '^\s*(?:"(?<exe>[^"]+)"|(?<exe>\S+))\s*(?<rest>.*)$') { Write-Error "heavy-run: cannot read the command '$text'."; exit 2 }
$exe = $Matches.exe; $rest = $Matches.rest

if ($WhatIf) {
    Write-Host "heavy-run (WhatIf): [$Label] program: $exe"
    Write-Host "heavy-run (WhatIf): [$Label] arguments: $rest"
    Write-Host "heavy-run (WhatIf): lock $LockDir, log $(Join-Path $WaveDir 'runs.jsonl')"
    exit 0
}

$started = (Get-Date).ToUniversalTime()
$slot = $null
$code = 'none'
$seconds = $null
try {
    $slot = Enter-HeavyLock "heavy-run $Label"
    Write-Host "heavy-run: slot $($slot.Slot) after $($slot.WaitSeconds) s, run: $text"
    $t0 = Get-Date
    try {
        # The child gets the console of this process and the BelowNormal priority that Enter-HeavyLock set.
        $startArgs = @{ FilePath = $exe; NoNewWindow = $true; PassThru = $true }
        if ($rest) { $startArgs.ArgumentList = $rest }
        $proc = Start-Process @startArgs
        $proc.WaitForExit()
        $code = $proc.ExitCode
    }
    catch {
        Write-Host "heavy-run: $($_.Exception.Message)"
        $code = 127
    }
    $seconds = [int]((Get-Date) - $t0).TotalSeconds
}
finally {
    Exit-HeavyLock $slot
    $root = git rev-parse --show-toplevel 2>$null
    Write-L1 @{
        script = 'heavy-run'; label = $Label; pr = $Pr; command = $text; worktree = $root ?? (Get-Location).Path
        start = $started.ToString('o'); seconds = $seconds ?? [int]((Get-Date).ToUniversalTime() - $started).TotalSeconds
        exit = $code; lockWaitSeconds = $slot.WaitSeconds
    }
}
Write-Host "heavy-run: [$Label] exit $code in $seconds s"
exit ($code -is [int] ? $code : 1)
