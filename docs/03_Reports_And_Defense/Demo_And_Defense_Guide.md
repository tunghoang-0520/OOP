# HƯỚNG DẪN DEMO END-TO-END & SỔ TAY VẤN ĐÁP 6/6 LIVE PROBES (NHÓM TV1 & TV2)
## Đề tài: Hệ thống Quản lý Nhà thuốc GPP (`PharmacyManagement` — PharmCare Pro, MI4090)

> Chuẩn hóa theo Phần V & Phần VI của Rubric `Grading_Guide` (MI4090) — Dành cho cả **TV1 (Lâm Quý Đô — `Pharmacy.Inventory`)** và **TV2 (Hoàng Vũ Tùng — `Pharmacy.Sales`)** trong buổi chấm vấn đáp 15 phút + Live Coding tắt AI.

---

## 1. KỊCH BẢN LIVE DEMO END-TO-END (4 PHÚT — CÂN ĐỐI 2 PHÚT/TV)

### 1.1. Phần TV1 (`0:00 – 2:00` — Phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy)
| Thời lượng | Thao tác trực tiếp trên Web (`http://localhost:5000`) / IDE | Trọng tâm thuyết minh |
| :---: | :--- | :--- |
| `0:00 – 0:25` | Đăng nhập `kho01` / `Kho@123` tại `LoginPage` → vào `MainShellLayout` (`DashboardPage`), chỉ menu phân quyền RBAC, Avatar Dropdown Menu (**Thông tin tài khoản** / **Đổi mật khẩu** qua `AccountSettingsModal` / **Đăng xuất**) & chuông cảnh báo góc phải (`3` thuốc dưới định mức từ Seed Data qua SSE). | *"Toàn hệ thống dùng chung 1 Shell React (`MainShellLayout`), phân quyền RBAC đồng bộ Cookie API + `RoleGuard` Service, cập nhật hồ sơ/đổi mật khẩu/đăng xuất qua `AuthUserService`, nhận cảnh báo kho tức thì qua Observer + SSE."* |
| `0:25 – 1:00` | Mở `ImportReceiptPage` (`/imports`) **[M-D #1]**, nhập thử `HSD <= NgayNhap + 30 ngày` xem Validation 2 lớp (Client + `DomainExceptionMiddleware` / `BR01`), sửa hợp lệ và bấm **Duyệt nhập kho**. | *"Duyệt nhập chạy trong 1 `SqlUnitOfWork` ACID: đổi trạng thái `Completed`, sinh lô `DrugBatch` mới và tăng công nợ NCC."* |
| `1:00 – 1:30` | Mở `StockDisposalPage` (`/disposals`) **[M-D #2]** bằng `kho01`: kiểm kê chênh lệch tồn trên Tab 1 (**Kiểm kê Tồn kho theo Lô**), bấm **Chuyển sang Phiếu Xuất hủy →** sang Tab 2 → nút **Duyệt xuất hủy (Admin)** bị khóa (`BR04`); chứng minh qua `IT09` nếu vượt UI vẫn bị `RoleGuard` chặn. | *"Nghiệp vụ 3.3 đầy đủ 2 bước Kiểm kê chênh lệch → Lập biên bản xuất hủy, bắt buộc Admin phê duyệt ở tầng Service (`BR04`)."* |
| `1:30 – 2:00` | Mở `InventoryReportsPage` (`/reports/inventory`, `/reports/procurement`), lọc `BC01` mốc `01/12/2026` (30/60/90 ngày), xem `BC02` (`51,593,000 VNĐ`, đã thanh toán `19,000,000 VNĐ`), xuất `.xlsx` & `.pdf` kiểm tra font tiếng Việt sạch dấu. | *"Báo cáo dùng Factory Method (`ReportExporterFactory`) xuất Excel/PDF nhúng font Arial Unicode, khớp 100% bảng tính tay."* |

### 1.2. Phần TV2 (`2:00 – 4:00` — Đơn Rx, POS FEFO, Đổi trả, Đối soát LSP & BC Tổng hợp)
| Thời lượng | Thao tác trực tiếp trên Web (`http://localhost:5000`) / IDE | Trọng tâm thuyết minh |
| :---: | :--- | :--- |
| `2:00 – 2:35` | Đăng nhập `banhang01` / `BanHang@123`, mở `PrescriptionPage` (`/prescriptions`) **[M-D #3]** kiểm tra/sửa đơn Rx `Pending` còn hạn 5 ngày (`BR06`), rồi chuyển sang `PosCheckoutPage` (`/pos`) **[M-D #4]**. | *"Thuốc Rx bắt buộc gắn đơn còn hiệu lực ≤ 5 ngày và không vượt `PrescribedQuantity`; chỉ cho sửa đơn đang `Pending`."* |
| `2:35 – 3:15` | Chọn `KH003` (dị ứng `Penicillin`) thử thêm `Amoxicillin` (`BR07+` dị ứng chéo) & thêm 2 thuốc chứa `Paracetamol` (`BR11`) → xem cảnh báo lâm sàng trực tiếp tại POS; bán đơn hợp lệ với `MemberTier` / CTKM (`BR14`) / `NEAR_EXPIRY_10` (`BR12`), sau đó minh họa `ReturnExchangePage` (`/returns`) **[M-D #5]** đổi trả hoàn kho & chuyển nhanh sang POS đổi thuốc (`BR15`). | *"GoF `PharmacyCheckoutFacade` điều phối trừ kho FEFO sang `IInventoryService` (TV1); đổi trả hoàn kho và hủy đổi trả hoàn ngược lô trong cùng 1 ACID Transaction."* |
| `3:15 – 3:40` | Mở `RevenueProfitReportPage` (`/reports/revenue`, bằng `admin` / `Admin@123`), xem `BC03–BC05` (`NetRevenue = 20,004,720 VNĐ`, `GrossProfit = 4,147,720 VNĐ`), bấm **Đối soát Sổ chứng từ (LSP)** chạy `DocumentAuditEngine` trên 6 loại chứng từ thực, và mở `ForecastAndClearancePage` (`/reports/forecast`, `5.4` — 2 tab `DaysOfSupply` & `BR12`). | *"`BC05` nối thật Nhập/Hủy TV1 với Bán hàng/Đổi trả TV2; `DocumentAuditEngine` chạy đa hình 0 cast ngay trên UI Admin."* |
| `3:40 – 4:00` | Chạy `dotnet test PharmacyManagement.sln --configuration Release` hiển thị **69/69 PASS** (`49` Unit Headless + `15` Integration SQL Server + `5` WebApi Integration Tests). | *"Bộ test kiểm chứng độc lập bằng Mock chéo, Rollback tiêm lỗi, diệt đột biến và kiểm thử HTTP/Cookie RBAC."* |

---

## 2. CẨM NANG TRẢ LỜI 6/6 NHÓM LIVE PROBES (RUBRIC `Grading_Guide` — PHẦN V)

### Probe 1: Phân tích & Ánh xạ ngược (`Δ` Biểu mẫu ↔ `BFD.pdf` ↔ Code)
- **TV1 — Grid nhập/hủy**: Cột `BatchNumber`, `ManufactureDate`, `ExpiryDate`, `UnitImportPrice` trên `ImportReceiptPage` ↔ `BM01` ↔ nhánh `3.1 Quản lý nhập kho` (`BFD.pdf`) ↔ `ImportReceiptItem` & `DrugBatch`.
- **TV2 — Grid hóa đơn**: Cột `HistoricalUnitPrice`, `HistoricalCostPrice`, `DrugBatchId` trên `PosCheckoutPage` ↔ `BM04` ↔ nhánh `4.2 Lập hóa đơn và thanh toán` (`BFD.pdf`) ↔ `InvoiceItem`. Tại sao không lấy `Drug.ListPrice` trực tiếp? Vì giá niêm yết và giá nhập thay đổi theo thời gian; lưu snapshot giúp bảo toàn số liệu hóa đơn cũ và `BC05` (`BR08`).
- **Tình huống `Δ`**: Đổi `1–n` sang `n–n` (ví dụ 1 hóa đơn trả nhiều phương thức thanh toán) → tách `PaymentMethod` thành bảng `InvoicePayment(InvoiceId, PaymentMethod, Amount)` có `SUM(Amount) == TotalAmount`.

### Probe 2: Thiết kế UML, Breakpoint Call Stack & State Guard
- **Đặt Breakpoint xuyên phân hệ (`TV2 → TV1`)**:
  1. Đặt Breakpoint tại `SqlDrugBatchRepository.Update(...)` (`src/Pharmacy.Infrastructure/Repositories/Inventory/SqlDrugBatchRepository.cs`) hoặc `DrugBatch.DeductStock(...)`.
  2. Thực hiện thanh toán trên `PosCheckoutPage` (hoặc debug test `IT01`/`IT02`) → mở **Call Stack** & **Locals/Watch**:
     `PosCheckoutPage → SalesController.CompleteSale → PharmacyCheckoutFacade.CompleteSale → InventoryService.AllocateAndDeductFefo → FefoAllocator.Allocate → DrugBatch.DeductStock → SqlDrugBatchRepository.Update`.
- **Kích hoạt State Guard sống**: Thử duyệt lại `ImportReceipt` đã `Completed` (`TV1`) hoặc hủy lại `Invoice` đã `Cancelled` (`TV2`) → Domain ném `InvalidStateTransitionException` trước khi chạm SQL.

### Probe 3: OOP, SOLID, DIP & Đóng gói Bất biến (`Δ`)
- **Phá bất biến**: Nếu đổi `DrugBatch.QuantityOnHand` (`TV1`) hoặc `Invoice.Items` (`TV2`) thành `public set` / `List<T>`, code ngoài có thể gán `QuantityOnHand = -5` hoặc `invoice.Items.Add(...)` vượt qua `BR01`/`BR03`/`BR08`. Nhờ `private set` + `IReadOnlyList<T>` + validate tại Constructor/Method, mọi bất biến luôn được bảo toàn.
- **Đổi SQL Server → SQLite/InMemory hoặc đổi giao diện UI (WinForms → React Web)**: **0 dòng sửa** trong `Pharmacy.Shared`, `Pharmacy.Inventory` và `Pharmacy.Sales` (kiểm `using`: không có `SqlClient`, `WinForms`, hay `AspNetCore`). Chỉ viết implementation mới trong `Pharmacy.Infrastructure` hoặc `Pharmacy.WebApi` + `pharmacy-web` và đổi đăng ký tại [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).
- **Xóa cha xuyên phân hệ**: Toàn bộ FK dùng `ON DELETE NO ACTION`, nghiệp vụ dùng khóa mềm `IsActive = 0`.

### Probe 4: Live OCP Extension (Tắt AI / Ngắt mạng — ≤ 3 phút, 0 sửa code cũ)

- **Bài tập TV1 (`Factory Method` — Thêm `CsvReportExporter`)**:
  1. Tạo `src/Pharmacy.Infrastructure/Exporters/CsvReportExporter.cs` cài đặt `IReportExporter` (`FormatCode => "CSV"`, `DisplayName => "CSV UTF-8 (.csv)"`, `FileExtension => ".csv"`).
  2. Thêm đúng **1 dòng** `new CsvReportExporter()` vào `ReportExporterFactory` trong [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).
  3. Build & mở trang Báo cáo Kho (`InventoryReportsPage`) hoặc Doanh thu (`RevenueProfitReportPage`) → Dropdown định dạng tự nạp `CSV` qua `GET /api/reports/export-formats` không cần sửa React/Service.

- **Bài tập TV2 (`Strategy` — Thêm `HolidayDiscountStrategy`)**:
  1. Tạo `src/Pharmacy.Sales/Patterns/HolidayDiscountStrategy.cs` cài đặt `IDiscountStrategy` (`Code => "HOLIDAY_15"`, `DisplayName => "Giảm 15% ngày lễ (đơn ≥ 500k)"`, tính giảm `15%` bằng `decimal` với `MidpointRounding.AwayFromZero`).
  2. Thêm đúng **1 dòng** `new HolidayDiscountStrategy()` vào `DiscountStrategyResolver` trong [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs).
  3. Build & mở `PosCheckoutPage` → Dropdown chiến lược tự nạp `HOLIDAY_15` qua `GET /api/sales/discount-strategies` và `SalesService.PreviewDiscount` tính đúng ngay lập tức.

### Probe 5: Live Fault-Injection & Debugger (`69/69 PASS`)
- Chạy `dotnet test PharmacyManagement.sln --configuration Release` xác nhận **69/69 PASS** (`49` Unit Headless + `15` Integration + `5` WebApi Integration).
- Tiêm lỗi thử nghiệm (tham chiếu biên bản [`Mutation_Check_Log.md`](../02_Data_And_Testing/Mutation_Check_Log.md)):
  - **TV1**: Đổi `>=` thành `>` tại `FefoAllocator.cs#L38` → `UT05` FAIL đỏ; bỏ `_uow.Rollback()` ở `ProcurementService.cs#L149` → `IT05` FAIL; bỏ `RoleGuard` ở `StockDisposalService.cs#L106` → `IT09` FAIL.
  - **TV2**: Đổi `> 5` thành `>= 5` ở `Prescription.IsValidForDispensing` → `UT15` FAIL; bỏ `_uow.Rollback()` ở `PharmacyCheckoutFacade.cs#L296` → `UT20`/`IT04`/`IT06` FAIL; bỏ `RoleGuard(Admin)` ở `SalesService.cs#L155` → `IT10` FAIL; bỏ `DeductSpecificBatchStock` ở `ReturnExchangeService.CancelReturn` → `UT33`/`IT13`/`IT15` FAIL.

### Probe 6: Phản biện Đánh đổi (`W`) & Câu hỏi Chéo TV1 ↔ TV2
- **Đánh đổi 3-Layer + DTO**: Tốn thêm công viết DTO/Interface/Mapper so với viết SQL thẳng trong Controller, đổi lại chạy được **49 Unit Tests Headless không cần SQL Server**, chuyển đổi UI từ desktop sang Web API + React mà **0 sửa đổi tầng lõi**, và bảo đảm 0 SQL Injection.
- **Nhược điểm GoF Pattern đang dùng**:
  - *Observer* (`IPharmacyEventBus`): Luồng chạy ẩn khó "Go To Definition" tĩnh; có nguy cơ rò rỉ tài nguyên nếu subscriber hoặc kết nối SSE giữ tham chiếu mà không dọn dẹp (`Unsubscribe()`, `CancellationToken` tại `EventsController`/`RealtimeEventBroadcaster` và `eventSource.close()` trong `AlertStreamContext`).
  - *Factory Method / Strategy*: Tăng số lượng lớp nhỏ; nếu chỉ có 1 định dạng hoặc 1 công thức không đổi thì sẽ là over-engineering.
- **Bảng tóm tắt Vấn đáp Chéo**:
  - **TV1 nắm chắc phần TV2**: `Customer` (`BR07+`, `BR10`), `Prescription` (`BR06` hạn 5 ngày), `Invoice` (`BR08`, `BR09` hủy 24h), `IDiscountStrategy` (4 strategies + `DiscountStrategyResolver`), `PharmacyCheckoutFacade` (mở `IUnitOfWork` gọi `IInventoryService` của TV1).
  - **TV2 nắm chắc phần TV1**: `DrugBatch` (`Active`/`Depleted`/`Expired`/`Disposed`), `FefoAllocator` (chọn lô HSD sớm nhất, không bán lô hết hạn), `ImportReceipt` (`BR01`, `BR02`), `DisposalReceipt` (`BR04` chỉ Admin duyệt), `ReportExporterFactory` & `DocumentAuditEngine` (nhận `BaseDocument` đa hình cả `ImportReceipt` và `Invoice`).
