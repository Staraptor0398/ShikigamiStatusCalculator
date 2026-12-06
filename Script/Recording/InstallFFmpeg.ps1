param(
    [string]$SevenZipPath = (Join-Path $PSScriptRoot '../../Tools/7za.exe'),
    [string]$DestinationDirectory = (Join-Path $PSScriptRoot '../../Tools/FFmpeg'),
    [string]$WorkDirectory = (Join-Path $PSScriptRoot '../Result/FFmpegInstall')
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$ffmpegUrl = 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.7z'
$expectedArchiveHash = '835B9A733445BA7A56A37A26CF7BDE84E2F3CE7DA2A8EC984276BB2ABB1B922C'
$expectedArchiveSize = 36671021
$expectedExecutableHash = 'ED8F66CB877087A96F5BBB40A2944F0E764F2AD8870D5CB647360D912E62BC07'
$expectedVersionPattern = '^ffmpeg version 9\.1-essentials_build-www\.gyan\.dev(?:\s|$)'

if (-not (Test-Path -LiteralPath $SevenZipPath -PathType Leaf)) {
    throw "7za.exe was not found: $SevenZipPath"
}
$sevenZip = (Resolve-Path -LiteralPath $SevenZipPath).Path

New-Item -ItemType Directory -Force -Path $DestinationDirectory | Out-Null
New-Item -ItemType Directory -Force -Path $WorkDirectory | Out-Null
$destination = (Resolve-Path -LiteralPath $DestinationDirectory).Path
$workRoot = (Resolve-Path -LiteralPath $WorkDirectory).Path

$installationId = [guid]::NewGuid().ToString('N')
$installationDirectory = Join-Path $workRoot "Install_$installationId"
$archivePath = Join-Path $installationDirectory 'ffmpeg.7z'
$extractDirectory = Join-Path $installationDirectory 'Extracted'
$installedFFmpeg = Join-Path $destination 'ffmpeg.exe'
$stagedFFmpeg = Join-Path $destination "ffmpeg.$installationId.exe"

$totalTimer = [System.Diagnostics.Stopwatch]::StartNew()
$stageTimer = [System.Diagnostics.Stopwatch]::new()

try {
    New-Item -ItemType Directory -Path $installationDirectory | Out-Null
    New-Item -ItemType Directory -Path $extractDirectory | Out-Null

    Write-Host "Downloading FFmpeg: $ffmpegUrl"
    $stageTimer.Start()
    Invoke-WebRequest -Uri $ffmpegUrl -OutFile $archivePath -UseBasicParsing -TimeoutSec 120
    $stageTimer.Stop()
    Write-Host ('[Timing] FFmpegDownload: {0:N2} ms' -f $stageTimer.Elapsed.TotalMilliseconds)

    $stageTimer.Restart()
    $archiveSize = (Get-Item -LiteralPath $archivePath).Length
    if ($archiveSize -ne $expectedArchiveSize) {
        throw "FFmpeg archive size mismatch: expected $expectedArchiveSize bytes, got $archiveSize bytes."
    }
    $archiveHash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
    if (-not [string]::Equals($archiveHash, $expectedArchiveHash, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "FFmpeg archive SHA256 mismatch: expected $expectedArchiveHash, got $archiveHash."
    }
    $stageTimer.Stop()
    Write-Host ('[Timing] FFmpegArchiveVerification: {0:N2} ms' -f $stageTimer.Elapsed.TotalMilliseconds)

    $stageTimer.Restart()
    $extractArguments = @('e', $archivePath, "-o$extractDirectory", '-y', '-r', 'ffmpeg.exe')
    & $sevenZip @extractArguments
    $extractExitCode = $LASTEXITCODE
    if ($extractExitCode -ne 0) {
        throw "FFmpeg extraction failed. ExitCode=$extractExitCode"
    }
    $extractedFFmpeg = Join-Path $extractDirectory 'ffmpeg.exe'
    if (-not (Test-Path -LiteralPath $extractedFFmpeg -PathType Leaf)) {
        throw 'ffmpeg.exe was not found in the extracted files.'
    }
    $stageTimer.Stop()
    Write-Host ('[Timing] FFmpegExtraction: {0:N2} ms' -f $stageTimer.Elapsed.TotalMilliseconds)

    # Verify the staged executable before replacing an existing installation.
    $stageTimer.Restart()
    Copy-Item -LiteralPath $extractedFFmpeg -Destination $stagedFFmpeg
    $executableHash = (Get-FileHash -LiteralPath $stagedFFmpeg -Algorithm SHA256).Hash
    if (-not [string]::Equals($executableHash, $expectedExecutableHash, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "FFmpeg executable SHA256 mismatch: expected $expectedExecutableHash, got $executableHash."
    }
    $versionOutput = @(& $stagedFFmpeg -version)
    $versionExitCode = $LASTEXITCODE
    if ($versionExitCode -ne 0 -or $versionOutput.Count -eq 0 -or $versionOutput[0] -cnotmatch $expectedVersionPattern) {
        throw "FFmpeg version verification failed. ExitCode=$versionExitCode"
    }
    Write-Host $versionOutput[0]
    $stageTimer.Stop()
    Write-Host ('[Timing] FFmpegExecutableVerification: {0:N2} ms' -f $stageTimer.Elapsed.TotalMilliseconds)

    $stageTimer.Restart()
    if ([System.IO.File]::Exists($installedFFmpeg)) {
        [System.IO.File]::Replace($stagedFFmpeg, $installedFFmpeg, [NullString]::Value)
    }
    else {
        [System.IO.File]::Move($stagedFFmpeg, $installedFFmpeg)
    }
    $stageTimer.Stop()
    Write-Host ('[Timing] FFmpegPlacement: {0:N2} ms' -f $stageTimer.Elapsed.TotalMilliseconds)
    Write-Host "FFmpeg installation completed: $installedFFmpeg"
}
finally {
    # Only remove files and directories owned by this invocation.
    try {
        if (Test-Path -LiteralPath $stagedFFmpeg) {
            Remove-Item -LiteralPath $stagedFFmpeg -Force
        }
    }
    catch {
        Write-Warning "Could not remove staged FFmpeg: $($_.Exception.Message)"
    }
    try {
        if (Test-Path -LiteralPath $installationDirectory) {
            Remove-Item -LiteralPath $installationDirectory -Recurse -Force
        }
    }
    catch {
        Write-Warning "Could not remove FFmpeg installation files: $($_.Exception.Message)"
    }
    $totalTimer.Stop()
    Write-Host ('[Timing] FFmpegInstall: {0:N2} ms' -f $totalTimer.Elapsed.TotalMilliseconds)
}
