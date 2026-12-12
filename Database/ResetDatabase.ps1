param(
    [string]$ServerInstance = ".\SQLEXPRESS",
    [string]$DatabaseName = "PharmacyManagementDB",
    [string]$Username = "",
    [string]$Password = "",
    [switch]$SkipSeed,
    [switch]$SkipExtendedSeed
)

$ErrorActionPreference = "Stop"

if ($DatabaseName -notmatch '^[A-Za-z0-9_]+$') {
    throw "Tên cơ sở dữ liệu '$DatabaseName' không hợp lệ. Chỉ cho phép chữ cái, chữ số và dấu gạch dưới."
}

$sqlCmdPath = Get-Command sqlcmd -ErrorAction SilentlyContinue
if (-not $sqlCmdPath) {
    throw "Không tìm thấy công cụ 'sqlcmd'. Vui lòng cài đặt SQL Server Command Line Utilities."
}

$schemaFile = Join-Path $PSScriptRoot "01_CreateSchema_3NF.sql"
$seedFile = Join-Path $PSScriptRoot "02_SeedData_120Plus.sql"

if (-not (Test-Path $schemaFile)) {
    throw "Không tìm thấy tệp schema: $schemaFile"
}

$authArgs = @()
if ([string]::IsNullOrWhiteSpace($Username)) {
    $authArgs += "-E"
}
else {
    $authArgs += @("-U", $Username, "-P", $Password)
}

function Invoke-SqlCmdChecked {
    param(
        [string]$Database,
        [string]$Query,
        [string]$InputFile
    )

    $args = @("-S", $ServerInstance, "-d", $Database, "-I", "-b", "-C") + $authArgs
    if (-not [string]::IsNullOrWhiteSpace($InputFile)) {
        $args += @("-f", "65001", "-i", $InputFile)
    }
    elseif (-not [string]::IsNullOrWhiteSpace($Query)) {
        $args += @("-Q", $Query)
    }

    & sqlcmd @args
    if ($LASTEXITCODE -ne 0) {
        throw "Lỗi thực thi sqlcmd trên database '$Database' (mã thoát $LASTEXITCODE)."
    }
}

Write-Host "[1/5] Tái tạo sạch cơ sở dữ liệu '$DatabaseName' trên '$ServerInstance'..." -ForegroundColor Cyan
$recreateSql = @"
IF DB_ID(N'$DatabaseName') IS NOT NULL
BEGIN
    ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$DatabaseName];
END;
CREATE DATABASE [$DatabaseName];
"@
Invoke-SqlCmdChecked -Database "master" -Query $recreateSql

Write-Host "[2/5] Nạp lược đồ 3NF & Indexes từ 01_CreateSchema_3NF.sql..." -ForegroundColor Cyan
Invoke-SqlCmdChecked -Database $DatabaseName -InputFile $schemaFile

if (-not $SkipSeed) {
    if (Test-Path $seedFile) {
        Write-Host "[3/5] Nạp dữ liệu mẫu từ 02_SeedData_120Plus.sql..." -ForegroundColor Cyan
        Invoke-SqlCmdChecked -Database $DatabaseName -InputFile $seedFile
    }
    else {
        Write-Host "[3/5] Chưa có tệp 02_SeedData_120Plus.sql — bỏ qua bước nạp dữ liệu mẫu." -ForegroundColor Yellow
    }
}
else {
    Write-Host "[3/5] Đã bật -SkipSeed — bỏ qua bước nạp dữ liệu mẫu." -ForegroundColor Yellow
}

Write-Host "[4/5] Áp dụng các script migration bổ sung (03–16)..." -ForegroundColor Cyan
$migrationFiles = @(
    "03_AddVietQrSetting.sql",
    "04_AddDrugBarcode.sql",
    "04_AddUserDegree.sql",
    "05_AddSystemSetting.sql",
    "06_AddPharmacyProfileSettings.sql",
    "07_AddInventoryRulesAndUnitConversions.sql",
    "07_AddUserDegreeDetails.sql",
    "08_AddPrintAndPeripheralSettings.sql",
    "08_AddSalesPricingTaxSettings.sql",
    "09_AddSecurityAuditBackupSettings.sql",
    "10_AddGoogleDriveBackupSettings.sql",
    "10_AddWorkShiftManagement.sql",
    "11_UpgradeBranch2Catalog.sql",
    "12_UpgradeCommercialGaps.sql",
    "13_UpgradeWorkShiftCashFlow.sql",
    "16_UpgradeBranch3Inventory.sql"
)
if (-not $SkipSeed -and -not $SkipExtendedSeed) {
    $migrationFiles += @("14_SeedBoundaryTestData.sql", "15_ConvertTabletDrugsToBasePill.sql")
}
foreach ($migration in $migrationFiles) {
    $migrationPath = Join-Path $PSScriptRoot $migration
    if (Test-Path $migrationPath) {
        Write-Host "  -> Đang chạy $migration..." -ForegroundColor DarkCyan
        Invoke-SqlCmdChecked -Database $DatabaseName -InputFile $migrationPath
    }
}

Write-Host "[5/5] Kiểm tra thống kê bảng đã tạo trong '$DatabaseName':" -ForegroundColor Green
$verifySql = @"
SET NOCOUNT ON;
SELECT COUNT(*) AS TotalTables FROM sys.tables;
SELECT name AS TableName FROM sys.tables ORDER BY name;
"@
Invoke-SqlCmdChecked -Database $DatabaseName -Query $verifySql

Write-Host "Hoàn tất tái lập cơ sở dữ liệu '$DatabaseName' thành công!" -ForegroundColor Green
