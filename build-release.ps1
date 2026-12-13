[CmdletBinding()]
param(
    [switch]$SkipTests,
    [switch]$SkipSmokeTest,
    [ValidatePattern('^\d+\.\d+\.\d+([-.+][0-9A-Za-z.-]+)?$')]
    [string]$Version = '0.3.1',
    [string]$SigningCertificateThumbprint,
    [string]$TimestampServer = 'http://timestamp.digicert.com'
)

$ErrorActionPreference = 'Stop'

$repoRoot = $PSScriptRoot
$solution = Join-Path $repoRoot 'src\DevToolsCurator.slnx'
$appProject = Join-Path $repoRoot 'src\DevToolsCurator.App\DevToolsCurator.App.csproj'
$testsProject = Join-Path $repoRoot 'src\DevToolsCurator.Tests\DevToolsCurator.Tests.csproj'
$releaseParent = Join-Path $repoRoot 'release'
$releaseRoot = Join-Path $repoRoot 'release\ThePantry'
$publishDir = Join-Path $releaseParent '.publish-temp-ThePantry'
$exePath = Join-Path $releaseRoot 'ThePantry.exe'

function Resolve-DotNet {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    $defaultPath = 'C:\Program Files\dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $defaultPath) {
        return $defaultPath
    }

    throw 'The .NET SDK was not found. Install the .NET SDK, then rerun build-release.ps1.'
}

function Assert-UnderRepo {
    param([Parameter(Mandatory)] [string]$Path)
    $resolvedRoot = [System.IO.Path]::GetFullPath($repoRoot).TrimEnd([char]92, [char]47) + [System.IO.Path]::DirectorySeparatorChar
    $resolvedPath = [System.IO.Path]::GetFullPath($Path)
    if (-not $resolvedPath.StartsWith($resolvedRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to operate outside repo: $resolvedPath"
    }
}

$dotnet = Resolve-DotNet
Assert-UnderRepo -Path $releaseRoot

Get-Process -Name ThePantry -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and ([System.IO.Path]::GetFullPath($_.Path)).Equals([System.IO.Path]::GetFullPath($exePath), [System.StringComparison]::OrdinalIgnoreCase) } |
    Stop-Process -Force

Write-Host "Using .NET SDK: $dotnet"
& $dotnet --info | Out-Host

Write-Host 'Restoring solution...'
& $dotnet restore $solution

Write-Host 'Building Release...'
& $dotnet build $solution -c Release --no-restore /p:Version=$Version

if (-not $SkipTests) {
    Write-Host 'Running regression tests...'
    & $dotnet run --project $testsProject -c Release --no-build
}

if (Test-Path -LiteralPath $releaseRoot) {
    Assert-UnderRepo -Path $releaseRoot
    Remove-Item -LiteralPath $releaseRoot -Recurse -Force
}

if (Test-Path -LiteralPath $publishDir) {
    Assert-UnderRepo -Path $publishDir
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $releaseRoot | Out-Null
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

Write-Host 'Publishing self-contained win-x64 single-file EXE...'
& $dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o $publishDir `
    /p:PublishSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true `
    /p:EnableCompressionInSingleFile=true `
    /p:Version=$Version

$publishedExe = Join-Path $publishDir 'ThePantry.exe'
if (-not (Test-Path -LiteralPath $publishedExe)) {
    throw "Publish did not create $publishedExe"
}

Move-Item -LiteralPath $publishedExe -Destination $exePath -Force
Remove-Item -LiteralPath $publishDir -Recurse -Force

$catalogPath = Join-Path $repoRoot 'tool_catalog.json'
if (Test-Path -LiteralPath $catalogPath) {
    Copy-Item -LiteralPath $catalogPath -Destination (Join-Path $releaseRoot 'tool_catalog.json') -Force
}

$configPath = Join-Path $repoRoot 'config.json'
if (Test-Path -LiteralPath $configPath) {
    Copy-Item -LiteralPath $configPath -Destination (Join-Path $releaseRoot 'config.default.json') -Force
}

@"
The Pantry
===========

Version: $Version

Double-click ThePantry.exe to launch the Windows developer environment curator.

Runtime behavior:
- By default, The Pantry stores config in %AppData%\ThePantry\config.json.
- Reports are written to %AppData%\ThePantry\reports.
- Cache files are written to %LocalAppData%\ThePantry\cache.
- Portable mode is enabled only when config.json, reports, cache, .portable, or ThePantry.portable exists next to ThePantry.exe.
- tool_catalog.json next to ThePantry.exe can override the embedded catalog. If it is missing or invalid, The Pantry uses the embedded default catalog and still opens.

No command prompt is required for normal use.
"@ | Set-Content -LiteralPath (Join-Path $releaseRoot 'README_RUN.txt') -Encoding UTF8

$signed = $false
if (-not [string]::IsNullOrWhiteSpace($SigningCertificateThumbprint)) {
    $normalizedThumbprint = $SigningCertificateThumbprint.Replace(' ', '')
    $certificate = Get-ChildItem -Path Cert:\CurrentUser\My, Cert:\LocalMachine\My |
        Where-Object { $_.Thumbprint -eq $normalizedThumbprint -and $_.HasPrivateKey } |
        Select-Object -First 1
    if (-not $certificate) {
        throw "Signing certificate with thumbprint $normalizedThumbprint and a private key was not found."
    }

    Write-Host "Signing ThePantry.exe with certificate $normalizedThumbprint..."
    $signature = Set-AuthenticodeSignature `
        -FilePath $exePath `
        -Certificate $certificate `
        -HashAlgorithm SHA256 `
        -TimestampServer $TimestampServer
    if ($signature.Status -ne 'Valid') {
        throw "Authenticode signing failed: $($signature.StatusMessage)"
    }
    $signed = $true
}

$sourceCommit = 'unversioned'
$sourceDirty = $null
if (Test-Path -LiteralPath (Join-Path $repoRoot '.git')) {
    $commitCount = [int](& git -C $repoRoot rev-list --count --all)
    if ($commitCount -gt 0) {
        $sourceCommit = (& git -C $repoRoot rev-parse HEAD).Trim()
    } else {
        $sourceCommit = 'uncommitted'
    }
    $sourceDirty = @(& git -C $repoRoot status --porcelain).Count -gt 0
}

$exeHash = (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash.ToLowerInvariant()
$sdkVersion = (& $dotnet --version).Trim()
$metadata = [ordered]@{
    product = 'The Pantry'
    version = $Version
    built_at_utc = [DateTimeOffset]::UtcNow.ToString('O')
    source_commit = $sourceCommit
    source_dirty = $sourceDirty
    dotnet_sdk = $sdkVersion
    runtime_identifier = 'win-x64'
    self_contained = $true
    signed = $signed
    sha256 = $exeHash
}
$metadata | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $releaseRoot 'build-metadata.json') -Encoding UTF8
"$exeHash *ThePantry.exe" | Set-Content -LiteralPath (Join-Path $releaseRoot 'SHA256SUMS') -Encoding ascii

if (-not $SkipSmokeTest) {
    Write-Host 'Running published EXE smoke test...'
    & $exePath --smoke-test
    if ($LASTEXITCODE -ne 0) {
        throw "Published smoke test failed with exit code $LASTEXITCODE"
    }

    Write-Host 'Running published EXE contract self-check...'
    & $exePath --contract-self-check
    if ($LASTEXITCODE -ne 0) {
        throw "Published contract self-check failed with exit code $LASTEXITCODE"
    }
}

$portableZip = Join-Path $releaseParent 'ThePantry-Portable-win-x64.zip'
$portableStage = Join-Path $releaseParent ('.portable-stage-' + [Guid]::NewGuid().ToString('N'))
$portableRoot = Join-Path $portableStage 'ThePantry-Portable'
$stagedZip = Join-Path $portableStage 'portable.zip'
Assert-UnderRepo -Path $portableStage
try {
    New-Item -ItemType Directory -Path $portableRoot -Force | Out-Null
    foreach ($name in 'ThePantry.exe', 'tool_catalog.json', 'config.default.json', 'build-metadata.json', 'SHA256SUMS') {
        Copy-Item -LiteralPath (Join-Path $releaseRoot $name) -Destination $portableRoot
    }
    New-Item -ItemType File -Path (Join-Path $portableRoot 'ThePantry.portable') | Out-Null
    @"
The Pantry Portable
===================

Version: $Version
Build signed: $signed

Extract the entire ThePantry-Portable folder to a writable USB drive.
Double-click ThePantry.exe from that folder. Keep ThePantry.portable beside it.

The Pantry stores config.json, theme.txt, reports, and cache in this folder.
Use Save Profile to put a portable setup snapshot here as well.
Keep private reports and profiles out of anything you share publicly.

Applications installed through The Pantry still install on the current PC.
Package downloads need WinGet or access to the publisher's website.
"@ | Set-Content -LiteralPath (Join-Path $portableRoot 'README_RUN.txt') -Encoding UTF8

    Compress-Archive -LiteralPath $portableRoot -DestinationPath $stagedZip
    Move-Item -LiteralPath $stagedZip -Destination $portableZip -Force
}
finally {
    if (Test-Path -LiteralPath $portableStage) {
        Remove-Item -LiteralPath $portableStage -Recurse -Force
    }
}

Write-Host ''
Write-Host "Release ready: $exePath"
Write-Host "USB archive ready: $portableZip"
