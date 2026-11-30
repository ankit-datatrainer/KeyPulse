# Builds dist\KeyPulse.exe and dist\KeyPulseSetup.exe.
#
# Default: small "framework-dependent" builds (about 1 MB each). They use the .NET 10 Desktop
# Runtime already installed on the PC; if it is missing, Windows offers the download on first run.
#
# -SelfContained: bundles the whole .NET runtime into each exe (about 75 MB app, 150 MB installer)
# so it runs on a PC with nothing installed.
param(
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$selfContainedArg = if ($SelfContained) { "true" } else { "false" }
$flavour = if ($SelfContained) { "self-contained" } else { "framework-dependent" }

$publishArgs = @(
    "-c", "Release",
    "-r", "win-x64",
    "-p:SelfContained=$selfContainedArg",
    "-p:PublishSingleFile=true",
    "-p:DebugType=none",
    "-p:DebugSymbols=false",
    # The win-x64 single-file publish adds SDK-only build packages to the restore graph.
    # Record that graph in obj\ instead of rewriting the committed packages.lock.json files,
    # which CI checks with a normal locked restore.
    "-p:NuGetLockFilePath=obj\packages.publish.lock.json",
    "-p:RestoreLockedMode=false"
)
if ($SelfContained) {
    $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"
    $publishArgs += "-p:EnableCompressionInSingleFile=true"
}

Write-Host "1/5 Running automated unit tests..." -ForegroundColor Cyan
dotnet test tests/KeyPulse.Core.Tests/KeyPulse.Core.Tests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Unit tests failed." }

Write-Host "2/5 Publishing $flavour KeyPulse.exe (win-x64)..." -ForegroundColor Cyan
$payloadDir = Join-Path $root "src\KeyPulse.Installer\Payload"
if (Test-Path $payloadDir) { Remove-Item $payloadDir -Recurse -Force }
dotnet publish src/KeyPulse.App/KeyPulse.App.csproj @publishArgs -o $payloadDir
if ($LASTEXITCODE -ne 0) { throw "Publishing KeyPulse.exe failed." }

$distDir = Join-Path $root "dist"
if (-not (Test-Path $distDir)) { New-Item -ItemType Directory -Path $distDir -Force | Out-Null }
Copy-Item (Join-Path $payloadDir "KeyPulse.exe") (Join-Path $distDir "KeyPulse.exe") -Force

Write-Host "3/5 Publishing $flavour KeyPulseSetup.exe (with embedded KeyPulse.exe)..." -ForegroundColor Cyan
$installerOut = Join-Path $root "artifacts\installer"
if (Test-Path $installerOut) { Remove-Item $installerOut -Recurse -Force }
dotnet publish src/KeyPulse.Installer/KeyPulse.Installer.csproj @publishArgs -o $installerOut
if ($LASTEXITCODE -ne 0) { throw "Publishing KeyPulseSetup.exe failed." }

Copy-Item (Join-Path $installerOut "KeyPulseSetup.exe") (Join-Path $distDir "KeyPulseSetup.exe") -Force

Write-Host "4/5 Creating helper scripts..." -ForegroundColor Cyan
$cmdContent = "@echo off`r`nstart `"`" `"%~dp0KeyPulseSetup.exe`"`r`n"
Set-Content -Path (Join-Path $distDir "Install-KeyPulse.cmd") -Value $cmdContent -Encoding ASCII

Write-Host "5/5 Build complete ($flavour)." -ForegroundColor Green
Get-ChildItem $distDir | Select-Object Name, @{ Name = "SizeMB"; Expression = { [math]::Round($_.Length / 1MB, 2) } }, LastWriteTime
