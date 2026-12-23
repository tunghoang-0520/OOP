# Hệ thống Quản lý Nhà thuốc GPP (BTL MI4090)

Ứng dụng quản lý nhà thuốc 3 tầng (.NET 8 Web API + React/Vite/TypeScript + SQL Server): **TV1** (Kho, Lô FEFO, Nhập/Hủy, Công nợ NCC) và **TV2** (POS, Hóa đơn, Đổi/Trả, Khuyến mãi, Báo cáo).

## Yêu cầu
- **.NET 8 SDK**
- **SQL Server / SQLEXPRESS** (kèm `sqlcmd`)
- **Node.js 18+** (kèm `npm`)

## Chạy nhanh (PowerShell tại thư mục gốc)

**Lần đầu (3 lệnh):**
```powershell
.\Database\ResetDatabase.ps1
npm --prefix src\pharmacy-web install; npm --prefix src\pharmacy-web run build
dotnet run --project src\Pharmacy.WebApi
```
Backend tự dùng cấu hình mặc định `src/Pharmacy.WebApi/appsettings.example.json` (`.\SQLEXPRESS`), phục vụ luôn giao diện tại `http://localhost:5000` và tự mở trình duyệt.

**Các lần sau (1 lệnh):**
```powershell
dotnet run --project src\Pharmacy.WebApi
```

**Gói thực thi đóng sẵn (`package/PharmCarePro-win-x64.zip`):**
Giải nén `package/PharmCarePro-win-x64.zip` và chạy `Start-PharmCarePro.bat` (hoặc `.\Start-PharmCarePro.ps1`), hoặc tự đóng gói lại bằng `.\BuildRelease.ps1`.

**Tùy chọn:**
- SQL instance khác `.\SQLEXPRESS`: chạy `.\Database\ResetDatabase.ps1 -ServerInstance "<instance>"`, copy `appsettings.example.json` thành `appsettings.json` và sửa `ConnectionStrings:PharmacyDb`.
- Dev Frontend (Hot Reload): `npm --prefix src\pharmacy-web run dev` → `http://localhost:5173`.
- Đổi cổng / tắt tự mở trình duyệt: đặt `ASPNETCORE_URLS` hoặc `PHARMACY_NO_BROWSER=1`.

## Cơ sở dữ liệu (`Database/`)
`01_CreateSchema_3NF.sql` · `02_SeedData_120Plus.sql` · `03_AddInventoryRulesAndUnitConversions.sql` · `04_SeedBoundaryTestData.sql` · `05_ConvertTabletDrugsToBasePill.sql` · `ResetDatabase.ps1` (17 bảng).

## Tài khoản mẫu (`dbo.[User]`)
| Username | Vai trò | Trạng thái |
| :--- | :--- | :--- |
| `admin` | Quản trị viên (`Role = 1`) | Hoạt động |
| `kho01` | Thủ kho (`Role = 2`) | Hoạt động |
| `banhang01`, `banhang02` | Dược sĩ / Bán hàng (`Role = 3`) | Hoạt động |
| `nv_nghi` | Dược sĩ / Bán hàng (`Role = 3`) | Đã khóa (`IsActive = 0`) |

*Mật khẩu được lưu dạng hash `PBKDF2-SHA256` trong `Database/02_SeedData_120Plus.sql`.*

## Kiểm thử
```powershell
dotnet test
```
