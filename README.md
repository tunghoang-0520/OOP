# Hệ thống Quản lý Nhà thuốc GPP — Pharmacy Management System (MI4090)

> **Bài tập lớn môn Hệ thống Thông tin Quản lý (MI4090 — Nhóm 02 sinh viên)**  
> **Nền tảng**: .NET 8.0 WinForms · C# 12 · SQL Server 2022 Express (ADO.NET thuần 100% `SqlParameter`) · xUnit + Moq · ClosedXML (Excel) · QuestPDF (PDF Unicode).

- **Repository**: https://github.com/tunghoang-0520/OOP

---

## 1. Tổng quan Kiến trúc & Điểm nổi bật

Hệ thống được xây dựng theo **Kiến trúc 3 tầng tách module dọc (Vertical Slicing / Modular Monolith)** với **0 Circular Dependency** và **0 phụ thuộc SQL/WinForms trong lõi nghiệp vụ**:

| Project | Vai trò & Trách nhiệm | Tham chiếu (`ProjectReference`) |
| :--- | :--- | :--- |
| `src/Pharmacy.Shared` | **Shared Kernel**: `BaseEntity`, `BaseDocument` (LSP #1), `PersonBase` (LSP #2), `Thuoc`, `NguoiDung`, `RoleGuard`, `CurrentUserContext`, cây `PharmacyDomainException` (7 lớp con), hợp đồng ISP/DIP (`IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IPharmacyEventBus`, `IReportExporter`) & Domain Events. | *(Không phụ thuộc dự án nào)* |
| `src/Pharmacy.Inventory` | **Phân hệ TV1 (Kho thuốc, Lô FEFO & Nhập/Hủy)**: 7 Rich Domain Entities (`NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy`), `FefoAllocator`, `InventoryService`, `CatalogService`, `ProcurementService`, `StockDisposalService`, `InventoryReportService`, `DocumentAuditEngine` (Cross-Module LSP), `ReportExporterFactory` (Factory Method), `LowStockAlertObserver`, `NearExpiryAlertObserver`. | `Pharmacy.Shared` |
| `src/Pharmacy.Sales` | **Phân hệ TV2 (Bán thuốc POS, Đơn Rx, Khách hàng & BC Tổng hợp)**: 5 Rich Domain Entities (`KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`), 5 Services RBAC (`AuthUserService`, `CustomerService`, `PrescriptionService`, `SalesService`, `ConsolidatedReportService`), `IDiscountStrategy` (Strategy: `NoDiscount`, `MemberTier`, `BulkOrder` + `DiscountStrategyResolver`), `PharmacyCheckoutFacade` (Facade cầu nối ACID TV1↔TV2), `PharmacyEventBus`, `DashboardMetricsObserver`. | `Pharmacy.Shared` |
| `src/Pharmacy.Infrastructure` | **DAL & Adapters**: `AppConfigLoader`, `SqlConnectionFactory`, `SqlUnitOfWork` (ACID Transaction xuyên bảng TV1–TV2), 10 SQL Repositories (`100% SqlParameter`, `0 N+1 query`), `Pbkdf2PasswordHasher` (PBKDF2-SHA256 + 16-byte Salt), `ExcelReportExporter` (`ClosedXML`), `PdfReportExporter` (`QuestPDF` nhúng font Arial Unicode). | `Shared`, `Inventory`, `Sales` |
| `src/Pharmacy.WinForms` | **Presentation Layer & Composition Root**: `CompositionRoot.cs` (điểm lắp ráp DI duy nhất), `Program.cs` (Global Exception Handler), `frm000_Login`, `frm000_MainShell`, 10 Form nghiệp vụ (4 Form Master-Detail + 3 Danh mục + 2 Báo cáo + 1 Quản trị User RBAC), `UITheme`, `UIFormatHelper`, `FormValidationHelper`. | `Shared`, `Inventory`, `Sales`, `Infrastructure` |
| `tests/Pharmacy.UnitTests` | **Unit Tests độc lập (Headless)**: xUnit + Moq, **0 tham chiếu SQL/Infrastructure**, chạy PASS 100% khi tắt SQL Server. | `Shared`, `Inventory`, `Sales` |
| `tests/Pharmacy.IntegrationTests` | **Integration Tests trên SQL Server thật**: tự động nạp sạch `01_CreateSchema_3NF.sql` + `02_SeedData_120Plus.sql`, kiểm chứng luồng liên PH, ACID Rollback (Fault-Injection), đối chứng `BC01–BC05` và RBAC 3 vai trò vượt UI. | `Shared`, `Inventory`, `Sales`, `Infrastructure` |

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **Windows 10/11 (x64)**
- **.NET 8.0 SDK** (`dotnet --version` ≥ `8.0.x`)
- **SQL Server 2019 / 2022 Express** (mặc định instance `.\SQLEXPRESS`, Windows Authentication) + **ODBC Driver / `sqlcmd`**

### Bước 1 — Clone mã nguồn & tạo tệp cấu hình duy nhất (~30 giây)
Dự án **không hard-code chuỗi kết nối** và đọc duy nhất từ tệp `src/Pharmacy.WinForms/appsettings.json`:

```powershell
git clone https://github.com/tunghoang-0520/OOP.git
cd OOP
Copy-Item src\Pharmacy.WinForms\appsettings.example.json src\Pharmacy.WinForms\appsettings.json
```

> Nếu máy của bạn dùng tên SQL Server Instance khác `.\SQLEXPRESS` (ví dụ `localhost` hoặc `(localdb)\MSSQLLocalDB`), mở `src\Pharmacy.WinForms\appsettings.json` và sửa duy nhất dòng `"PharmacyDb"`.

### Bước 2 — Tái tạo sạch CSDL 3NF (14 bảng) & Seed Data (178 bản ghi) (~30 giây)

```powershell
powershell -ExecutionPolicy Bypass -File Database\ResetDatabase.ps1
```

*(Nếu `sqlcmd` chưa nằm trong `PATH` mặc định của phiên PowerShell, thêm đường dẫn `Client SDK\ODBC` trước khi chạy `ResetDatabase.ps1`.)*

### Bước 3 — Biên dịch & Khởi chạy ứng dụng WinForms (~60 giây)

```powershell
dotnet build PharmacyManagement.sln --configuration Release
dotnet run --project src\Pharmacy.WinForms\Pharmacy.WinForms.csproj --configuration Release
```

Đóng gói bản thực thi **Release** độc lập (nếu cần bàn giao):
```powershell
dotnet publish src\Pharmacy.WinForms\Pharmacy.WinForms.csproj -c Release -o publish\PharmacyApp
Copy-Item src\Pharmacy.WinForms\appsettings.example.json publish\PharmacyApp\appsettings.json
```

---

## 3. Tài khoản Đăng nhập Mẫu & Ma trận Quyền RBAC

Toàn bộ mật khẩu trong `Database/02_SeedData_120Plus.sql` đều được băm thật bằng **`Pbkdf2PasswordHasher`** (`PBKDF2-HMAC-SHA256`, `100.000` vòng lặp, salt 16 bytes) và kiểm tra quyền trực tiếp tại **tầng Service** thông qua `RoleGuard` (không chỉ ẩn nút trên giao diện):

| Tên đăng nhập | Mật khẩu | Vai trò (`UserRole`) | Trạng thái | Quyền nghiệp vụ chính |
| :--- | :--- | :--- | :---: | :--- |
| **`admin`** | `Admin@123` | `Admin` (Chủ nhà thuốc) | Hoạt động | Toàn quyền 2 phân hệ: Duyệt Xuất hủy (`BR04`), Hủy Hóa đơn trong 24h (`BR09`), Quản trị User/RBAC (`UC09`), Xem Báo cáo Lợi nhuận gộp Tổng hợp `BC05`. |
| **`kho01`** | `Kho@123` | `WarehouseManager` (Dược sĩ Kho) | Hoạt động | Quản lý Danh mục Thuốc/NCC, Lập & Duyệt Phiếu nhập kho, Lập Phiếu xuất hủy nháp, Xem `BC01–BC02` (bị chặn bán hàng, hủy hóa đơn, duyệt xuất hủy, xem `BC05`). |
| **`banhang01`** *(hoặc **`banhang02`**)* | `BanHang@123` | `Pharmacist` (Dược sĩ Bán hàng) | Hoạt động | Quản lý Khách hàng, Tiếp nhận Đơn thuốc Rx (`BR06`), Bán thuốc POS theo FEFO (`UC07`), Xem `BC03–BC04` (bị chặn hủy hóa đơn `Completed`, quản trị User, nhập kho, xem `BC05`). |
| `nv_nghi` | `Locked@123` | `Pharmacist` | **Đã khóa (`IsActive = 0`)** | Tài khoản kiểm thử chặn đăng nhập tài khoản bị khóa mềm. |

---

## 4. Chạy Kiểm thử Tự động (Unit Tests & Integration Tests)

### 4.1. Chạy Unit Tests độc lập (KHÔNG cần SQL Server — Headless 100%)
`tests/Pharmacy.UnitTests` không tham chiếu `Pharmacy.Infrastructure` hay `SqlClient`, sử dụng **Moq** & **Stub** để giả lập biên tích hợp `IInventoryService` / `IInventoryQueryService` / `IPharmacyEventBus` / `BaseDocument`, chạy **PASS 100% ngay cả khi tắt dịch vụ SQL Server**:

```powershell
dotnet test tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release --verbosity normal
```

### 4.2. Chạy Integration Tests trên SQL Server thật (`IT01–IT10`)
Mỗi ca kiểm thử trong `tests/Pharmacy.IntegrationTests` tự động nạp sạch `01_CreateSchema_3NF.sql` và `02_SeedData_120Plus.sql`, kiểm chứng:
- **TV1 (`IT01`, `IT03`, `IT05`, `IT08`, `IT09`)**: Duyệt nhập kho → FEFO (`IT01`), Admin duyệt xuất hủy → chặn bán (`IT03`), ACID Rollback công nợ NCC (`IT05`), đối chứng `BC01–BC02` & xuất Excel/PDF (`IT08`), RBAC Service (`IT09`).
- **TV2 (`IT02`, `IT04`, `IT06`, `IT07`, `IT10`)**: Hủy hóa đơn hoàn tồn TV1 (`IT02`), ACID Rollback bán/hủy qua `FaultInjectingKhachHangRepository` (`IT04`, `IT06`), đối chứng `BC03–BC05` (`DoanhThuThuc = 20,049,720`, `COGS = 14,477,000`, `ThietHai = 1,380,000`, `LoiNhuanGop = 4,192,720`, `20.91%` — `IT07`), RBAC 3 vai trò vượt UI (`IT10`).

```powershell
dotnet test tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --configuration Release --verbosity normal
```

### 4.3. Chạy toàn bộ bộ kiểm thử của Solution
```powershell
dotnet test PharmacyManagement.sln --configuration Release
```

---

## 5. Điểm mở Live OCP (Mở rộng không sửa mã cũ)

Cả hai phân hệ đều thiết kế điểm mở rộng tuân thủ **Open/Closed Principle (OCP)** lắp ráp duy nhất tại [`src/Pharmacy.WinForms/CompositionRoot.cs`](src/Pharmacy.WinForms/CompositionRoot.cs):
- **TV1 — GoF Factory Method (`IReportExporter`)**: Tạo lớp mới cài đặt `IReportExporter` (ví dụ `CsvReportExporter`) và đăng ký thêm 1 dòng vào `ReportExporterFactory` trong `CompositionRoot.cs` → tự động xuất hiện trong ComboBox xuất báo cáo trên cả `frm_bc_TonKhoCanDate` và `frm_bc_DoanhThuLoiNhuan`.
- **TV2 — GoF Strategy (`IDiscountStrategy`)**: Tạo lớp mới cài đặt `IDiscountStrategy` (ví dụ `HolidayDiscountStrategy` giảm 15% cho đơn ≥ 500.000đ) và đăng ký thêm 1 dòng vào `DiscountStrategyResolver` trong `CompositionRoot.cs` → tự động xuất hiện và tính tiền động trên `frm_nv_BanThuocHoaDon` mà không sửa bất kỳ dòng code cũ nào.

---

## 6. Cấu trúc Thư mục & Tài liệu Kỹ thuật

```text
PharmacyManagement.sln
├── Database/
│   ├── 01_CreateSchema_3NF.sql              # 14 bảng 3NF (4 bảng n-n, 3 FK TV2→TV1, CHECK, INDEX)
│   ├── 02_SeedData_120Plus.sql              # 178 bản ghi lịch sử 3 tháng (09–11/2026) dùng chung TV1↔TV2
│   └── ResetDatabase.ps1                    # Script tái lập CSDL 1-click
├── Resource/Fonts/                          # Font Arial Unicode nhúng xuất PDF sạch dấu tiếng Việt
├── docs/
│   ├── PhanTich_TV1_KhoNhapHuy.md           # Phân tích 4W+1H, 2 biểu mẫu gốc & UC01–UC05 (TV1)
│   ├── SeedData_ExpectedReports.md          # Bảng tính tay đối chứng 100% BC01–BC05
│   ├── TestMatrix_Chung.md                  # Ma trận truy vết ca kiểm thử UT01–UT20 & IT01–IT10
│   ├── MutationCheck_Log.md                 # Biên bản Mutation Check 3/3 đột biến (TV1)
│   ├── UML_Code_Audit_TV2.md                # Báo cáo kiểm toán chéo mã nguồn ↔ UML (TV2)
│   ├── BaoCao_Va_Slide_TV1.md               # Đề cương Báo cáo, Slide & kịch bản Demo TV1
│   ├── KichBan_Demo_Va_VanDap_TV1.md        # Cẩm nang tổng duyệt 6/6 Live Probes TV1
│   └── Diagrams/                            # BFD, PackageDiagram 3 tầng, UML Tổng, 6 sơ đồ Seq/State (TV1 & TV2)
├── src/                                     # 5 Projects (Shared, Inventory, Sales, Infrastructure, WinForms)
└── tests/                                   # 2 Projects (Pharmacy.UnitTests, Pharmacy.IntegrationTests)
```
