# Hệ thống Quản lý Nhà thuốc GPP — BTL MI4090

Ứng dụng WinForms (`.NET 8`) xây dựng theo kiến trúc **Modular Monolith 3 tầng + Clean Boundaries**, tích hợp **SQL Server (`Microsoft.Data.SqlClient`)**, phân bổ xuất kho **FEFO**, kiểm soát **RBAC 3 vai trò**, xuất báo cáo **Excel/PDF chuẩn Unicode**, và bộ kiểm thử tự động **Unit Tests (xUnit + Moq)** + **Integration Tests (ACID SQL)**.

- **Repository**: https://github.com/tunghoang-0520/OOP

---

## 1. CÀI ĐẶT & CHẠY CLEAN-ROOM TRONG ≤ 3 PHÚT

### Yêu cầu môi trường
- Windows 10/11 (x64)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet --version` ≥ `8.0`)
- **SQL Server Express** (`.\SQLEXPRESS`) + `sqlcmd` trong `PATH`

### Các bước cài đặt từ máy sạch (3 bước)

1. **Khởi tạo & nạp CSDL 3NF + Seed Data (1-click)**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Database\ResetDatabase.ps1
   ```
   *(Lệnh trên tạo sạch CSDL `PharmacyManagementDB` gồm `14` bảng 3NF, `Indexes`, `CHECK` constraints và nạp `02_SeedData_120Plus.sql`.)*

2. **Cấu hình chuỗi kết nối (`0` hard-code)**:
   Sao chép [appsettings.example.json](src/Pharmacy.WinForms/appsettings.example.json) thành `src/Pharmacy.WinForms/appsettings.json` (và chỉnh `Server=` nếu máy dùng instance SQL khác `.\SQLEXPRESS`):
   ```powershell
   Copy-Item .\src\Pharmacy.WinForms\appsettings.example.json .\src\Pharmacy.WinForms\appsettings.json
   ```

3. **Build & Chạy kiểm thử / Ứng dụng**:
   ```powershell
   # Build toàn bộ Solution (Release — 0 Warning, 0 Error)
   dotnet build PharmacyManagement.sln --configuration Release

   # Chạy Headless Unit Tests (không cần SQL Server)
   dotnet test tests\Pharmacy.UnitTests\Pharmacy.UnitTests.csproj --configuration Release

   # Chạy toàn bộ Unit + Integration Tests (trên .\SQLEXPRESS)
   dotnet test PharmacyManagement.sln --configuration Release

   # Khởi chạy ứng dụng WinForms
   dotnet run --project src\Pharmacy.WinForms\Pharmacy.WinForms.csproj --configuration Release
   ```

---

## 2. TÀI KHOẢN MẪU & PHÂN QUYỀN RBAC

Mật khẩu được băm bằng `Pbkdf2PasswordHasher` (`PBKDF2-SHA256`, `100.000` iterations, salt 16 bytes):

| Tên đăng nhập | Mật khẩu | Vai trò | Phạm vi quyền tiêu biểu |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin@123` | `Admin` | Toàn quyền hệ thống, duyệt phiếu nhập & **duyệt xuất hủy (`BR04`)** |
| `kho01` | `Kho@123` | `WarehouseManager` | Quản lý Danh mục Thuốc/NCC, Nhập kho, Lập nháp Xuất hủy, Báo cáo `BC01–BC02` *(bị chặn duyệt xuất hủy)* |
| `banhang01` | `BanHang@123` | `Pharmacist` | Tra cứu Danh mục Thuốc, Khối Bán thuốc POS & Đơn Rx *(bị chặn tại Service các nghiệp vụ Kho)* |
| `nv_nghi` | `Locked@123` | `Pharmacist` *(Khóa)* | Tài khoản thử nghiệm trạng thái `IsActive = 0` |

---

## 3. KIẾN TRÚC SOLUTION & PHÂN CÔNG

| Project | Tầng / Trách nhiệm | Phụ thuộc |
| :--- | :--- | :--- |
| `src/Pharmacy.Shared` | `BaseEntity`, `BaseDocument` (LSP #1), `PersonBase` (LSP #2), `Thuoc`, `NguoiDung`, `RoleGuard`, `PharmacyDomainException`, Contracts ISP (`IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IReportExporter`, `IPharmacyEventBus`) | *(Không phụ thuộc project nào)* |
| `src/Pharmacy.Inventory` | **TV1**: 7 Rich Domain Entities (`BR01–BR05`), `FefoAllocator`, Services (`Catalog`, `Procurement`, `StockDisposal`, `Inventory`, `InventoryReport`, `DocumentAuditEngine`), GoF `ReportExporterFactory` & Observers | `Pharmacy.Shared` |
| `src/Pharmacy.Sales` | **TV2**: Rich Domain Entities (`KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`), GoF Strategy `IDiscountStrategy` | `Pharmacy.Shared` |
| `src/Pharmacy.Infrastructure` | `SqlConnectionFactory`, `SqlUnitOfWork` (ACID), 5 `Sql*Repo` parameterized (`0` N+1), `ExcelReportExporter` (`ClosedXML`), `PdfReportExporter` (`QuestPDF` nhúng font Unicode `Resource/Fonts/arial*.ttf`), `Pbkdf2PasswordHasher`, `AppConfigLoader` | `Shared`, `Inventory`, `Sales` |
| `src/Pharmacy.WinForms` | `UITheme`, `UIFormatHelper`, `FormValidationHelper`, `frm000_MainShell`, 5 Form Kho (`frm_dm_Thuoc`, `frm_dm_NhaCungCap`, `frm_nv_PhieuNhapKho`, `frm_nv_KiemKeXuatHuy`, `frm_bc_TonKhoCanDate`), Global Exception Handler (`Program.cs`) | `Shared`, `Inventory`, `Sales`, `Infrastructure` |
| `tests/Pharmacy.UnitTests` | Unit Tests AAA/F.I.R.S.T. + Moq/Stub (`dotnet test` PASS khi tắt SQL Server) | `Shared`, `Inventory`, `Sales` |
| `tests/Pharmacy.IntegrationTests` | Integration Tests trên `.\SQLEXPRESS` thật (luồng liên PH, ACID Rollback, Báo cáo khớp tính tay, RBAC Service) | `Shared`, `Inventory`, `Sales`, `Infrastructure` |

---

## 4. TÀI LIỆU & SƠ ĐỒ KIẾN TRÚC (`docs/`)

- Phân tích & đặc tả TV1: [docs/PhanTich_TV1_KhoNhapHuy.md](docs/PhanTich_TV1_KhoNhapHuy.md)
- Bảng tính tay đối chứng Seed Data `BC01–BC02`: [docs/SeedData_ExpectedReports.md](docs/SeedData_ExpectedReports.md)
- Ma trận kiểm thử & Biên bản Mutation Check: [docs/TestMatrix_Chung.md](docs/TestMatrix_Chung.md) · [docs/MutationCheck_Log.md](docs/MutationCheck_Log.md)
- Sơ đồ UML & Hành vi (Mermaid): `docs/Diagrams/BFD_TongHop.mmd`, `UML_ClassDiagram_Tong.mmd`, `PackageDiagram_3Layer.mmd`, `Seq_PhieuNhap.mmd`, `Seq_XuatHuy.mmd`, `State_PhieuNhap_LoThuoc.mmd`
- Hồ sơ báo cáo, Slide & Diễn tập 6 Live Probes TV1: [docs/BaoCao_Va_Slide_TV1.md](docs/BaoCao_Va_Slide_TV1.md) · [docs/KichBan_Demo_Va_VanDap_TV1.md](docs/KichBan_Demo_Va_VanDap_TV1.md)
