# Hệ Thống Quản Lý Nhà Thuốc Chuẩn GPP (`PharmacyManagement`)

> **Đồ án Lập trình Hướng đối tượng (OOP) — 3-Layer + Modular Monolith (.NET 8 WinForms & SQL Server)**  
> **Trạng thái nhánh `main`**: Build **0 Warning / 0 Error** · Kiểm thử tự động **53/53 PASS** (`41` Unit + `12` Integration) · CSDL chuẩn **3NF (15 bảng)** & **182 dòng dữ liệu mẫu (`BC01–BC05`)** · Sơ đồ BFD & phân công TV1/TV2 chuẩn hóa tại [`docs/`](docs/README.md).

---

## 1. Tổng quan Kiến trúc & Phân công Nghiệp vụ

Hệ thống được tổ chức theo mô hình **3 tầng (UI / BLL / DAL)** kết hợp **Modular Monolith** nhằm tách biệt rạch ròi hai phân hệ nghiệp vụ nhưng giao tiếp xuyên phân hệ thông qua `Pharmacy.Shared.Contracts` (`IInventoryService`, `IInventoryQueryService`, `IPharmacyEventBus`) và lắp ráp tập trung tại [`CompositionRoot.cs`](src/Pharmacy.WinForms/CompositionRoot.cs):

| Phân hệ / Thành viên | Project chính | Phạm vi nghiệp vụ & Mẫu thiết kế |
| :--- | :--- | :--- |
| **Lõi dùng chung (Core Contracts)** | [`Pharmacy.Shared`](src/Pharmacy.Shared) | `BaseEntity`, `IAggregateRoot`, `RoleGuard`, `DomainException`, `IUnitOfWork`, `IInventoryService`, `IPharmacyEventBus` (Observer) |
| **Hạ tầng & CSDL (DAL / Export)** | [`Pharmacy.Infrastructure`](src/Pharmacy.Infrastructure) | `SqlConnectionFactory`, `SqlUnitOfWork`, `Pbkdf2PasswordHasher`, 11 SQL Repositories (ADO.NET Parameterized), `ExcelReportExporter`, `PdfReportExporter`, `DocumentAuditEngine` |
| **TV1 — Kho thuốc, Lô FEFO & Nhập/Hủy** | [`Pharmacy.Inventory`](src/Pharmacy.Inventory) | Danh mục Thuốc / Nhóm thuốc / NCC · Nhập kho & Sinh lô tự động (`BR02`) · **FEFO Allocator** ưu tiên HSD gần nhất (`BR03`) · Quản lý lô chuyên biệt & Đánh dấu hết hạn · Kiểm kê & Xuất hủy có Admin duyệt (`BR04`) · Thanh toán công nợ NCC (`BR13`) · Báo cáo `BC03–BC04` · **GoF**: *Factory Method* (`ReportExporterFactory`), *Observer* (`LowStockAlertObserver`, `NearExpiryAlertObserver`) |
| **TV2 — Bán thuốc POS, Đơn Rx & Tổng hợp** | [`Pharmacy.Sales`](src/Pharmacy.Sales) | Đăng nhập PBKDF2 & RBAC (`BR01`) · Kê đơn Rx còn hạn 5 ngày (`BR05`) · Bán hàng POS xuyên phân hệ (`PharmacyCheckoutFacade`) · Hủy hóa đơn hoàn kho trong 24h (`BR06`) · Báo cáo doanh thu & lãi gộp `BC01, BC02, BC05` · **GoF**: *Facade*, *Strategy* (`DiscountStrategyResolver`), *Observer* (`DashboardMetricsObserver`) |
| **Giao diện Desktop (UI)** | [`Pharmacy.WinForms`](src/Pharmacy.WinForms) | MDI Shell phân quyền (`frmMain`), 15+ màn hình nghiệp vụ `Inventory` & `Sales`, `AppConfigLoader`, `CompositionRoot` |

> **4 Mẫu thiết kế GoF thuộc đủ 3 nhóm**: *Factory Method* (Creational), *Facade* (Structural), *Strategy* & *Observer* (Behavioral).

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **.NET 8 SDK** (Windows x64 — chạy WinForms Desktop).
- **SQL Server** (Express / Developer / LocalDB) và công cụ dòng lệnh `sqlcmd`.

### Quy trình 3 bước
1. **Khởi tạo CSDL 3NF (15 bảng) & 182 dòng Seed Data (`BC01–BC05`)**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Mặc định trỏ `.\SQLEXPRESS`, DB `PharmacyManagementDB`, Windows Auth. Có thể truyền `-ServerInstance "..." -Username "..." -Password "..."` nếu dùng SQL Login.)*

2. **Tạo cấu hình chạy cục bộ từ tệp mẫu** *(bỏ qua bước này nếu `appsettings.json` đã tồn tại)*:
   ```powershell
   Copy-Item .\src\Pharmacy.WinForms\appsettings.example.json .\src\Pharmacy.WinForms\appsettings.json
   ```
   Kiểm tra lại chuỗi kết nối `ConnectionStrings:PharmacyDb` trong [`appsettings.example.json`](src/Pharmacy.WinForms/appsettings.example.json) cho khớp SQL Server trên máy của bạn (`NearExpiryWarningDays = 30`, `PrescriptionValidityDays = 5`, `InvoiceCancelWindowHours = 24`).

3. **Biên dịch & Khởi chạy ứng dụng**:
   ```powershell
   dotnet build PharmacyManagement.sln --configuration Release
   dotnet run --project .\src\Pharmacy.WinForms\Pharmacy.WinForms.csproj --configuration Release
   ```

---

## 3. Tài khoản Đăng nhập Mẫu (RBAC — Seed Data)

Tất cả tài khoản trong [`02_SeedData_120Plus.sql`](Database/02_SeedData_120Plus.sql) dùng băm **PBKDF2-SHA256 (`100.000 iterations`)**:

| Tên đăng nhập | Mật khẩu | Vai trò | Trạng thái | Mục đích kiểm thử nhanh |
| :--- | :--- | :--- | :---: | :--- |
| `admin` | `Admin@123` | `Admin` (Quản trị viên) | Hoạt động | Toàn quyền hệ thống, duyệt phiếu xuất hủy (`BR04`), xem `BC01–BC05`, quản lý user |
| `kho01` | `Kho@123` | `WarehouseStaff` (Thủ kho) | Hoạt động | Quản lý danh mục, nhập hàng, lập phiếu xuất hủy nháp (bị chặn tự duyệt), xem `BC03–BC04` |
| `banhang01` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Bán thuốc POS, kê đơn Rx, hủy hóa đơn trong 24h (`BR06`), xem `BC01–BC02` |
| `banhang02` | `BanHang@123` | `Pharmacist` (Dược sĩ bán hàng) | Hoạt động | Kiểm thử dữ liệu giao dịch nhiều nhân viên bán hàng |
| `nv_nghi` | `Locked@123` | `Pharmacist` (Khóa mềm) | `IsActive = 0` | Kiểm thử cơ chế chặn đăng nhập tài khoản bị vô hiệu hóa (`BR01`) |

---

## 4. Kiểm thử Tự động (53/53 Tests PASS)

Toàn bộ danh sách ca kiểm thử được đối chiếu tại [`docs/02_DuLieu_Va_KiemThu/TestMatrix_Chung.md`](docs/02_DuLieu_Va_KiemThu/TestMatrix_Chung.md):

| Bộ kiểm thử | Số lượng | Lệnh chạy | Đặc tả |
| :--- | :---: | :--- | :--- |
| **Unit Tests** ([`Pharmacy.UnitTests`](tests/Pharmacy.UnitTests)) | **41 / 41** | `dotnet test .\tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release` | Headless (In-Memory / Mock), kiểm tra FEFO `BR03`, Entity invariants, đơn Rx `BR05–BR06`, an toàn lâm sàng `BR07+/BR11`, dự báo `DaysOfSupply`, Strategy `BR12`, thanh toán công nợ `BR13`, quản lý lô, Facade, Factory Method |
| **Integration Tests** ([`Pharmacy.IntegrationTests`](tests/Pharmacy.IntegrationTests)) | **12 / 12** | `dotnet test .\tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release` | Chạy trên SQL Server thực: `IUnitOfWork` ACID Rollback (Fault Injection), duyệt nhập/xuất hủy/chi công nợ `BR02`/`BR04`/`BR13`, quét lô hết hạn, khóa mềm RBAC `BR01`, đối chiếu báo cáo `BC01–BC05` |
| **Toàn bộ Solution** | **53 / 53** | `dotnet test PharmacyManagement.sln --configuration Release` | Chạy gộp cả Unit + Integration Tests |

> Lưu ý: Integration Tests cần SQL Server đang chạy và đã khởi tạo DB bằng `Database\ResetDatabase.ps1` (mặc định đọc cấu hình hoặc biến môi trường kết nối tương ứng).

---

## 5. Điểm Mở rộng Live OCP (Open/Closed Principle)

Hai điểm mở rộng chuẩn bị sẵn trong [`CompositionRoot.cs`](src/Pharmacy.WinForms/CompositionRoot.cs) cho phép thêm hành vi mới trong **≤ 3 phút** mà không phải sửa code cốt lõi đang chạy:

- **TV1 — Thêm định dạng xuất báo cáo mới** *(Factory Method)*: Tạo lớp mới kế thừa `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký **1 dòng** trong `ReportExporterFactory` (`CompositionRoot.cs` dòng 86–90).
- **TV2 — Thêm chính sách chiết khấu mới** *(Strategy)*: Tạo lớp mới kế thừa `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy`) và đăng ký **1 dòng** trong `DiscountStrategyResolver` (`CompositionRoot.cs` dòng 93–98).

---

## 6. Cấu trúc Thư mục Dự án

```text
PharmacyManagement/
├── PharmacyManagement.sln              # Solution .NET 8 (7 projects: 5 src + 2 tests)
├── README.md                           # Tài liệu tổng quan & hướng dẫn chạy nhanh
├── Database/                           # SQL Server 3NF & công cụ cài đặt
│   ├── 01_CreateSchema_3NF.sql         # 15 bảng chuẩn 3NF, PK/FK, Check & Unique Constraints
│   ├── 02_SeedData_120Plus.sql         # 182 dòng dữ liệu mẫu khớp tay BC01–BC05
│   └── ResetDatabase.ps1               # Script tạo mới / reset DB tự động
├── docs/                               # Hồ sơ Phân tích, Thiết kế, Kiểm thử & Bảo vệ
│   ├── README.md                       # Mục lục trung tâm (Docs Hub — đọc bắt đầu tại đây)
│   ├── huongdanchamdiem.pdf            # Rubric & hướng dẫn chấm điểm MI4090
│   ├── phieudanhgia.pdf                # Phiếu đánh giá cuối kỳ nhóm 02 người
│   ├── 01_PhanTich_Va_PhanCong/        # Đối chiếu BFD.pdf, Phân công 50/50 TV1/TV2, Khảo sát, Nghiệp vụ & TK CSDL/GD
│   ├── 02_DuLieu_Va_KiemThu/           # Đối chiếu Seed BC01–BC05, Test Matrix (53/53 PASS), Mutation Log
│   ├── 03_BaoCao_Va_BaoVe/             # Phiếu tự kê khai nhóm & Hướng dẫn Demo/Vấn đáp 6/6 Live Probes
│   └── Diagrams/                       # Sơ đồ BFD.pdf & tệp nguồn diagram.drawio
├── src/                                # Mã nguồn 3-Layer + Modular Monolith
│   ├── Pharmacy.Shared/
│   ├── Pharmacy.Infrastructure/
│   ├── Pharmacy.Inventory/
│   ├── Pharmacy.Sales/
│   └── Pharmacy.WinForms/
└── tests/                              # Kiểm thử tự động xUnit (53/53 PASS)
    ├── Pharmacy.UnitTests/
    └── Pharmacy.IntegrationTests/
```

👉 **Đọc tiếp**: Mở [**Mục lục Tài liệu Trung tâm (`docs/README.md`)**](docs/README.md) để tra cứu nhanh từng tài liệu theo vai trò (Giảng viên chấm điểm, Thành viên nhóm, hoặc Chuẩn bị bảo vệ).
