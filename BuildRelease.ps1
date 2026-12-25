param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "package\PharmCarePro",
    [string]$ZipPath = "package\PharmCarePro-win-x64.zip"
)

$ErrorActionPreference = "Stop"

Write-Host "1. Building frontend (React + Vite)..." -ForegroundColor Cyan
npm --prefix src\pharmacy-web run build
if ($LASTEXITCODE -ne 0) {
    throw "Frontend build failed with exit code $LASTEXITCODE."
}

Write-Host "2. Publishing NhaThuoc.WebApi ($Configuration)..." -ForegroundColor Cyan
if (Test-Path $OutputDir) {
    Remove-Item -Recurse -Force $OutputDir
}
dotnet publish src\NhaThuoc.WebApi\NhaThuoc.WebApi.csproj -c $Configuration --no-self-contained -o $OutputDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

# Remove local appsettings.json if copied; keep appsettings.example.json as template
$localAppSettings = Join-Path $OutputDir "appsettings.json"
if (Test-Path $localAppSettings) {
    Remove-Item -Force $localAppSettings
}

# Create 1-click launcher scripts inside release folder
$psLauncher = @'
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
if (-not (Test-Path "appsettings.json") -and (Test-Path "appsettings.example.json")) {
    Copy-Item "appsettings.example.json" "appsettings.json"
    Write-Host "Created appsettings.json from appsettings.example.json" -ForegroundColor Yellow
}
Write-Host "Starting PharmCare Pro at http://localhost:5000 ..." -ForegroundColor Green
dotnet --roll-forward LatestMajor NhaThuoc.WebApi.dll
'@
Set-Content -Path (Join-Path $OutputDir "Start-PharmCarePro.ps1") -Value $psLauncher -Encoding UTF8

$batLauncher = @'
@echo off
cd /d "%~dp0"
if not exist "appsettings.json" if exist "appsettings.example.json" copy /Y "appsettings.example.json" "appsettings.json" >nul
echo Starting PharmCare Pro at http://localhost:5000 ...
dotnet --roll-forward LatestMajor NhaThuoc.WebApi.dll
pause
'@
Set-Content -Path (Join-Path $OutputDir "Start-PharmCarePro.bat") -Value $batLauncher -Encoding ASCII

Write-Host "3. Creating archive $ZipPath ..." -ForegroundColor Cyan
$zipParent = Split-Path -Path $ZipPath -Parent
if (-not [string]::IsNullOrWhiteSpace($zipParent) -and -not (Test-Path $zipParent)) {
    New-Item -ItemType Directory -Path $zipParent -Force | Out-Null
}
if (Test-Path $ZipPath) {
    Remove-Item -Force $ZipPath
}
Compress-Archive -Path "$OutputDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal
Write-Host "Done! Release package: $ZipPath" -ForegroundColor Green
