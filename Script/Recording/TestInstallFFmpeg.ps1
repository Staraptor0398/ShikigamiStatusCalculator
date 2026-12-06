param(
    [string]$VerifiedFFmpegPath = (Join-Path $PSScriptRoot '../Result/FFmpegInstallTest/ffmpeg.exe')
)

$ErrorActionPreference = 'Stop'
if (Test-Path Variable:PSNativeCommandUseErrorActionPreference) {
    $PSNativeCommandUseErrorActionPreference = $false
}
$installerPath = Join-Path $PSScriptRoot 'InstallFFmpeg.ps1'
$fixtureExecutableHash = 'ED8F66CB877087A96F5BBB40A2944F0E764F2AD8870D5CB647360D912E62BC07'
$fixtureArchiveHash = '835B9A733445BA7A56A37A26CF7BDE84E2F3CE7DA2A8EC984276BB2ABB1B922C'
$fixtureArchiveSize = 36671021

if (-not (Test-Path -LiteralPath $installerPath -PathType Leaf)) {
    throw "Installer not found: $installerPath"
}
if (-not (Test-Path -LiteralPath $VerifiedFFmpegPath -PathType Leaf)) {
    throw "Verified FFmpeg not found: $VerifiedFFmpegPath. Run the real installer first."
}
$verifiedExecutable = (Resolve-Path -LiteralPath $VerifiedFFmpegPath).Path
$actualHash = (Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $verifiedExecutable -Algorithm SHA256).Hash
if ($actualHash -ne $fixtureExecutableHash) {
    throw 'The fixture FFmpeg executable does not match the pinned build.'
}

$resultRoot = Join-Path $PSScriptRoot '../Result/FFmpegInstallerTests'
New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null
$resultRoot = (Resolve-Path -LiteralPath $resultRoot).Path
$fixtureRoot = Join-Path $resultRoot ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixtureRoot | Out-Null
$reportPath = Join-Path $fixtureRoot 'TestReport.txt'
$report = [System.Collections.Generic.List[string]]::new()
$passed = 0
$failed = 0

function Write-TestResult([string]$Text) {
    $report.Add($Text)
    Write-Host $Text
}

function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}

# The production script is invoked unchanged in a child scope. These two
# command doubles isolate network access and the archive hash only.
function Invoke-WebRequest {
    param([string]$Uri, [string]$OutFile, [switch]$UseBasicParsing, [int]$TimeoutSec)

    Assert-True ($Uri -ceq 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.7z') 'Unexpected download URL.'
    if ($caseMode -eq 'DownloadFailure') {
        [System.IO.File]::WriteAllText($OutFile, 'partial download')
        throw 'Injected download failure.'
    }
    $stream = [System.IO.File]::Open($OutFile, [System.IO.FileMode]::CreateNew)
    try {
        $length = if ($caseMode -eq 'ArchiveSize') { 1 } else { $fixtureArchiveSize }
        $stream.SetLength($length)
    }
    finally {
        $stream.Dispose()
    }
}

function Get-FileHash {
    param([string]$LiteralPath, [string]$Algorithm)

    if ([System.IO.Path]::GetFileName($LiteralPath) -ceq 'ffmpeg.7z') {
        $hash = if ($caseMode -eq 'ArchiveHash') { '0' * 64 } else { $fixtureArchiveHash }
        return [pscustomobject]@{ Hash = $hash }
    }
    if ($caseMode -eq 'VersionFailure') {
        # Allow the deliberately wrong executable to reach the version check.
        return [pscustomobject]@{ Hash = $fixtureExecutableHash }
    }
    return (Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $LiteralPath -Algorithm $Algorithm)
}

function Invoke-TestCase {
    param(
        [string]$Name,
        [string]$Mode,
        [bool]$Existing,
        [string]$ExpectedError = ''
    )

    $caseMode = $Mode
    $caseDirectory = Join-Path $fixtureRoot $Name
    $destination = Join-Path $caseDirectory 'Destination with spaces'
    $work = Join-Path $caseDirectory 'Work with spaces'
    $sevenZip = Join-Path $caseDirectory 'extract-fixture.cmd'
    $installed = Join-Path $destination 'ffmpeg.exe'
    $sentinel = Join-Path $destination 'unrelated.txt'
    $workSentinel = Join-Path $work 'unrelated.txt'
    $oldContent = 'existing installation sentinel'
    $oldHash = $null
    $lock = $null
    try {
        New-Item -ItemType Directory -Force -Path $destination, $work | Out-Null
        [System.IO.File]::WriteAllText($sentinel, 'keep destination')
        [System.IO.File]::WriteAllText($workSentinel, 'keep work')
        if ($Existing) {
            [System.IO.File]::WriteAllText($installed, $oldContent)
            $oldHash = (Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash
        }

        # A local native command double for 7za. It receives the real installer
        # arguments, checks the extraction contract, and creates only the fixture.
        $batch = @'
@echo off
setlocal DisableDelayedExpansion
if not "%~1"=="e" exit /b 91
if not exist "%~2" exit /b 92
set "output=%~3"
if not "%output:~0,2%"=="-o" exit /b 93
set "output=%output:~2%"
if not "%~4"=="-y" exit /b 94
if not "%~5"=="-r" exit /b 95
if not "%~6"=="ffmpeg.exe" exit /b 96
if not "%~7"=="" exit /b 97
if "%FFMPEG_TEST_MODE%"=="ExtractFailure" exit /b 7
if "%FFMPEG_TEST_MODE%"=="MissingExecutable" exit /b 0
if "%FFMPEG_TEST_MODE%"=="ExecutableHash" (
    echo invalid executable>"%output%\ffmpeg.exe"
    exit /b 0
)
copy /y "%FFMPEG_TEST_SOURCE%" "%output%\ffmpeg.exe" >nul
exit /b %errorlevel%
'@
        if ($Mode -ne 'MissingTool') {
            [System.IO.File]::WriteAllText($sevenZip, $batch, [System.Text.Encoding]::ASCII)
        }
        $env:FFMPEG_TEST_MODE = $Mode
        $env:FFMPEG_TEST_SOURCE = if ($Mode -eq 'VersionFailure') {
            Join-Path $env:SystemRoot 'System32/where.exe'
        }
        else { $verifiedExecutable }
        if ($Mode -eq 'PlacementFailure') {
            $lock = [System.IO.File]::Open($installed, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::None)
        }

        $caught = $null
        try {
            & $installerPath -SevenZipPath $sevenZip -DestinationDirectory $destination -WorkDirectory $work *> (Join-Path $caseDirectory 'InstallerOutput.txt')
        }
        catch { $caught = $_ }
        finally {
            if ($null -ne $lock) { $lock.Dispose(); $lock = $null }
        }
        if ([string]::IsNullOrEmpty($ExpectedError)) {
            if ($null -ne $caught) { throw $caught }
            Assert-True (Test-Path -LiteralPath $installed -PathType Leaf) 'Installed executable is missing.'
            $hash = (Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash
            Assert-True ($hash -eq $fixtureExecutableHash) 'Installed executable hash does not match.'
        }
        else {
            Assert-True ($null -ne $caught) 'Expected installation failure, but installation succeeded.'
            if ($Mode -eq 'PlacementFailure') {
                $outputText = Get-Content -LiteralPath (Join-Path $caseDirectory 'InstallerOutput.txt') -Raw
                Assert-True ($outputText -match '\[Timing\] FFmpegExecutableVerification:') 'Failure occurred before placement.'
            }
            if ($ExpectedError -ne '*') {
                Assert-True ($caught.Exception.Message -like "*$ExpectedError*") "Unexpected error: $($caught.Exception.Message)"
            }
            if ($Existing) {
                Assert-True (Test-Path -LiteralPath $installed -PathType Leaf) 'Existing installation was removed.'
                $hash = (Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash
                Assert-True ($hash -eq $oldHash) 'Existing installation was modified.'
            }
            else {
                Assert-True (-not (Test-Path -LiteralPath $installed)) 'Failed installation left a destination executable.'
            }
        }
        Assert-True ([System.IO.File]::ReadAllText($sentinel) -ceq 'keep destination') 'Unrelated destination file changed.'
        Assert-True ([System.IO.File]::ReadAllText($workSentinel) -ceq 'keep work') 'Unrelated work file changed.'
        $staged = @(Get-ChildItem -LiteralPath $destination -File -Filter 'ffmpeg.*.exe')
        $remaining = @(Get-ChildItem -LiteralPath $work -Directory -Filter 'Install_*')
        Assert-True ($staged.Count -eq 0) 'Staged executable was not removed.'
        Assert-True ($remaining.Count -eq 0) 'Installation work directory was not removed.'
        $script:passed++
        Write-TestResult "PASS: $Name"
    }
    catch {
        $script:failed++
        Write-TestResult "FAIL: ${Name}: $($_.Exception.Message)"
    }
    finally {
        if ($null -ne $lock) { $lock.Dispose() }
        # Preserve the case's textual log; discard only test-owned binary data.
        foreach ($path in @($destination, $work)) {
            if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
        }
        if (Test-Path -LiteralPath $sevenZip) { Remove-Item -LiteralPath $sevenZip -Force }
    }
}

$previousMode = $env:FFMPEG_TEST_MODE
$previousSource = $env:FFMPEG_TEST_SOURCE
try {
    Write-TestResult "PowerShell: $($PSVersionTable.PSVersion) ($($PSVersionTable.PSEdition))"
    Write-TestResult 'Offline installer tests: download and archive hash are simulated; extractor is a local command double.'
    Invoke-TestCase -Name 'FreshInstallation' -Mode 'Success' -Existing $false
    Invoke-TestCase -Name 'ReplaceExistingInstallation' -Mode 'Success' -Existing $true
    Invoke-TestCase -Name 'MissingExtractionTool' -Mode 'MissingTool' -Existing $true -ExpectedError '7za.exe was not found'
    Invoke-TestCase -Name 'DownloadFailure' -Mode 'DownloadFailure' -Existing $true -ExpectedError 'Injected download failure'
    Invoke-TestCase -Name 'WrongArchiveSize' -Mode 'ArchiveSize' -Existing $true -ExpectedError 'archive size mismatch'
    Invoke-TestCase -Name 'WrongArchiveHash' -Mode 'ArchiveHash' -Existing $true -ExpectedError 'archive SHA256 mismatch'
    Invoke-TestCase -Name 'ExtractionFailure' -Mode 'ExtractFailure' -Existing $true -ExpectedError 'extraction failed'
    Invoke-TestCase -Name 'MissingExtractedExecutable' -Mode 'MissingExecutable' -Existing $true -ExpectedError 'ffmpeg.exe was not found in the extracted files'
    Invoke-TestCase -Name 'WrongExecutableHash' -Mode 'ExecutableHash' -Existing $true -ExpectedError 'executable SHA256 mismatch'
    Invoke-TestCase -Name 'VersionVerificationFailure' -Mode 'VersionFailure' -Existing $true -ExpectedError 'version verification failed'
    Invoke-TestCase -Name 'LockedDestination' -Mode 'PlacementFailure' -Existing $true -ExpectedError '*'
    Invoke-TestCase -Name 'FreshInstallationFailure' -Mode 'ExecutableHash' -Existing $false -ExpectedError 'executable SHA256 mismatch'
}
finally {
    $env:FFMPEG_TEST_MODE = $previousMode
    $env:FFMPEG_TEST_SOURCE = $previousSource
    Write-TestResult "Total: $($passed + $failed); PASS: $passed; FAIL: $failed"
    [System.IO.File]::WriteAllLines($reportPath, $report.ToArray(), [System.Text.UTF8Encoding]::new($false))
    Write-Host "Report: $reportPath"
}
if ($failed -gt 0) { exit 1 }
exit 0
