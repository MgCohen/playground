#Requires -Version 7
<#
Warning count for each project, from MSBuild warning logs (-flp:LogFile=<log>;WarningsOnly). check.ps1 uses it.
The parse rule is the same as part c of scripts/done-gate.ps1 in vsa-template. The key is the project, not the file.
  . warnings.ps1
  $now = Get-ProjectWarnings -Logs a.log, b.log -Root C:\wt\x
  $diff = Compare-ProjectWarnings -Now $now -Base $baseline
Self-test with fake logs:  pwsh warnings.ps1 -SelfTest
#>
param([switch]$SelfTest)

# Returns @{ Counts = @{ project = n }; Items = @{ project = @(key, ...) } }.
# A key is "file|code|text" with the file relative to -Root. The line position is not in the key, because
# positions move when a PR adds lines. The same warning for two target frameworks counts one time.
function Get-ProjectWarnings([string[]]$Logs, [string]$Root) {
    $prefix = ($Root -replace '\\', '/').TrimEnd('/') + '/'
    $seen = [System.Collections.Generic.HashSet[string]]::new()
    $counts = @{}; $keys = @{}
    foreach ($log in $Logs) {
        if (-not (Test-Path $log)) { continue }
        foreach ($line in Get-Content $log) {
            $m = [regex]::Match($line, '^\s*(?<file>.+?)(\((?<pos>[\d,]+)\))?\s*:\s*warning\s+(?<code>[A-Za-z0-9]+)\s*:\s*(?<text>.*?)\s*\[(?<proj>[^\]]+)\]\s*$')
            if (-not $m.Success) { continue }
            $file = $m.Groups['file'].Value -replace '\\', '/'
            if ($file.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) { $file = $file.Substring($prefix.Length) }
            # The count unit is the source file, as in part c of done-gate.ps1 (fault F1-3: a count for each project
            # hid a new warning when another warning of the same project went away).
            $proj = $file
            $key = "$file|$($m.Groups['code'].Value)|$($m.Groups['text'].Value)"
            if (-not $seen.Add("$($m.Groups['pos'].Value)|$key")) { continue }
            $counts[$proj] = 1 + ($counts[$proj] ?? 0)
            if (-not $keys[$proj]) { $keys[$proj] = [System.Collections.Generic.List[string]]::new() }
            $keys[$proj].Add($key)
        }
    }
    return @{ Counts = $counts; Items = $keys }
}

# Returns one row for each project with more warnings than the base. A project with no base value counts as 0.
# Sample: up to 3 warning keys of the project that the base does not have.
function Compare-ProjectWarnings($Now, $Base) {
    foreach ($proj in $Now.Counts.Keys | Sort-Object) {
        $before = $Base.Counts[$proj] ?? 0
        if ($Now.Counts[$proj] -le $before) { continue }
        $baseKeys = @($Base.Items[$proj] ?? @())
        [pscustomobject]@{
            Project = $proj; Base = $before; Now = $Now.Counts[$proj]
            Sample = @($Now.Items[$proj] | Where-Object { $_ -notin $baseKeys } | Select-Object -First 3)
        }
    }
}

# Merges $Add into $Into. For a project in both, the larger count wins (two builds of one project give the same set).
function Merge-ProjectWarnings($Into, $Add) {
    foreach ($proj in $Add.Counts.Keys) {
        if (($Into.Counts[$proj] ?? -1) -lt $Add.Counts[$proj]) {
            $Into.Counts[$proj] = $Add.Counts[$proj]
            $Into.Items[$proj] = @($Add.Items[$proj])
        }
    }
}

if ($SelfTest) {
    $dir = Join-Path ([System.IO.Path]::GetTempPath()) "warnings-selftest-$PID"
    New-Item -ItemType Directory -Force $dir | Out-Null
    $baseLog = Join-Path $dir 'base.log'; $prLog = Join-Path $dir 'pr.log'
    @(
        'C:\b\src\engine\A.cs(10,5): warning CS8618: Field x is null. [C:\b\src\engine\Engine.csproj::TargetFramework=net8.0]'
        'C:\b\src\engine\A.cs(10,5): warning CS8618: Field x is null. [C:\b\src\engine\Engine.csproj::TargetFramework=net10.0]'
        'C:\b\tests\T\T1.cs(3,1): warning xUnit1004: Skipped test. [C:\b\tests\T\T.csproj]'
    ) | Set-Content $baseLog
    @(
        'C:\p\src\engine\A.cs(12,5): warning CS8618: Field x is null. [C:\p\src\engine\Engine.csproj::TargetFramework=net8.0]'
        'C:\p\src\engine\JsonLines.cs(4,9): warning CA1822: Make static. [C:\p\src\engine\Engine.csproj]'
        'C:\p\src\engine\JsonLines.cs(9,9): warning CA1822: Make static. [C:\p\src\engine\Engine.csproj]'
        'C:\p\tests\T\T1.cs(3,1): warning xUnit1004: Skipped test. [C:\p\tests\T\T.csproj]'
        'C:\p\src\New\N.cs(1,1): warning CS0168: Unused. [C:\p\src\New\New.csproj]'
        'Build succeeded.'
    ) | Set-Content $prLog
    $base = Get-ProjectWarnings -Logs $baseLog -Root 'C:\b'
    $now = Get-ProjectWarnings -Logs $prLog, (Join-Path $dir 'missing.log') -Root 'C:\p'
    $diff = @(Compare-ProjectWarnings -Now $now -Base $base)
    $diff | Format-Table Project, Base, Now, Sample -AutoSize | Out-String -Width 200 | Write-Host
    $a = 'src/engine/A.cs'; $j = 'src/engine/JsonLines.cs'
    $ok = $base.Counts[$a] -eq 1 -and $now.Counts[$a] -eq 1 -and $now.Counts[$j] -eq 2 -and $diff.Count -eq 2 -and
        ($diff | Where-Object Project -eq $j).Sample.Count -eq 2 -and ($diff | Where-Object Project -eq 'src/New/N.cs').Base -eq 0 -and
        -not ($diff | Where-Object Project -eq 'tests/T/T1.cs') -and -not ($diff | Where-Object Project -eq $a)
    $merged = @{ Counts = @{ $j = 1 }; Items = @{ $j = @('k') } }
    Merge-ProjectWarnings $merged $now
    $ok = $ok -and $merged.Counts[$j] -eq 2 -and $merged.Counts['tests/T/T1.cs'] -eq 1
    Remove-Item -Recurse -Force $dir
    Write-Host ($ok ? 'warnings self-test: PASS' : 'warnings self-test: FAIL')
    exit ($ok ? 0 : 1)
}
