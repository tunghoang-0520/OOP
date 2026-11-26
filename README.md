# Hệ thống Quản lý Nhà thuốc GPP — Pharmacy Management System (MI4090)

> **Bài tập lớn môn Hệ thống Thông tin Quản lý (MI4090 — Nhóm 02 sinh viên)**  
> **Nền tảng**: .NET 8.0 WinForms · C# 12 · SQL Server 2022 Express (ADO.NET thuần 100% `SqlParameter`) · xUnit + Moq · ClosedXML (Excel) · QuestPDF (PDF Unicode).

---

## 1. Tổng quan Kiến trúc & Điểm nổi bật

Hệ thống được xây dựng theo **Kiến trúc 3 tầng tách module dọc (Vertical Slicing)** với **0 Circular Dependency** và **0 phụ thuộc SQL/WinForms trong lõi nghiệp vụ**:

| Project | Vai trò & Trách nhiệm | Tham chiếu (`ProjectReference`) |
| :--- | :--- | :--- |
| `src/Pharmacy.Shared` | **Shared Kernel**: `BaseEntity`, `BaseDocument` (LSP #1), `PersonBase` (LSP #2), `Thuoc`, `NguoiDung`, `RoleGuard`, `CurrentUserContext`, cây `PharmacyDomainException` (7 lớp con), hợp đồng ISP/DIP (`IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IPharmacyEventBus`, `IReportExporter`) & Domain Events. | *(Không phụ thuộc dự án nào)* |
| `src/Pharmacy.Inventory` | **Phân hệ TV1 (Kho thuốc, Lô FEFO & Nhập/Hủy)**: 7 Rich Domain Entities (`NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy`), `FefoAllocator`, `InventoryService`, `CatalogService`, `ProcurementService`, `StockDisposalService`, `InventoryReportService`, `DocumentAuditEngine` (Cross-Module LSP), `ReportExporterFactory` (Factory Method), `LowStockAlertObserver`, `NearExpiryAlertObserver`. | `Pharmacy.Shared` |
| `src/Pharmacy.Sales` | **Phân hệ TV2 (Bán thuốc POS, Đơn Rx, Khách hàng & BC Tổng hợp)**: 5 Rich Domain Entities (`KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`), 5 Services RBAC (`AuthUserService`, `CustomerService`, `PrescriptionService`, `SalesService`, `ConsolidatedReportService`), `IDiscountStrategy` (Strategy: `NoDiscount`, `MemberTier`, `BulkOrder` + `DiscountStrategyResolver`), `PharmacyCheckoutFacade` (Facade cầu nối ACID TV1↔TV2), `PharmacyEventBus`, `DashboardMetricsObserver`. | `Pharmacy.Shared` |
| `src/Pharmacy.Infrastructure` | **DAL & Adapters**: `AppConfigLoader`, `SqlConnectionFactory`, `SqlUnitOfWork` (ACID Transaction xuyên bảng TV1–TV2), 10 SQL Repositories (`100% SqlParameter`, `0 N+1 query`), `Pbkdf2PasswordHasher` (PBKDF2-SHA256 + 16-byte Salt), `ExcelReportExporter`, `PdfReportExporter`. | `Shared`, `Inventory`, `Sales` |
| `src/Pharmacy.WinForms` | **Presentation Layer & Composition Root**: `CompositionRoot.cs` (điểm lắp ráp DI duy nhất), `Program.cs` (Global Exception Handler), `frm000_Login`, `frm000_MainShell`, 10 Form nghiệp vụ (4 Form Master-Detail + 3 Danh mục + 2 Báo cáo + 1 Quản trị User RBAC), `UITheme`, `UIFormatHelper`, `FormValidationHelper`. | `Shared`, `Inventory`, `Sales`, `Infrastructure` |
| `tests/Pharmacy.UnitTests` | **Unit Tests độc lập (Headless)**: xUnit + Moq, **0 tham chiếu SQL/Infrastructure**, chạy PASS 100% khi tắt SQL Server. | `Shared`, `Inventory`, `Sales` |
| `tests/Pharmacy.IntegrationTests` | **Integration Tests trên SQL Server thật**: tự động nạp sạch `01_CreateSchema_3NF.sql` + `02_SeedData_120Plus.sql`, kiểm chứng ACID Rollback xuyên phân hệ (Decorator Fault-Injection), đối chiếu `BC05` và RBAC 3 vai trò vượt UI. | `Shared`, `Inventory`, `Sales`, `Infrastructure` |

---

## 2. Hướng dẫn Cài đặt & Chạy Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **Windows 10/11 (x64)**
- **.NET 8.0 SDK** (`dotnet --version` ≥ `8.0.x`)
- **SQL Server 2019 / 2022 Express** (mặc định instance `.\SQLEXPRESS`, Windows Authentication) + **ODBC Driver / `sqlcmd`** (hoặc chỉ cần dịch vụ SQL Server đang chạy nếu nạp DB qua Integration Tests).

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

Tuỳ chọn chỉ định Server / tài khoản SQL khác mặc định:
```powershell
powershell -ExecutionPolicy Bypass -File Database\ResetDatabase.ps1 -ServerInstance "localhost" -DatabaseName "PharmacyManagementDB"
```

> **Lưu ý trên Windows 11 cài song song `go-sqlcmd` & ODBC 17**: nếu `sqlcmd` báo lỗi kết nối Shared Memory trên `.\SQLEXPRESS`, thêm đường dẫn ODBC 17 lên đầu `PATH` trước khi chạy script:
> ```powershell
> $env:PATH = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn;" + $env:PATH
> powershell -ExecutionPolicy Bypass -File Database\ResetDatabase.ps1
> ```

### Bước 3 — Biên dịch & Khởi chạy ứng dụng WinForms (~60 giây)

```powershell
dotnet build PharmacyManagement.sln
dotnet run --project src\Pharmacy.WinForms\Pharmacy.WinForms.csproj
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
`tests/Pharmacy.UnitTests` không tham chiếu `Pharmacy.Infrastructure` hay `SqlClient`, sử dụng **Moq** để giả lập biên tích hợp `IInventoryService` / `IInventoryQueryService` và chạy **PASS 100% ngay cả khi đã tắt hẳn dịch vụ SQL Server**:

```powershell
dotnet test tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --verbosity normal
```

### 4.2. Chạy Integration Tests trên SQL Server thật
Mỗi ca kiểm thử trong `tests/Pharmacy.IntegrationTests` tự động nạp sạch `01_CreateSchema_3NF.sql` và `02_SeedData_120Plus.sql` qua ADO.NET (đọc chuỗi kết nối từ `appsettings.json`), kiểm chứng:
- `IT02`: Hủy hóa đơn `Completed` (`HD-202611-007`) hoàn tồn kho TV1 + trừ điểm khách hàng.
- `IT04` & `IT06`: Tiêm lỗi có chủ đích bằng GoF Decorator `FaultInjectingKhachHangRepository` chứng minh **ACID Rollback 100%** xuyên bảng TV1–TV2.
- `IT07`: Đối chiếu `BC05` (và `BC03–BC04`) khớp từng đồng với bảng tính tay `docs/SeedData_ExpectedReports.md` (`DoanhThuThuc = 20,049,720`, `COGS = 14,477,000`, `ThietHai = 1,380,000`, `LoiNhuanGop = 4,192,720`, `20.91%`).
- `IT10`: Gọi thẳng Service/Facade (vượt UI) chứng minh RBAC 3 vai trò (`Admin`, `WarehouseManager`, `Pharmacist`).

```powershell
dotnet test tests\Pharmacy.IntegrationTests\Pharmacy.IntegrationTests.csproj --verbosity normal
```

### 4.3. Chạy toàn bộ bộ kiểm thử của Solution
```powershell
dotnet test PharmacyManagement.sln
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
│   ├── 01_CreateSchema_3NF.sql          # 14 bảng 3NF (4 bảng n-n, 3 FK TV2→TV1, 36 CHECK, 27 INDEX)
│   ├── 02_SeedData_120Plus.sql          # 178 bản ghi lịch sử 3 tháng (09–11/2026) dùng chung TV1↔TV2
│   └── ResetDatabase.ps1                # Script tái lập CSDL 1-click
├── Resource/Fonts/                      # Font Arial Unicode nhúng xuất PDF sạch dấu tiếng Việt
├── docs/
│   ├── SeedData_ExpectedReports.md      # Bảng tính tay đối chứng 100% BC01–BC05
│   ├── TestMatrix_Chung.md              # Ma trận truy vết ca kiểm thử UT & IT chung nhóm
│   ├── UML_Code_Audit_TV2.md            # Báo cáo kiểm toán chéo mã nguồn ↔ UML đạt 0% Drift
│   └── Diagrams/                        # BFD, PackageDiagram 3 tầng, UML Tổng, 3 sơ đồ Seq/State TV2
├── src/                                 # 5 Projects (Shared, Inventory, Sales, Infrastructure, WinForms)
└── tests/                               # 2 Projects (Pharmacy.UnitTests, Pharmacy.IntegrationTests)
```
