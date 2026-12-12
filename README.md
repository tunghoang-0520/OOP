# Hệ Thống Quản Lý Nhà Thuốc Chuẩn GPP (`PharmacyManagement` — PharmCare Pro)

> **Đồ án Lập trình Hướng đối tượng & Xây dựng Hệ thống Thông tin Quản lý (`MI4090`)**
> Kiến trúc **3-Layer + Modular Monolith** · **.NET 8 ASP.NET Core Web API + React 19 TypeScript + SQL Server 3NF**

![Giao diện PharmCare Pro Dashboard](docs/slide/figures/ui_dashboard.png)

---

## Mục lục
1. [Tổng quan Nhanh](#1-tổng-quan-nhanh)
2. [Thông tin Đồ án & Phân công Thành viên](#2-thông-tin-đồ-án--phân-công-thành-viên)
3. [Kiến trúc Hệ thống (3-Layer + Modular Monolith)](#3-kiến-trúc-hệ-thống-3-layer--modular-monolith)
4. [Áp dụng OOP, SOLID & Design Patterns](#4-áp-dụng-oop-solid--design-patterns)
5. [Quy tắc Nghiệp vụ & Báo cáo Trọng tâm](#5-quy-tắc-nghiệp-vụ--báo-cáo-trọng-tâm)
6. [Bản đồ API Controllers & Màn hình Giao diện](#6-bản-đồ-api-controllers--màn-hình-giao-diện)
7. [Hướng dẫn Cài đặt & Chạy Clean-Room](#7-hướng-dẫn-cài-đặt--chạy-clean-room)
8. [Tài khoản Đăng nhập Mẫu (RBAC)](#8-tài-khoản-đăng-nhập-mẫu-rbac)
9. [Kiểm thử Tự động (xUnit)](#9-kiểm-thử-tự-động-xunit)
10. [Điểm Mở rộng Live OCP](#10-điểm-mở-rộng-live-ocp)
11. [Cấu trúc Thư mục Dự án](#11-cấu-trúc-thư-mục-dự-án)

---

## 1. Tổng quan Nhanh

| Hạng mục | Chi tiết thực tế trong Solution |
| :--- | :--- |
| **Kiến trúc & Mẫu thiết kế** | **3-Layer + Modular Monolith**, **4 GoF Design Patterns** (*Factory Method*, *Facade*, *Strategy*, *Observer*) + *Repository & Unit of Work* + *Cross-Module LSP* (`DocumentAuditEngine`) + *ISP* (`IInventoryQueryService`, `IPostCommitHookRegistrar`) |
| **Backend & Web API** | **.NET 8 ASP.NET Core**, **22 Controllers** chia theo 3 nhóm (`Inventory/`, `Sales/`, `System/`), **21 SQL Repositories** (ADO.NET thuần), **33 lớp Domain** (`0 public set`), Cookie Auth PBKDF2-SHA256, RBAC 3 vai trò động chống leo quyền Admin-only, SSE Realtime, VietQR, OCR/QR đơn thuốc (Gemini Vision + `jsQR`), Khung mẫu Báo cáo Excel tùy biến, Cấu hình hệ thống, Audit Log & Backup/Google Drive |
| **Frontend SPA** | **React 19 + TypeScript + Tailwind CSS v4 + Vite 6**, **21 màn hình** `*Page.tsx` (tổ chức theo feature module `types` + custom hook `use*` + sub-components, **0 tệp > 500 dòng** trên toàn bộ C# & TS/TSX), 100% Offline `@fontsource` + `lucide-react`, Recharts, `pdfjs-dist`, `@zxing`/`jsqr`, chuẩn ngày `dd/MM/yyyy` |
| **Cơ sở dữ liệu** | **SQL Server 3NF**: **31 bảng nền tảng** trong [`01_CreateSchema_3NF.sql`](Database/01_CreateSchema_3NF.sql) + **4 bảng mở rộng** qua migration (`SystemSetting`, `DrugUnitConversion`, `SystemAuditLog`, `WorkShiftCashFlow` — tổng **35 bảng DDL**, gồm `32` bảng đang vận hành), seed đa kỳ **425 bản ghi / 26 bảng** qua [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) & migration `03–16` |
| **Kiểm thử tự động** | **xUnit (207 test cases — 100% PASS)**: `174` Unit Tests ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) + `15` Integration Tests ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) + `18` WebApi Integration Tests ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) |
| **Tài liệu ôn tập, báo cáo & thiết kế** | [`Báo cáo đồ án (PDF)`](docs/baocao/main.pdf), [`DEFENSE_CHECKLIST_10_OF_10.md`](docs/DEFENSE_CHECKLIST_10_OF_10.md), [`OOP_STUDY_GUIDE.md`](docs/OOP_STUDY_GUIDE.md), [`REFACTOR_PLAN.md`](docs/REFACTOR_PLAN.md), [`docs/Diagrams/`](docs/Diagrams), [`docs/require/`](docs/require), [`docs/slide/main.pdf`](docs/slide/main.pdf) |

Video Demo (3–5 phút): _(Đang cập nhật link sau khi quay)_

---

## 2. Thông tin Đồ án & Phân công Thành viên

- **Học phần**: Lập trình Hướng đối tượng / Xây dựng Hệ thống Thông tin Quản lý (`MI4090`) — Nhóm 6 (Mã lớp `174374`) — ĐH Bách khoa Hà Nội
- **Giảng viên hướng dẫn**: TS. Trần Ngọc Thăng
- **Kho mã nguồn (GitHub)**: https://github.com/tunghoang-0520/OOP

| Thành viên | MSSV | Phân hệ phụ trách chính |
| :--- | :---: | :--- |
| **Lâm Quý Đô (`TV1`)** | `202418868` | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) — Danh mục thuốc & quy đổi đơn vị, Nhà cung cấp & công nợ NCC, Nhập kho, Trả hàng NCC & sinh lô, **FEFO Allocator**, Kiểm kê & Xuất hủy, Báo cáo kho `BC01–BC02` & Khung mẫu Excel |
| **Hoàng Vũ Tùng (`TV2`)** | `202419012` | [`Pharmacy.Sales`](src/Pharmacy.Sales) — Auth PBKDF2 & RBAC 3 vai trò, Khách hàng & dị ứng chéo, Khuyến mãi & Bảng giá, Mẫu đơn & Quét đơn thuốc OCR/QR, Bán hàng POS, Ca làm việc & Dòng tiền, Đổi trả, Dự báo/Xả kho cận date, Báo cáo tổng hợp `BC03–BC05` |

---

## 3. Kiến trúc Hệ thống (3-Layer + Modular Monolith)

Hệ thống tách biệt hai phân hệ nghiệp vụ `Pharmacy.Inventory` (`TV1`) và `Pharmacy.Sales` (`TV2`) theo mô hình **Modular Monolith** kết hợp **3 tầng (UI / BLL / DAL)**:

```mermaid
flowchart TB
    UI["Presentation Layer<br/>React 19 SPA (pharmacy-web) + ASP.NET Core Controllers (Pharmacy.WebApi)"]
    CORE["Core Contracts & Domain Base<br/>Pharmacy.Shared (Entities, Interfaces, DomainEvents, Exceptions, RoleGuard)"]
    INV["Business Logic — TV1<br/>Pharmacy.Inventory (FEFO, Kho, Nhập/Trả NCC/Kiểm kê/Hủy, Công nợ NCC)"]
    SAL["Business Logic — TV2<br/>Pharmacy.Sales (POS Facade, Strategy, OCR/QR, Ca, Đổi trả)"]
    INFRA["Infrastructure / DAL<br/>Pharmacy.Infrastructure (21 ADO.NET Repositories, SqlUnitOfWork, FileServices, AI, Backup)"]
    DB[("SQL Server 3NF<br/>35 Bảng DDL")]

    UI --> INV
    UI --> SAL
    UI --> INFRA
    INV --> CORE
    SAL --> CORE
    INFRA --> CORE
    INV -. "Giao tiếp qua Interface (IInventoryService, IPharmacyEventBus)" .- SAL
    INFRA --> DB
```

- **Quy tắc phụ thuộc**:
  - `Pharmacy.Inventory` và `Pharmacy.Sales` **không tham chiếu chéo trực tiếp** lẫn nhau; mọi giao tiếp xuyên phân hệ đi qua `interface` và `DomainEvent` trong [`Pharmacy.Shared`](src/Pharmacy.Shared) (`IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`, `IUnitOfWork`, `IPostCommitHookRegistrar`).
  - Toàn bộ dependency được lắp ráp tại một Composition Root duy nhất: [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).
  - Tầng DAL ([`Pharmacy.Infrastructure`](src/Pharmacy.Infrastructure)) dùng **100% ADO.NET thuần với `SqlParameter`** (**21** Repositories: 9 Inventory + 10 Sales + 2 System) và quản lý ACID transaction qua `SqlUnitOfWork` (kèm cơ chế hoãn phát `StockChangedEvent` sau `Commit()`).

---

## 4. Áp dụng OOP, SOLID & Design Patterns

> Xem bảng tra cứu nhanh phục vụ ôn thi cuối kỳ tại [`docs/OOP_STUDY_GUIDE.md`](docs/OOP_STUDY_GUIDE.md).

### 4.1. Bốn tính chất OOP
1. **Đóng gói (Encapsulation)**: Các Domain Entity (`Invoice`, `DrugBatch`, `Customer`, `Drug`, `DisposalReceipt`, `SupplierReturnReceipt`) dùng `private set` và `IReadOnlyList` cho trạng thái và số liệu nhạy cảm; chỉ thay đổi qua các method có kiểm tra bất biến như `invoice.Complete(...)`, `invoice.Cancel(...)`, `customer.EarnPoints(...)`, `batch.DeductStock(...)`, `disposal.Approve(...)`.
2. **Kế thừa (Inheritance)**: Hệ thống Exception phân cấp từ `PharmacyDomainException` xuống `ValidationDomainException`, `BusinessRuleException`, `UnauthorizedAccessDomainException`, `InsufficientStockException`; các entity kế thừa `BaseEntity` / `BaseDocument` / `PersonBase`.
3. **Đa hình (Polymorphism)**: `IDiscountStrategy.CalculateDiscount(...)` được cài đặt đa hình cho các chính sách giảm giá; `IReportExporter` được cài đặt bởi `ExcelReportExporter` và `PdfReportExporter`.
4. **Trừu tượng hóa (Abstraction)**: BLL chỉ làm việc qua `interface` trong `Pharmacy.Shared` (`IUnitOfWork`, `IInventoryService`, `IInvoiceRepository`, `ISystemConfigProvider`) mà không phụ thuộc chi tiết SQL Server hay thư viện xuất file.

### 4.2. Năm nguyên lý SOLID
- **SRP (Single Responsibility)**: Controller chỉ nhận HTTP & kiểm tra quyền; nghiệp vụ tách xuống Service/Facade; `CatalogController` tách vòng lặp import sang `CatalogImportCoordinator.cs` và DTO sang `CatalogRequests.cs`; các service lớn (`SystemSettingService`, `BackupRestoreService`, `AuthUserService`, `StockDisposalService`) tách riêng DTO, Validator và Helper.
- **OCP (Open/Closed)**: Thêm định dạng xuất báo cáo qua `IReportExporter` + `ReportExporterFactory`, hoặc thêm chiến lược chiết khấu qua `IDiscountStrategy` + `DiscountStrategyResolver` mà không sửa code gọi.
- **LSP (Liskov Substitution)**: Các cài đặt `IDiscountStrategy`, `IReportExporter`, hay các chứng từ kế thừa `BaseDocument` (`DocumentAuditEngine`) thay thế cho nhau an toàn.
- **ISP (Interface Segregation)**: Tách `IInventoryQueryService` (chỉ đọc) khỏi `IInventoryService` (cập nhật/trừ kho FEFO), đồng thời tách `IPostCommitHookRegistrar` khỏi `IUnitOfWork` để mỗi module/mock chỉ phụ thuộc đúng hợp đồng mình cần.
- **DIP (Dependency Inversion)**: Module nghiệp vụ (`Pharmacy.Sales`, `Pharmacy.Inventory`) phụ thuộc abstraction ở `Pharmacy.Shared`; cài đặt ở `Pharmacy.Infrastructure` được inject từ `PharmacyComposition.cs`.

### 4.3. Các Design Pattern trọng tâm

| Pattern | Phân loại | Thành phần & Vị trí | Vai trò trong hệ thống |
| :--- | :--- | :--- | :--- |
| **Facade** | Structural (GoF) | [`PharmacyCheckoutFacade.cs`](src/Pharmacy.Sales/Patterns/PharmacyCheckoutFacade.cs) | Gom luồng thanh toán POS xuyên phân hệ (`CompleteSale`, `CancelInvoice`): Validate → Strategy giảm giá → Trừ kho FEFO → ACID Transaction → Observer Event. |
| **Strategy** | Behavioral (GoF) | [`IDiscountStrategy.cs`](src/Pharmacy.Sales/Patterns/IDiscountStrategy.cs), [`DiscountStrategyResolver.cs`](src/Pharmacy.Sales/Patterns/DiscountStrategyResolver.cs), [`PrescriptionQrParserStrategies.cs`](src/Pharmacy.Sales/Patterns/PrescriptionQrParserStrategies.cs) | Hoán đổi thuật toán tính chiết khấu (Hạng thẻ, Số lượng lớn, CTKM, Kết hợp) và bộ phân tích mã QR đơn thuốc lúc runtime. |
| **Observer** | Behavioral (GoF) | [`PharmacyEventBus.cs`](src/Pharmacy.Sales/Patterns/PharmacyEventBus.cs), [`DashboardMetricsObserver.cs`](src/Pharmacy.Sales/Patterns/DashboardMetricsObserver.cs), [`LowStockAlertObserver.cs`](src/Pharmacy.Inventory/Patterns/LowStockAlertObserver.cs) | Chỉ phát sự kiện (`InvoiceCompletedEvent`, `StockChangedEvent`, `CustomerTierChangedEvent`) **sau khi ACID transaction commit** (hoãn qua `IPostCommitHookRegistrar`), cập nhật dashboard và cảnh báo tồn kho/hết hạn mà không làm phình Facade. |
| **Factory Method** | Creational (GoF) | [`ReportExporterFactory.cs`](src/Pharmacy.Inventory/Patterns/ReportExporterFactory.cs) | Khởi tạo `IReportExporter` (`ExcelReportExporter` theo khung mẫu Admin tùy biến / `PdfReportExporter`) theo định dạng yêu cầu. |
| **Repository + Unit of Work** | Architectural | `SqlUnitOfWork.cs`, `21` Repositories trong `Pharmacy.Infrastructure` | Tách biệt truy vấn SQL ADO.NET và đảm bảo giao dịch ACID (`BeginTransaction` / `Commit` / `Rollback` + post-commit hook). |

---

## 5. Quy tắc Nghiệp vụ & Báo cáo Trọng tâm

- **`BR01–BR02`**: Quản lý nhập kho theo lô, kiểm tra hạn sử dụng hợp lệ và ghi nhận giá vốn lịch sử theo từng lô.
- **`BR03` (FEFO)**: Xuất kho tự động ưu tiên lô có **hạn sử dụng gần nhất** còn tồn (`FefoAllocator`).
- **`BR04`**: Kiểm kê chênh lệch theo lô; phiếu **Xuất hủy** bắt buộc do `Admin` duyệt (chặn tự duyệt `ApprovedByUserId != CreatedByUserId` và không bị leo quyền qua dynamic RBAC).
- **`BR05` & `BR13`**: Quản lý hủy phiếu nhập, **trả hàng từng phần cho NCC** (`SupplierReturnService` tích hợp ngay trong màn Quản lý Nhập kho) tự động trừ tồn kho lô & cấn trừ công nợ NCC, và thanh toán công nợ NCC.
- **`BR07+` & `BR11`**: Cảnh báo lâm sàng & dị ứng chéo nhóm dược lý tại quầy POS (`ClinicalSafetyAdvisor`), chặn áp dụng khuyến mãi cho thuốc kê đơn (`IsPrescriptionDrug`).
- **`BR08`–`BR09`**: Thanh toán POS xuyên phân hệ trong 1 transaction; chỉ `Admin` được hủy hóa đơn trong **24 giờ** và hệ thống tự hoàn tồn kho FEFO.
- **`BR10` & `BR14`**: 4 hạng thẻ thành viên tích điểm; CRUD Chương trình Khuyến mãi kiểm tra điều kiện đơn tối thiểu, thời gian hiệu lực và lượt dùng.
- **`BR12`**: Dự báo nhập hàng thông minh theo `DaysOfSupply` & đề xuất xả kho lô cận date.
- **`BR15`**: Đổi trả hàng khách mua trong **7 ngày** (chỉ `Admin` được hủy phiếu đổi trả trong **24 giờ**), hoàn ngược tồn kho chính xác.
- **Báo cáo `BC01–BC05`**: `BC01` (Tồn kho & Cận date) và `BC02` (Nhập hàng & Công nợ NCC) ở `InventoryReportService`; `BC03` (Doanh thu), `BC04` (Khách hàng & điểm tích lũy) và `BC05` (Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận gộp theo giá vốn lịch sử liên phân hệ) ở `ConsolidatedReportService`, hỗ trợ xuất `.xlsx` (theo khung mẫu Admin tùy biến) và `.pdf`.

---

## 6. Bản đồ API Controllers & Màn hình Giao diện

### 6.1. Backend — 22 Web API Controllers (`src/Pharmacy.WebApi/Controllers/`)
- **`Inventory/` (6)**: `BatchesController`, `CatalogController`, `DebtPaymentsController`, `DisposalsController`, `ImportsController`, `SupplierReturnsController` *(dùng chung `[RbacFeature("imports")]`)*
- **`Sales/` (8)**: `CustomersController`, `PrescriptionTemplatesController`, `PriceBooksController`, `PromotionsController`, `ReturnsController`, `SalesController`, `ShiftsController`, `VietQrController`
- **`System/` (8)**: `AuthController`, `DashboardController`, `EventsController` (SSE Realtime), `ExcelReportTemplateController`, `RbacMatrixController`, `ReportsController`, `SystemSettingsController`, `UsersController`

### 6.2. Frontend — 21 Màn hình React (`src/pharmacy-web/src/features/`)
- **`auth/` (1)**: `LoginPage.tsx`
- **`dashboard/` (1)**: `DashboardPage.tsx`
- **`inventory/` (7)**: `DrugCatalogPage.tsx`, `SupplierCatalogPage.tsx`, `ImportReceiptPage.tsx` *(gồm 2 tab: Phiếu nhập kho & Trả hàng NCC)*, `DrugBatchManagementPage.tsx`, `StockDisposalPage.tsx`, `SupplierDebtPaymentPage.tsx`, `InventoryReportsPage.tsx`
- **`sales/` (9)**: `PosCheckoutPage.tsx`, `InvoiceManagementPage.tsx`, `ReturnExchangePage.tsx`, `ShiftManagementPage.tsx`, `CustomerCatalogPage.tsx`, `PromotionCatalogPage.tsx`, `UserManagementPage.tsx`, `ForecastAndClearancePage.tsx`, `RevenueProfitReportPage.tsx`
- **`system/` (3)**: `SystemSettingsPage.tsx` *(gồm VietQR & Khung mẫu Báo cáo Excel)*, `PermissionManagementPage.tsx`, `BackupRestorePage.tsx`

---

## 7. Hướng dẫn Cài đặt & Chạy Clean-Room

### Yêu cầu môi trường
- **.NET 8 SDK**
- **Node.js 20+**
- **SQL Server** (Express / Developer / LocalDB) và công cụ dòng lệnh `sqlcmd`

### Quy trình 3 bước
1. **Khởi tạo CSDL 3NF & Dữ liệu mẫu (script `01–16`)**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Mặc định kết nối `.\SQLEXPRESS`, DB `PharmacyManagementDB`, Windows Auth, đã bật cờ `-C` tương thích ODBC 18. Có thể truyền `-ServerInstance "..." -Username "..." -Password "..."` nếu dùng SQL Login, `-SkipSeed` để tạo CSDL trắng không nạp seed, hoặc `-SkipExtendedSeed` để bỏ qua script biên `14–15`.)*

2. **Kiểm tra cấu hình & Build giao diện React**:
   - [`src/Pharmacy.WebApi/appsettings.example.json`](src/Pharmacy.WebApi/appsettings.example.json) đã được đóng gói sẵn để chạy Clean-Room trực tiếp trên `.\SQLEXPRESS`; hoặc copy `appsettings.example.json` thành `appsettings.json` để tùy chỉnh `ConnectionStrings:PharmacyDb` và các key tùy chọn (`GeminiAi`, `OtpSettings`, `GoogleDrive`).
   - Build bundle tĩnh ra `src/Pharmacy.WebApi/wwwroot`:
     ```powershell
     cd .\src\pharmacy-web; npm install; npm run build; cd ..\..
     ```

3. **Biên dịch & Khởi chạy ứng dụng (mặc định `http://localhost:5000`)**:
   ```powershell
   dotnet run --project .\src\Pharmacy.WebApi\Pharmacy.WebApi.csproj --configuration Release
   ```

> **Chế độ Phát triển (Hot-Reload Dev Mode)**:
> Chạy song song Backend (`dotnet run --project .\src\Pharmacy.WebApi\Pharmacy.WebApi.csproj`) ở cổng `5000` và Frontend (`cd .\src\pharmacy-web; npm run dev`) ở cổng `5173` (đã proxy `/api` và `/uploads` → `http://localhost:5000` trong [`vite.config.ts`](src/pharmacy-web/vite.config.ts)). Đặt `PHARMACY_NO_BROWSER=1` nếu không muốn tự mở trình duyệt.

Video Demo (3–5 phút): _(Đang cập nhật link sau khi quay)_

---

## 8. Tài khoản Đăng nhập Mẫu (RBAC)

Tất cả tài khoản seed trong [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) dùng băm **PBKDF2-SHA256 (`100.000 iterations`)**:

| Tên đăng nhập | Mật khẩu | Vai trò | Trạng thái | Mục đích kiểm thử nhanh |
| :--- | :--- | :--- | :---: | :--- |
| `admin` | `Admin@123` | `Admin` (Quản trị viên) | Hoạt động | Toàn quyền hệ thống, duyệt xuất hủy (`BR04`), CRUD khuyến mãi (`BR14`), hủy HĐ/Đổi trả trong 24h (`BR09`/`BR15`), xem `BC01–BC05`, quản lý user, RBAC & cấu hình |
| `kho01` | `Kho@123` | `WarehouseManager` (Thủ kho) | Hoạt động | Danh mục, nhập hàng & trả hàng NCC (trong `/imports`), quản lý lô & kiểm kê, lập phiếu xuất hủy nháp (bị chặn duyệt `403`), trả nợ NCC (`BR13`), xem `BC01–BC02` & Dự báo/Xả kho |
| `banhang01` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Bán thuốc POS (CTKM `BR14` + cảnh báo lâm sàng `BR07+`/`BR11` + quét đơn OCR/QR), đổi trả trong 7 ngày (`BR15`), ca làm việc & dòng tiền, xem `BC03–BC04` |
| `banhang02` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Kiểm thử dữ liệu giao dịch nhiều nhân viên bán hàng |
| `nv_nghi` | `Locked@123` | `Pharmacist` (Khóa mềm) | `IsActive = 0` | Kiểm thử cơ chế chặn đăng nhập tài khoản bị khóa |

---

## 9. Kiểm thử Tự động (xUnit)

| Bộ kiểm thử | Số lượng | Lệnh chạy | Phạm vi kiểm thử |
| :--- | :---: | :--- | :--- |
| **Unit Tests** ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) | **174** | `dotnet test .\tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release` | Headless (In-Memory / Mock): FEFO `BR03`, Entity invariants & BR04 chống tự duyệt, Trả hàng NCC (`SupplierReturnTests`), Post-Commit Event Atomicity, Khung mẫu Excel (`ExcelReportTemplateTests`), OCR/QR đơn thuốc, an toàn lâm sàng `BR07+/BR11`, dự báo `DaysOfSupply`, Strategy `BR12`, công nợ `BR13`, khuyến mãi `BR14`, đổi trả `BR15`, bảng giá, mẫu đơn, ca làm việc, kiểm kê, quy đổi đơn vị, RBAC chống leo quyền/Audit/Backup, Facade, Factory Method, Cross-Module LSP |
| **Integration Tests** ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) | **15** | `dotnet test .\tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release` | SQL Server thực: `IUnitOfWork` ACID Rollback (Fault Injection), duyệt nhập/xuất hủy/chi công nợ, quét lô hết hạn, CRUD khuyến mãi, đổi trả & hoàn ngược kho khi hủy, đối soát `DocumentAuditEngine`, RBAC 3 vai trò, đối chiếu `BC01–BC05` & xuất `.xlsx`/`.pdf` |
| **WebApi Tests** ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) | **18** | `dotnet test .\tests\Pharmacy.WebApi.Tests\Pharmacy.WebApi.Tests.csproj --configuration Release` | `WebApplicationFactory<Program>`: Cookie Auth PBKDF2 & chặn `nv_nghi`, RBAC `403` qua `RoleGuard` (gồm kiểm thử chống leo quyền Admin-only trên `disposals/approve`, `debt-payments/cancel`, `returns/cancel`), CRUD/upload/preview Khung mẫu Excel, 2 điểm Live OCP (`/api/reports/export-formats`, `/api/sales/discount-strategies`), Cross-Module LSP `/api/reports/audit-documents`, stream `.xlsx`/`.pdf`, endpoints POS/Khách hàng/Ca |
| **Toàn bộ Solution** | **207** | `dotnet test PharmacyManagement.sln --configuration Release -m:1` | Chạy tuần tự (`-m:1`) gộp cả Unit + Integration + WebApi Tests |

> **Lưu ý**: `IntegrationTests` và `WebApi.Tests` yêu cầu SQL Server đang chạy với DB đã khởi tạo qua `ResetDatabase.ps1`, nên chạy tuần tự (`-m:1` hoặc từng project, không chạy song song trên cùng một DB), và cần tắt tiến trình `Pharmacy.WebApi` đang chạy nền (nếu có) trước khi build/test để tránh khóa tệp `.dll`. Trạng thái kiểm thử đã xác nhận trực tiếp: **`174/174` Unit + `15/15` Integration + `18/18` WebApi = `207/207 PASS`**.

---

## 10. Điểm Mở rộng Live OCP

Hai điểm mở rộng được chuẩn bị sẵn trong [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) để thêm hành vi mới mà không sửa code lõi:

1. **TV1 — Thêm định dạng xuất báo cáo** *(Factory Method)*: Tạo class implement `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký **1 dòng** trong `ReportExporterFactory` — giao diện React tự nạp qua `GET /api/reports/export-formats`.
2. **TV2 — Thêm chiến lược chiết khấu** *(Strategy)*: Tạo class implement `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy`) và đăng ký **1 dòng** trong `DiscountStrategyResolver` (chạy song song với `dbo.Promotion`) — màn hình POS tự nạp qua `GET /api/sales/discount-strategies`.

---

## 11. Cấu trúc Thư mục Dự án

```text
PharmacyManagement/
├── PharmacyManagement.sln              # Solution .NET 8 (5 src + 3 test projects) + 1 React SPA
├── README.md                           # Tài liệu tổng quan, kiến trúc & hướng dẫn cài đặt
├── Database/                           # SQL Server 3NF & công cụ cài đặt
│   ├── 01_CreateSchema_3NF.sql         # 31 bảng 3NF nền tảng
│   ├── 02_SeedData_120Plus.sql         # Dữ liệu mẫu khớp BC01–BC05
│   ├── 03..16_*.sql                    # Migration mở rộng (VietQR, Barcode, SystemSetting, UnitConversion, AuditLog, WorkShift, PriceBook...)
│   └── ResetDatabase.ps1               # Script reset DB & chạy migration 03–16
├── docs/                               # Tài liệu thiết kế, ôn thi & báo cáo
│   ├── DEFENSE_CHECKLIST_10_OF_10.md   # Checklist bảo vệ đồ án 10/10
│   ├── OOP_STUDY_GUIDE.md              # Bảng tra cứu OOP, SOLID & Design Patterns ôn thi
│   ├── REFACTOR_PLAN.md                # Kế hoạch & kết quả Deep Refactor Đợt 0–3
│   ├── baocao/                         # Báo cáo đồ án cuối kỳ MI4090 (main.pdf & nguồn LaTeX)
│   ├── Diagrams/                       # BFD.pdf, diagram.drawio & Class_Diagrams.md
│   ├── require/                        # Checklist & hướng dẫn chấm điểm BTL
│   └── slide/                          # Slide bảo vệ (main.pdf & nguồn LaTeX)
├── src/                                # Mã nguồn 3-Layer + Modular Monolith (0 tệp > 500 dòng)
│   ├── Pharmacy.Shared/                # Lõi dùng chung: Entities, Contracts, DomainEvents, Exceptions, Security
│   ├── Pharmacy.Infrastructure/        # 21 SQL Repositories (ADO.NET), Config, Backup, AI OCR, FileServices (Excel/PDF)
│   ├── Pharmacy.Inventory/             # Phân hệ Kho thuốc, FEFO, Nhập/Trả NCC/Kiểm kê/Hủy, Công nợ NCC (TV1)
│   ├── Pharmacy.Sales/                 # Phân hệ POS, Khuyến mãi, Đổi trả, Ca làm việc, Báo cáo tổng hợp (TV2)
│   ├── Pharmacy.WebApi/                # ASP.NET Core Web API (22 Controllers theo Inventory/Sales/System, Contracts, Services, SSE)
│   └── pharmacy-web/                   # React 19 + TS + Tailwind v4 (21 màn hình tổ chức theo features/<domain>/<feature>/)
└── tests/                              # Kiểm thử tự động xUnit (207 test cases — 100% PASS)
    ├── Pharmacy.UnitTests/             # 174 Unit Tests
    ├── Pharmacy.IntegrationTests/      # 15 SQL Integration Tests
    └── Pharmacy.WebApi.Tests/          # 18 WebApi Integration Tests
```
