function Read-ScenarioBatchJsonObject {
    param([Parameter(Mandatory)][string]$Path)

    $jsonText = [System.IO.File]::ReadAllText($Path)
    if (-not $jsonText.TrimStart().StartsWith('{', [System.StringComparison]::Ordinal)) {
        return [pscustomobject]@{
            IsObjectRoot = $false
            Value = $null
        }
    }

    return [pscustomobject]@{
        IsObjectRoot = $true
        Value = (ConvertFrom-Json -InputObject $jsonText -ErrorAction Stop)
    }
}

function Get-ScenarioBatchJsonProperty {
    param(
        [Parameter(Mandatory)]
        [object]$Object,

        [Parameter(Mandatory)]
        [string]$Name
    )

    $propertyMatches = @($Object.PSObject.Properties | Where-Object {
        [string]::Equals($_.Name, $Name, [System.StringComparison]::Ordinal)
    })
    if ($propertyMatches.Count -eq 1) {
        return $propertyMatches[0]
    }

    return $null
}

function Test-ScenarioBatchInteger {
    param([object]$Value)

    return ($Value -is [int] -or $Value -is [long]) -and
        $Value -gt 0 -and
        $Value -le [int]::MaxValue
}

function Test-ScenarioBatchRelativePath {
    param([string]$Path)

    if ([string]::IsNullOrWhiteSpace($Path) -or
        [System.IO.Path]::IsPathRooted($Path) -or
        $Path.Contains('\') -or
        $Path.Contains(':')) {
        return $false
    }

    foreach ($segment in $Path.Split('/')) {
        if ([string]::IsNullOrWhiteSpace($segment) -or
            [string]::Equals($segment, '.', [System.StringComparison]::Ordinal) -or
            [string]::Equals($segment, '..', [System.StringComparison]::Ordinal)) {
            return $false
        }
    }

    return $true
}

function Read-ScenarioBatchArtifact {
    param(
        [Parameter(Mandatory)]
        [string]$ArtifactDirectory,

        [Parameter(Mandatory)]
        [string]$RunId,

        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [object[]]$LogEntries
    )

    $issues = [System.Collections.Generic.List[string]]::new()
    $metadataFiles = @(Get-ChildItem -LiteralPath $ArtifactDirectory -Recurse -File -Filter 'ScenarioBatchMetadata.json')
    $planFiles = @(Get-ChildItem -LiteralPath $ArtifactDirectory -Recurse -File -Filter 'ScenarioBatchPlan.json')
    $hasIdentityHeaders = @($LogEntries | Where-Object { $_.Record.HasIdentityHeaders }).Count -gt 0

    $result = [pscustomobject]@{
        Status = 'INVALID_NEW_ARTIFACT'
        Metadata = $null
        PlanEntries = @()
        ExpectedScenarioCount = $null
        Issues = $issues
    }

    if ($metadataFiles.Count -gt 1) {
        $issues.Add("Multiple ScenarioBatchMetadata.json files found: $($metadataFiles.Count)")
        return $result
    }
    if ($planFiles.Count -gt 1) {
        $issues.Add("Multiple ScenarioBatchPlan.json files found: $($planFiles.Count)")
        return $result
    }
    if ($metadataFiles.Count -eq 0 -and $planFiles.Count -eq 0) {
        if ($hasIdentityHeaders) {
            $identityLogNames = @($LogEntries | Where-Object { $_.Record.HasIdentityHeaders } | ForEach-Object { $_.Record.FileName })
            $issues.Add("Scenario identity headers exist in logs ($($identityLogNames -join ', ')), but metadata and plan are both missing.")
            return $result
        }

        $result.Status = 'UNVERIFIABLE'
        return $result
    }
    if ($metadataFiles.Count -eq 0) {
        $issues.Add('ScenarioBatchPlan.json exists without ScenarioBatchMetadata.json.')
        return $result
    }

    try {
        $metadataJson = Read-ScenarioBatchJsonObject -Path $metadataFiles[0].FullName
    }
    catch {
        $issues.Add("ScenarioBatchMetadata.json is invalid JSON: $($_.Exception.Message)")
        return $result
    }
    if (-not $metadataJson.IsObjectRoot) {
        $issues.Add('ScenarioBatchMetadata.json must contain a JSON object.')
        return $result
    }
    $metadataObject = $metadataJson.Value
    if ($null -eq $metadataObject -or $metadataObject -isnot [pscustomobject]) {
        $issues.Add('ScenarioBatchMetadata.json must contain a JSON object.')
        return $result
    }

    $metadataValues = @{}
    foreach ($name in @(
        'SchemaVersion',
        'RunId',
        'RunAttempt',
        'WorkflowCommit',
        'CheckoutCommit',
        'RequestedRef',
        'PlanProtocolSupported',
        'PlanExpected'
    )) {
        $property = Get-ScenarioBatchJsonProperty -Object $metadataObject -Name $name
        if ($null -eq $property) {
            $issues.Add("ScenarioBatchMetadata.json is missing required property: $name")
        }
        else {
            $metadataValues[$name] = $property.Value
        }
    }
    if ($issues.Count -gt 0) {
        return $result
    }

    if (-not (Test-ScenarioBatchInteger $metadataValues.SchemaVersion) -or $metadataValues.SchemaVersion -ne 1) {
        $issues.Add("Unsupported or invalid metadata SchemaVersion: $($metadataValues.SchemaVersion)")
    }
    if ($metadataValues.RunId -isnot [string] -or
        -not [string]::Equals($metadataValues.RunId, $RunId, [System.StringComparison]::Ordinal)) {
        $issues.Add("Metadata RunId does not match analyzed RunId $RunId.")
    }
    if (-not (Test-ScenarioBatchInteger $metadataValues.RunAttempt)) {
        $issues.Add('Metadata RunAttempt must be a positive integer.')
    }
    foreach ($name in @('WorkflowCommit', 'CheckoutCommit')) {
        if ($metadataValues[$name] -isnot [string] -or $metadataValues[$name] -notmatch '^[0-9a-fA-F]{40}$') {
            $issues.Add("Metadata $name must be a 40-character commit SHA.")
        }
    }
    if ($metadataValues.RequestedRef -isnot [string] -or
        [string]::IsNullOrWhiteSpace($metadataValues.RequestedRef)) {
        $issues.Add('Metadata RequestedRef must not be empty.')
    }
    if ($metadataValues.PlanProtocolSupported -isnot [bool] -or
        $metadataValues.PlanExpected -isnot [bool]) {
        $issues.Add('Metadata PlanProtocolSupported and PlanExpected must be JSON booleans.')
    }
    elseif ($metadataValues.PlanProtocolSupported -ne $metadataValues.PlanExpected) {
        $issues.Add('Metadata PlanProtocolSupported and PlanExpected are contradictory.')
    }
    if ($issues.Count -gt 0) {
        return $result
    }

    $result.Metadata = [pscustomobject]@{
        RunId = $metadataValues.RunId
        RunAttempt = $metadataValues.RunAttempt
        CheckoutCommit = $metadataValues.CheckoutCommit
        PlanProtocolSupported = $metadataValues.PlanProtocolSupported
        PlanExpected = $metadataValues.PlanExpected
    }

    if (-not $metadataValues.PlanExpected) {
        if ($planFiles.Count -gt 0) {
            $issues.Add('A plan exists although metadata declares that no plan is expected.')
            return $result
        }
        if ($hasIdentityHeaders) {
            $issues.Add('Scenario identity headers exist in logs, but metadata declares that no plan is expected.')
            return $result
        }
        $result.Status = 'UNVERIFIABLE_OLD_CLI'
        return $result
    }
    if ($planFiles.Count -eq 0) {
        $issues.Add('Metadata declares a plan, but ScenarioBatchPlan.json is missing.')
        return $result
    }

    try {
        $planJson = Read-ScenarioBatchJsonObject -Path $planFiles[0].FullName
    }
    catch {
        $issues.Add("ScenarioBatchPlan.json is invalid JSON: $($_.Exception.Message)")
        return $result
    }
    if (-not $planJson.IsObjectRoot) {
        $issues.Add('ScenarioBatchPlan.json must contain a JSON object.')
        return $result
    }
    $planObject = $planJson.Value
    if ($null -eq $planObject -or $planObject -isnot [pscustomobject]) {
        $issues.Add('ScenarioBatchPlan.json must contain a JSON object.')
        return $result
    }

    $planValues = @{}
    foreach ($name in @('SchemaVersion', 'ExpectedScenarioCount', 'Scenarios')) {
        $property = Get-ScenarioBatchJsonProperty -Object $planObject -Name $name
        if ($null -eq $property) {
            $issues.Add("ScenarioBatchPlan.json is missing required property: $name")
        }
        else {
            $planValues[$name] = $property.Value
        }
    }
    if ($issues.Count -gt 0) {
        return $result
    }

    if (-not (Test-ScenarioBatchInteger $planValues.SchemaVersion) -or $planValues.SchemaVersion -ne 1) {
        $issues.Add("Unsupported or invalid plan SchemaVersion: $($planValues.SchemaVersion)")
    }
    if (Test-ScenarioBatchInteger $planValues.ExpectedScenarioCount) {
        $result.ExpectedScenarioCount = [int]$planValues.ExpectedScenarioCount
    }
    else {
        $issues.Add('Plan ExpectedScenarioCount must be a positive integer.')
    }
    if ($null -eq $planValues.Scenarios -or $planValues.Scenarios -isnot [array]) {
        $issues.Add('Plan Scenarios must be a JSON array.')
        return $result
    }

    $scenarios = @($planValues.Scenarios)
    if ($result.ExpectedScenarioCount -ne $scenarios.Count) {
        $issues.Add("Plan ExpectedScenarioCount $($result.ExpectedScenarioCount) does not match Scenarios length $($scenarios.Count).")
    }

    $sequences = [System.Collections.Generic.HashSet[int]]::new()
    $relativePaths = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $validEntries = [System.Collections.Generic.List[object]]::new()
    for ($index = 0; $index -lt $scenarios.Count; $index++) {
        $scenario = $scenarios[$index]
        if ($null -eq $scenario -or $scenario -isnot [pscustomobject]) {
            $issues.Add("Plan Scenarios[$index] must be a JSON object.")
            continue
        }

        $sequenceProperty = Get-ScenarioBatchJsonProperty -Object $scenario -Name 'Sequence'
        $pathProperty = Get-ScenarioBatchJsonProperty -Object $scenario -Name 'RelativePath'
        if ($null -eq $sequenceProperty -or $null -eq $pathProperty) {
            $issues.Add("Plan Scenarios[$index] is missing Sequence or RelativePath.")
            continue
        }

        $sequence = $sequenceProperty.Value
        $relativePath = $pathProperty.Value
        if (-not (Test-ScenarioBatchInteger $sequence)) {
            $issues.Add("Plan Scenarios[$index] Sequence must be a positive integer.")
            continue
        }
        if (-not $sequences.Add([int]$sequence)) {
            $issues.Add("Duplicate plan Sequence: $sequence")
        }
        if ($sequence -ne ($index + 1)) {
            $issues.Add("Plan Sequence $sequence at index $index is not the expected $($index + 1).")
        }
        if ($relativePath -isnot [string] -or -not (Test-ScenarioBatchRelativePath $relativePath)) {
            $pathText = if ($null -eq $relativePath) { '<null>' } else { [string]$relativePath }
            $issues.Add("Plan Scenarios[$index] has an invalid RelativePath: $pathText")
            continue
        }
        if (-not $relativePaths.Add($relativePath)) {
            $issues.Add("Duplicate plan RelativePath: $relativePath")
        }
        $validEntries.Add([pscustomobject]@{
            Sequence = [int]$sequence
            RelativePath = $relativePath
        })
    }

    if ($issues.Count -gt 0) {
        return $result
    }

    $result.Status = 'PLAN_READY'
    $result.PlanEntries = @($validEntries.ToArray())
    return $result
}

function Get-ScenarioBatchLogRecord {
    param(
        [Parameter(Mandatory)]
        [string]$FileName,

        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [string[]]$Lines
    )

    $issues = [System.Collections.Generic.List[string]]::new()
    $relativePaths = [System.Collections.Generic.List[string]]::new()
    $sequences = [System.Collections.Generic.List[int]]::new()
    $hasIdentityHeaders = $false
    $malformedIdentityHeaders = 0
    $resultLines = [System.Collections.Generic.List[string]]::new()
    $malformedResultLines = 0
    $hasError = $false
    $analysisLines = [System.Collections.Generic.List[string]]::new()
    $lineNumber = 0

    foreach ($line in $Lines) {
        $lineNumber++
        $hasRelativePathHeader = $line -cmatch '^(?:\[[^\]]+\]\s*)?Scenario Relative Path:'
        $hasSequenceHeader = $line -cmatch '^(?:\[[^\]]+\]\s*)?Scenario Sequence:'
        $hasResultHeader = $line -cmatch '^(?:\[[^\]]+\]\s*)?Scenario Result:'
        if ($hasRelativePathHeader -or $hasSequenceHeader) {
            $hasIdentityHeaders = $true
        }
        if ($line -match '^\[[^\]]+\]\s+ERROR:') {
            $hasError = $true
        }
        $invalidTimestamp = $false
        if ($line -match '^\[(\d{2}:\d{2}:\d{2}(?:\.\d+)?)\]') {
            if ($Matches[1] -notmatch '^(?:[01]\d|2[0-3]):[0-5]\d:[0-5]\d(?:\.\d{3})?$') {
                $issues.Add("Invalid timestamp at line $lineNumber in $FileName.")
                $invalidTimestamp = $true
            }
        }
        if (-not $invalidTimestamp) {
            $analysisLines.Add($line)
        }

        if ($hasRelativePathHeader) {
            $hasIdentityHeaders = $true
            if ($line -match '^\[(?:[01]\d|2[0-3]):[0-5]\d:[0-5]\d(?:\.\d{3})?\] Scenario Relative Path: (.*)$') {
                $relativePaths.Add($Matches[1])
            }
            else {
                $malformedIdentityHeaders++
            }
        }
        if ($hasSequenceHeader) {
            $hasIdentityHeaders = $true
            if ($line -match '^\[(?:[01]\d|2[0-3]):[0-5]\d:[0-5]\d(?:\.\d{3})?\] Scenario Sequence: ([0-9]+)$') {
                $sequenceValue = 0
                if ([int]::TryParse(
                    $Matches[1],
                    [System.Globalization.NumberStyles]::None,
                    [System.Globalization.CultureInfo]::InvariantCulture,
                    [ref]$sequenceValue) -and $sequenceValue -gt 0) {
                    $sequences.Add($sequenceValue)
                }
                else {
                    $malformedIdentityHeaders++
                }
            }
            else {
                $malformedIdentityHeaders++
            }
        }
        if ($hasResultHeader) {
            if ($line -match '^\[(?:[01]\d|2[0-3]):[0-5]\d:[0-5]\d(?:\.\d{3})?\] Scenario Result: (PASS|FAIL|STOPPED|VALIDATION FAILED)$') {
                $resultLines.Add($Matches[1])
            }
            else {
                $malformedResultLines++
            }
        }
    }

    $relativePath = $null
    $sequence = $null
    if ($hasIdentityHeaders) {
        if ($malformedIdentityHeaders -gt 0) {
            $issues.Add("Malformed scenario identity heading in $FileName.")
        }
        if ($relativePaths.Count -ne 1) {
            $issues.Add("Expected one Scenario Relative Path heading in $FileName, found $($relativePaths.Count).")
        }
        elseif (-not (Test-ScenarioBatchRelativePath $relativePaths[0])) {
            $issues.Add("Invalid Scenario Relative Path in ${FileName}: $($relativePaths[0])")
        }
        else {
            $relativePath = $relativePaths[0]
        }
        if ($sequences.Count -ne 1) {
            $issues.Add("Expected one Scenario Sequence heading in $FileName, found $($sequences.Count).")
        }
        else {
            $sequence = $sequences[0]
        }
    }
    else {
        $issues.Add("Missing Scenario Relative Path heading in $FileName.")
        $issues.Add("Missing Scenario Sequence heading in $FileName.")
    }

    $resultStatus = 'UNKNOWN'
    if ($malformedResultLines -gt 0) {
        $issues.Add("Malformed Scenario Result heading in $FileName.")
        $resultStatus = 'INVALID'
    }
    if ($resultLines.Count -eq 0) {
        if ($malformedResultLines -eq 0) {
            $issues.Add("Missing Scenario Result heading in $FileName.")
            $resultStatus = 'UNKNOWN'
        }
    }
    elseif ($resultLines.Count -gt 1) {
        $issues.Add("Duplicate or contradictory Scenario Result headings in $FileName.")
        $resultStatus = 'INVALID'
    }
    elseif ($resultStatus -ne 'INVALID') {
        $resultStatus = $resultLines[0]
    }
    if ($hasError) {
        $issues.Add("Scenario log contains ERROR: in $FileName.")
        if ($resultStatus -eq 'PASS') {
            $resultStatus = 'INVALID'
        }
    }

    return [pscustomobject]@{
        FileName = $FileName
        HasIdentityHeaders = $hasIdentityHeaders
        RelativePath = $relativePath
        Sequence = $sequence
        Result = $resultStatus
        HasError = $hasError
        Issues = $issues
        AnalysisLines = @($analysisLines.ToArray())
    }
}

function Compare-ScenarioBatchRun {
    param(
        [Parameter(Mandatory)]
        [object]$Artifact,

        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [object[]]$LogEntries,

        [bool]$ExpectedScenarioCountSpecified = $false,

        [int]$ExpectedScenarioCount = 0
    )

    $details = [System.Collections.Generic.List[string]]::new()
    $actualCount = $LogEntries.Count
    $checkoutCommit = if ($null -ne $Artifact.Metadata) { $Artifact.Metadata.CheckoutCommit } else { 'N/A' }
    $runAttempt = if ($null -ne $Artifact.Metadata) { $Artifact.Metadata.RunAttempt } else { 'N/A' }
    $result = [pscustomobject]@{
        RunId = ''
        CheckoutCommit = $checkoutCommit
        RunAttempt = $runAttempt
        Status = $Artifact.Status
        ExpectedCount = if ($null -ne $Artifact.ExpectedScenarioCount) { $Artifact.ExpectedScenarioCount } else { 'N/A' }
        ActualLogCount = $actualCount
        MatchedCount = 'N/A'
        MissingCount = 'N/A'
        DuplicateCount = 'N/A'
        UnexpectedCount = 'N/A'
        SequenceMismatchCount = 'N/A'
        NonPassCount = 'N/A'
        OtherIssueCount = $Artifact.Issues.Count
        CountCheck = 'N/A'
        Details = $details
    }
    foreach ($issue in $Artifact.Issues) {
        $details.Add($issue)
    }

    if ($Artifact.Status -eq 'UNVERIFIABLE' -or $Artifact.Status -eq 'UNVERIFIABLE_OLD_CLI') {
        if ($ExpectedScenarioCountSpecified) {
            $result.Status = 'COUNT_ONLY'
            $result.ExpectedCount = $ExpectedScenarioCount
            if ($actualCount -eq $ExpectedScenarioCount) {
                $result.CountCheck = 'MATCH'
            }
            else {
                $result.CountCheck = 'MISMATCH'
                $details.Add("Expected $ExpectedScenarioCount Scenario logs; found $actualCount.")
            }
        }
        return $result
    }
    if ($Artifact.Status -ne 'PLAN_READY') {
        return $result
    }
    if ($ExpectedScenarioCountSpecified) {
        $details.Add("Explicit ExpectedScenarioCount $ExpectedScenarioCount is ignored; the Artifact plan is authoritative.")
    }

    $planByPath = [System.Collections.Generic.Dictionary[string, object]]::new([System.StringComparer]::Ordinal)
    foreach ($planned in $Artifact.PlanEntries) {
        $planByPath.Add($planned.RelativePath, $planned)
    }
    $logsByPath = [System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[object]]]::new([System.StringComparer]::Ordinal)
    $sequenceMismatchCount = 0
    $unexpectedCount = 0
    $nonPassCount = 0
    $otherIssueCount = 0

    foreach ($entry in $LogEntries) {
        if (-not $entry.FileNameValid) {
            $otherIssueCount++
            $details.Add("Unknown Scenario log filename format: $($entry.Record.FileName)")
        }
        foreach ($issue in $entry.Record.Issues) {
            $otherIssueCount++
            $details.Add($issue)
        }
        if ($entry.Record.Result -ne 'PASS') {
            $nonPassCount++
            $details.Add("Scenario did not PASS ($($entry.Record.Result)): $($entry.Record.FileName)")
        }
        if ($null -eq $entry.Record.RelativePath) {
            continue
        }
        if (-not $planByPath.ContainsKey($entry.Record.RelativePath)) {
            $unexpectedCount++
            $details.Add("Unexpected Scenario path $($entry.Record.RelativePath): $($entry.Record.FileName)")
            continue
        }
        if ($entry.Record.Sequence -ne $planByPath[$entry.Record.RelativePath].Sequence) {
            $sequenceMismatchCount++
            $details.Add("Sequence mismatch for $($entry.Record.RelativePath): expected $($planByPath[$entry.Record.RelativePath].Sequence), got $($entry.Record.Sequence) in $($entry.Record.FileName).")
        }
        if (-not $logsByPath.ContainsKey($entry.Record.RelativePath)) {
            $logsByPath.Add($entry.Record.RelativePath, [System.Collections.Generic.List[object]]::new())
        }
        $logsByPath[$entry.Record.RelativePath].Add($entry)
    }

    $missingCount = 0
    $duplicateCount = 0
    $matchedCount = 0
    foreach ($planned in $Artifact.PlanEntries) {
        if (-not $logsByPath.ContainsKey($planned.RelativePath)) {
            $missingCount++
            $details.Add("Missing Scenario log for planned path: $($planned.RelativePath)")
            continue
        }
        $matches = $logsByPath[$planned.RelativePath]
        if ($matches.Count -gt 1) {
            $duplicateCount += $matches.Count - 1
            $details.Add("Duplicate Scenario logs for $($planned.RelativePath): $(($matches | ForEach-Object { $_.Record.FileName }) -join ', ')")
            continue
        }
        $match = $matches[0]
        if ($match.FileNameValid -and
            $match.Record.Sequence -eq $planned.Sequence -and
            $match.Record.Result -eq 'PASS' -and
            $match.Record.Issues.Count -eq 0) {
            $matchedCount++
        }
    }

    $result.ExpectedCount = $Artifact.ExpectedScenarioCount
    $result.MatchedCount = $matchedCount
    $result.MissingCount = $missingCount
    $result.DuplicateCount = $duplicateCount
    $result.UnexpectedCount = $unexpectedCount
    $result.SequenceMismatchCount = $sequenceMismatchCount
    $result.NonPassCount = $nonPassCount
    $result.OtherIssueCount = $otherIssueCount
    $result.Status = if ($missingCount -eq 0 -and
        $duplicateCount -eq 0 -and
        $unexpectedCount -eq 0 -and
        $sequenceMismatchCount -eq 0 -and
        $nonPassCount -eq 0 -and
        $otherIssueCount -eq 0 -and
        $matchedCount -eq $Artifact.ExpectedScenarioCount) {
        'PASS'
    }
    else {
        'FAIL'
    }
    return $result
}
