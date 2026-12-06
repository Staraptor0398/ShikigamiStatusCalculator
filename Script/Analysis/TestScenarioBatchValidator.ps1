$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ScenarioBatchValidator.ps1')

$script:passed = 0
$script:failed = 0
$script:failures = [System.Collections.Generic.List[string]]::new()
$script:testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('TestScenarioBatchValidator_' + [guid]::NewGuid().ToString('N'))
$script:runId = '12345'
$script:commitA = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
$script:commitB = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
$script:utf8 = [System.Text.UTF8Encoding]::new($false)

function Assert-Equal {
    param([object]$Expected, [object]$Actual, [string]$Description)

    if ($Expected -is [string] -and $Actual -is [string]) {
        if (-not [string]::Equals($Expected, $Actual, [System.StringComparison]::Ordinal)) {
            throw "${Description}: expected=[$Expected], actual=[$Actual]"
        }
    }
    elseif ($Expected -is [array] -or $Actual -is [array]) {
        $expectedItems = @($Expected)
        $actualItems = @($Actual)
        if ($expectedItems.Count -ne $actualItems.Count) {
            throw "${Description}: expected count=[$($expectedItems.Count)], actual count=[$($actualItems.Count)]"
        }
        for ($index = 0; $index -lt $expectedItems.Count; $index++) {
            Assert-Equal $expectedItems[$index] $actualItems[$index] "${Description}[$index]"
        }
    }
    elseif ($Expected -cne $Actual) {
        throw "${Description}: expected=[$Expected], actual=[$Actual]"
    }
}

function Assert-Count {
    param([int]$Expected, [object]$Items, [string]$Description)

    Assert-Equal $Expected @($Items).Count $Description
}

function Assert-Contains {
    param([string]$Fragment, [object]$Items, [string]$Description)

    $matched = @($Items | Where-Object {
        $text = [string]$_
        $text.Contains($Fragment)
    })
    if ($matched.Count -eq 0) {
        throw "${Description}: expected fragment [$Fragment]"
    }
}

function Assert-NotContains {
    param([string]$Fragment, [object]$Items, [string]$Description)

    $matched = @($Items | Where-Object {
        $text = [string]$_
        $text.Contains($Fragment)
    })
    if ($matched.Count -gt 0) {
        throw "${Description}: unexpected fragment [$Fragment]"
    }
}

function Assert-Throws {
    param([scriptblock]$Body, [string]$Description)

    try {
        & $Body
    }
    catch {
        return
    }
    throw "${Description}: expected an exception"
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
        $message = "FAIL: ${Name}: $($_.Exception.Message)"
        $script:failures.Add($message)
        Write-Host $message -ForegroundColor Red
    }
}

function Write-TestText {
    param([string]$Path, [string]$Text)

    $parent = [System.IO.Path]::GetDirectoryName($Path)
    [System.IO.Directory]::CreateDirectory($parent) | Out-Null
    [System.IO.File]::WriteAllText($Path, $Text, $script:utf8)
}

function Write-TestJson {
    param([string]$Path, [object]$Value)

    Write-TestText $Path (ConvertTo-Json -InputObject $Value -Depth 20)
}

function New-TestMetadata {
    param(
        [bool]$PlanExpected = $true,
        [bool]$PlanProtocolSupported = $true,
        [string]$RunId = $script:runId
    )

    return [ordered]@{
        SchemaVersion = 1
        RunId = $RunId
        RunAttempt = 1
        WorkflowCommit = $script:commitA
        CheckoutCommit = $script:commitA
        RequestedRef = 'refs/heads/master'
        PlanProtocolSupported = $PlanProtocolSupported
        PlanExpected = $PlanExpected
    }
}

function New-TestPlan {
    param([object[]]$Scenarios = @([pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' }))

    return [ordered]@{
        SchemaVersion = 1
        ExpectedScenarioCount = @($Scenarios).Count
        Scenarios = @($Scenarios)
    }
}

function New-TestArtifact {
    param(
        [object]$Metadata = (New-TestMetadata),
        [object]$Plan = (New-TestPlan),
        [switch]$WithoutMetadata,
        [switch]$WithoutPlan
    )

    $directory = Join-Path $script:testRoot ([guid]::NewGuid().ToString('N'))
    [System.IO.Directory]::CreateDirectory($directory) | Out-Null
    $metadataPath = Join-Path $directory 'ScenarioBatchMetadata.json'
    $planPath = Join-Path $directory 'ScenarioBatchPlan.json'
    if (-not $WithoutMetadata -and $null -ne $Metadata) {
        Write-TestJson $metadataPath $Metadata
    }
    if (-not $WithoutPlan -and $null -ne $Plan) {
        Write-TestJson $planPath $Plan
    }
    return [pscustomobject]@{
        Directory = $directory
        MetadataPath = $metadataPath
        PlanPath = $planPath
    }
}

function New-TestIdentityLines {
    param(
        [string]$RelativePath = 'Scenario/One.scenario',
        [int]$Sequence = 1,
        [AllowNull()][object]$Result = 'PASS',
        [string[]]$AdditionalLines = @(),
        [string]$Clock = '01:00:00.000'
    )

    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add("[$Clock] Scenario Relative Path: $RelativePath")
    $lines.Add("[$Clock] Scenario Sequence: $Sequence")
    foreach ($line in $AdditionalLines) {
        $lines.Add($line)
    }
    if ($null -ne $Result) {
        $lines.Add("[$Clock] Scenario Result: $Result")
    }
    return $lines.ToArray()
}

function New-TestLogEntry {
    param(
        [string]$RelativePath = 'Scenario/One.scenario',
        [int]$Sequence = 1,
        [string]$Result = 'PASS',
        [string]$FileName = 'ScenarioRunner_20261206_010000_One.scenario.log',
        [string[]]$Lines,
        [bool]$FileNameValid = $true
    )

    if ($null -eq $Lines) {
        $Lines = New-TestIdentityLines -RelativePath $RelativePath -Sequence $Sequence -Result $Result
    }
    $record = Get-ScenarioBatchLogRecord -FileName $FileName -Lines $Lines
    return [pscustomobject]@{
        FileNameValid = $FileNameValid
        Record = $record
    }
}

function Invoke-ReadArtifact {
    param(
        [Parameter(Mandatory)][object]$Fixture,
        [object[]]$LogEntries = @()
    )

    return Read-ScenarioBatchArtifact -ArtifactDirectory $Fixture.Directory -RunId $script:runId -LogEntries @($LogEntries)
}

function Assert-InvalidArtifact {
    param([object]$Artifact, [string]$Issue)

    Assert-Equal 'INVALID_NEW_ARTIFACT' $Artifact.Status 'artifact status'
    Assert-Count 1 $Artifact.Issues.Count 'artifact issue collection'
    if (-not [string]::IsNullOrEmpty($Issue)) {
        Assert-Contains $Issue $Artifact.Issues 'artifact issue'
    }
}

function New-AnalysisFixture {
    $root = Join-Path $script:testRoot ([guid]::NewGuid().ToString('N'))
    $scriptDirectory = Join-Path $root 'Script'
    $analysisDirectory = Join-Path $scriptDirectory 'Analysis'
    [System.IO.Directory]::CreateDirectory($analysisDirectory) | Out-Null
    foreach ($name in @(
        'AnalyzeScenarioBatch.ps1',
        'Analysis/SessionMatcher.ps1',
        'Analysis/ScenarioSessionParser.ps1',
        'Analysis/PerformanceSessionParser.ps1',
        'Analysis/ScenarioCommandParser.ps1',
        'Analysis/ScenarioBatchValidator.ps1'
    )) {
        $source = Join-Path (Split-Path -Parent $PSScriptRoot) $name
        $destination = Join-Path $scriptDirectory $name
        [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($destination)) | Out-Null
        Copy-Item -LiteralPath $source -Destination $destination
        Unblock-File -LiteralPath $destination
    }
    return [pscustomobject]@{
        Root = $root
        Script = Join-Path $scriptDirectory 'AnalyzeScenarioBatch.ps1'
        RunIdFile = Join-Path $root 'RunIds.txt'
        OutputDirectory = Join-Path $root 'AnalysisOutput'
        ArtifactRoot = Join-Path (Join-Path $root 'AnalysisOutput') 'Artifacts'
    }
}

function Add-AnalysisRun {
    param(
        [Parameter(Mandatory)][object]$Fixture,
        [Parameter(Mandatory)][string]$RunId,
        [object[]]$Scenarios = @([pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' }),
        [switch]$OldCli,
        [switch]$WithoutScenarioLogs,
        [switch]$WithoutPerformanceLog,
        [switch]$InvalidPlan
    )

    $runDirectory = Join-Path $Fixture.ArtifactRoot $RunId
    [System.IO.Directory]::CreateDirectory($runDirectory) | Out-Null
    if ($OldCli) {
        $metadata = New-TestMetadata -PlanExpected $false -PlanProtocolSupported $false -RunId $RunId
        Write-TestJson (Join-Path $runDirectory 'ScenarioBatchMetadata.json') $metadata
    }
    else {
        $metadata = New-TestMetadata -RunId $RunId
        $plan = New-TestPlan -Scenarios $Scenarios
        if ($InvalidPlan) {
            $plan.ExpectedScenarioCount++
        }
        Write-TestJson (Join-Path $runDirectory 'ScenarioBatchMetadata.json') $metadata
        Write-TestJson (Join-Path $runDirectory 'ScenarioBatchPlan.json') $plan
    }

    if (-not $WithoutScenarioLogs) {
        $index = 0
        foreach ($scenario in $Scenarios) {
            $index++
            $fileBase = [System.IO.Path]::GetFileNameWithoutExtension($scenario.RelativePath)
            $fileName = "ScenarioRunner_20261206_01000$($index)_$fileBase.scenario.log"
            $lines = if ($OldCli) {
                @(
                    '[01:00:00.000] Scenario: ' + $fileBase + '.scenario',
                    '[01:00:00.500] Scenario Result: PASS'
                )
            }
            else {
                New-TestIdentityLines -RelativePath $scenario.RelativePath -Sequence $scenario.Sequence -Result 'PASS' -AdditionalLines @(
                    '[01:00:00.100] Scenario: ' + $fileBase + '.scenario',
                    '[01:00:00.200] [1] OPEN GUI    START',
                    '[01:00:00.300] [1] OPEN GUI    PASS',
                    '[01:00:00.400] [2] CLOSE GUI    PASS'
                )
            }
            Write-TestText (Join-Path $runDirectory $fileName) (($lines -join "`r`n") + "`r`n")
        }
    }

    if (-not $WithoutPerformanceLog) {
        $performanceLines = @(
            '2026-12-06 01:00:00.100 Session=cccccccccccccccccccccccccccccccc Event=Begin',
            '2026-12-06 01:00:00.200 Session=cccccccccccccccccccccccccccccccc Target=Calculation Count=1 TotalMs=5.000 AverageMs=5.000 MaxMs=5.000',
            '2026-12-06 01:00:00.500 Session=cccccccccccccccccccccccccccccccc Event=End'
        )
        Write-TestText (Join-Path $runDirectory 'ShikigamiApp_Performance_20261206.log') (($performanceLines -join "`r`n") + "`r`n")
    }
    return $runDirectory
}

function Set-AnalysisRunIds {
    param([object]$Fixture, [string[]]$RunIds)

    Write-TestText $Fixture.RunIdFile (($RunIds -join "`r`n") + "`r`n")
}

function Invoke-Analysis {
    param([Parameter(Mandatory)][object]$Fixture)

    & $Fixture.Script -RunIdFile $Fixture.RunIdFile -OutputDirectory $Fixture.OutputDirectory -SkipDownload
}

function Get-ReportRow {
    param([object]$Fixture, [string]$RunId)

    $reportPath = Join-Path $Fixture.OutputDirectory 'PerformanceReport.md'
    $row = @([System.IO.File]::ReadAllLines($reportPath) | Where-Object {
        $_ -match "^\| $RunId \|.*\| (PASS|FAIL|UNVERIFIABLE|UNVERIFIABLE_OLD_CLI|COUNT_ONLY|INVALID_NEW_ARTIFACT) \|"
    })
    Assert-Count 1 $row "report row for $RunId"
    return $row[0]
}

function Get-ReportFields {
    param([object]$Fixture, [string]$RunId)

    $row = Get-ReportRow $Fixture $RunId
    return @($row.Split('|') | ForEach-Object { $_.Trim() })
}

function Get-TestArchive {
    param([object]$Fixture)

    $archives = @(Get-ChildItem -LiteralPath $Fixture.OutputDirectory -File -Filter 'ScenarioBatchAnalysis_*.zip')
    Assert-Count 1 $archives 'analysis archive count'
    return $archives[0]
}

[System.IO.Directory]::CreateDirectory($script:testRoot) | Out-Null
try {
    Invoke-Test 'Valid metadata and one-entry plan are accepted' {
        $fixture = New-TestArtifact
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Equal $script:runId $result.Metadata.RunId 'RunId'
        Assert-Equal $script:commitA $result.Metadata.CheckoutCommit 'CheckoutCommit'
        Assert-Equal 1 $result.ExpectedScenarioCount 'expected count'
        Assert-Count 1 $result.PlanEntries 'plan entries'
        Assert-Equal 1 $result.PlanEntries[0].Sequence 'sequence'
        Assert-Equal 'Scenario/One.scenario' $result.PlanEntries[0].RelativePath 'relative path'
        Assert-Count 0 $result.Issues 'issues'
    }

    Invoke-Test 'Multiple planned Scenarios retain order and paths' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' }
        )
        $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Equal 2 $result.ExpectedScenarioCount 'expected count'
        Assert-Equal @(1, 2) @($result.PlanEntries | ForEach-Object { $_.Sequence }) 'sequences'
        Assert-Equal @('Scenario/One.scenario', 'Scenario/Two.scenario') @($result.PlanEntries | ForEach-Object { $_.RelativePath }) 'paths'
    }

    Invoke-Test 'WorkflowCommit and CheckoutCommit may differ' {
        $metadata = New-TestMetadata
        $metadata.CheckoutCommit = $script:commitB
        $fixture = New-TestArtifact -Metadata $metadata
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Equal $script:commitB $result.Metadata.CheckoutCommit 'CheckoutCommit'
    }

    Invoke-Test 'Same Scenario filename in different directories is distinct' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'First/Test.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Second/Test.scenario' }
        )
        $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Count 2 $result.PlanEntries 'plan entries'
    }

    Invoke-Test 'Relative paths differing only by case are distinct' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/Test.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'scenario/Test.scenario' }
        )
        $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Count 2 $result.PlanEntries 'plan entries'
    }

    Invoke-Test 'Malformed metadata JSON is rejected' {
        $fixture = New-TestArtifact
        Write-TestText $fixture.MetadataPath '{"SchemaVersion":'
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'invalid JSON'
    }

    Invoke-Test 'Malformed plan JSON is rejected' {
        $fixture = New-TestArtifact
        Write-TestText $fixture.PlanPath '{"Scenarios":'
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'invalid JSON'
    }

    Invoke-Test 'Required metadata properties cannot be omitted' {
        foreach ($name in @('SchemaVersion', 'RunId', 'RunAttempt', 'WorkflowCommit', 'CheckoutCommit', 'RequestedRef', 'PlanProtocolSupported', 'PlanExpected')) {
            $metadata = New-TestMetadata
            $metadata.Remove($name)
            $fixture = New-TestArtifact -Metadata $metadata
            $result = Invoke-ReadArtifact $fixture
            Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status "$name status"
            Assert-Contains "missing required property: $name" $result.Issues "$name missing"
        }
    }

    Invoke-Test 'Required metadata properties cannot be null' {
        foreach ($name in @('SchemaVersion', 'RunId', 'RunAttempt', 'WorkflowCommit', 'CheckoutCommit', 'RequestedRef', 'PlanProtocolSupported', 'PlanExpected')) {
            $metadata = New-TestMetadata
            $metadata[$name] = $null
            $fixture = New-TestArtifact -Metadata $metadata
            $result = Invoke-ReadArtifact $fixture
            Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status "$name status"
            Assert-Count 1 $result.Issues "$name issues"
        }
    }

    Invoke-Test 'Metadata property names are case-sensitive' {
        $metadata = New-TestMetadata
        $metadata.Remove('RunId')
        $metadata.runId = $script:runId
        $fixture = New-TestArtifact -Metadata $metadata
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status 'status'
        Assert-Contains 'missing required property: RunId' $result.Issues 'RunId issue'
    }

    Invoke-Test 'Unknown metadata SchemaVersion is rejected' {
        $metadata = New-TestMetadata
        $metadata.SchemaVersion = 2
        $fixture = New-TestArtifact -Metadata $metadata
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'SchemaVersion'
    }

    Invoke-Test 'Metadata integer fields reject strings, decimals, and booleans' {
        $invalidValues = @(
            [pscustomobject]@{ Value = '1'; Label = 'string' },
            [pscustomobject]@{ Value = 1.5; Label = 'decimal' },
            [pscustomobject]@{ Value = $true; Label = 'boolean' }
        )
        foreach ($name in @('SchemaVersion', 'RunAttempt')) {
            foreach ($case in $invalidValues) {
                $metadata = New-TestMetadata
                $metadata[$name] = $case.Value
                $fixture = New-TestArtifact -Metadata $metadata
                $result = Invoke-ReadArtifact $fixture
                Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status "$name $($case.Label) status"
                Assert-Count 1 $result.Issues "$name $($case.Label) issues"
            }
        }
    }

    Invoke-Test 'RunId mismatch is rejected' {
        $fixture = New-TestArtifact
        Assert-InvalidArtifact (Read-ScenarioBatchArtifact -ArtifactDirectory $fixture.Directory -RunId '54321' -LogEntries @()) 'does not match'
    }

    Invoke-Test 'RunAttempt must be positive' {
        foreach ($value in @(0, -1)) {
            $metadata = New-TestMetadata
            $metadata.RunAttempt = $value
            $fixture = New-TestArtifact -Metadata $metadata
            Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'RunAttempt'
        }
    }

    Invoke-Test 'Commit hashes must be exactly forty hexadecimal characters' {
        foreach ($value in @('not-a-sha', ('a' * 39), ('g' * 40))) {
            $metadata = New-TestMetadata
            $metadata.WorkflowCommit = $value
            $fixture = New-TestArtifact -Metadata $metadata
            Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'WorkflowCommit'
        }
    }

    Invoke-Test 'RequestedRef cannot be empty or whitespace' {
        foreach ($value in @('', '   ')) {
            $metadata = New-TestMetadata
            $metadata.RequestedRef = $value
            $fixture = New-TestArtifact -Metadata $metadata
            Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'RequestedRef'
        }
    }

    Invoke-Test 'Plan flags reject strings and contradictory booleans' {
        $metadata = New-TestMetadata
        $metadata.PlanExpected = 'true'
        $fixture = New-TestArtifact -Metadata $metadata
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'JSON booleans'

        $metadata = New-TestMetadata -PlanExpected $true -PlanProtocolSupported $false
        $fixture = New-TestArtifact -Metadata $metadata
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'contradictory'
    }

    Invoke-Test 'Duplicate metadata artifacts are rejected' {
        $fixture = New-TestArtifact
        $duplicateDirectory = Join-Path $fixture.Directory 'Nested'
        [System.IO.Directory]::CreateDirectory($duplicateDirectory) | Out-Null
        Copy-Item -LiteralPath $fixture.MetadataPath -Destination (Join-Path $duplicateDirectory 'ScenarioBatchMetadata.json')
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'Multiple ScenarioBatchMetadata.json'
    }

    Invoke-Test 'Duplicate plan artifacts are rejected' {
        $fixture = New-TestArtifact
        $duplicateDirectory = Join-Path $fixture.Directory 'Nested'
        [System.IO.Directory]::CreateDirectory($duplicateDirectory) | Out-Null
        Copy-Item -LiteralPath $fixture.PlanPath -Destination (Join-Path $duplicateDirectory 'ScenarioBatchPlan.json')
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'Multiple ScenarioBatchPlan.json'
    }

    Invoke-Test 'Plan schema and count values reject unsupported versions and wrong types' {
        $wrongValues = @(
            [pscustomobject]@{ Value = 2; Label = 'unknown version' },
            [pscustomobject]@{ Value = '1'; Label = 'string number' },
            [pscustomobject]@{ Value = 1.5; Label = 'decimal' },
            [pscustomobject]@{ Value = $true; Label = 'boolean' }
        )
        foreach ($case in $wrongValues) {
            $plan = New-TestPlan
            $plan.SchemaVersion = $case.Value
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status "SchemaVersion $($case.Label)"
        }

        foreach ($case in @(
            [pscustomobject]@{ Value = '1'; Label = 'string number' },
            [pscustomobject]@{ Value = 1.5; Label = 'decimal' },
            [pscustomobject]@{ Value = $true; Label = 'boolean' },
            [pscustomobject]@{ Value = 0; Label = 'zero' }
        )) {
            $plan = New-TestPlan
            $plan.ExpectedScenarioCount = $case.Value
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status "ExpectedScenarioCount $($case.Label)"
        }
    }

    Invoke-Test 'Required plan properties cannot be omitted or null' {
        foreach ($name in @('SchemaVersion', 'ExpectedScenarioCount', 'Scenarios')) {
            $plan = New-TestPlan
            $plan.Remove($name)
            $fixture = New-TestArtifact -Plan $plan
            $result = Invoke-ReadArtifact $fixture
            Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status "$name missing status"
            Assert-Contains "missing required property: $name" $result.Issues "$name missing issue"

            $plan = New-TestPlan
            $plan[$name] = $null
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status "$name null status"
        }
    }

    Invoke-Test 'Scenarios must be a JSON array and the JSON root must be an object' {
        foreach ($value in @('not-an-array', [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' }, $null)) {
            $plan = New-TestPlan
            $plan.Scenarios = $value
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status 'non-array Scenarios'
        }

        $fixture = New-TestArtifact
        Write-TestText $fixture.MetadataPath '[1,2]'
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'must contain a JSON object'
        Write-TestText $fixture.MetadataPath 'null'
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'must contain a JSON object'
    }

    Invoke-Test 'Plan JSON root must be an object' {
        $fixture = New-TestArtifact
        Write-TestText $fixture.PlanPath '["not","an","object"]'
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'must contain a JSON object'
    }

    Invoke-Test 'Metadata and plan reject all non-object JSON roots' {
        $metadataJson = ConvertTo-Json -InputObject (New-TestMetadata) -Depth 20 -Compress
        $planJson = ConvertTo-Json -InputObject (New-TestPlan) -Depth 20 -Compress
        $metadataRoots = @('[1,2]', '["not","an","object"]', 'null', '[]', '[{}]', "[$metadataJson]")
        $planRoots = @('[1,2]', '["not","an","object"]', 'null', '[]', '[{}]', "[$planJson]")

        foreach ($json in $metadataRoots) {
            $fixture = New-TestArtifact
            Write-TestText $fixture.MetadataPath $json
            Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'must contain a JSON object'
        }
        foreach ($json in $planRoots) {
            $fixture = New-TestArtifact
            Write-TestText $fixture.PlanPath $json
            Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'must contain a JSON object'
        }

        $fixture = New-TestArtifact
        Write-TestText $fixture.MetadataPath ("  `r`n" + $metadataJson)
        Write-TestText $fixture.PlanPath (" `t" + $planJson)
        Assert-Equal 'PLAN_READY' (Invoke-ReadArtifact $fixture).Status 'whitespace before object roots'
    }

    Invoke-Test 'Expected count must equal the preserved one-item array length' {
        $plan = New-TestPlan -Scenarios @([pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' })
        $fixture = New-TestArtifact -Plan $plan
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'PLAN_READY' $result.Status 'status'
        Assert-Equal 1 $result.ExpectedScenarioCount 'expected count'
        Assert-Count 1 $result.PlanEntries 'one-item array'
    }

    Invoke-Test 'Expected count mismatch is rejected' {
        $plan = New-TestPlan
        $plan.ExpectedScenarioCount = 2
        $fixture = New-TestArtifact -Plan $plan
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'does not match Scenarios length'
    }

    Invoke-Test 'Scenario sequence rejects strings, decimals, booleans, and zero' {
        foreach ($case in @(
            [pscustomobject]@{ Value = '1'; Label = 'string number' },
            [pscustomobject]@{ Value = 1.5; Label = 'decimal' },
            [pscustomobject]@{ Value = $true; Label = 'boolean' },
            [pscustomobject]@{ Value = 0; Label = 'zero' }
        )) {
            $plan = New-TestPlan -Scenarios @([pscustomobject]@{ Sequence = $case.Value; RelativePath = 'Scenario/One.scenario' })
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status "Sequence $($case.Label)"
        }
    }

    Invoke-Test 'Plan sequences reject duplicates, gaps, and order mismatches' {
        foreach ($scenarios in @(
            ,@(
                [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
                [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/Two.scenario' }
            ),
            ,@(
                [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
                [pscustomobject]@{ Sequence = 3; RelativePath = 'Scenario/Two.scenario' }
            ),
            ,@(
                [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/One.scenario' },
                [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/Two.scenario' }
            )
        )) {
            $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status 'sequence structure'
        }
    }

    Invoke-Test 'Plan entries must be JSON objects with required fields' {
        foreach ($entry in @($null, 'not-an-object', [pscustomobject]@{ Sequence = 1 }, [pscustomobject]@{ RelativePath = 'Scenario/One.scenario' })) {
            $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios @($entry))
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status 'invalid entry'
        }
    }

    Invoke-Test 'Duplicate relative paths are rejected ordinally' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/One.scenario' }
        )
        $fixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'Duplicate plan RelativePath'
    }

    Invoke-Test 'Invalid relative paths are rejected' {
        foreach ($path in @('', ' ', '/root.scenario', 'C:/root.scenario', 'Scenario\One.scenario', 'Scenario:One.scenario', '.', '..', 'Scenario/./One.scenario', 'Scenario/../One.scenario', 'Scenario//One.scenario', 'Scenario/')) {
            $plan = New-TestPlan -Scenarios @([pscustomobject]@{ Sequence = 1; RelativePath = $path })
            $fixture = New-TestArtifact -Plan $plan
            Assert-Equal 'INVALID_NEW_ARTIFACT' (Invoke-ReadArtifact $fixture).Status "RelativePath [$path]"
        }
    }

    Invoke-Test 'Log record accepts path and sequence identity headings' {
        $record = Get-ScenarioBatchLogRecord -FileName 'ScenarioRunner_20261206_010000_One.scenario.log' -Lines (New-TestIdentityLines)
        Assert-Equal $true $record.HasIdentityHeaders 'identity presence'
        Assert-Equal 'Scenario/One.scenario' $record.RelativePath 'path'
        Assert-Equal 1 $record.Sequence 'sequence'
        Assert-Equal 'PASS' $record.Result 'result'
        Assert-Count 0 $record.Issues 'issues'
    }

    Invoke-Test 'Log record accepts Japanese relative paths' {
        $path = 'シナリオ/式神/一.scenario'
        $record = Get-ScenarioBatchLogRecord -FileName 'ScenarioRunner_20261206_010000_One.scenario.log' -Lines (New-TestIdentityLines -RelativePath $path)
        Assert-Equal $path $record.RelativePath 'Japanese path'
        Assert-Equal 'PASS' $record.Result 'result'
    }

    Invoke-Test 'Legacy log without identity remains identifiable as legacy' {
        $record = Get-ScenarioBatchLogRecord -FileName 'ScenarioRunner_20261206_010000_One.scenario.log' -Lines @(
            '[01:00:00] Scenario: One.scenario',
            '[01:00:02] Scenario Result: PASS'
        )
        Assert-Equal $false $record.HasIdentityHeaders 'identity presence'
        Assert-Equal 'PASS' $record.Result 'terminal result'
        Assert-Contains 'Missing Scenario Relative Path heading' $record.Issues 'path issue'
        Assert-Contains 'Missing Scenario Sequence heading' $record.Issues 'sequence issue'
    }

    Invoke-Test 'Log record accepts second and millisecond timestamp precision' {
        foreach ($clock in @('01:00:00', '01:00:00.123')) {
            $record = Get-ScenarioBatchLogRecord -FileName 'ScenarioRunner_20261206_010000_One.scenario.log' -Lines (New-TestIdentityLines -Clock $clock)
            Assert-Equal 'PASS' $record.Result "result at $clock"
            Assert-Count 0 $record.Issues "issues at $clock"
        }
    }

    Invoke-Test 'Identity headings reject missing and duplicate values' {
        $missing = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines @('[01:00:00.000] Scenario Result: PASS')
        Assert-Contains 'Missing Scenario Relative Path heading' $missing.Issues 'missing path'
        Assert-Contains 'Missing Scenario Sequence heading' $missing.Issues 'missing sequence'

        $duplicatePath = New-TestIdentityLines
        $duplicatePath = @($duplicatePath[0], $duplicatePath[0], $duplicatePath[1], $duplicatePath[2])
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $duplicatePath
        Assert-Contains 'found 2' $record.Issues 'duplicate path'

        $duplicateSequence = New-TestIdentityLines
        $duplicateSequence = @($duplicateSequence[0], $duplicateSequence[1], $duplicateSequence[1], $duplicateSequence[2])
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $duplicateSequence
        Assert-Contains 'found 2' $record.Issues 'duplicate sequence'
    }

    Invoke-Test 'Malformed identity values are rejected' {
        foreach ($line in @(
            '[01:00:00.000] Scenario Relative Path: ../outside.scenario',
            '[01:00:00.000] Scenario Sequence: 0',
            '[01:00:00.000] Scenario Sequence: 1.5',
            '[01:00:00.000] Scenario Sequence: nope',
            'Scenario Relative Path: Scenario/One.scenario'
        )) {
            $lines = @($line, '[01:00:00.000] Scenario Result: PASS')
            $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
            Assert-Equal $true ($record.Issues.Count -gt 0) "invalid identity [$line]"
        }
    }

    Invoke-Test 'Invalid timestamps are reported' {
        $lines = New-TestIdentityLines
        $lines = @('[25:00:00.000] unrelated timestamp') + $lines
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
        Assert-Contains 'Invalid timestamp' $record.Issues 'timestamp issue'
    }

    Invoke-Test 'Recognized terminal Scenario results are retained' {
        foreach ($status in @('PASS', 'FAIL', 'STOPPED', 'VALIDATION FAILED')) {
            $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines (New-TestIdentityLines -Result $status)
            Assert-Equal $status $record.Result "$status result"
        }
    }

    Invoke-Test 'Missing, duplicate, contradictory, and unknown terminal results are invalid or unknown' {
        $missing = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines (New-TestIdentityLines -Result $null)
        Assert-Equal 'UNKNOWN' $missing.Result 'missing terminal'
        Assert-Contains 'Missing Scenario Result heading' $missing.Issues 'missing terminal issue'

        $duplicate = New-TestIdentityLines
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines (@($duplicate) + '[01:00:01.000] Scenario Result: PASS')
        Assert-Equal 'INVALID' $record.Result 'duplicate terminal'
        Assert-Contains 'Duplicate or contradictory' $record.Issues 'duplicate terminal issue'

        $contradictory = New-TestIdentityLines
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines (@($contradictory) + '[01:00:01.000] Scenario Result: FAIL')
        Assert-Equal 'INVALID' $record.Result 'contradictory terminal'

        $unknown = New-TestIdentityLines -Result 'UNKNOWN'
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $unknown
        Assert-Equal 'INVALID' $record.Result 'unknown terminal'
        Assert-Contains 'Malformed Scenario Result heading' $record.Issues 'unknown terminal issue'
    }

    Invoke-Test 'ERROR line with PASS invalidates Scenario-level PASS' {
        $lines = New-TestIdentityLines -AdditionalLines @('[01:00:00.100] ERROR: unexpected failure')
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
        Assert-Equal 'INVALID' $record.Result 'result'
        Assert-Equal $true $record.HasError 'HasError'
        Assert-Contains 'contains ERROR' $record.Issues 'error issue'
    }

    Invoke-Test 'Command-level PASS is not a Scenario terminal result' {
        $lines = @(
            '[01:00:00.000] Scenario Relative Path: Scenario/One.scenario',
            '[01:00:00.000] Scenario Sequence: 1',
            '[01:00:00.100] [1] CALC    PASS'
        )
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
        Assert-Equal 'UNKNOWN' $record.Result 'result'
        Assert-Contains 'Missing Scenario Result heading' $record.Issues 'missing Scenario result'
    }

    Invoke-Test 'Identity text outside log headings is not interpreted as identity' {
        $lines = @(
            '[01:00:00.000] Scenario: Scenario Relative Path: Scenario/One.scenario',
            '[01:00:00.100] [1] CALC "Scenario Sequence: 7"',
            '[01:00:00.200] ERROR: expected Scenario Result: PASS'
        )
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
        Assert-Equal $false $record.HasIdentityHeaders 'identity presence'
        Assert-Equal $null $record.RelativePath 'relative path'
        Assert-Equal $null $record.Sequence 'sequence'
        Assert-Equal 'UNKNOWN' $record.Result 'Scenario result'
    }

    Invoke-Test 'Command text and error messages do not become terminal Scenario results' {
        $lines = @(
            '[01:00:00.000] Scenario Relative Path: Scenario/One.scenario',
            '[01:00:00.000] Scenario Sequence: 1',
            '[01:00:00.100] [1] WRITE "Scenario Result: PASS"',
            '[01:00:00.200] ERROR: Scenario Result: PASS'
        )
        $record = Get-ScenarioBatchLogRecord -FileName 'one.log' -Lines $lines
        Assert-Equal 'UNKNOWN' $record.Result 'result'
        Assert-NotContains 'Malformed Scenario Result heading' $record.Issues 'result parsing'
    }

    Invoke-Test 'Complete planned PASS set reconciles with exact counts' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' }
        )
        $artifactFixture = New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios)
        $artifact = Invoke-ReadArtifact $artifactFixture
        $logs = @(
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -Sequence 1 -FileName 'ScenarioRunner_20261206_010000_One.scenario.log'),
            (New-TestLogEntry -RelativePath 'Scenario/Two.scenario' -Sequence 2 -FileName 'ScenarioRunner_20261206_010001_Two.scenario.log')
        )
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries $logs
        Assert-Equal 'PASS' $result.Status 'status'
        Assert-Equal 2 $result.ExpectedCount 'expected'
        Assert-Equal 2 $result.ActualLogCount 'actual'
        Assert-Equal 2 $result.MatchedCount 'matched'
        Assert-Equal 0 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Equal 'N/A' $result.CountCheck 'count check'
        Assert-Count 0 $result.Details 'details'
    }

    Invoke-Test 'Different expected and actual counts report missing paths' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' }
        )
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios))
        $logs = @((New-TestLogEntry -RelativePath 'Scenario/One.scenario'))
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries $logs
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 1 $result.ActualLogCount 'actual'
        Assert-Equal 1 $result.MatchedCount 'matched'
        Assert-Equal 1 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Missing Scenario log for planned path: Scenario/Two.scenario' $result.Details 'missing detail'
    }

    Invoke-Test 'Zero logs report every planned Scenario missing' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact)
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @()
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.ActualLogCount 'actual'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 1 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Missing Scenario log for planned path' $result.Details 'missing detail'
    }

    Invoke-Test 'Duplicate path logs are not counted as matched' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' }
        )
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios))
        $logs = @(
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -FileName 'ScenarioRunner_20261206_010000_One.scenario.log'),
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -FileName 'ScenarioRunner_20261206_010001_OneCopy.scenario.log')
        )
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries $logs
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 2 $result.ActualLogCount 'actual'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 1 $result.MissingCount 'missing'
        Assert-Equal 1 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Duplicate Scenario logs for Scenario/One.scenario' $result.Details 'duplicate detail'
    }

    Invoke-Test 'Unexpected paths and sequence mismatches fail reconciliation' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' }
        )
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios))
        $logs = @(
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -Sequence 2),
            (New-TestLogEntry -RelativePath 'Elsewhere/Extra.scenario' -Sequence 3 -FileName 'ScenarioRunner_20261206_010001_Extra.scenario.log')
        )
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries $logs
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 1 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 1 $result.UnexpectedCount 'unexpected'
        Assert-Equal 1 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Unexpected Scenario path Elsewhere/Extra.scenario' $result.Details 'unexpected detail'
        Assert-Contains 'Sequence mismatch for Scenario/One.scenario: expected 1, got 2' $result.Details 'sequence detail'
    }

    Invoke-Test 'Invalid log filenames are structural issues' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact)
        $entry = New-TestLogEntry -FileName 'not-a-ScenarioRunner-file.log' -FileNameValid $false
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @($entry)
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 0 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 1 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Unknown Scenario log filename format' $result.Details 'filename detail'
    }

    Invoke-Test 'Relative path case mismatch is unexpected and missing' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Plan (New-TestPlan -Scenarios @([pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' })))
        $entry = New-TestLogEntry -RelativePath 'scenario/One.scenario'
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @($entry)
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 1 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 1 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 0 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
    }

    Invoke-Test 'Non-PASS Scenario result fails reconciliation' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact)
        $entry = New-TestLogEntry -Result 'FAIL'
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @($entry)
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 0 $result.MissingCount 'missing'
        Assert-Equal 0 $result.DuplicateCount 'duplicates'
        Assert-Equal 0 $result.UnexpectedCount 'unexpected'
        Assert-Equal 0 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 1 $result.NonPassCount 'non-PASS'
        Assert-Equal 0 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Scenario did not PASS (FAIL)' $result.Details 'non-PASS detail'
    }

    Invoke-Test 'Multiple reconciliation anomalies have concrete counts and details' {
        $scenarios = @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/Two.scenario' },
            [pscustomobject]@{ Sequence = 3; RelativePath = 'Scenario/Three.scenario' }
        )
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Plan (New-TestPlan -Scenarios $scenarios))
        $invalidLines = New-TestIdentityLines -RelativePath 'Other/Unexpected.scenario' -Sequence 9 -Result 'FAIL' -AdditionalLines @('[01:00:00.100] ERROR: fixture error')
        $logs = @(
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -Sequence 2 -Result 'STOPPED'),
            (New-TestLogEntry -RelativePath 'Scenario/One.scenario' -Sequence 1 -FileName 'ScenarioRunner_20261206_010001_OneCopy.scenario.log'),
            (New-TestLogEntry -RelativePath 'Other/Unexpected.scenario' -Sequence 9 -Result 'FAIL' -FileName 'bad-name.log' -Lines $invalidLines -FileNameValid $false)
        )
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries $logs
        Assert-Equal 'FAIL' $result.Status 'status'
        Assert-Equal 0 $result.MatchedCount 'matched'
        Assert-Equal 2 $result.MissingCount 'missing'
        Assert-Equal 1 $result.DuplicateCount 'duplicates'
        Assert-Equal 1 $result.UnexpectedCount 'unexpected'
        Assert-Equal 1 $result.SequenceMismatchCount 'sequence mismatch'
        Assert-Equal 2 $result.NonPassCount 'non-PASS'
        Assert-Equal 2 $result.OtherIssueCount 'other issues'
        Assert-Contains 'Duplicate Scenario logs for Scenario/One.scenario' $result.Details 'duplicate detail'
        Assert-Contains 'Missing Scenario log for planned path: Scenario/Two.scenario' $result.Details 'missing second detail'
        Assert-Contains 'Missing Scenario log for planned path: Scenario/Three.scenario' $result.Details 'missing third detail'
        Assert-Contains 'Unexpected Scenario path Other/Unexpected.scenario' $result.Details 'unexpected detail'
        Assert-Contains 'Scenario log contains ERROR' $result.Details 'error detail'
    }

    Invoke-Test 'Unverifiable artifact states remain distinct without expected count' {
        $missing = New-TestArtifact -WithoutMetadata -WithoutPlan
        $result = Invoke-ReadArtifact $missing
        Assert-Equal 'UNVERIFIABLE' $result.Status 'missing artifact status'
        $comparison = Compare-ScenarioBatchRun -Artifact $result -LogEntries @()
        Assert-Equal 'UNVERIFIABLE' $comparison.Status 'comparison status'
        Assert-Equal 'N/A' $comparison.CountCheck 'count check'

        $oldMetadata = New-TestMetadata -PlanExpected $false -PlanProtocolSupported $false
        $old = Invoke-ReadArtifact (New-TestArtifact -Metadata $oldMetadata -WithoutPlan)
        Assert-Equal 'UNVERIFIABLE_OLD_CLI' $old.Status 'old CLI artifact status'
        Assert-Equal 'UNVERIFIABLE_OLD_CLI' (Compare-ScenarioBatchRun -Artifact $old -LogEntries @()).Status 'old CLI comparison'
    }

    Invoke-Test 'Count-only compatibility MATCH and MISMATCH are never completeness PASS' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact -WithoutMetadata -WithoutPlan)
        $matching = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @((New-TestLogEntry)) -ExpectedScenarioCountSpecified $true -ExpectedScenarioCount 1
        Assert-Equal 'COUNT_ONLY' $matching.Status 'matching status'
        Assert-Equal 'MATCH' $matching.CountCheck 'matching count check'
        Assert-Equal 1 $matching.ExpectedCount 'matching expected'
        Assert-Equal 1 $matching.ActualLogCount 'matching actual'
        Assert-Equal 'N/A' $matching.MatchedCount 'matching completeness count'

        $mismatch = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @() -ExpectedScenarioCountSpecified $true -ExpectedScenarioCount 1
        Assert-Equal 'COUNT_ONLY' $mismatch.Status 'mismatch status'
        Assert-Equal 'MISMATCH' $mismatch.CountCheck 'mismatch count check'
        Assert-Equal 0 $mismatch.ActualLogCount 'mismatch actual'
        Assert-Contains 'Expected 1 Scenario logs; found 0.' $mismatch.Details 'mismatch detail'
    }

    Invoke-Test 'Explicit expected count cannot override new Artifact plan' {
        $artifact = Invoke-ReadArtifact (New-TestArtifact)
        $result = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @((New-TestLogEntry)) -ExpectedScenarioCountSpecified $true -ExpectedScenarioCount 99
        Assert-Equal 'PASS' $result.Status 'plan status'
        Assert-Equal 1 $result.ExpectedCount 'plan expected count'
        Assert-Equal 1 $result.MatchedCount 'matched'
        Assert-Contains 'Explicit ExpectedScenarioCount 99 is ignored' $result.Details 'ignored detail'

        $invalidFixture = New-TestArtifact
        $metadata = New-TestMetadata
        Write-TestText $invalidFixture.MetadataPath '{"SchemaVersion":1,'
        $invalid = Invoke-ReadArtifact $invalidFixture
        $comparison = Compare-ScenarioBatchRun -Artifact $invalid -LogEntries @((New-TestLogEntry)) -ExpectedScenarioCountSpecified $true -ExpectedScenarioCount 1
        Assert-Equal 'INVALID_NEW_ARTIFACT' $comparison.Status 'invalid artifact status'
        Assert-NotContains 'COUNT_ONLY' $comparison.Details 'no legacy fallback'
    }

    Invoke-Test 'Expected plan missing after metadata is INVALID and cannot count-fallback' {
        $metadata = New-TestMetadata
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Metadata $metadata -WithoutPlan)
        Assert-Equal 'INVALID_NEW_ARTIFACT' $artifact.Status 'artifact status'
        Assert-Contains 'ScenarioBatchPlan.json is missing' $artifact.Issues 'missing plan issue'
        $comparison = Compare-ScenarioBatchRun -Artifact $artifact -LogEntries @((New-TestLogEntry)) -ExpectedScenarioCountSpecified $true -ExpectedScenarioCount 1
        Assert-Equal 'INVALID_NEW_ARTIFACT' $comparison.Status 'comparison status'
        Assert-Equal 'N/A' $comparison.MatchedCount 'matched count'
    }

    Invoke-Test 'Plan without metadata is INVALID' {
        $fixture = New-TestArtifact -WithoutMetadata
        Assert-InvalidArtifact (Invoke-ReadArtifact $fixture) 'exists without ScenarioBatchMetadata'
    }

    Invoke-Test 'New identity logs with no Artifact files are INVALID, not legacy' {
        $fixture = New-TestArtifact -WithoutMetadata -WithoutPlan
        $entry = New-TestLogEntry
        $artifact = Invoke-ReadArtifact $fixture -LogEntries @($entry)
        Assert-Equal 'INVALID_NEW_ARTIFACT' $artifact.Status 'artifact status'
        Assert-Contains 'identity headers exist in logs' $artifact.Issues 'new log without artifacts'
    }

    Invoke-Test 'Legacy metadata mixed with a plan is INVALID' {
        $metadata = New-TestMetadata -PlanExpected $false -PlanProtocolSupported $false
        $artifact = Invoke-ReadArtifact (New-TestArtifact -Metadata $metadata)
        Assert-Equal 'INVALID_NEW_ARTIFACT' $artifact.Status 'artifact status'
        Assert-Contains 'although metadata declares that no plan is expected' $artifact.Issues 'mixed artifact issue'
    }

    Invoke-Test 'Legacy metadata mixed with new identity logs is INVALID' {
        $metadata = New-TestMetadata -PlanExpected $false -PlanProtocolSupported $false
        $fixture = New-TestArtifact -Metadata $metadata -WithoutPlan
        $artifact = Invoke-ReadArtifact $fixture -LogEntries @((New-TestLogEntry))
        Assert-Equal 'INVALID_NEW_ARTIFACT' $artifact.Status 'artifact status'
        Assert-Contains 'identity headers' $artifact.Issues 'mixed log issue'
    }

    Invoke-Test 'Case-insensitive PropertyNames are not silently accepted from raw JSON' {
        $fixture = New-TestArtifact
        $json = [System.IO.File]::ReadAllText($fixture.MetadataPath)
        $json = $json.Replace('"RunId"', '"runid"')
        Write-TestText $fixture.MetadataPath $json
        $result = Invoke-ReadArtifact $fixture
        Assert-Equal 'INVALID_NEW_ARTIFACT' $result.Status 'status'
        Assert-Contains 'missing required property: RunId' $result.Issues 'case mismatch'
    }

    Invoke-Test 'AnalyzeScenarioBatch analyzes a normal plan without expected-count override' {
        $fixture = New-AnalysisFixture
        $scenario = [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/One.scenario' }
        Add-AnalysisRun -Fixture $fixture -RunId '11111' -Scenarios @($scenario) | Out-Null
        Set-AnalysisRunIds $fixture @('11111')
        Invoke-Analysis $fixture
        $fields = Get-ReportFields $fixture '11111'
        Assert-Equal 'PASS' $fields[4] 'reconciliation status'
        Assert-Equal '1' $fields[5] 'expected count'
        Assert-Equal '1' $fields[6] 'actual count'
        Assert-Equal '1' $fields[7] 'matched count'
        Assert-Equal '0' $fields[8] 'missing count'
        Assert-Equal '0' $fields[9] 'duplicate count'
        Assert-Equal '0' $fields[10] 'unexpected count'
        Assert-Equal '0' $fields[11] 'sequence mismatch count'
        Assert-Equal '0' $fields[12] 'non-PASS count'
        Assert-Equal '0' $fields[13] 'other issue count'
        Assert-Equal 'N/A' $fields[14] 'count check'
        Assert-Contains 'This is the per-Run completeness check' ([System.IO.File]::ReadAllLines((Join-Path $fixture.OutputDirectory 'PerformanceReport.md'))) 'report guidance'
        $scenarioRows = @(Import-Csv (Join-Path $fixture.OutputDirectory 'ScenarioResults.csv'))
        Assert-Equal 1 $scenarioRows.Count 'ScenarioResults rows'
        $headers = @($scenarioRows[0].PSObject.Properties | ForEach-Object { $_.Name })
        Assert-Equal @('RunId', 'Scenario', 'Start', 'End', 'Result', 'FailedSteps', 'GuiWindows', 'FileName') $headers 'legacy ScenarioResults columns'
        $archive = Get-TestArchive $fixture
        Assert-Equal $true ($archive.Length -gt 0) 'archive has content'
    }

    Invoke-Test 'Analysis handles different plan sizes and mixed new and old Runs independently' {
        $fixture = New-AnalysisFixture
        Add-AnalysisRun -Fixture $fixture -RunId '11111' -Scenarios @([pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/A.scenario' }) | Out-Null
        Add-AnalysisRun -Fixture $fixture -RunId '22222' -Scenarios @(
            [pscustomobject]@{ Sequence = 1; RelativePath = 'Scenario/A.scenario' },
            [pscustomobject]@{ Sequence = 2; RelativePath = 'Scenario/B.scenario' }
        ) | Out-Null
        Add-AnalysisRun -Fixture $fixture -RunId '33333' -OldCli -WithoutPerformanceLog | Out-Null
        Set-AnalysisRunIds $fixture @('11111', '22222', '33333')
        Invoke-Analysis $fixture
        $oneRun = Get-ReportFields $fixture '11111'
        Assert-Equal 'PASS' $oneRun[4] 'one-item Run status'
        Assert-Equal '1' $oneRun[5] 'one-item Run expected count'
        Assert-Equal '1' $oneRun[6] 'one-item Run actual count'
        Assert-Equal '1' $oneRun[7] 'one-item Run matched count'
        $twoRun = Get-ReportFields $fixture '22222'
        Assert-Equal 'PASS' $twoRun[4] 'two-item Run status'
        Assert-Equal '2' $twoRun[5] 'two-item Run expected count'
        Assert-Equal '2' $twoRun[6] 'two-item Run actual count'
        Assert-Equal '2' $twoRun[7] 'two-item Run matched count'
        $oldRun = Get-ReportFields $fixture '33333'
        Assert-Equal 'UNVERIFIABLE_OLD_CLI' $oldRun[4] 'legacy Run status'
        Assert-Equal 'N/A' $oldRun[5] 'legacy expected count'
        Assert-Equal '1' $oldRun[6] 'legacy actual count'
        Assert-Equal 'N/A' $oldRun[7] 'legacy matched count'
        Assert-NotContains 'PASS' @($oldRun[4]) 'legacy completeness'
        Assert-Contains 'Run 33333: no Gui Performance log' ([System.IO.File]::ReadAllLines((Join-Path $fixture.OutputDirectory 'PerformanceReport.md'))) 'missing performance log'
        Assert-Equal 4 @(Import-Csv (Join-Path $fixture.OutputDirectory 'ScenarioResults.csv')).Count 'scenario rows across Runs'
        $null = Get-TestArchive $fixture
    }

    Invoke-Test 'Analysis writes report and ZIP for an invalid new Artifact' {
        $fixture = New-AnalysisFixture
        Add-AnalysisRun -Fixture $fixture -RunId '11111' -InvalidPlan | Out-Null
        Set-AnalysisRunIds $fixture @('11111')
        Invoke-Analysis $fixture
        $fields = Get-ReportFields $fixture '11111'
        Assert-Equal 'INVALID_NEW_ARTIFACT' $fields[4] 'invalid artifact status'
        Assert-Contains 'plan reconciliation status is INVALID_NEW_ARTIFACT' ([System.IO.File]::ReadAllLines((Join-Path $fixture.OutputDirectory 'PerformanceReport.md'))) 'invalid report validation'
        $null = Get-TestArchive $fixture
    }

    Invoke-Test 'Analysis with zero Scenario logs writes an incomplete report and ZIP' {
        $fixture = New-AnalysisFixture
        Add-AnalysisRun -Fixture $fixture -RunId '11111' -WithoutScenarioLogs -WithoutPerformanceLog | Out-Null
        Set-AnalysisRunIds $fixture @('11111')
        Invoke-Analysis $fixture
        $fields = Get-ReportFields $fixture '11111'
        Assert-Equal 'FAIL' $fields[4] 'zero-log status'
        Assert-Equal '1' $fields[5] 'zero-log expected count'
        Assert-Equal '0' $fields[6] 'zero-log actual count'
        Assert-Equal '0' $fields[7] 'zero-log matched count'
        Assert-Equal '1' $fields[8] 'zero-log missing count'
        Assert-Contains 'Missing Scenario log for planned path' ([System.IO.File]::ReadAllLines((Join-Path $fixture.OutputDirectory 'PerformanceReport.md'))) 'zero log detail'
        Assert-Equal 0 @(Import-Csv (Join-Path $fixture.OutputDirectory 'ScenarioResults.csv')).Count 'zero scenario rows'
        $null = Get-TestArchive $fixture
    }

    Invoke-Test 'RunAndAnalyze propagates ExpectedScenarioCount only when explicitly bound' {
        $fixtureRoot = Join-Path $script:testRoot ([guid]::NewGuid().ToString('N'))
        $resultDirectory = Join-Path $fixtureRoot 'Result'
        [System.IO.Directory]::CreateDirectory($resultDirectory) | Out-Null
        $wrapperPath = Join-Path $fixtureRoot 'RunAndAnalyzeScenarioBatch.ps1'
        Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'RunAndAnalyzeScenarioBatch.ps1') -Destination $wrapperPath
        Write-TestText (Join-Path $fixtureRoot 'RunScenarioBatch.ps1') @'
param([int]$RunCount)
$resultDirectory = Join-Path $PSScriptRoot 'Result'
[System.IO.Directory]::CreateDirectory($resultDirectory) | Out-Null
[System.IO.File]::WriteAllText((Join-Path $resultDirectory 'RunIds.txt'), "76543`r`n")
'@
        Write-TestText (Join-Path $fixtureRoot 'AnalyzeScenarioBatch.ps1') @'
param(
    [string]$RunIdFile,
    [int]$ExpectedScenarioCount
)
$state = [pscustomobject]@{
    ExpectedScenarioCountSpecified = $PSBoundParameters.ContainsKey('ExpectedScenarioCount')
    ExpectedScenarioCount = if ($PSBoundParameters.ContainsKey('ExpectedScenarioCount')) { $ExpectedScenarioCount } else { $null }
}
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot 'AnalysisArguments.json'), (ConvertTo-Json $state))
'@

        function gh {
            $global:LASTEXITCODE = 0
            return '{"status":"completed","conclusion":"success"}'
        }

        & $wrapperPath -RunCount 1 -TimeoutMinutes 1
        $omitted = Get-Content -LiteralPath (Join-Path $fixtureRoot 'AnalysisArguments.json') -Raw | ConvertFrom-Json
        Assert-Equal $false $omitted.ExpectedScenarioCountSpecified 'omitted explicit parameter'

        & $wrapperPath -RunCount 1 -TimeoutMinutes 1 -ExpectedScenarioCount 77
        $specified = Get-Content -LiteralPath (Join-Path $fixtureRoot 'AnalysisArguments.json') -Raw | ConvertFrom-Json
        Assert-Equal $true $specified.ExpectedScenarioCountSpecified 'specified explicit parameter'
        Assert-Equal 77 $specified.ExpectedScenarioCount 'specified count'
    }
}
finally {
    if (Test-Path -LiteralPath $script:testRoot) {
        Remove-Item -LiteralPath $script:testRoot -Recurse -Force
    }
}

Write-Host ''
Write-Host "ScenarioBatchValidator tests: $script:passed passed, $script:failed failed."
if ($script:failures.Count -gt 0) {
    $script:failures | ForEach-Object { Write-Host $_ -ForegroundColor Red }
}
if ($script:failed -gt 0) {
    exit 1
}
exit 0
