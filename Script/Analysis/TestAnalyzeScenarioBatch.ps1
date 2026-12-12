param([switch]$ExpectLegacyBehavior)

$ErrorActionPreference = 'Stop'
$script:passed = 0
$script:failed = 0
$script:testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('TestAnalyzeScenarioBatch_' + [guid]::NewGuid().ToString('N'))
$script:sourceScript = Join-Path (Split-Path -Parent $PSScriptRoot) 'AnalyzeScenarioBatch.ps1'
$script:utf8 = [System.Text.UTF8Encoding]::new($false)
$script:targetName = 'ScenarioRunner_20261121_010100_Target.log'
$script:runId = '12345'

function Assert-Equal {
    param([object]$Expected, [object]$Actual, [string]$Description)
    if ($Expected -cne $Actual) {
        throw "${Description}: expected=[$Expected], actual=[$Actual]"
    }
}

function Assert-Contains {
    param([string]$Fragment, [string]$Text)
    if (-not $Text.Contains($Fragment)) {
        throw "Expected fragment: $Fragment"
    }
}

function Assert-NotContains {
    param([string]$Fragment, [string]$Text)
    if ($Text.Contains($Fragment)) {
        throw "Unexpected fragment: $Fragment"
    }
}

function Write-TestFile {
    param([string]$Path, [string[]]$Lines)
    [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($Path)) | Out-Null
    [System.IO.File]::WriteAllText($Path, (($Lines -join "`r`n") + "`r`n"), $script:utf8)
}

function New-ParentTiming {
    param([string]$Result = 'PASS', [string]$Attempts = '1', [int]$TotalMs = 10)
    $route = if ($Result -eq 'PASS') { 'NativeOwner' } else { 'None' }
    $nativeMs = if ($Attempts -eq '0') { 0 } else { $TotalMs }
    $otherMs = $TotalMs - $nativeMs
    $candidateAttempts = if ($Attempts -eq '0') { 0 } else { 1 }
    return "[Timing] FileDialogWaiter.WaitForFileDialog Result=$Result Route=$route Attempts=$Attempts NativeCandidateAttempts=$candidateAttempts TotalMs=$TotalMs NativeOwnerMs=$nativeMs OwnerDescendantMs=0 DesktopMs=0 SleepMs=0 OtherMs=$otherMs"
}

function New-NativeTiming {
    param([string]$Found = 'True', [int]$TotalMs = 10)
    return "[Timing] FileDialogWaiter.NativeOwner Attempt=1 Found=$Found Handles=1 Candidates=1 TotalMs=$TotalMs GetOwnerHandleMs=0 EnumWindowsMs=0 FromHandleMs=0 CandidateSelectionMs=$TotalMs"
}

function Write-ScenarioLog {
    param(
        [string]$RunDirectory, [string]$Name, [string]$Minute,
        [string[]]$Timing, [string]$Result = 'PASS',
        [string]$Command = 'SAVE MITAMA',
        [switch]$WrongLine, [switch]$OutsideCommand
    )
    $prefix = "01:${Minute}:"
    $lines = @(
        "[${prefix}00.000] Scenario: $Name.scenario",
        "[${prefix}00.100] [2] OPEN GUI    START"
    )
    if ($WrongLine) {
        $lines += "[${prefix}00.150] $(New-NativeTiming)"
    }
    $lines += "[${prefix}00.200] [2] OPEN GUI    PASS"
    if ($OutsideCommand) {
        foreach ($item in $Timing) { $lines += "[${prefix}00.250] $item" }
    }
    $lines += "[${prefix}00.300] [3] $Command    START"
    if (-not $OutsideCommand) {
        foreach ($item in $Timing) { $lines += "[${prefix}06.400] $item" }
    }
    $lines += "[${prefix}06.500] [3] $Command    $Result"
    if ($Result -eq 'PASS') {
        $lines += @("[${prefix}06.600] [4] CLOSE GUI    START", "[${prefix}06.700] [4] CLOSE GUI    PASS")
    }
    $lines += "[${prefix}06.800] Scenario Result: $Result"
    Write-TestFile (Join-Path $RunDirectory "ScenarioRunner_20261121_01${Minute}00_$Name.log") $lines
}

function Write-PerformanceLog {
    param([string]$RunDirectory)
    $id = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
    Write-TestFile (Join-Path $RunDirectory 'ShikigamiApp_Performance_20261121.log') @(
        "2026-11-21 01:00:00.100 Session=$id Event=Begin",
        "2026-11-21 01:00:00.300 Session=$id Target=Calculation Count=1 TotalMs=5.000 AverageMs=5.000 MaxMs=5.000",
        "2026-11-21 01:00:06.600 Session=$id Event=End"
    )
}

function Invoke-AnalysisFixture {
    param(
        [string[]]$Timing, [string]$Result = 'PASS', [string]$Command = 'SAVE MITAMA',
        [switch]$LegacyRun, [switch]$WrongLine, [switch]$OtherRunChild,
        [switch]$OutsideCommand
    )
    $root = Join-Path $script:testRoot ([guid]::NewGuid().ToString('N'))
    $output = Join-Path $root 'Analysis'
    $anchorRun = Join-Path $output 'Artifacts/12345'
    $targetRun = $anchorRun
    $targetId = '12345'
    $runIds = @('12345')
    $expectedCount = 2
    if ($LegacyRun) {
        $targetRun = Join-Path $output 'Artifacts/12346'
        $targetId = '12346'
        $runIds += '12346'
        $expectedCount = 1
    }
    # A valid child in the same Run activates the existing instrumented-run check.
    Write-ScenarioLog -RunDirectory $anchorRun -Name 'Anchor' -Minute '00' -Timing @(
        (New-NativeTiming), (New-ParentTiming),
        '[Timing] SaveDataOperator.GetLoadDialog Result=PASS TotalMs=10 GetMainWindowMs=0 WaitForProcessWindowMs=10'
    )
    Write-PerformanceLog $anchorRun
    Write-ScenarioLog -RunDirectory $targetRun -Name 'Target' -Minute '01' -Timing $Timing `
        -Result $Result -Command $Command -WrongLine:$WrongLine -OutsideCommand:$OutsideCommand
    if ($LegacyRun) { Write-PerformanceLog $targetRun }
    if ($OtherRunChild) {
        $otherRun = Join-Path $output 'Artifacts/12346'
        $runIds += '12346'
        Write-ScenarioLog -RunDirectory $otherRun -Name 'Anchor' -Minute '00' -Timing @((New-NativeTiming), (New-ParentTiming))
        Write-ScenarioLog -RunDirectory $otherRun -Name 'Target' -Minute '01' -Timing @((New-NativeTiming), (New-ParentTiming))
        Write-PerformanceLog $otherRun
    }
    $runIdFile = Join-Path $root 'RunIds.txt'
    Write-TestFile $runIdFile $runIds
    & $script:sourceScript -RunIdFile $runIdFile -OutputDirectory $output -ExpectedScenarioCount $expectedCount -SkipDownload | Out-Host
    $report = Get-Content -LiteralPath (Join-Path $output 'PerformanceReport.md') -Raw -Encoding UTF8
    $parents = @(Import-Csv -LiteralPath (Join-Path $output 'FileDialogTimingOperations.csv'))
    $stages = @(Import-Csv -LiteralPath (Join-Path $output 'FileDialogTimingStages.csv'))
    $children = @(Import-Csv -LiteralPath (Join-Path $output 'DetailedTimingOperations.csv'))
    $routes = @(Import-Csv -LiteralPath (Join-Path $output 'FileDialogTimingRoutes.csv'))
    return [pscustomobject]@{
        Report = $report
        MissingMessage = "Missing FileDialogWaiter.NativeOwner detailed timing in $targetId / $($script:targetName), line 3"
        Parents = @($parents | Where-Object { $_.RunId -eq $targetId -and $_.FileName -eq $script:targetName })
        Stages = @($stages | Where-Object { $_.RunId -eq $targetId -and $_.FileName -eq $script:targetName })
        Children = @($children | Where-Object { $_.RunId -eq $targetId -and $_.FileName -eq $script:targetName -and $_.Method -eq 'FileDialogWaiter.NativeOwner' })
        Routes = $routes
    }
}

function Assert-MissingNative {
    param([object]$Fixture, [bool]$Expected)
    if ($Expected) {
        Assert-Contains $Fixture.MissingMessage $Fixture.Report
        Assert-Contains 'FAIL: structural issues were detected.' $Fixture.Report
    }
    else {
        Assert-NotContains $Fixture.MissingMessage $Fixture.Report
    }
}

function Assert-Parent {
    param([object]$Fixture, [string]$Result, [int]$Attempts, [int]$TotalMs)
    Assert-Equal 1 $Fixture.Parents.Count 'Target parent count'
    Assert-Equal $Result $Fixture.Parents[0].Result 'Result'
    Assert-Equal $Attempts ([int]$Fixture.Parents[0].Attempts) 'Attempts'
    Assert-Equal $TotalMs ([double]$Fixture.Parents[0].TotalMs) 'TotalMs'
    Assert-Equal 5 $Fixture.Stages.Count 'Stage count'
    Assert-Equal $TotalMs (($Fixture.Stages | Measure-Object DurationMs -Sum).Sum) 'Stage sum'
}

function Invoke-Test {
    param([string]$Name, [scriptblock]$Body)
    try {
        & $Body
        $script:passed++
        Write-Host "PASS: $Name" -ForegroundColor Green
    }
    catch {
        $script:failed++
        Write-Host "FAIL: ${Name}: $($_.Exception.Message)" -ForegroundColor Red
    }
}

try {
    Invoke-Test 'TL-C01: zero-attempt failure retains parent and stages' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming -Result FAIL -Attempts 0 -TotalMs 5)) -Result FAIL
        Assert-MissingNative $actual ([bool]$ExpectLegacyBehavior)
        Assert-Parent $actual FAIL 0 5
        Assert-Equal 0 ([int]$actual.Parents[0].NativeCandidateAttempts) 'NativeCandidateAttempts'
        Assert-Equal 'None' $actual.Parents[0].Route 'Route'
        foreach ($stage in $actual.Stages) {
            $expected = if ($stage.Stage -eq 'Other') { 5 } else { 0 }
            Assert-Equal $expected ([double]$stage.DurationMs) "Stage $($stage.Stage)"
        }
        Assert-Equal 0 $actual.Children.Count 'Child count'
        $route = @($actual.Routes | Where-Object { $_.Route -eq 'None' -and $_.CommandType -eq 'SAVE MITAMA' })
        Assert-Equal 1 $route.Count 'Route rows'
        Assert-Equal 1 ([int]$route[0].Count) 'Route operation count'
        Assert-Equal 5 ([double]$route[0].TotalMs) 'Route total'
        Assert-Contains 'Run 12345: one or more scenarios did not PASS' $actual.Report
    }
    Invoke-Test 'TL-C02: successful parent with child' {
        $actual = Invoke-AnalysisFixture -Timing @((New-NativeTiming), (New-ParentTiming))
        Assert-MissingNative $actual $false
        Assert-Parent $actual PASS 1 10
        Assert-Equal 1 $actual.Children.Count 'Child count'
        Assert-Contains 'PASS: required performance/log structural checks completed without errors.' $actual.Report
    }
    Invoke-Test 'TL-C03: successful parent without child' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming))
        Assert-MissingNative $actual $true
        Assert-Parent $actual PASS 1 10
    }
    Invoke-Test 'TL-C04: failed parent with attempts without child' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming -Result FAIL)) -Result FAIL
        Assert-MissingNative $actual $true
        Assert-Parent $actual FAIL 1 10
    }
    Invoke-Test 'TL-C05: successful zero-attempt parent is not exempt' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming -Attempts 0))
        Assert-MissingNative $actual $true
        Assert-Parent $actual PASS 0 10
    }
    Invoke-Test 'TL-C06: legacy Run without detailed child remains supported' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming)) -LegacyRun
        Assert-MissingNative $actual $false
        Assert-Parent $actual PASS 1 10
        Assert-Contains 'PASS: required performance/log structural checks completed without errors.' $actual.Report
    }
    Invoke-Test 'TL-C07: wrong file and wrong line do not satisfy child lookup' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming)) -WrongLine
        Assert-MissingNative $actual $true
        Assert-Equal 1 $actual.Children.Count 'Wrong-line child count'
        Assert-Equal 2 ([int]$actual.Children[0].LineNumber) 'Wrong line'
    }
    Invoke-Test 'TL-C07: child in another Run does not satisfy lookup' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming)) -OtherRunChild
        Assert-MissingNative $actual $true
        Assert-Equal 0 $actual.Children.Count 'Target Run child count'
    }
    Invoke-Test 'TL-C08: existing load parent and detail checks still detect omissions' {
        $actual = Invoke-AnalysisFixture -Command 'LOAD MITAMA "Test.mitama.json"' -Timing @(
            '[Timing] SaveDataOperator.load LoadType=Mitama Result=PASS Stage=Completed TotalMs=20 GetMainLoadElementMs=10 GetLoadDialogMs=10 PendingMs=0'
        )
        Assert-Contains "Missing FileDialogWaiter timing for 12345 / $($script:targetName), line 3" $actual.Report
        Assert-Contains "Missing GetLoadDialog detailed timing in 12345 / $($script:targetName), line 3" $actual.Report
        Assert-Contains 'FAIL: structural issues were detected.' $actual.Report
    }
    Invoke-Test 'TL-C09: negative and non-numeric values are still rejected' {
        foreach ($value in @('-1', 'not-a-number')) {
            $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming -Attempts $value))
            Assert-Contains "Invalid FileDialog timing in 12345 / $($script:targetName):" $actual.Report
            Assert-Equal 0 $actual.Parents.Count 'Invalid parent omitted'
            Assert-Contains 'FAIL: structural issues were detected.' $actual.Report
        }
    }
    Invoke-Test 'TL-C09: missing required field is still rejected' {
        $timing = (New-ParentTiming) -replace ' Attempts=1', ''
        $actual = Invoke-AnalysisFixture -Timing @($timing)
        Assert-Contains "Invalid FileDialog timing fields in 12345 / $($script:targetName):" $actual.Report
        Assert-Equal 0 $actual.Parents.Count 'Invalid parent omitted'
        Assert-Contains 'FAIL: structural issues were detected.' $actual.Report
    }
    Invoke-Test 'TL-C09: timing outside active command is still rejected' {
        $actual = Invoke-AnalysisFixture -Timing @((New-ParentTiming)) -OutsideCommand
        Assert-Contains "FileDialog timing without an active command in 12345 / $($script:targetName):" $actual.Report
        Assert-Equal 0 $actual.Parents.Count 'Unassociated parent omitted'
        Assert-Contains 'FAIL: structural issues were detected.' $actual.Report
    }
    Invoke-Test 'TL-C09: stage mismatch remains a warning, not a structural error' {
        $timing = (New-ParentTiming) -replace 'NativeOwnerMs=10', 'NativeOwnerMs=1'
        $actual = Invoke-AnalysisFixture -Timing @((New-NativeTiming), $timing)
        Assert-Contains "FileDialog stage total differs from TotalMs in 12345 / $($script:targetName), line 3" $actual.Report
        Assert-Contains 'PASS: required performance/log structural checks completed without errors.' $actual.Report
    }
    Invoke-Test 'TL-C10: late success is retained' {
        $actual = Invoke-AnalysisFixture -Timing @((New-NativeTiming -TotalMs 6000), (New-ParentTiming -TotalMs 6000))
        Assert-MissingNative $actual $false
        Assert-Parent $actual PASS 1 6000
        Assert-Contains 'PASS: required performance/log structural checks completed without errors.' $actual.Report
    }
    Invoke-Test 'TL-C10: failed parent with attempts and child is retained' {
        $actual = Invoke-AnalysisFixture -Timing @((New-NativeTiming -Found False), (New-ParentTiming -Result FAIL)) -Result FAIL
        Assert-MissingNative $actual $false
        Assert-Parent $actual FAIL 1 10
        Assert-Equal 1 $actual.Children.Count 'Child count'
        Assert-Contains 'Run 12345: one or more scenarios did not PASS' $actual.Report
    }
}
finally {
    if ($script:failed -eq 0 -and (Test-Path -LiteralPath $script:testRoot)) {
        Remove-Item -LiteralPath $script:testRoot -Recurse -Force
    }
    elseif ($script:failed -gt 0) {
        Write-Host "Failed test evidence: $script:testRoot"
    }
}
Write-Host "Passed: $script:passed, Failed: $script:failed"
if ($script:failed -gt 0) { exit 1 }
