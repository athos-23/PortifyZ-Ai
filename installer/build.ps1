# Script di packaging locale (opzionale). Su CI, è la pipeline build.yml a occuparsi di tutto.
# Uso:
#   pwsh installer/build.ps1 -Version 1.0.0 -PublishDir ..\artifacts\win-x64

[CmdletBinding()]
param(
    [string]$Version = "1.0.0",
    [string]$PublishDir = "..\artifacts\win-x64",
    [string]$OutputMsi = "..\artifacts\Portify-$Version.msi"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$wxs = Join-Path $PSScriptRoot "Portify.wxs"

Write-Host "Building Portify installer v$Version"
Write-Host "  PublishDir: $PublishDir"
Write-Host "  Output:     $OutputMsi"

# 1) Verifica WiX
$wix = Get-Command wix -ErrorAction SilentlyContinue
if (-not $wix) {
    Write-Error "WiX v4 CLI non trovato. Installa con: dotnet tool install -g wix"
    exit 1
}

# 2) Variabili per WiX
$publishAbs = (Resolve-Path $PublishDir).Path
& wix build $wxs -o $OutputMsi -d "Version=$Version" -d "PublishDir=$publishAbs\"
if ($LASTEXITCODE -ne 0) {
    Write-Error "WiX build fallita."
    exit $LASTEXITCODE
}

Write-Host "OK: $OutputMsi"
