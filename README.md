# Hệ Thống Quản Lý Nhà Thuốc Chuẩn GPP (`PharmacyManagement` — PharmCare Pro)

> **Đồ án Lập trình Hướng đối tượng / Xây dựng Hệ thống Thông tin Quản lý (`MI4090`)** · Kiến trúc **3-Layer + Modular Monolith** (**.NET 8 ASP.NET Core Web API + React 19 TypeScript + SQL Server**)

![Giao diện PharmCare Pro Dashboard](docs/slide/figures/ui_dashboard.png)

## Tổng quan nhanh

| Hạng mục | Chỉ số & Hiện trạng thực tế |
| :--- | :--- |
| **Kiến trúc & Mẫu thiết kế** | **3-Layer + Modular Monolith**, **4 GoF Patterns** đủ 3 nhóm (*Factory Method*, *Facade*, *Strategy*, *Observer*) + Cross-Module LSP (`DocumentAuditEngine`) |
| **Backend & API** | **.NET 8 ASP.NET Core**, **22 Controllers** (Cookie Auth PBKDF2, RBAC 3 vai trò động, SSE Realtime, VietQR, OCR/QR đơn thuốc, Đặt hàng & Trả hàng NCC, Ca làm việc & Dòng tiền, Cấu hình hệ thống, Audit Log & Backup/Drive) |
| **Frontend SPA** | **React 19 + TypeScript + Tailwind CSS v4 + Vite 6** (**25 màn hình** `*Page.tsx`, 100% Offline `@fontsource` + `lucide-react`, Recharts, `pdfjs-dist`, Quét mã vạch `@zxing`/`jsqr`, chuẩn ngày `dd/MM/yyyy`, lọc cột kiểu Excel & dòng tổng hoàn tất trên `DataTable`, hiệu ứng chuyển cảnh mượt mà) |
| **Cơ sở dữ liệu** | **SQL Server 3NF**: **31 bảng** trong [`01_CreateSchema_3NF.sql`](Database/01_CreateSchema_3NF.sql) + **4 bảng mở rộng** qua migration (`SystemSetting`, `DrugUnitConversion`, `SystemAuditLog`, `WorkShiftCashFlow` — tổng **35 bảng**), kèm dữ liệu mẫu [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) và migration `03–17` |
| **Kiểm thử tự động** | **xUnit (195 test cases)** — `164` Unit Tests ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) + `15` Integration Tests ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) + `16` WebApi Integration Tests ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) |
| **Tài liệu & Báo cáo** | Sơ đồ thiết kế [`docs/Diagrams/`](docs/Diagrams), tài liệu yêu cầu [`docs/require/`](docs/require) & Slide bảo vệ [`docs/slide/main.pdf`](docs/slide/main.pdf) |

---

## Thông tin Đồ án & Thành viên Nhóm

- **Học phần**: Lập trình Hướng đối tượng / Xây dựng Hệ thống Thông tin Quản lý (`MI4090`) — Nhóm 6 (Mã lớp `174374`) — ĐH Bách khoa Hà Nội
- **Giảng viên hướng dẫn**: TS. Trần Ngọc Thăng

| Thành viên | MSSV | Phân hệ phụ trách chính |
| :--- | :---: | :--- |
| **Lâm Quý Đô (`TV1`)** | `202418868` | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) — Kho thuốc, Lô FEFO, Đặt hàng/Nhập/Kiểm kê/Xuất hủy/Trả hàng NCC, Công nợ NCC & Báo cáo `BC01–BC02` |
| **Hoàng Vũ Tùng (`TV2`)** | `202419012` | [`Pharmacy.Sales`](src/Pharmacy.Sales) — Quản trị & RBAC, Khách hàng, Khuyến mãi, Bảng giá, Mẫu đơn & Quét đơn thuốc, POS, Ca làm việc, Đổi trả, Dự báo/Xả kho & `BC03–BC05` |

---

## 1. Tổng quan Kiến trúc & Phân công Nghiệp vụ

Hệ thống tổ chức theo mô hình **3 tầng (UI / BLL / DAL)** kết hợp **Modular Monolith** để tách biệt hai phân hệ nghiệp vụ `Inventory` (`TV1`) và `Sales` (`TV2`). Giao tiếp xuyên phân hệ đi qua [`Pharmacy.Shared`](src/Pharmacy.Shared) (`IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`, …) và được lắp ráp tại một Composition Root duy nhất: [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).

| Phân hệ / Thành viên | Project chính | Phạm vi nghiệp vụ & Mẫu thiết kế |
| :--- | :--- | :--- |
| **Lõi dùng chung (Core Contracts)** | [`Pharmacy.Shared`](src/Pharmacy.Shared) | • **Domain Base**: `BaseEntity`, `BaseDocument`, `PersonBase`, `User`, `Drug`, `DrugUnitConversion`, `DomainExceptions`, `RoleGuard`<br>• **Contracts & Events**: `IUnitOfWork`, `IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus` (*Observer*), `ISystemConfigProvider`, `IRbacMatrixRepository`, `IAuditLogService` |
| **Hạ tầng & CSDL (DAL / Config / Export)** | [`Pharmacy.Infrastructure`](src/Pharmacy.Infrastructure) | • **DB & Security**: `SqlConnectionFactory`, `SqlUnitOfWork`, `Pbkdf2PasswordHasher`, `SmtpAndDemoOtpSender`, `AppConfigLoader`, `SystemConfigProvider`, `SystemSettingService`, `RbacMatrixService`, `AuditLogService`, `BackupRestoreService`, `GoogleDriveBackupStorage`<br>• **DAL, AI & Export**: **22 SQL Repositories** (`10` Inventory + `10` Sales + `2` System, 100% ADO.NET `SqlParameter`), `GeminiPrescriptionOcrProvider`, `ExcelReportExporter`, `PdfReportExporter`, Import/Export danh mục |
| **TV1 — Kho thuốc, Lô FEFO, Cung ứng & Công nợ** | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) | • **Danh mục & Kho**: Thuốc, Nhóm thuốc, Quy đổi đơn vị (`Viên/Vỉ/Hộp`), NCC & Nhóm NCC · Đặt hàng NCC (`PurchaseOrderService`) · Nhập kho & Sinh lô (`ProcurementService`, `BR01–BR02`) · **FEFO Allocator** ưu tiên HSD gần nhất (`BR03`)<br>• **Kiểm kê, Hủy, Trả NCC & Công nợ**: Quản lý lô & Quét hết hạn (`InventoryBatchService`) · Kiểm kê chênh lệch theo lô, gợi ý lô hết hạn & Xuất hủy Admin duyệt (`StockDisposalService`, `BR04`) · Trả hàng NCC lọc lô theo đúng NCC & hoàn tất phiếu Nháp (`SupplierReturnService`) · Hoàn kho & Trừ ngược lô (`BR05`) · Trả nợ NCC (`SupplierDebtPaymentService`, `BR13`)<br>• **Báo cáo & GoF**: `InventoryReportService` (`BC01–BC02`), `DocumentAuditEngine` (LSP), *Factory Method* (`ReportExporterFactory`), *Observer* (`LowStockAlertObserver`, `NearExpiryAlertObserver`) |
| **TV2 — Bán thuốc POS, KM, Đổi trả & Tổng hợp** | [`Pharmacy.Sales`](src/Pharmacy.Sales) | • **Xác thực & Danh mục**: Đăng nhập PBKDF2, Quên MK OTP & Đổi MK cá nhân (`AuthUserService`), RBAC 3 vai trò · Khách hàng & Nhóm KH, công nợ KH, dị ứng chéo nhóm dược lý (`BR07+`), 4 hạng thẻ (`BR10`) · Quản lý & CRUD Khuyến mãi (`BR14`) & Bảng giá (`PriceBookService`) · Mẫu đơn thuốc (`PrescriptionTemplateService`)<br>• **POS, Quét đơn, Ca & Đổi trả**: Quét đơn thuốc OCR/QR (`PrescriptionScanService`, `PrescriptionQrParserStrategies`) · POS xuyên phân hệ (`PharmacyCheckoutFacade`, `BR08`, `ClinicalSafetyAdvisor` `BR11`) · Hủy HĐ 24h (`BR09`) · Đổi trả hoàn kho & hoàn ngược tồn khi hủy (`ReturnExchangeService`, `BR15`) · Ca làm việc & Dòng tiền (`WorkShiftService`) · VietQR (`VietQrService`)<br>• **Dự báo, Báo cáo & GoF**: `SmartReorderForecastService` (`DaysOfSupply` & Xả kho cận date `BR12`) · `ConsolidatedReportService` (`BC03–BC05`) · *Facade*, *Strategy* (`DiscountStrategyResolver`), *Observer* (`DashboardMetricsObserver`) |
| **Giao diện Web & API (UI)** | [`Pharmacy.WebApi`](src/Pharmacy.WebApi) + [`pharmacy-web`](src/pharmacy-web) | • **Web API**: ASP.NET Core (**22** Controllers + Middleware RBAC/Exception + SSE Realtime + `GppAutoEnrichmentHostedService`), [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs)<br>• **Frontend**: React 19 + TypeScript + Tailwind CSS v4 (**25 màn hình** `*Page.tsx`, bố cục bảng toàn chiều rộng + hộp thoại `Modal` đồng bộ cho chứng từ kho/công nợ, lọc từng cột kiểu Excel & dòng tổng hoàn tất trên [`DataTable.tsx`](src/pharmacy-web/src/components/ui/DataTable.tsx), chuẩn nhập ngày `dd/MM/yyyy` [`DateInputVi.tsx`](src/pharmacy-web/src/components/ui/DateInputVi.tsx), nhập số an toàn [`NumberInput.tsx`](src/pharmacy-web/src/components/ui/NumberInput.tsx), chuyển cảnh mượt mà, 100% Offline `@fontsource` + `lucide-react`) |

> **4 Mẫu thiết kế GoF thuộc đủ 3 nhóm**: *Factory Method* (Creational), *Facade* (Structural), *Strategy* & *Observer* (Behavioral).

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room

### Yêu cầu môi trường
- **.NET 8 SDK** & **Node.js 20+** (build giao diện React [`src/pharmacy-web`](src/pharmacy-web)).
- **SQL Server** (Express / Developer / LocalDB) và công cụ dòng lệnh `sqlcmd`.

### Quy trình 3 bước
1. **Khởi tạo CSDL 3NF & Dữ liệu mẫu**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Mặc định trỏ `.\SQLEXPRESS`, DB `PharmacyManagementDB`, Windows Auth. Script tự động chạy `01_CreateSchema_3NF.sql`, `02_SeedData_120Plus.sql` và toàn bộ script migration `03–17` gồm cả dữ liệu biên `14_SeedBoundaryTestData.sql`, quy đổi `Viên/Vỉ/Hộp` `15_ConvertTabletDrugsToBasePill.sql`, nâng cấp kho `16_UpgradeBranch3Inventory.sql` và đơn đặt hàng NCC `17_AddPurchaseOrder.sql` bằng `sqlcmd -I`. Có thể truyền `-ServerInstance "..." -Username "..." -Password "..."` nếu dùng SQL Login, hoặc `-SkipSeed` nếu bỏ qua seed.)*

2. **Kiểm tra cấu hình & Build giao diện React**:
   - Kiểm tra chuỗi kết nối `ConnectionStrings:PharmacyDb` trong [`src/Pharmacy.WebApi/appsettings.json`](src/Pharmacy.WebApi/appsettings.json) cho khớp SQL Server trên máy của bạn (tham số mặc định: `NearExpiryWarningDays = 30`, `PrescriptionValidityDays = 5`, `InvoiceCancelWindowHours = 24`, `CommandTimeoutSeconds = 30`; có thể cấu hình thêm `GeminiAi`, `OtpSettings`, `GoogleDrive` nếu dùng OCR/Email OTP/Backup Drive).
   - Build frontend bundle:
   ```powershell
   cd .\src\pharmacy-web; npm install; npm run build; cd ..\..
   ```
   *(Lệnh `npm run build` chạy `tsc --noEmit && vite build` và xuất static bundle vào `src/Pharmacy.WebApi/wwwroot` để backend phục vụ trực tiếp ở bước 3.)*

3. **Biên dịch & Khởi chạy ứng dụng (tự mở `http://localhost:5000`)**:
   ```powershell
   dotnet build PharmacyManagement.sln --configuration Release
   dotnet run --project .\src\Pharmacy.WebApi\Pharmacy.WebApi.csproj --configuration Release
   ```

> **Ghi chú chế độ Phát triển (Dev Mode)**:
> - Nếu muốn chạy hot-reload frontend khi phát triển, chạy song song `dotnet run` (cổng `5000`) và `cd .\src\pharmacy-web; npm run dev` (cổng `5173`, đã cấu hình proxy `/api` và `/uploads` → `http://localhost:5000` trong [`vite.config.ts`](src/pharmacy-web/vite.config.ts)).
> - Đặt biến môi trường `PHARMACY_NO_BROWSER=1` nếu không muốn ứng dụng tự mở trình duyệt khi khởi động.

---

## 3. Tài khoản Đăng nhập Mẫu (RBAC — Seed Data)

Tất cả tài khoản trong [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) dùng băm **PBKDF2-SHA256 (`100.000 iterations`)**:

| Tên đăng nhập | Mật khẩu | Vai trò | Trạng thái | Mục đích kiểm thử nhanh |
| :--- | :--- | :--- | :---: | :--- |
| `admin` | `Admin@123` | `Admin` (Quản trị viên) | Hoạt động | Toàn quyền hệ thống, duyệt xuất hủy (`BR04`), quản lý khuyến mãi (`BR14`), hủy HĐ/Đổi trả trong 24h (`BR09`/`BR15`), xem `BC01–BC05`, đối soát LSP, quản lý user, phân quyền RBAC & cài đặt hệ thống |
| `kho01` | `Kho@123` | `WarehouseManager` (Thủ kho) | Hoạt động | Quản lý danh mục, đặt hàng/nhập hàng/trả hàng NCC, quản lý lô & kiểm kê, lập phiếu xuất hủy nháp (bị chặn tự duyệt), trả nợ NCC (`BR13`), xem `BC01–BC02` & Dự báo/Xả kho |
| `banhang01` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Bán thuốc POS (chọn CTKM `BR14` + cảnh báo lâm sàng `BR07+`/`BR11` + quét đơn OCR/QR), lập đổi trả trong 7 ngày (`BR15`), quản lý ca làm việc & dòng tiền, xem `BC03–BC04` |
| `banhang02` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Kiểm thử dữ liệu giao dịch nhiều nhân viên bán hàng |
| `nv_nghi` | `Locked@123` | `Pharmacist` (Khóa mềm) | `IsActive = 0` | Kiểm thử cơ chế chặn đăng nhập tài khoản bị vô hiệu hóa |

---

## 4. Kiểm thử Tự động (xUnit — 195 Test Cases)

| Bộ kiểm thử | Số lượng | Lệnh chạy | Đặc tả |
| :--- | :---: | :--- | :--- |
| **Unit Tests** ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) | **164** | `dotnet test .\tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release` | Headless (In-Memory / Mock): FEFO `BR03`, Entity invariants, quét đơn thuốc OCR/QR, an toàn lâm sàng `BR07+/BR11`, dự báo `DaysOfSupply`, Strategy `BR12`, thanh toán công nợ `BR13`, khuyến mãi `BR14`, đổi trả & hoàn ngược kho `BR15`, bảng giá, mẫu đơn thuốc, ca làm việc, đặt hàng/trả hàng NCC, kiểm kê & quy đổi đơn vị, RBAC/Audit/Backup, Facade, Factory Method, Cross-Module LSP |
| **Integration Tests** ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) | **15** | `dotnet test .\tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release` | Chạy trên SQL Server thực: `IUnitOfWork` ACID Rollback (Fault Injection), duyệt nhập/xuất hủy/chi công nợ, quét lô hết hạn, CRUD khuyến mãi, đổi trả & hoàn ngược kho khi hủy, đối soát `DocumentAuditEngine`, RBAC 3 vai trò, đối chiếu `BC01–BC05` & xuất `.xlsx`/`.pdf` |
| **WebApi Integration Tests** ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) | **16** | `dotnet test .\tests\Pharmacy.WebApi.Tests\Pharmacy.WebApi.Tests.csproj --configuration Release` | Kiểm thử `WebApplicationFactory<Program>`: Cookie Auth PBKDF2 & chặn tài khoản khóa `nv_nghi`, RBAC `403` qua `RoleGuard`, 2 điểm Live OCP (`/api/reports/export-formats`, `/api/sales/discount-strategies`), Cross-Module LSP `/api/reports/audit-documents`, xuất stream `.xlsx`/`.pdf`, endpoints POS/Khách hàng/Ca làm việc |
| **Toàn bộ Solution** | **195** | `dotnet test PharmacyManagement.sln --configuration Release` | Chạy gộp cả Unit + Integration + WebApi Tests |

> **Lưu ý khi chạy Integration & WebApi Tests**:
> - `IntegrationTests` và `WebApi.Tests` cần SQL Server đang chạy và đã khởi tạo DB mới nhất bằng `Database\ResetDatabase.ps1`.
> - Đảm bảo đã tắt tiến trình `Pharmacy.WebApi` đang chạy nền (nếu có) trước khi chạy `WebApi.Tests` hoặc `dotnet test PharmacyManagement.sln` để tránh lỗi khóa tệp `.dll` khi build.

---

## 5. Điểm Mở rộng Live OCP (Open/Closed Principle)

Hai điểm mở rộng chuẩn bị sẵn trong [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) cho phép thêm hành vi mới mà không phải sửa code cốt lõi đang chạy:

- **TV1 — Thêm định dạng xuất báo cáo mới** *(Factory Method)*: Tạo lớp mới kế thừa `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký **1 dòng** trong `ReportExporterFactory` (`PharmacyComposition.cs`) — React UI tự nạp qua `GET /api/reports/export-formats`.
- **TV2 — Thêm chính sách chiết khấu mới** *(Strategy)*: Tạo lớp mới kế thừa `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy`) và đăng ký **1 dòng** trong `DiscountStrategyResolver` (`PharmacyComposition.cs`, hoạt động song song với tra cứu động `dbo.Promotion`) — POS React tự nạp qua `GET /api/sales/discount-strategies`.

---

## 6. Cấu trúc Thư mục Dự án

```text
PharmacyManagement/
├── PharmacyManagement.sln              # Solution .NET 8 (8 projects: 5 src + 3 tests) + 1 React SPA
├── README.md                           # Tài liệu tổng quan & hướng dẫn chạy nhanh
├── Database/                           # SQL Server 3NF & công cụ cài đặt
│   ├── 01_CreateSchema_3NF.sql         # 31 bảng 3NF nền tảng
│   ├── 02_SeedData_120Plus.sql         # Dữ liệu mẫu khớp BC01–BC05
│   ├── 03..17_*.sql                    # Các script migration & nâng cấp (VietQR, Barcode, SystemSetting, UnitConversion, AuditLog, WorkShift, Catalog, PriceBook, BoundaryData, PurchaseOrder...)
│   └── ResetDatabase.ps1               # Script tạo mới / reset DB & chạy migration 03–17
├── docs/                               # Tài liệu, Sơ đồ & Slide bảo vệ
│   ├── Diagrams/                       # BFD.pdf, diagram.drawio & Class_Diagrams.md
│   ├── require/                        # Checklist_BTL_HTTTQL_v2026.pdf, hướng dẫn chấm điểm
│   ├── slide/                          # Slide bảo vệ đồ án (main.pdf & nguồn LaTeX)
│   └── ui/                             # Tài nguyên thiết kế giao diện
├── src/                                # Mã nguồn 3-Layer + Modular Monolith
│   ├── Pharmacy.Shared/                # Lõi dùng chung, Entities, Contracts & Events
│   ├── Pharmacy.Infrastructure/        # 22 SQL Repositories (ADO.NET), Security, Config, AI OCR, Exporters
│   ├── Pharmacy.Inventory/             # Phân hệ Kho thuốc, FEFO, Đặt/Nhập/Hủy/Trả NCC, Công nợ NCC (TV1)
│   ├── Pharmacy.Sales/                 # Phân hệ Bán thuốc POS, KM, Đổi trả, Ca làm việc, Tổng hợp (TV2)
│   ├── Pharmacy.WebApi/                # ASP.NET Core Web API (22 Controllers + Cookie RBAC + SSE)
│   └── pharmacy-web/                   # React 19 + TS + Tailwind v4 (25 màn hình)
└── tests/                              # Kiểm thử tự động xUnit (195 test cases)
    ├── Pharmacy.UnitTests/             # 164 Unit Tests
    ├── Pharmacy.IntegrationTests/      # 15 SQL Integration Tests
    └── Pharmacy.WebApi.Tests/          # 16 WebApi Integration Tests
```
