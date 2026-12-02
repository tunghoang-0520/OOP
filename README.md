# Hệ Thống Quản Lý Nhà Thuốc Chuẩn GPP (`PharmacyManagement` — PharmCare Pro)

> **Đồ án Lập trình Hướng đối tượng (OOP — MI4090)** · Kiến trúc **3-Layer + Modular Monolith** (**.NET 8 ASP.NET Core Web API + React 19 TypeScript + SQL Server**)

![Giao diện PharmCare Pro Dashboard](docs/slide/figures/ui_dashboard.png)

## Tổng quan nhanh

| Hạng mục | Chỉ số & Hiện trạng thực tế |
| :--- | :--- |
| **Mức độ hoàn thiện (`BFD.pdf`)** | **18 / 18** chức năng lá (`100% DONE`), **15** quy tắc nghiệp vụ (`BR01–BR15`) |
| **Kiến trúc & Mẫu thiết kế** | **3-Layer + Modular Monolith**, **4 GoF Patterns** đủ 3 nhóm (*Factory Method*, *Facade*, *Strategy*, *Observer*) + Cross-Module LSP |
| **Backend & API** | **.NET 8**, `17` Controllers (Cookie Auth PBKDF2, RBAC 3 vai trò, SSE Realtime, Ca làm việc & Cấu hình hệ thống), Build Debug & Release **0 Warning / 0 Error** |
| **Frontend SPA** | **React 19 + TypeScript + Tailwind CSS v4** (*Stitch Clinical Clarity*, **22 màn hình**, 100% Offline `@fontsource` + `lucide-react`) |
| **Cơ sở dữ liệu** | **SQL Server 3NF**: **18 bảng nền tảng** (`01_CreateSchema_3NF.sql`, `31` FK) + **3 bảng mở rộng** từ migration `03–10` (`DrugUnitConversion`, `SystemSetting`, `SystemAuditLog` — tổng **21 bảng**), **190 dòng** dữ liệu mẫu (`BC01–BC05`) |
| **Kiểm thử tự động** | **69 / 69 PASS (`100%`)** — `49` Unit (`UT01–UT36`) + `15` Integration (`IT01–IT15`) + `5` WebApi Integration Tests (`WT01–WT05`) |
| **Tài liệu dự án** | Chuẩn hóa tại [`docs/README.md`](docs/README.md) & Slide bảo vệ [`docs/slide/main.pdf`](docs/slide/main.pdf) |

---

## Thông tin Đồ án & Thành viên Nhóm

- **Học phần**: Lập trình Hướng đối tượng / Xây dựng Hệ thống Thông tin Quản lý (`MI4090`) — Khoa Toán - Tin, ĐH Bách khoa Hà Nội
- **Giảng viên hướng dẫn**: TS. Trần Ngọc Thăng

| Thành viên | MSSV | Phân hệ phụ trách chính |
| :--- | :---: | :--- |
| **Lâm Quý Đô (`TV1`)** | `202418868` | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) — Kho thuốc, Lô FEFO, Nhập/Kiểm kê/Xuất hủy, Công nợ NCC & Báo cáo `BC01–BC02` |
| **Hoàng Vũ Tùng (`TV2`)** | `202419012` | [`Pharmacy.Sales`](src/Pharmacy.Sales) — Quản trị & RBAC, Khách hàng, Khuyến mãi, Đơn Rx, POS, Đổi trả, Dự báo/Xả kho & `BC03–BC05` |

---

## 1. Tổng quan Kiến trúc & Phân công Nghiệp vụ

Hệ thống tổ chức theo mô hình **3 tầng (UI / BLL / DAL)** kết hợp **Modular Monolith** để tách biệt hai phân hệ nghiệp vụ `Inventory` (`TV1`) và `Sales` (`TV2`). Giao tiếp xuyên phân hệ đi qua `Pharmacy.Shared.Contracts` (`IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`) và được lắp ráp tại một Composition Root duy nhất: [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).

| Phân hệ / Thành viên | Project chính | Phạm vi nghiệp vụ & Mẫu thiết kế |
| :--- | :--- | :--- |
| **Lõi dùng chung (Core Contracts)** | [`Pharmacy.Shared`](src/Pharmacy.Shared) | • **Domain Base**: `BaseEntity`, `BaseDocument`, `PersonBase`, `User`, `Drug`, `DomainException`, `RoleGuard`<br>• **Contracts & Events**: `IUnitOfWork`, `IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus` (*Observer*) |
| **Hạ tầng & CSDL (DAL / Config / Export)** | [`Pharmacy.Infrastructure`](src/Pharmacy.Infrastructure) | • **DB & Security**: `SqlConnectionFactory`, `SqlUnitOfWork`, `Pbkdf2PasswordHasher`, `AppConfigLoader`, `SystemConfigProvider`, `SystemSettingService`, `AuditLogService`, `BackupRestoreService`<br>• **DAL & Export**: **16 SQL Repositories** (100% ADO.NET `SqlParameter`), `ExcelReportExporter`, `PdfReportExporter` |
| **TV1 — Kho thuốc, Lô FEFO, Nhập/Hủy & Công nợ** | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) | • **Danh mục & Kho**: Thuốc, Nhóm thuốc (Thêm/Sửa/Khóa), NCC · Nhập kho & Sinh lô (`BR01–BR02`) · **FEFO Allocator** ưu tiên HSD gần nhất (`BR03`)<br>• **Kiểm kê, Hủy & Công nợ**: Quản lý lô & Quét hết hạn · Kiểm kê chênh lệch theo lô & Xuất hủy Admin duyệt (`BR04`) · Hoàn kho & Trừ ngược lô (`BR05`, `DeductSpecificBatchStock`) · Trả nợ NCC (`BR13`)<br>• **Báo cáo & GoF**: `BC01–BC02`, `DocumentAuditEngine` (LSP nối `RevenueProfitReportPage`), *Factory Method* (`ReportExporterFactory`), *Observer* (`LowStockAlertObserver`, `NearExpiryAlertObserver`) |
| **TV2 — Bán thuốc POS, KM, Đổi trả & Tổng hợp** | [`Pharmacy.Sales`](src/Pharmacy.Sales) | • **Xác thực & Danh mục**: Đăng nhập PBKDF2, Xem/Cập nhật hồ sơ & Đổi MK cá nhân (`GET/PUT /api/auth/profile`), Đăng xuất (`AuthUserService`) & RBAC 3 vai trò · Khách hàng, dị ứng chéo nhóm dược lý (`BR07+`), 4 hạng thẻ (`BR10`) · Khuyến mãi (`BR14`)<br>• **POS, Rx & Đổi trả**: Đơn thuốc Rx 5 ngày (`BR06`, sửa đơn `Pending`) · POS xuyên phân hệ (`PharmacyCheckoutFacade`, `BR08`, `ClinicalSafetyAdvisor` `BR11`) · Hủy HĐ 24h (`BR09`) · Đổi trả hoàn kho & hoàn ngược tồn khi hủy + chuyển POS (`BR15`)<br>• **Dự báo, Báo cáo & GoF**: `DaysOfSupply` & Xả kho cận date (`BR12`, 2 tab `5.4`) · `BC03–BC05` (trừ đổi trả, `BC04` phụ trợ `5.1`) · *Facade*, *Strategy* (4 Concrete + `CatalogPromotionDiscountStrategy`, `DiscountStrategyResolver`), *Observer* (`DashboardMetricsObserver`) |
| **Giao diện Web & API (UI)** | [`Pharmacy.WebApi`](src/Pharmacy.WebApi) + [`pharmacy-web`](src/pharmacy-web) | • **Web API**: ASP.NET Core (`17` Controllers + Cookie RBAC + SSE Realtime), [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs)<br>• **Frontend**: React 19 + TypeScript + Tailwind CSS v4 (*Clinical Clarity*, **22 màn hình**, Avatar Dropdown Menu & `AccountSettingsModal`, 100% Offline `@fontsource` + `lucide-react`) |

> **4 Mẫu thiết kế GoF thuộc đủ 3 nhóm**: *Factory Method* (Creational), *Facade* (Structural), *Strategy* & *Observer* (Behavioral).

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **.NET 8 SDK** & **Node.js 20+** (build giao diện React [`src/pharmacy-web`](src/pharmacy-web)).
- **SQL Server** (Express / Developer / LocalDB) và công cụ dòng lệnh `sqlcmd`.

### Quy trình 3 bước
1. **Khởi tạo CSDL 3NF (21 bảng gồm 18 bảng nền tảng + migration `03–10`) & 190 dòng Seed Data (`BC01–BC05`)**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Mặc định trỏ `.\SQLEXPRESS`, DB `PharmacyManagementDB`, Windows Auth. Script tự động chạy `01_CreateSchema_3NF.sql`, `02_SeedData_120Plus.sql` và toàn bộ các script migration `03–10` với `sqlcmd -I`. Có thể truyền `-ServerInstance "..." -Username "..." -Password "..."` nếu dùng SQL Login.)*

2. **Tạo cấu hình cục bộ & Build giao diện React** *(bỏ qua copy nếu `appsettings.json` đã tồn tại)*:
   ```powershell
   Copy-Item .\src\Pharmacy.WebApi\appsettings.example.json .\src\Pharmacy.WebApi\appsettings.json
   cd .\src\pharmacy-web; npm install; npm run build; cd ..\..
   ```
   - Kiểm tra lại chuỗi kết nối `ConnectionStrings:PharmacyDb` trong `src/Pharmacy.WebApi/appsettings.json` cho khớp SQL Server trên máy của bạn (tham số mặc định: `NearExpiryWarningDays = 30`, `PrescriptionValidityDays = 5`, `InvoiceCancelWindowHours = 24`).
   - Lệnh `npm run build` tự động xuất static bundle vào `src/Pharmacy.WebApi/wwwroot` để backend phục vụ trực tiếp ở bước 3.

3. **Biên dịch & Khởi chạy ứng dụng (1 lệnh — tự mở `http://localhost:5000`)**:
   ```powershell
   dotnet build PharmacyManagement.sln --configuration Release
   dotnet run --project .\src\Pharmacy.WebApi\Pharmacy.WebApi.csproj --configuration Release
   ```

> **Ghi chú chế độ Phát triển (Dev Mode)**:
> - Nếu muốn chạy hot-reload frontend khi phát triển, chạy song song `dotnet run` (cổng `5000`) và `cd .\src\pharmacy-web; npm run dev` (cổng `5173`, đã cấu hình proxy `/api` → `http://localhost:5000` trong [`vite.config.ts`](src/pharmacy-web/vite.config.ts)).
> - Đặt biến môi trường `PHARMACY_NO_BROWSER=1` nếu không muốn ứng dụng tự mở trình duyệt khi khởi động.

---

## 3. Tài khoản Đăng nhập Mẫu (RBAC — Seed Data)

Tất cả tài khoản trong [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) dùng băm **PBKDF2-SHA256 (`100.000 iterations`)**:

| Tên đăng nhập | Mật khẩu | Vai trò | Trạng thái | Mục đích kiểm thử nhanh |
| :--- | :--- | :--- | :---: | :--- |
| `admin` | `Admin@123` | `Admin` (Quản trị viên) | Hoạt động | Toàn quyền hệ thống, duyệt xuất hủy (`BR04`), quản lý khuyến mãi (`BR14`), hủy HĐ/Đổi trả trong 24h (`BR09`/`BR15`), xem `BC01–BC05`, đối soát LSP, quản lý user |
| `kho01` | `Kho@123` | `WarehouseManager` (Thủ kho) | Hoạt động | Quản lý danh mục, nhập hàng, quản lý lô, lập phiếu xuất hủy nháp (bị chặn tự duyệt), trả nợ NCC (`BR13`), xem `BC01–BC02` & Dự báo/Xả kho |
| `banhang01` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Bán thuốc POS (chọn CTKM `BR14` + cảnh báo lâm sàng `BR07+`/`BR11`), kê/sửa đơn Rx `Pending` (`BR06`), lập đổi trả trong 7 ngày (`BR15`), đổi MK cá nhân, xem `BC03–BC04` |
| `banhang02` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Kiểm thử dữ liệu giao dịch nhiều nhân viên bán hàng |
| `nv_nghi` | `Locked@123` | `Pharmacist` (Khóa mềm) | `IsActive = 0` | Kiểm thử cơ chế chặn đăng nhập tài khoản bị vô hiệu hóa |

---

## 4. Kiểm thử Tự động (69 / 69 Tests PASS)

Toàn bộ danh sách ca kiểm thử được đối chiếu tại [`docs/02_Data_And_Testing/Test_Matrix.md`](docs/02_Data_And_Testing/Test_Matrix.md):

| Bộ kiểm thử | Số lượng | Lệnh chạy | Đặc tả |
| :--- | :---: | :--- | :--- |
| **Unit Tests** ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) | **49 / 49** | `dotnet test .\tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release` | Headless (In-Memory / Mock), phủ trọn `UT01–UT36`: FEFO `BR03`, Entity invariants, đơn Rx `BR06` (tạo/sửa `Pending`), an toàn lâm sàng `BR07+/BR11`, dự báo `DaysOfSupply`, Strategy `BR12`, thanh toán công nợ `BR13`, khuyến mãi `BR14`, đổi trả & hoàn ngược kho khi hủy `BR15`, kiểm kê kho & nhóm thuốc, đổi MK cá nhân & Logout, Facade, Factory Method, Cross-Module LSP |
| **Integration Tests** ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) | **15 / 15** | `dotnet test .\tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release` | Chạy trên SQL Server thực, phủ trọn `IT01–IT15`: `IUnitOfWork` ACID Rollback (Fault Injection), duyệt nhập/xuất hủy/chi công nợ `BR02`/`BR04`/`BR13`, quét lô hết hạn, CRUD khuyến mãi `BR14`, đổi trả & hoàn ngược kho khi hủy + chặn thiếu tồn `BR15`, đổi MK cá nhân, sửa đơn Rx `Pending`, đối soát 6 loại `BaseDocument` thực (`DocumentAuditEngine`), RBAC 3 vai trò, đối chiếu `BC01–BC05` & xuất `.xlsx`/`.pdf` |
| **WebApi Integration Tests** ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) | **5 / 5** | `dotnet test .\tests\Pharmacy.WebApi.Tests\Pharmacy.WebApi.Tests.csproj --configuration Release` | Kiểm thử `WebApplicationFactory<Program>` (`WT01–WT05`): Cookie Auth PBKDF2 & chặn tài khoản khóa `nv_nghi`, RBAC `403` qua `RoleGuard`, 2 điểm Live OCP (`/api/reports/export-formats`, `/api/sales/discount-strategies`), Cross-Module LSP `/api/reports/audit-documents`, xuất stream `.xlsx`/`.pdf` |
| **Toàn bộ Solution** | **69 / 69** | `dotnet test PharmacyManagement.sln --configuration Release` | Chạy gộp cả Unit + Integration + WebApi Tests (**100% PASS**) |

> Lưu ý: `IntegrationTests` và `WebApi.Tests` cần SQL Server đang chạy và đã khởi tạo DB bằng `Database\ResetDatabase.ps1`.

---

## 5. Điểm Mở rộng Live OCP (Open/Closed Principle)

Hai điểm mở rộng chuẩn bị sẵn trong [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) cho phép thêm hành vi mới trong **≤ 3 phút** mà không phải sửa code cốt lõi đang chạy:

- **TV1 — Thêm định dạng xuất báo cáo mới** *(Factory Method)*: Tạo lớp mới kế thừa `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký **1 dòng** trong `ReportExporterFactory` (`PharmacyComposition.cs`) — React UI tự nạp qua `GET /api/reports/export-formats`.
- **TV2 — Thêm chính sách chiết khấu mới** *(Strategy)*: Tạo lớp mới kế thừa `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy`) và đăng ký **1 dòng** trong `DiscountStrategyResolver` (`PharmacyComposition.cs`, hoạt động song song với tra cứu động `dbo.Promotion`) — POS React tự nạp qua `GET /api/sales/discount-strategies`.

---

## 6. Cấu trúc Thư mục Dự án

```text
PharmacyManagement/
├── PharmacyManagement.sln              # Solution .NET 8 (8 projects: 5 src + 3 tests) + 1 React SPA
├── README.md                           # Tài liệu tổng quan & hướng dẫn chạy nhanh
├── Database/                           # SQL Server 3NF & công cụ cài đặt
│   ├── 01_CreateSchema_3NF.sql         # 18 bảng nền tảng 3NF, 31 FK (5 n-n, 5 FK TV2->TV1)
│   ├── 02_SeedData_120Plus.sql         # 190 dòng dữ liệu mẫu khớp tay BC01–BC05
│   ├── 03..10_*.sql                    # Các script migration bổ sung (SystemSetting, SystemAuditLog, DrugUnitConversion, WorkShift...)
│   └── ResetDatabase.ps1               # Script tạo mới / reset DB & tự chạy migration 03–10
├── Resource/                           # Tài nguyên dùng chung (font Arial Unicode xuất PDF)
│   └── Fonts/
├── docs/                               # Hồ sơ Phân tích, Thiết kế, Kiểm thử & Bảo vệ
│   ├── README.md                       # Mục lục trung tâm (Docs Hub — đọc bắt đầu tại đây)
│   ├── 01_Analysis_And_Allocation/     # Đối chiếu BFD.pdf (18/18 DONE), Phân công 50/50 TV1/TV2, Khảo sát, Nghiệp vụ & TK CSDL/GD
│   ├── 02_Data_And_Testing/            # Đối chiếu Seed BC01–BC05, Test Matrix (69/69 PASS), Mutation Log
│   ├── 03_Reports_And_Defense/         # Phiếu tự kê khai nhóm & Hướng dẫn Demo/Vấn đáp 6/6 Live Probes
│   ├── Diagrams/                       # BFD.pdf, diagram.drawio & Class_Diagrams.md
│   └── slide/                          # Slide bảo vệ đồ án (main.pdf & nguồn LaTeX)
├── src/                                # Mã nguồn 3-Layer + Modular Monolith
│   ├── Pharmacy.Shared/
│   ├── Pharmacy.Infrastructure/
│   ├── Pharmacy.Inventory/
│   ├── Pharmacy.Sales/
│   ├── Pharmacy.WebApi/                # ASP.NET Core Web API (17 Controllers + Cookie RBAC + SSE)
│   └── pharmacy-web/                   # React 19 + TS + Tailwind v4 (22 màn hình Clinical Clarity)
└── tests/                              # Kiểm thử tự động xUnit (69/69 PASS)
    ├── Pharmacy.UnitTests/
    ├── Pharmacy.IntegrationTests/
    └── Pharmacy.WebApi.Tests/
```

👉 **Đọc tiếp**: Mở [**Mục lục Tài liệu Trung tâm (`docs/README.md`)**](docs/README.md) để tra cứu nhanh từng tài liệu theo vai trò (Giảng viên chấm điểm, Thành viên nhóm, hoặc Chuẩn bị bảo vệ).
