# Hệ Thống Quản Lý Nhà Thuốc Chuẩn GPP (`PharmacyManagement`)

> **Đồ án Lập trình Hướng đối tượng (OOP) — 3-Layer + Modular Monolith (.NET 8 ASP.NET Core Web API + React 19 TypeScript & SQL Server)**  
> **Trạng thái hoàn thiện (`18/18` chức năng `BFD.pdf`)**: Build Debug & Release **0 Warning / 0 Error** · Kiểm thử tự động **73/73 PASS** (`49` Unit `UT01–UT36` + `15` Integration `IT01–IT15` + `9` WebApi E2E Tests `WT01–WT09`, diệt `7/7` đột biến) · CSDL chuẩn **3NF (18 bảng, 5 `n-n`, 5 FK nối TV2→TV1, 31 FK)** & **190 dòng dữ liệu mẫu (`BC01–BC05`)** · **17 Màn hình React Clinical Clarity** (`2` Login/Shell + `15` Màn hình NV gồm `5` M-D) + **15 WebApi Controllers** · **15 Quy tắc (`BR01–BR15`)** · Tài liệu chuẩn hóa tại [`docs/`](docs/README.md).

---

## 1. Tổng quan Kiến trúc & Phân công Nghiệp vụ

Hệ thống được tổ chức theo mô hình **3 tầng (UI / BLL / DAL)** kết hợp **Modular Monolith** nhằm tách biệt rạch ròi hai phân hệ nghiệp vụ nhưng giao tiếp xuyên phân hệ thông qua `Pharmacy.Shared.Contracts` (`IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`) và lắp ráp tập trung tại [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs):

| Phân hệ / Thành viên | Project chính | Phạm vi nghiệp vụ & Mẫu thiết kế |
| :--- | :--- | :--- |
| **Lõi dùng chung (Core Contracts)** | [`Pharmacy.Shared`](src/Pharmacy.Shared) | `BaseEntity`, `BaseDocument`, `PersonBase`, `User`, `Drug`, `RoleGuard`, `DomainException`, `IUnitOfWork`, `IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus` (Observer) |
| **Hạ tầng & CSDL (DAL / Export)** | [`Pharmacy.Infrastructure`](src/Pharmacy.Infrastructure) | `SqlConnectionFactory`, `SqlUnitOfWork`, `Pbkdf2PasswordHasher`, **13 SQL Repositories** (6 TV1 + 7 TV2, 100% ADO.NET `SqlParameter`), `ExcelReportExporter`, `PdfReportExporter` |
| **TV1 — Kho thuốc, Lô FEFO, Nhập/Hủy & Công nợ** | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) | Danh mục Thuốc / Quản lý Nhóm thuốc (Thêm/Sửa/Khóa) / NCC · Nhập kho & Sinh lô tự động (`BR01–BR02`) · **FEFO Allocator** ưu tiên HSD gần nhất (`BR03`) · Quản lý lô chuyên biệt & Đánh dấu hết hạn · **Kiểm kê chênh lệch tồn theo lô** & Xuất hủy có Admin duyệt (`BR04`) · Hoàn kho & Trừ ngược lô khi hủy đổi trả (`BR05`, `DeductSpecificBatchStock`) · Thanh toán công nợ NCC (`BR13`) · Báo cáo `BC01–BC02` · `DocumentAuditEngine` (LSP nối trực tiếp UI `RevenueProfitReportPage`) · **GoF**: *Factory Method* (`ReportExporterFactory`), *Observer* (`LowStockAlertObserver`, `NearExpiryAlertObserver`) |
| **TV2 — Bán thuốc POS, KM, Đổi trả & Tổng hợp** | [`Pharmacy.Sales`](src/Pharmacy.Sales) | Đăng nhập PBKDF2, Đổi mật khẩu cá nhân, Đăng xuất (`AuthUserService`) & RBAC 3 vai trò · Khách hàng, dị ứng chéo nhóm dược lý (`BR07+`) & 4 hạng thành viên (`BR10`) · Danh mục Khuyến mãi (`BR14`) · Đơn thuốc Rx còn hạn 5 ngày (`BR06`, cho sửa đơn `Pending`) · Bán hàng POS xuyên phân hệ (`PharmacyCheckoutFacade`, `BR08`, tích hợp cảnh báo lâm sàng `ClinicalSafetyAdvisor` `BR11`) · Hủy hóa đơn trong 24h (`BR09`) · Quản lý Đổi trả hoàn kho & hoàn ngược tồn khi hủy + chuyển nhanh POS đổi thuốc (`BR15`) · Dự báo `DaysOfSupply` & Xả kho cận date (`BR12`, đúng 2 tab mục `5.4`) · Báo cáo `BC03–BC05` (trừ hoàn đổi trả, `BC04` phụ trợ `5.1`) · **GoF**: *Facade*, *Strategy* (4 Concrete + `CatalogPromotionDiscountStrategy` & `DiscountStrategyResolver`), *Observer* (`DashboardMetricsObserver`) |
| **Giao diện Web & API (UI)** | [`Pharmacy.WebApi`](src/Pharmacy.WebApi) + [`pharmacy-web`](src/pharmacy-web) | ASP.NET Core Web API (`15` Controllers + Cookie RBAC + SSE Realtime) & React 19 + TypeScript + Tailwind CSS (Stitch *Clinical Clarity*, **17 màn hình**, **5 M-D**, 100% Offline `@fontsource` + `lucide-react`), `AppConfigLoader`, [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) |

> **4 Mẫu thiết kế GoF thuộc đủ 3 nhóm**: *Factory Method* (Creational), *Facade* (Structural), *Strategy* & *Observer* (Behavioral).

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **.NET 8 SDK** & **Node.js 20+** (cho build giao diện React `src/pharmacy-web`).
- **SQL Server** (Express / Developer / LocalDB) và công cụ dòng lệnh `sqlcmd`.

### Quy trình 3 bước
1. **Khởi tạo CSDL 3NF (18 bảng) & 190 dòng Seed Data (`BC01–BC05`)**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Mặc định trỏ `.\SQLEXPRESS`, DB `PharmacyManagementDB`, Windows Auth. Có thể truyền `-ServerInstance "..." -Username "..." -Password "..."` nếu dùng SQL Login.)*

2. **Tạo cấu hình chạy cục bộ & Build giao diện React** *(bỏ qua copy nếu `appsettings.json` đã tồn tại)*:
   ```powershell
   Copy-Item .\src\Pharmacy.WebApi\appsettings.example.json .\src\Pharmacy.WebApi\appsettings.json
   cd .\src\pharmacy-web; npm install; npm run build; cd ..\..
   ```
   Kiểm tra lại chuỗi kết nối `ConnectionStrings:PharmacyDb` trong [`appsettings.example.json`](src/Pharmacy.WebApi/appsettings.example.json) cho khớp SQL Server trên máy của bạn (`NearExpiryWarningDays = 30`, `PrescriptionValidityDays = 5`, `InvoiceCancelWindowHours = 24`).

3. **Biên dịch & Khởi chạy ứng dụng (1 lệnh — tự mở `http://localhost:5000`)**:
   ```powershell
   dotnet build PharmacyManagement.sln --configuration Release
   dotnet run --project .\src\Pharmacy.WebApi\Pharmacy.WebApi.csproj --configuration Release
   ```

---

## 3. Tài khoản Đăng nhập Mẫu (RBAC — Seed Data)

Tất cả tài khoản trong [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) dùng băm **PBKDF2-SHA256 (`100.000 iterations`)**:

| Tên đăng nhập | Mật khẩu | Vai trò | Trạng thái | Mục đích kiểm thử nhanh |
| :--- | :--- | :--- | :---: | :--- |
| `admin` | `Admin@123` | `Admin` (Quản trị viên) | Hoạt động | Toàn quyền hệ thống, duyệt xuất hủy (`BR04`), quản lý khuyến mãi (`BR14`), hủy HĐ/Đổi trả trong 24h (`BR09`/`BR15`), xem `BC01–BC05`, quản lý user |
| `kho01` | `Kho@123` | `WarehouseManager` (Thủ kho) | Hoạt động | Quản lý danh mục, nhập hàng, quản lý lô, lập phiếu xuất hủy nháp (bị chặn tự duyệt), trả nợ NCC (`BR13`), xem `BC01–BC02` & Dự báo/Xả kho |
| `banhang01` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Bán thuốc POS (chọn CTKM `BR14` + cảnh báo lâm sàng `BR07+`/`BR11`), kê/sửa đơn Rx `Pending` (`BR06`), lập đổi trả trong 7 ngày (`BR15`), đổi MK cá nhân, xem `BC03–BC04` |
| `banhang02` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Kiểm thử dữ liệu giao dịch nhiều nhân viên bán hàng |
| `nv_nghi` | `Locked@123` | `Pharmacist` (Khóa mềm) | `IsActive = 0` | Kiểm thử cơ chế chặn đăng nhập tài khoản bị vô hiệu hóa |

---

## 4. Kiểm thử Tự động (73/73 Tests PASS)

Toàn bộ danh sách ca kiểm thử được đối chiếu tại [`docs/02_Data_And_Testing/Test_Matrix.md`](docs/02_Data_And_Testing/Test_Matrix.md) và biên bản diệt `7/7` đột biến thật (`3/3` TV1 + `4/4` TV2) tại [`docs/02_Data_And_Testing/Mutation_Check_Log.md`](docs/02_Data_And_Testing/Mutation_Check_Log.md):

| Bộ kiểm thử | Số lượng | Lệnh chạy | Đặc tả |
| :--- | :---: | :--- | :--- |
| **Unit Tests** ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) | **49 / 49** | `dotnet test .\tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release` | Headless (In-Memory / Mock), phủ trọn `UT01–UT36`: FEFO `BR03`, Entity invariants, đơn Rx `BR06` (tạo/sửa `Pending`), an toàn lâm sàng `BR07+/BR11`, dự báo `DaysOfSupply`, Strategy `BR12`, thanh toán công nợ `BR13`, khuyến mãi `BR14`, đổi trả & hoàn ngược kho khi hủy `BR15`, kiểm kê kho & nhóm thuốc, đổi MK cá nhân & Logout, Facade, Factory Method, Cross-Module LSP |
| **Integration Tests** ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) | **15 / 15** | `dotnet test .\tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release` | Chạy trên SQL Server thực, phủ trọn `IT01–IT15`: `IUnitOfWork` ACID Rollback (Fault Injection), duyệt nhập/xuất hủy/chi công nợ `BR02`/`BR04`/`BR13`, quét lô hết hạn, CRUD khuyến mãi `BR14`, đổi trả & hoàn ngược kho khi hủy + chặn thiếu tồn `BR15`, đổi MK cá nhân, sửa đơn Rx `Pending`, đối soát 6 loại `BaseDocument` thực (`DocumentAuditEngine`), RBAC 3 vai trò, đối chiếu `BC01–BC05` & xuất `.xlsx`/`.pdf` |
| **WebApi E2E Tests** ([`Pharmacy.WebApi.Tests`](tests/Pharmacy.WebApi.Tests)) | **9 / 9** | `dotnet test .\tests\Pharmacy.WebApi.Tests\Pharmacy.WebApi.Tests.csproj --configuration Release` | Kiểm thử `WebApplicationFactory<Program>` (`WT01–WT09`): Cookie Auth PBKDF2 & chặn tài khoản khóa `nv_nghi`, RBAC `403` cho cả kho & bán thuốc, 2 điểm Live OCP, Cross-Module LSP `/api/reports/audit-documents`, an toàn lâm sàng `BR07+/BR11`, xem trước chiết khấu `BR12`, xuất stream `.xlsx`/`.pdf` cho `BC01`, `BC03`, `BC05`, `forecast`, `clearance` |
| **Toàn bộ Solution** | **73 / 73** | `dotnet test PharmacyManagement.sln --configuration Release -m:1` | Chạy tuần tự gộp cả Unit + Integration + WebApi E2E Tests (**100% PASS**) |

> Lưu ý: Integration & WebApi Tests cần SQL Server đang chạy và đã khởi tạo DB bằng `Database\ResetDatabase.ps1`. Khi chạy toàn bộ Solution, dùng cờ `-m:1` để `Pharmacy.IntegrationTests` (reset DB 15 lần nối tiếp) không chạy đè song song với `Pharmacy.WebApi.Tests` trên cùng `PharmacyManagementDB`.

---

## 5. Điểm Mở rộng Live OCP (Open/Closed Principle)

Hai điểm mở rộng chuẩn bị sẵn trong [`PharmacyComposition.cs`](src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) cho phép thêm hành vi mới trong **≤ 3 phút** mà không phải sửa code cốt lõi đang chạy:

- **TV1 — Thêm định dạng xuất báo cáo mới** *(Factory Method)*: Tạo lớp mới kế thừa `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký **1 dòng** trong `ReportExporterFactory` (`PharmacyComposition.cs`) — React UI tự nạp qua `GET /api/reports/export-formats`.
- **TV2 — Thêm chính sách chiết khấu mới** *(Strategy)*: Tạo lớp mới kế thừa `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy`) và đăng ký **1 dòng** trong `DiscountStrategyResolver` (`PharmacyComposition.cs`, hoạt động song song với tra cứu động `dbo.Promotion`) — POS React tự nạp qua `GET /api/sales/discount-strategies`.

---

## 6. Cấu trúc Thư mục Dự án

```text
PharmacyManagement/
├── PharmacyManagement.sln              # Solution .NET 8 (8 projects: 5 src + 3 tests)
├── README.md                           # Tài liệu tổng quan & hướng dẫn chạy nhanh
├── Database/                           # SQL Server 3NF & công cụ cài đặt
│   ├── 01_CreateSchema_3NF.sql         # 18 bảng chuẩn 3NF, 31 FK (5 n-n, 5 FK TV2->TV1)
│   ├── 02_SeedData_120Plus.sql         # 190 dòng dữ liệu mẫu khớp tay BC01–BC05
│   └── ResetDatabase.ps1               # Script tạo mới / reset DB tự động
├── docs/                               # Hồ sơ Phân tích, Thiết kế, Kiểm thử & Bảo vệ
│   ├── README.md                       # Mục lục trung tâm (Docs Hub — đọc bắt đầu tại đây)
│   ├── Grading_Guide.pdf            # Rubric & hướng dẫn chấm điểm MI4090
│   ├── Evaluation_Form.pdf                # Phiếu đánh giá cuối kỳ nhóm 02 người
│   ├── 01_Analysis_And_Allocation/        # Đối chiếu BFD.pdf (18/18 DONE), Phân công 50/50 TV1/TV2, Khảo sát, Nghiệp vụ & TK CSDL/GD
│   ├── 02_Data_And_Testing/           # Đối chiếu Seed BC01–BC05, Test Matrix (73/73 PASS), Mutation Log (7/7 diệt)
│   ├── 03_Reports_And_Defense/             # Phiếu tự kê khai nhóm & Hướng dẫn Demo/Vấn đáp 6/6 Live Probes
│   └── Diagrams/                       # Sơ đồ BFD.pdf & tệp nguồn diagram.drawio (BFD + Sales UML/ERD + Sequence Đổi trả)
├── src/                                # Mã nguồn 3-Layer + Modular Monolith
│   ├── Pharmacy.Shared/
│   ├── Pharmacy.Infrastructure/
│   ├── Pharmacy.Inventory/
│   ├── Pharmacy.Sales/
│   ├── Pharmacy.WebApi/                  # ASP.NET Core Web API (15 Controllers + SSE)
│   └── pharmacy-web/                     # React 19 + TS + Tailwind (17 màn hình Stitch)
└── tests/                                # Kiểm thử tự động xUnit (73/73 PASS)
    ├── Pharmacy.UnitTests/
    ├── Pharmacy.IntegrationTests/
    └── Pharmacy.WebApi.Tests/
```

👉 **Đọc tiếp**: Mở [**Mục lục Tài liệu Trung tâm (`docs/README.md`)**](docs/README.md) để tra cứu nhanh từng tài liệu theo vai trò (Giảng viên chấm điểm, Thành viên nhóm, hoặc Chuẩn bị bảo vệ).
