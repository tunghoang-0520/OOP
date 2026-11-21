# PHÂN TÍCH & PHÂN CÔNG CÔNG VIỆC BÀI TẬP LỚN MI4090 — ĐẠT ĐIỂM A
## Đề tài: Hệ thống Quản lý Nhà thuốc (HTTTQL — Nhóm 02 sinh viên)

> **Căn cứ đánh giá**:
> - `Checklist_BTL_HTTTQL_v2026.pdf` (Phiếu đánh giá BTL cuối kỳ MI4090 — Nhóm 02 người, 20 tiêu chí / 2 Trục / 5 Nhóm).
> - `Checklist_BTL_HTTTQL_v2026 (1).pdf` (Rubric A–F, Hệ thống Cổng kiểm định `G_Product` / `G_Epistemic`, Quy đổi phân nhánh K69, 5 Khóa chặn chống đối phó & Ngân hàng Live Probes).
> - **Phân nhánh đề tài**: Nhánh 1 — *HTTTQL Doanh nghiệp / Tổ chức (Truyền thống)* — **Nhà thuốc**.

---

## 1. CHIẾN LƯỢC ĐẠT ĐIỂM A TUYỆT ĐỐI (10/10 & HỆ SỐ CÁ NHÂN 1.00 CHO CẢ 2 TV)

### 1.1. Cơ chế tính điểm & 2 Cổng kiểm định sống còn
- **Trục I — Hoàn thiện Sản phẩm (4.00 điểm — 40%)**: 8 tiêu chí (`1.1`–`1.4`, `2.1`–`2.4`), mỗi tiêu chí tối đa `0.50đ` (mức A).
- **Trục II — Độ hiểu sâu Phân tích – Thiết kế – Kiểm thử ↔ Code (6.00 điểm — 60%)**: 12 tiêu chí (`3.1`–`3.3`, `4.1`–`4.6`, `5.1`–`5.3`), mỗi tiêu chí tối đa `0.50đ` (mức A).
- **Cổng 1 (`G_Product`)**: Phải đạt `PASS` (chạy thông suốt End-to-End Clean-room ≤ 3 phút, đạt ≥ 80% định mức thực chất, không gian lận khối lượng) → mở trần `10.0`. Nếu `WARN_SCOPE` bị khóa trần `6.0`; `FAIL_RUN` khóa trần `3.5 (F)`.
- **Cổng 2 (`G_Epistemic`)**: Tổng Trục II phải đạt ≥ `3.00/6.00` (mục tiêu của ta là **≥ 5.50–6.00/6.00**) → mở trần `10.0`. Nếu `< 3.00` khóa trần `6.5`; `< 1.80` khóa trần `3.5 (F)`.
- **Hệ số cá nhân TV1 & TV2 (`1.00`)**:
  - Đóng góp mã logic cân đối **40%–60%** trên Git (mục tiêu **50% / 50%**), rải đều **≥ 3 tuần** (mục tiêu **4 tuần**).
  - Phân công **DỌC (Vertical Slicing)**: Cả TV1 và TV2 đều tự tay làm đủ chuỗi *Phân tích (BFD/UC) → Rich Domain Entity → SQL/Repository → Service + Quy tắc + RBAC → GoF Pattern (kèm điểm Live OCP riêng) → WinForms (Master-Detail + Danh mục + Báo cáo) → Unit Test (có Mock chéo) + Integration Test → Báo cáo & Slide*.
  - Cả 2 thành viên đều tự vượt qua **Live OCP (tắt AI)**, **Live Fault-Injection / Debug Call Stack** và **Vấn đáp chéo** về biên tích hợp của bạn.

### 1.2. Bản đồ Kiểm soát 5 Khóa chặn chống đối phó
| Khóa chặn | Bẫy dễ mắc phải | Biện pháp phòng ngừa trong thiết kế Nhà thuốc |
| :--- | :--- | :--- |
| **Khóa 1: Class Bloat & Anemic Model** | Tạo lớp rỗng chỉ `get/set`; đếm cả `*.Designer.cs`, `Program.cs`, DTO, Enum ≤ 2 giá trị | Mọi lớp Domain (`Thuoc`, `LoThuoc`, `PhieuNhap`, `PhieuXuatHuy`, `KhachHang`, `DonThuoc`, `HoaDon`...) đều dùng `private set`, `IReadOnlyList<T>`, validate tại Constructor/Method & chứa hành vi nghiệp vụ thật. 16 lớp Entity + ~16 lớp Service/Pattern/Repo = **~32 lớp thực chất**. |
| **Khóa 2: Copy-paste CRUD đơn** | > 40% bảng/Form là danh mục 1 bảng lặp lại; thiếu Master-Detail | Chỉ **4/14 bảng (28.6%)** và **3/10 Form (30.0%)** là danh mục đơn (thấp hơn hẳn ngưỡng `≤ 40%`). Có **4 Form Master-Detail** phức hợp (2 TV1 + 2 TV2) và **10 quy tắc nghiệp vụ** phi tầm thường. |
| **Khóa 3: Gánh team & Rửa commit** | 1 người code 85%, 1 người làm báo cáo/slide; dồn >60% commit vào 48h cuối | Phân công dọc 50/50 theo nhánh Git riêng `feat/tv1-*` và `feat/tv2-*`; rải **32–40 commits thực chất** qua **4 tuần**, bắt buộc mở **≥ 6 Pull Requests** có review chéo thật trước khi merge. |
| **Khóa 4: Unit Test hình thức** | Test getter/setter, `Assert.IsNotNull`, Tautology chép công thức, dùng `==` với float, phụ thuộc DB thật | Thiết kế **30 tests** (20 Unit + 10 Integration) chuẩn AAA/F.I.R.S.T., dùng `decimal` cho tiền tệ, có giá trị đối chứng tính tay, phủ BVA/EP/State/Exception và kiểm thử **Mutation Check** (đổi `>=` thành `>`, tắt Rollback, bỏ RBAC → test phải FAIL đỏ ngay). |
| **Khóa 5: Dead Code, Fake Pattern & AI hộ** | Pattern không chạy qua Call Stack; gọi Repository/Singleton là GoF; không giải thích được code | Dùng **4 mẫu GoF chính thống** thuộc đủ **3 nhóm** (`Strategy`, `Factory Method`, `Observer`, `Facade`), mọi mẫu đều đi qua Call Stack thực tế khi thao tác Form; cả 2 TV tự luyện Live OCP tắt AI 2–3 phút. |

### 1.3. Tổng hợp Chỉ tiêu Định mức (Yêu cầu chuẩn N2 vs Mục tiêu thiết kế đạt A)
| Hạng mục | Yêu cầu tối thiểu Nhóm 2 SV | Mục tiêu thiết kế Nhà thuốc | Phân bổ TV1 / TV2 / Chung |
| :--- | :--- | :--- | :--- |
| Nhánh BFD cấp 2 | ≥ 6 nhánh (≥ 3/TV) | **6 nhánh** | TV1: 3 \| TV2: 3 |
| Use Cases cốt lõi | ≥ 8 UC (≥ 4/TV, ≥ 4 giao dịch phức hợp, ≥ 2 liên PH) | **10 UC** (5 giao dịch phức hợp, 4 luồng liên PH) | TV1: 5 \| TV2: 5 |
| Form nghiệp vụ | ≥ 9 Form (≥ 4/TV, ≥ 4 M-D, ≤ 40% danh mục) | **10 Form NV** (4 M-D, 30% danh mục) + 2 Shell/Login | TV1: 5 (2 M-D) \| TV2: 5 (2 M-D) |
| Báo cáo thống kê | ≥ 5 BC (≥ 2/TV + ≥ 1 tổng hợp liên PH), xuất Excel/PDF | **5 Báo cáo** + Dashboard tổng hợp, xuất Excel/PDF | TV1: 2 \| TV2: 2 \| Liên PH: 1 |
| Vai trò RBAC | ≥ 3 vai trò (chặn ở tầng BLL/Service) | **3 vai trò** (`Admin`, `WarehouseManager`, `Pharmacist`) | Áp dụng xuyên suốt TV1 & TV2 |
| Lớp Entity/Domain thực chất | ≥ 13 lớp (Rich Domain chung TV1–TV2) | **16 lớp Entity/Domain** (0 trùng lặp, 0 Anemic) | Shared: 4 \| TV1: 7 \| TV2: 5 |
| Lớp UML tổng thực chất | ≥ 20 lớp, đủ 6 quan hệ UML | **~32 lớp thực chất**, đủ 6 quan hệ UML | 01 UML tổng đồng bộ 100% |
| Bảng CSDL 3NF | ≥ 11 bảng (≥ 3 n-n, ≥ 2 FK nối, ≤ 40% danh mục) | **14 bảng 3NF** (4 bảng n-n, 3 FK nối, 28.6% danh mục) | Shared: 1 \| TV1: 8 \| TV2: 5 |
| Quy tắc nghiệp vụ | ≥ 8 quy tắc (≥ 4/TV, ≥ 2 liên PH) | **10 quy tắc** (3 quy tắc liên PH) | TV1: 5 \| TV2: 5 |
| Sơ đồ hành vi (Seq/State) | ≥ 4 sơ đồ (≥ 2/TV, ≥ 1 xuyên PH) | **6 sơ đồ** (4 Sequence + 2 State Machine, 2 xuyên PH) | TV1: 3 \| TV2: 3 |
| Design Pattern GoF | ≥ 3 mẫu (≥ 2 nhóm, mỗi TV ≥ 1, ≥ 1 cầu nối) | **4 mẫu GoF đủ 3 nhóm** (2 mẫu cầu nối TV1↔TV2) | TV1: 1 \| TV2: 1 \| Cầu nối: 2 |
| Dữ liệu mẫu Seed Data | ≥ 120 dòng (1 script, ≥ 11 bảng, 2–3 tháng) | **~165 dòng** (1 script, 14 bảng, 3 tháng, đủ trạng thái) | Chung 1 script + Bảng tính tay |
| Kiểm thử tự động | ≥ 26 tests (≥ 18 Unit [≥ 9/TV, ≥ 2 Mock/TV] + ≥ 8 Int) | **30 tests** (20 Unit [10/TV, 2 Mock/TV] + 10 Int) | TV1: 15 \| TV2: 15 |
| Lịch sử Git | ≥ 24 commits rải ≥ 3 tuần, 40–60%/TV, ≥ 2 PR | **32–40 commits** rải 4 tuần, 50%/50%, ≥ 6 PR review | TV1: ~18 \| TV2: ~18 |

---

## 2. KIẾN TRÚC PHÂN TẦNG, RANH GIỚI MODULE & HỢP ĐỒNG TV1 ↔ TV2

### 2.1. Công nghệ & Quy ước đặt tên (Chuẩn `HuongdanXDHTTTQL` — Thầy Thăng)
- **Ngôn ngữ & Nền tảng đề xuất**: C# (.NET 8.0 WinForms) + SQL Server (ADO.NET thuần 100% Parameterized SQL để kiểm soát ACID Transaction & chứng minh 0 SQL Injection, dễ chuyển sang SQLite/InMemory cho câu hỏi Δ DIP) + xUnit/NUnit + Moq + ClosedXML (xuất Excel) + QuestPDF hoặc iTextSharp (xuất PDF nhúng font Arial/Roboto Unicode sạch dấu tiếng Việt).
  *(Ghi chú: Nếu nhóm dùng .NET Framework 4.8 thì thay `appsettings.json` bằng `App.config`, toàn bộ thiết kế kiến trúc & phân công giữ nguyên 100%.)*
- **Quy ước đặt tên bắt buộc đồng nhất toàn repo (Tiêu chí 2.4)**:
  - Thư mục gốc giải pháp: `Database/`, `Resource/`, `src/`, `tests/`, `docs/`.
  - Form: `frm000_Login.cs`, `frm000_MainShell.cs`, `frm_dm_<TenDanhMuc>.cs` (Form Danh mục), `frm_nv_<TenNghiepVu>.cs` (Form Nghiệp vụ / Master-Detail), `frm_bc_<TenBaoCao>.cs` (Form Báo cáo).
  - Format hiển thị đồng nhất trên toàn app (tạo lớp dùng chung `UIFormatHelper`): Tiền tệ `#,##0` VNĐ, Ngày `dd/MM/yyyy`, Ngày giờ `dd/MM/yyyy HH:mm`.
  - Ngoại lệ: 1 cây `PharmacyDomainException` chung (`ValidationDomainException`, `BusinessRuleException`, `InvalidStateTransitionException`, `InsufficientStockException`, `AllergyConflictException`, `UnauthorizedAccessDomainException`, `DataAccessException`). **Cấm tuyệt đối `catch {}` rỗng!**

### 2.2. Cấu trúc Solution & Sơ đồ Phụ thuộc (0 Circular Dependency)
```text
PharmacyManagement.sln
├── Database/
│   ├── 01_CreateSchema_3NF.sql          # 14 bảng 3NF, PK/FK, CHECK, INDEX
│   ├── 02_SeedData_120Plus.sql          # ~165 bản ghi liên thông 3 tháng (1 file duy nhất)
│   └── ResetDatabase.ps1                # Script tái lập CSDL sạch 1-click
├── Resource/
│   ├── Fonts/                           # Font Unicode cho xuất PDF không lỗi dấu
│   └── Icons/                           # Bộ icon thống nhất cho Main Shell
├── docs/
│   ├── SeedData_ExpectedReports.md      # Bảng tính tay đối chứng 100% số liệu báo cáo
│   └── Diagrams/                        # BFD, ERD, UML Tổng, Package, 6 Sequence/State
├── src/
│   ├── Pharmacy.Shared/                 # [SHARED KERNEL] — 0 phụ thuộc UI/SQL!
│   │   ├── Domain/                      # BaseEntity, BaseDocument, PersonBase, Thuoc, NguoiDung, Enums
│   │   ├── Exceptions/                  # Cây CustomException thống nhất
│   │   ├── Security/                    # ICurrentUserContext, RoleGuard, IPasswordHasher
│   │   ├── Contracts/                   # HỢP ĐỒNG TV1↔TV2: IInventoryService, IInventoryQueryService,
│   │   │                                # IUnitOfWork, IPharmacyEventBus, IReportExporter, DTOs
│   │   └── Events/                      # StockChangedEvent, InvoiceCompletedEvent, InvoiceCancelledEvent
│   │
│   ├── Pharmacy.Inventory/              # [MODULE TV1] — Chỉ ref Pharmacy.Shared (KHÔNG ref Sales/SQL/UI!)
│   │   ├── Domain/                      # NhomThuoc, NhaCungCap, LoThuoc, PhieuNhap, ChiTietPhieuNhap,
│   │   │                                # PhieuXuatHuy, ChiTietXuatHuy
│   │   ├── Repositories/                # Interfaces: IThuocRepo, ILoThuocRepo, IPhieuNhapRepo, IPhieuXuatHuyRepo, INhaCungCapRepo
│   │   ├── Services/                    # InventoryService (cài IInventoryService), ProcurementService,
│   │   │                                # StockDisposalService, FefoAllocator, DocumentAuditEngine (LSP), InventoryReportService
│   │   └── Patterns/                    # ReportExporterFactory (Factory Method), LowStockAlertObserver, NearExpiryAlertObserver
│   │
│   ├── Pharmacy.Sales/                  # [MODULE TV2] — Chỉ ref Pharmacy.Shared (KHÔNG ref Inventory/SQL/UI!)
│   │   ├── Domain/                      # KhachHang, DonThuoc, ChiTietDonThuoc, HoaDon, ChiTietHoaDon
│   │   ├── Repositories/                # Interfaces: IKhachHangRepo, IDonThuocRepo, IHoaDonRepo, INguoiDungRepo, IConsolidatedReportRepo
│   │   ├── Services/                    # SalesService, PrescriptionService, CustomerService, AuthUserService, ConsolidatedReportService
│   │   └── Patterns/                    # IDiscountStrategy + Concrete Strategies (Strategy),
│   │                                    # PharmacyCheckoutFacade (Facade cầu nối), DashboardMetricsObserver
│   │
│   ├── Pharmacy.Infrastructure/         # [DAL & ADAPTERS] — Chứa 100% SQL, Hash, Excel/PDF Exporter
│   │   ├── Config/                      # AppConfigLoader (đọc 1 file appsettings.json duy nhất)
│   │   ├── Data/                        # SqlConnectionFactory, SqlUnitOfWork (ACID Transaction xuyên bảng)
│   │   ├── Repositories/Inventory/      # [TV1] SqlThuocRepo, SqlLoThuocRepo, SqlPhieuNhapRepo, SqlPhieuXuatHuyRepo, SqlNhaCungCapRepo
│   │   ├── Repositories/Sales/          # [TV2] SqlKhachHangRepo, SqlDonThuocRepo, SqlHoaDonRepo, SqlNguoiDungRepo, SqlConsolidatedReportRepo
│   │   ├── Security/                    # Pbkdf2PasswordHasher
│   │   └── Exporters/                   # ExcelReportExporter (ClosedXML), PdfReportExporter (QuestPDF)
│   │
│   └── Pharmacy.WinForms/               # [UI + COMPOSITION ROOT] — 0 SQL, 0 nghiệp vụ trong Form!
│       ├── appsettings.json             # 1 file cấu hình duy nhất (+ appsettings.example.json)
│       ├── CompositionRoot.cs           # Đăng ký toàn bộ DI (Interfaces → Implementations, Strategies, Observers)
│       ├── Common/                      # UITheme, UIFormatHelper, FormValidationHelper (ErrorProvider)
│       ├── Shell/                       # frm000_Login, frm000_MainShell
│       ├── Inventory/                   # [TV1] frm_dm_Thuoc, frm_dm_NhaCungCap, frm_nv_PhieuNhapKho, frm_nv_KiemKeXuatHuy, frm_bc_TonKhoCanDate
│       └── Sales/                       # [TV2] frm_dm_KhachHang, frm_nv_DonThuocRx, frm_nv_BanThuocHoaDon, frm_nv_QuanLyNguoiDung, frm_bc_DoanhThuLoiNhuan
│
└── tests/
    ├── Pharmacy.UnitTests/              # [20 UNIT TESTS] — 0 DB thật, chạy Headless PASS 100%
    │   ├── Inventory/                   # [TV1] 10 tests (gồm ≥2 ca Mock EventBus / Stub BaseDocument TV2)
    │   └── Sales/                       # [TV2] 10 tests (gồm ≥2 ca Mock IInventoryService TV1)
    └── Pharmacy.IntegrationTests/       # [10 INTEGRATION TESTS] — Chạy trên Seed DB thật
        ├── Inventory/                   # [TV1] 5 tests (Nhập/Hủy liên PH, Rollback, Báo cáo kho, RBAC)
        └── Sales/                       # [TV2] 5 tests (Bán/Hủy FEFO liên PH, Rollback xuyên PH, Báo cáo lợi nhuận, RBAC)
```

### 2.3. Hợp đồng Tích hợp TV1 ↔ TV2 (Nằm tại `Pharmacy.Shared/Contracts`)
Để đảm bảo **DIP/DI 100%** và **0 Circular Dependency**, TV2 **TUYỆT ĐỐI KHÔNG** gọi trực tiếp `InventoryService` hay bảng `LoThuoc` bằng SQL; mọi giao tiếp đi qua các hợp đồng sau:
1. **`IInventoryService`** *(TV1 cài đặt, TV2 tiêm qua Constructor)*:
   - `IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(int thuocId, int quantity, DateTime saleDate, IUnitOfWork uow);` — Phân bổ & trừ kho theo FEFO, trả về danh sách `(LoThuocId, SoLo, HanSuDung, SoLuongXuat, GiaNhapLichSu)` để TV2 lưu vào `ChiTietHoaDon`.
   - `void RestoreBatchStock(IReadOnlyList<BatchRestoreRequest> items, IUnitOfWork uow);` — Hoàn tồn kho đúng từng `LoThuocId` khi TV2 hủy hóa đơn.
   - `ThuocSummaryDto? GetDrugInfo(int thuocId);` — Trả về `GiaBanNiemYet`, `HoatChat`, `IsPrescriptionOnly`, `TongTonKhaDung`.
2. **`IUnitOfWork`** *(Dùng chung 1 `SqlConnection` + `SqlTransaction` xuyên TV1–TV2)*:
   - `void BeginTransaction(); void Commit(); void Rollback();`
   - Đảm bảo khi TV2 chạy `PharmacyCheckoutFacade.CompleteSale(...)` hay `CancelInvoice(...)`, mọi lệnh SQL của TV1 (trừ/hoàn `LoThuoc`) và TV2 (lưu `HoaDon`/`ChiTietHoaDon`, cập nhật `KhachHang.DiemTichLuy`) dùng **CÙNG 1 TRANSACTION**. Nếu bước cuối ở TV2 lỗi → `Rollback()` khôi phục sạch 100% dữ liệu bảng `LoThuoc` bên TV1!
3. **`IPharmacyEventBus`** *(Cầu nối Observer Pattern)*:
   - `void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);`
   - `void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);`
   - `void Publish<TEvent>(TEvent domainEvent);`
4. **`BaseDocument`** *(Cầu nối Cross-Module LSP)*:
   - Lớp cha trừu tượng dùng chung trong `Pharmacy.Shared/Domain`: `PhieuNhap` (TV1), `PhieuXuatHuy` (TV1), `HoaDon` (TV2), `DonThuoc` (TV2) đều kế thừa `BaseDocument` và cài đặt đúng hợp đồng `CalculateTotalAmount()`, `ValidateBusinessInvariants()`, `GetLedgerSummary()`. Module TV1 có lớp `DocumentAuditEngine` nhận `IEnumerable<BaseDocument>` để duyệt tổng hợp chứng từ của cả 2 phân hệ mà **không dùng `is`/`as`/cast**!

---

## 3. PHÂN CHIA CHI TIẾT CÔNG VIỆC CHO 2 THÀNH VIÊN (DỌC 50% – 50%)

### 3.1. Bảng phân vai tổng quát
| Hạng mục | Thành viên 1 (TV1) — Kho thuốc, Lô FEFO & Nhập hàng | Thành viên 2 (TV2) — Bán thuốc POS, Đơn Rx & Thanh toán | Làm chung (Thống nhất Tuần 1) |
| :--- | :--- | :--- | :--- |
| **Phân hệ phụ trách** | `Pharmacy.Inventory` (Kho, Danh mục Thuốc/NCC, Nhập kho, Lô HSD, Kiểm kê/Hủy, Cảnh báo kho) | `Pharmacy.Sales` (Khách hàng, Đơn thuốc Rx, Bán thuốc/Hủy hóa đơn, Phân quyền người dùng, Báo cáo Tổng hợp) | `Pharmacy.Shared`, `SqlUnitOfWork`, `frm000_MainShell`, `appsettings.json`, `01_CreateSchema`, `02_SeedData` |
| **BFD cấp 2 (6 nhánh)** | `F1.1` DM Thuốc & NCC<br>`F1.2` Nhập kho & Lô HSD<br>`F1.3` Kiểm kê, Xuất hủy & BC Kho | `F2.1` Khách hàng & Đơn Rx<br>`F2.2` Bán thuốc & Đổi/Trả HĐ<br>`F2.3` Quản trị RBAC & BC Doanh thu/Lợi nhuận | Sơ đồ BFD cấp 0–1–2 hợp nhất |
| **Use Cases (10 UC)** | `UC01` DM Thuốc & NCC<br>`UC02` Lập & Duyệt Phiếu nhập (phức hợp)<br>`UC03` Kiểm kê & Xuất hủy cận date (phức hợp)<br>`UC04` Phân bổ/Hoàn kho FEFO *(liên PH)*<br>`UC05` Cảnh báo & BC Kho | `UC06` Khách hàng & Tiếp nhận Đơn Rx<br>`UC07` Bán thuốc OTC/Rx *(phức hợp + liên PH)*<br>`UC08` Hủy Hóa đơn & Hoàn kho *(phức hợp + liên PH)*<br>`UC09` Quản trị User & RBAC<br>`UC10` Dashboard & BC Doanh thu/Lợi nhuận *(liên PH)* | Đặc tả 2 luồng liên phân hệ chính (`UC07`, `UC08`) |
| **Form WinForms (10 NV + 2 Shell)** | 1. `frm_dm_Thuoc`<br>2. `frm_dm_NhaCungCap`<br>3. `frm_nv_PhieuNhapKho` **[M-D #1]**<br>4. `frm_nv_KiemKeXuatHuy` **[M-D #2]**<br>5. `frm_bc_TonKhoCanDate` | 6. `frm_dm_KhachHang`<br>7. `frm_nv_DonThuocRx` **[M-D #3]**<br>8. `frm_nv_BanThuocHoaDon` **[M-D #4]**<br>9. `frm_nv_QuanLyNguoiDung`<br>10. `frm_bc_DoanhThuLoiNhuan` | `frm000_Login` (TV2 chính, TV1 review)<br>`frm000_MainShell` (TV1 chính, TV2 review)<br>`UITheme` + `UIFormatHelper` |
| **Báo cáo (5 BC)** | `BC01` Tồn kho theo Lô & Cận date<br>`BC02` Nhập hàng & Công nợ NCC | `BC03` Doanh thu theo Kỳ/NV/OTC-Rx<br>`BC04` Khách hàng & Tiêu thụ Đơn Rx<br>`BC05` **Tổng hợp Nhập-Xuất-Tồn & Lợi nhuận gộp (TV1↔TV2)** | Cả 2 cùng đối chiếu bảng số liệu tính tay cho `BC05` |
| **Bảng CSDL 3NF (14 bảng)** | `NhomThuoc`, `NhaCungCap`, `Thuoc`, `PhieuNhap`, `ChiTietPhieuNhap` (n-n), `LoThuoc`, `PhieuXuatHuy`, `ChiTietXuatHuy` (n-n) | `KhachHang`, `DonThuoc`, `ChiTietDonThuoc` (n-n, FK→`Thuoc`), `HoaDon`, `ChiTietHoaDon` (n-n, FK→`Thuoc` & `LoThuoc`) | `NguoiDung` (1 bảng dùng chung), gộp 1 file DDL & 1 file Seed duy nhất |
| **Lớp Domain Entity (16 lớp)** | `Thuoc` (Shared owner), `NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy` | `KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon`, `NguoiDung` (Shared owner) | `BaseEntity`, `BaseDocument`, `PersonBase` (cơ sở cho 2 cây kế thừa LSP) |
| **Quy tắc Nghiệp vụ (10 BR)** | `BR01` HSD/NSX nhập kho<br>`BR02` State Guard Phiếu nhập & Công nợ<br>`BR03` FEFO & Chặn hết hạn *(liên PH)*<br>`BR04` Duyệt xuất hủy (Admin RBAC)<br>`BR05` Chặn hoàn kho vượt SL gốc *(liên PH)* | `BR06` Bắt buộc Đơn Rx & Hạn 5 ngày *(liên PH)*<br>`BR07` Cảnh báo/Chặn Dị ứng hoạt chất<br>`BR08` Bất biến tài chính & Snapshot giá<br>`BR09` State Guard Hủy HĐ + ACID hoàn kho *(liên PH)*<br>`BR10` Tích điểm & Tự động thăng hạng KH | Ma trận RBAC 3 vai trò (`Admin`, `WarehouseManager`, `Pharmacist`) |
| **Sơ đồ hành vi (6 sơ đồ)** | 1. Seq: Lập & Duyệt Phiếu nhập<br>2. Seq: Duyệt Xuất hủy lô hết hạn<br>3. State: `PhieuNhap` & `LoThuoc` | 4. Seq *(xuyên PH)*: Bán thuốc OTC/Rx FEFO<br>5. Seq *(xuyên PH)*: Hủy Hóa đơn & Rollback<br>6. State: `HoaDon` | Cùng kiểm khớp Call Stack khi Debug |
| **GoF Pattern & Live OCP** | • **Factory Method** (`ReportExporterFactory` + `IReportExporter`: Excel, PDF) → *Live OCP TV1: thêm `CsvReportExporter` / `HtmlReportExporter` trong 2–3p*<br>• **Observer** (phía `LowStockAlertObserver`, `NearExpiryAlertObserver`) | • **Strategy** (`IDiscountStrategy`: None, MemberTier, BulkOrder) → *Live OCP TV2: thêm `HolidayDiscountStrategy` trong 2–3p*<br>• **Facade** (`PharmacyCheckoutFacade` cầu nối TV1↔TV2)<br>• **Observer** (phía `DashboardMetricsObserver`) | `IPharmacyEventBus` (Cầu nối Observer dùng chung) |
| **Kiểm thử tự động (30 tests)** | **10 Unit Tests** (gồm 2 ca Mock EventBus & Stub `BaseDocument` TV2)<br>**5 Integration Tests** (Nhập/Hủy, Rollback nhập kho, BC01/BC02 khớp tay, RBAC kho) | **10 Unit Tests** (gồm 2 ca Mock `IInventoryService` TV1)<br>**5 Integration Tests** (Bán/Hủy FEFO, Rollback bán & hủy xuyên PH, BC05 khớp tay, RBAC bán hàng) | Ma trận truy vết ca test chung `A ↔ TC ↔ B` |

### 3.2. Ma trận Phân quyền RBAC thực thi tại Tầng Service (`IAuthorizationService`)
*(Chú ý: KHÔNG chỉ ẩn nút trên WinForms! Mỗi hàm Service quản trị đều gọi `RoleGuard.RequireRoles(...)` ở dòng đầu tiên → Vượt UI gọi thẳng Service bị chặn đứng bằng `UnauthorizedAccessDomainException`.)*

| Nghiệp vụ / Service Method | `Admin` (Chủ NT) | `WarehouseManager` (DS Kho) | `Pharmacist` (DS Bán hàng) |
| :--- | :---: | :---: | :---: |
| Quản lý Danh mục Thuốc, Nhóm thuốc, NCC (Thêm/Sửa/Khóa) | ✅ | ✅ | ❌ (Chỉ xem) |
| Lập & Duyệt / Hủy Phiếu Nhập kho (`ProcurementService`) | ✅ | ✅ | ❌ |
| Lập Phiếu Xuất hủy lô hết hạn (`StockDisposalService.Create`) | ✅ | ✅ | ❌ |
| **Duyệt Phiếu Xuất hủy (`StockDisposalService.Approve`)** | ✅ | ❌ | ❌ |
| Quản lý Khách hàng & Tiếp nhận Đơn Rx (`PrescriptionService`) | ✅ | ❌ (Chỉ xem) | ✅ |
| Lập & Thanh toán Hóa đơn bán thuốc (`PharmacyCheckoutFacade.Checkout`) | ✅ | ❌ | ✅ |
| **Hủy Hóa đơn đã thanh toán (`SalesService.CancelInvoice`)** | ✅ | ❌ | ❌ |
| Xem `BC01` (Tồn kho/Cận date) & `BC02` (Nhập/Công nợ NCC) | ✅ | ✅ | ❌ (Chỉ xem tồn tra cứu) |
| Xem `BC03` (Doanh thu ca) & `BC04` (Khách hàng/Đơn Rx) | ✅ | ❌ | ✅ |
| **Xem `BC05` (Báo cáo Lợi nhuận gộp Tổng hợp TV1↔TV2)** | ✅ | ❌ | ❌ |
| **Quản lý Tài khoản & Phân quyền (`AuthUserService`)** | ✅ | ❌ | ❌ |

---

## 4. MA TRẬN ÁNH XẠ 20 TIÊU CHÍ CHECKLIST → NHIỆM VỤ ĐẠT ĐIỂM A

### TRỤC I: HOÀN THIỆN SẢN PHẨM (4.00 ĐIỂM — 40%)

#### Nhóm 1: Khối lượng Công việc & Hoàn thiện Chức năng (2.00đ)
- **Tiêu chí 1.1 — Quy mô & Hoàn thiện chức năng liên phân hệ (0.50đ)**:
  - *Mục tiêu A*: 6 nhánh BFD (3/TV), 10 UC (5/TV, 5 phức hợp, 4 liên PH), 10 Form NV (5/TV, 30% danh mục) trên 1 Main Shell, 3 vai trò RBAC chạy thông suốt.
  - *TV1*: Hoàn thiện 5 Form & 5 UC phân hệ Kho/Nhập/Hủy + `frm000_MainShell` (phần khung điều hướng RBAC).
  - *TV2*: Hoàn thiện 5 Form & 5 UC phân hệ Bán/Đơn Rx/User/BC Tổng hợp + `frm000_Login`.
  - *Kiểm chứng A↔B*: Đăng nhập lần lượt 3 tài khoản (`admin`, `kho01`, `banhang01`) thao tác chéo phân hệ; mọi nút BFD mở đúng Form tương ứng.
- **Tiêu chí 1.2 — Chức năng nâng cao, Master-Detail & Báo cáo tổng hợp (0.50đ)**:
  - *Mục tiêu A*: 4 Form Master-Detail (nạp chi tiết & tính tổng tiền động khi thêm/sửa/xóa dòng), lọc đa tiêu chí cả 2 phân hệ, 5 Báo cáo (khớp 100% nguồn) xuất Excel (`.xlsx`) & PDF (`.pdf`) sạch font tiếng Việt.
  - *TV1*: `frm_nv_PhieuNhapKho` (M-D #1), `frm_nv_KiemKeXuatHuy` (M-D #2), bộ lọc đa tiêu chí Thuốc/Lô, `BC01`, `BC02`, cài `ExcelReportExporter` & `PdfReportExporter` nhúng font Unicode.
  - *TV2*: `frm_nv_DonThuocRx` (M-D #3), `frm_nv_BanThuocHoaDon` (M-D #4), bộ lọc đa tiêu chí Hóa đơn/Khách hàng, `BC03`, `BC04`, `BC05` (tổng hợp nối thật TV1↔TV2).
  - *Kiểm chứng B→A*: Bán 1 hóa đơn mới ở TV2 → mở ngay `BC01` (TV1) thấy tồn lô giảm đúng FEFO và mở `BC05` (TV2) thấy doanh thu/lợi nhuận tăng ngay lập tức!
- **Tiêu chí 1.3 — Dữ liệu mẫu Seed Data liên thông 2 phân hệ (0.50đ)**:
  - *Mục tiêu A*: 1 file `Database/02_SeedData_120Plus.sql` tạo **~165 dòng** phủ 14 bảng, trải dài **3 tháng**, đủ 3 vai trò và đủ trạng thái (`Draft`, `Completed`, `Cancelled`, `Expired`, cận date, công nợ NCC, dị ứng KH).
  - *TV1*: Viết phần seed bảng `NhomThuoc`, `NhaCungCap`, `Thuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `LoThuoc`, `PhieuXuatHuy`, `ChiTietXuatHuy` + tính tay đáp án `BC01`, `BC02`.
  - *TV2*: Viết phần seed bảng `NguoiDung` (hash mật khẩu thật), `KhachHang`, `DonThuoc`, `ChiTietDonThuoc`, `HoaDon`, `ChiTietHoaDon` (khớp PK/FK `LoThuocId` của TV1!) + tính tay đáp án `BC03`, `BC04`, `BC05`.
  - *Chung*: Gộp chung **1 file duy nhất**, chạy thử trên DB trống mở Dashboard xem số liệu ngay.
- **Tiêu chí 1.4 — Đóng gói Clean-Room, Hồ sơ & Git nhóm (0.50đ)**:
  - *Mục tiêu A*: Build/run máy sạch ≤ 3 phút (0 hard-code), đủ `README.md`, gói thực thi (`Release` + script DB), Slide, Video demo 3–5 phút, `.gitignore` chuẩn; Git ≥ 24 commits (mục tiêu 32–40) rải ≥ 3 tuần (4 tuần), tỷ lệ mã logic **40–60%/TV**, ≥ 6 PR có review chéo.
  - *TV1 & TV2*: Mỗi người tự viết báo cáo & slide cho phần phân hệ mình, quay chung 1 video 4 phút (TV1 thuyết minh phần kho/nhập/hủy, TV2 thuyết minh bán hàng/đơn Rx/lợi nhuận), kiểm thử chạy Clean-Room trên máy thứ 2 không cài môi trường dev trước.

#### Nhóm 2: Chất lượng Sản phẩm, Trải nghiệm & Độ tin cậy (2.00đ)
- **Tiêu chí 2.1 — Chất lượng UI/UX đồng nhất 2 phân hệ & Validation 2 lớp (0.50đ)**:
  - *Mục tiêu A*: Chung 1 `UITheme` (màu xanh y tế `#0F766E`, font `Segoe UI 9.5pt`, căn phải số tiền `#,##0`, ngày `dd/MM/yyyy`), tách biệt rõ Form Danh mục vs Nghiệp vụ; Validation lớp 1 tại Form (`ErrorProvider` hiển thị icon đỏ ngay cạnh control) & Validation lớp 2 tại Domain/Service (ném `ValidationDomainException`).
  - *TV1*: Thiết kế `UITheme`, `UIFormatHelper`, `FormValidationHelper` và áp dụng cho 5 Form TV1 + Domain TV1.
  - *TV2*: Áp dụng 100% cùng `UITheme`/`FormValidationHelper` cho 5 Form TV2 + Domain TV2; kiểm chéo UI 2 bên trông như cùng 1 tác giả.
- **Tiêu chí 2.2 — Độ ổn định End-to-End, Ngoại lệ, Bảo mật & ACID xuyên phân hệ (0.50đ)**:
  - *Mục tiêu A*: 0 crash/freeze, 1 cây `CustomException` duy nhất (0 `catch {}` rỗng), mật khẩu lưu hash (`PBKDF2-SHA256` kèm salt ngẫu nhiên, không plaintext), 100% SQL `SqlParameter` (0 nối chuỗi SQL), ACID Transaction Rollback sạch xuyên bảng TV1–TV2.
  - *TV1*: Xây dựng cây `CustomException`, `SqlUnitOfWork`, toàn bộ SQL Parameterized phía Kho/Nhập/Hủy (có Transaction).
  - *TV2*: Xây dựng `Pbkdf2PasswordHasher`, Global Exception Handler tại `Program.cs`, toàn bộ SQL Parameterized phía Bán/Hủy hóa đơn dùng chung `SqlUnitOfWork` với TV1.
- **Tiêu chí 2.3 — Hiệu năng liên phân hệ, Cấu hình thống nhất & Tái lập (0.50đ)**:
  - *Mục tiêu A*: Truy vấn JOIN có `INDEX` trên các cột FK & `NgayLap`/`HanSuDung` (0 N+1 query, 0 treo UI); đúng **1 file `appsettings.json`** (+ `appsettings.example.json`) cho cả 2 phân hệ; script `ResetDatabase.ps1` tái lập CSDL 1-click.
  - *TV1*: Viết script tạo Index CSDL & `ResetDatabase.ps1`, tối ưu truy vấn JOIN báo cáo tồn kho/nhập hàng.
  - *TV2*: Xây dựng `AppConfigLoader` đọc duy nhất `appsettings.json`, tối ưu truy vấn JOIN báo cáo tổng hợp `BC05` (tránh vòng lặp truy vấn từng hóa đơn gây N+1).
- **Tiêu chí 2.4 — Chất lượng mã nguồn, Clean Code & Đồng nhất 2 thành viên (0.50đ)**:
  - *Mục tiêu A*: Tuân thủ 100% Solution/Naming `HuongdanXDHTTTQL`, DRY (không copy-paste helper giữa 2 bên), 0 dead code/code AI thừa, có lịch sử comment review PR thật trên GitHub/GitLab.
  - *TV1 & TV2*: Đặt luật **Cross-PR Review** — mọi PR của TV1 phải do TV2 review naming/clean code/DRY trước khi merge và ngược lại.

---

### TRỤC II: ĐỘ HIỂU SÂU PHÂN TÍCH – THIẾT KẾ – KIỂM THỬ ↔ CODE (6.00 ĐIỂM — 60%)

#### Nhóm 3: Độ hiểu sâu Phân tích gắn với Cài đặt Code (1.50đ)
- **Tiêu chí 3.1 — Khảo sát (4W+1H, Biểu mẫu thật), BFD ≥ 6 nhánh & ≥ 8 UC ↔ Code (0.50đ)**:
  - *Mục tiêu A*: Khảo sát nghiệp vụ nhà thuốc thực tế (GPP), thu thập/mô phỏng ít nhất 4 biểu mẫu thật (Phiếu nhập kho thuốc, Biên bản xuất hủy thuốc quá hạn, Đơn thuốc bác sĩ chuẩn Bộ Y tế, Hóa đơn bán lẻ nhà thuốc); ánh xạ 100% từng cột trên Grid về đúng ô trên biểu mẫu & nút `F1.x.y`/`F2.x.y`.
  - *TV1*: Khảo sát + Biểu mẫu Phiếu nhập & Biên bản hủy + BFD nhánh `F1.1–F1.3` + Đặc tả `UC01–UC05`.
  - *TV2*: Khảo sát + Biểu mẫu Đơn thuốc Rx & Hóa đơn bán thuốc + BFD nhánh `F2.1–F2.3` + Đặc tả `UC06–UC10`.
  - *Luyện tập Δ*: Cả 2 TV phải trả lời trôi chảy: *"Nếu thêm 1 bước Duyệt hóa đơn giảm giá cao hoặc đổi 1 hóa đơn trả nhiều phương thức thanh toán (1–n → n–n) thì sửa bảng nào, lớp nào, DTO nào, Service nào?"*.
- **Tiêu chí 3.2 — Mô hình Miền chung (ERD ≥ 3 n-n) ↔ ≥ 13 lớp Entity thống nhất (0.50đ)**:
  - *Mục tiêu A*: 01 ERD hợp nhất (4 liên kết n-n có thuộc tính lịch sử) ánh xạ sang 16 lớp Entity/Domain thống nhất (0 tạo 2 bản sao `Thuoc` hay `LoThuoc` ở 2 thư mục!).
  - *TV1 & TV2*: Cùng thiết kế ERD chung Tuần 1; TV1 sở hữu thực thể nhóm Kho + `Thuoc`, TV2 sở hữu thực thể nhóm Bán + `NguoiDung`; cả 2 thuộc lòng ý nghĩa các thuộc tính lịch sử (`DonGiaBanLichSu`, `DonGiaVonLichSu`, `DonGiaNhap`).
- **Tiêu chí 3.3 — Quy tắc Nghiệp vụ (≥ 8 quy tắc) & RBAC (≥ 3 vai trò) ↔ Code (0.50đ)**:
  - *Mục tiêu A*: Cài đủ 10 quy tắc (`BR01–BR05` TV1, `BR06–BR10` TV2) vào đúng lớp Domain/Service (chống Anemic Model) + chặn quyền RBAC tại tầng BLL/Service.
  - *Kiểm chứng Δ*: Nêu chính xác Pre-condition, Post-condition, Actor hợp lệ cho từng quy tắc; chứng minh gọi thẳng hàm quản trị không qua UI bị chặn bằng `UnauthorizedAccessDomainException`.

#### Nhóm 4: Độ hiểu sâu Thiết kế, UML, OOP/SOLID & Design Pattern ↔ Code (3.00đ)
- **Tiêu chí 4.1 — UML Tổng (≥ 20 lớp), 6 quan hệ & CSDL 3NF (≥ 11 bảng) ↔ Code (0.50đ)**:
  - *Mục tiêu A*: Đúng **01 UML Class Diagram tổng** (~32 lớp thực chất), khớp **100%** tên lớp, visibility (`+`/`-`/`#`), kiểu dữ liệu, chữ ký hàm, 6 quan hệ UML và 01 Schema CSDL 14 bảng 3NF (3 FK nối TV1–TV2).
  - *TV1 & TV2*: Cập nhật UML tổng **sau khi chốt code Tuần 3** (tránh tuyệt đối *Diagram–Code Drift*!). Kiểm toán ngẫu nhiên chéo 3 lớp TV1 + 3 lớp TV2 so với UML.
- **Tiêu chí 4.2 — Sơ đồ Hành vi động (≥ 4 sơ đồ) ↔ Debugger xuyên phân hệ (0.50đ)**:
  - *Mục tiêu A*: 6 sơ đồ (TV1: 2 Sequence + 1 State; TV2: 2 Sequence xuyên PH + 1 State), khớp 100% thứ tự Lifelines trên Call Stack thực tế + State Guard chặn chuyển trạng thái cấm.
  - *Luyện tập thực chiến*: Cả TV1 và TV2 đều tự tay đặt Breakpoint tại `SqlLoThuocRepository.UpdateStock` khi bán thuốc → mở cửa sổ **Call Stack** đọc đúng chuỗi `frm_nv_BanThuocHoaDon → PharmacyCheckoutFacade → InventoryService → LoThuoc.DeductStock → SqlLoThuocRepository`!
- **Tiêu chí 4.3 — Kiến trúc Phân tầng, Chia Module TV1–TV2 & Đánh đổi (0.50đ)**:
  - *Mục tiêu A*: Package Diagram 3 tầng tách rõ `Shared` / `Inventory (TV1)` / `Sales (TV2)` / `Infrastructure` / `WinForms`; 0 `using System.Data.SqlClient` hay `System.Windows.Forms` trong `Shared`/`Inventory`/`Sales`; 0 Circular Dependency; chạy Headless Test (`dotnet test`).
  - *TV1 & TV2*: Soi toàn bộ khối `using` và file `.csproj` ở Tuần 3 để bảo đảm 0 rò rỉ phụ thuộc; chuẩn bị lý luận phản biện ranh giới (câu W).
- **Tiêu chí 4.4 — Đóng gói Bất biến chung, Đa hình & Cross-Module LSP (0.50đ)**:
  - *Mục tiêu A*: 0 trường `public` mutable (dùng `private set`, `IReadOnlyList<T>`), validate ngay Constructor/Method; ≥ 2 cây kế thừa (`BaseDocument`, `PersonBase`) thỏa LSP; chứng minh **Cross-Module LSP**: truyền `HoaDon` (TV2) vào `DocumentAuditEngine` (TV1) nhận `IEnumerable<BaseDocument>` chạy đa hình chuẩn **0 dùng `is`/`as`/cast**.
  - *TV1*: Xây dựng `BaseDocument`, `DocumentAuditEngine`, `PhieuNhap`, `PhieuXuatHuy`, `NhaCungCap`.
  - *TV2*: Xây dựng `PersonBase`, `HoaDon`, `DonThuoc`, `KhachHang` tuân thủ nghiêm ngặt tiền/hậu điều kiện lớp cha.
- **Tiêu chí 4.5 — SOLID Cấu trúc (SRP, ISP, DIP/DI) & Hợp đồng TV1↔TV2 (0.50đ)**:
  - *Mục tiêu A*: 0 God Class, 0 Fat Interface (tách `IInventoryService` ghi và `IInventoryQueryService` đọc — chứng minh ISP!), 100% Constructor Injection lắp ráp tại `CompositionRoot.cs`, 0 `new SqlRepository()` hay gọi Concrete class của bạn.
  - *Kiểm chứng Δ*: Sửa thuật toán nội bộ trong `InventoryService` (TV1) → `Pharmacy.Sales` (TV2) biên dịch không lỗi 0 dòng sửa; giải thích đổi SQL Server → SQLite chỉ sửa `CompositionRoot.cs`.
- **Tiêu chí 4.6 — Design Pattern GoF (≥ 3 mẫu, Cầu nối TV1↔TV2) & Live OCP (0.50đ)**:
  - *Mục tiêu A*: 4 mẫu GoF thuộc đủ 3 nhóm:
    1. `Factory Method` (`ReportExporterFactory` — TV1).
    2. `Strategy` (`IDiscountStrategy` — TV2).
    3. `Observer` (`IPharmacyEventBus` — Cầu nối TV1↔TV2).
    4. `Facade` (`PharmacyCheckoutFacade` — Cầu nối TV1↔TV2).
  - *Live OCP cá nhân (tắt AI, 2–3 phút, 0 sửa code cũ)*:
    - **TV1**: Tự thêm `CsvReportExporter` (hoặc `HtmlReportExporter`) implement `IReportExporter` + đăng ký 1 dòng tại Factory/CompositionRoot → bấm xuất báo cáo chạy ngay.
    - **TV2**: Tự thêm `Holiday15PercentDiscountStrategy` implement `IDiscountStrategy` + đăng ký 1 dòng tại CompositionRoot → chọn trên `frm_nv_BanThuocHoaDon` tính giảm 15% ngay.
  - *Phản biện W*: Cả 2 đều nắm rõ nhược điểm thực tế của cả 4 mẫu (ví dụ: Observer dễ memory leak nếu quên `Unsubscribe` khi đóng Form WinForms & khó trace tĩnh; Strategy tăng số lượng class nhỏ; Facade dễ phình thành God Object nếu nhồi logic vào thay vì chỉ điều phối).

#### Nhóm 5: Độ hiểu sâu Kiểm thử & Kiểm chứng gắn với Code (1.50đ)
- **Tiêu chí 5.1 — Ma trận Ca test chung & ≥ 18 Unit Tests AAA (Mock chéo) (0.50đ)**:
  - *Mục tiêu A*: Ma trận truy vết `TC-ID` rõ `[TV1]`/`[TV2]` (phủ EP/BVA/State/Exception); **20 Unit Tests AAA** (10 TV1 + 10 TV2), mỗi TV có **≥ 2 ca Mock/Stub Interface của bạn**; chạy PASS 100% khi tắt hẳn SQL Server; khớp `git blame`.
  - *TV1*: Viết 10 Unit Tests trong `Pharmacy.UnitTests/Inventory/` (gồm Mock `IPharmacyEventBus` & Stub `BaseDocument` TV2).
  - *TV2*: Viết 10 Unit Tests trong `Pharmacy.UnitTests/Sales/` (gồm Mock `IInventoryService` trả về kết quả FEFO & Mock ném `InsufficientStockException`).
- **Tiêu chí 5.2 — Integration Test liên phân hệ (≥ 8 ca), Rollback & RBAC (0.50đ)**:
  - *Mục tiêu A*: **10 Integration Tests** trên DB Seed ≥ 120 dòng: 3 ca luồng liên PH (`IT01–IT03`), 3 ca Rollback tiêm lỗi xuyên PH (`IT04–IT06`), 2 ca đối chiếu báo cáo khớp tính tay (`IT07–IT08`), 2 ca RBAC 3 vai trò ở tầng Service (`IT09–IT10`).
  - *TV1*: Viết `IT01` (phối hợp), `IT03`, `IT05`, `IT08`, `IT09`.
  - *TV2*: Viết `IT02`, `IT04`, `IT06`, `IT07`, `IT10`.
- **Tiêu chí 5.3 — Live Fault-Injection, Debug xuyên phân hệ & Hỏi chéo (0.50đ)**:
  - *Mục tiêu A*: Chạy trực tiếp 30/30 tests PASS 100%; tự kiểm nghiệm Mutation Check trước ở nhà (đổi `>=` thành `>` ở `FefoAllocator`, tạm comment `uow.Rollback()` trong `CheckoutFacade`, bỏ `RoleGuard` trong `CancelInvoice` / `ApproveDisposal` → chắc chắn có test FAIL đỏ ngay lập tức!).
  - *TV1 & TV2*: Tổ chức 2 buổi "đóng vai giám khảo" hỏi chéo nhau: TV1 đọc và giải thích code/test `HoaDon`, `IDiscountStrategy`, `PharmacyCheckoutFacade` của TV2; TV2 đọc và giải thích code/test `LoThuoc`, `FefoAllocator`, `ReportExporterFactory` của TV1.

---

## 5. LỘ TRÌNH THỰC HIỆN 4 TUẦN & KỶ LUẬT GIT (CHỐNG KHÓA 3)

> **Quy tắc Git bắt buộc**:
> - Tuyệt đối **KHÔNG** push thẳng lên `main`. Mọi tính năng làm trên nhánh `feat/tv1-<ten>` hoặc `feat/tv2-<ten>`, tạo **Pull Request** vào `develop`, người kia **Review & Comment thật** rồi mới Merge.
> - Phân bố đều qua **4 tuần** (mỗi tuần mỗi TV tối thiểu **4–5 commits** có ý nghĩa logic → tổng **32–40 commits**, tỷ lệ mã logic **48%–52% mỗi người**).
> - Không dồn > 25% commit vào tuần cuối; tuyệt đối không commit xả comment/format.

### Tuần 1: Khảo sát, Kiến trúc, Hợp đồng TV1↔TV2 & Khung CSDL (~8–10 commits)
- **Chung (Ngày 1–2)**: Chốt khảo sát 4W+1H, 4 biểu mẫu nhà thuốc, BFD 6 nhánh, ERD 14 bảng, Solution 5 project + `.gitignore`, `appsettings.json`, `Pharmacy.Shared` (`BaseDocument`, `PersonBase`, `CustomException`, `IInventoryService`, `IUnitOfWork`, `IPharmacyEventBus`).
- **TV1 (`feat/tv1-schema-domain`)**: Viết DDL 8 bảng TV1 + Indexes + `ResetDatabase.ps1`; cài Domain Entities TV1 (`Thuoc`, `NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `PhieuXuatHuy` + Rich Domain Methods); tạo `UITheme` & `frm000_MainShell` cơ bản.
- **TV2 (`feat/tv2-schema-domain`)**: Viết DDL 6 bảng TV2 + `NguoiDung` (gồm 3 FK nối TV1); cài Domain Entities TV2 (`NguoiDung`, `KhachHang`, `DonThuoc`, `HoaDon` + Rich Domain Methods); cài `Pbkdf2PasswordHasher`, `AppConfigLoader`, `frm000_Login`.
- **Mốc cuối Tuần 1**: Mở **PR #1 (TV1)** và **PR #2 (TV2)** → Review chéo → Merge `develop`. DB tạo sạch 1-click, Solution build xanh 0 lỗi, 0 Circular Dependency.

### Tuần 2: Tầng Service, Quy tắc Nghiệp vụ, GoF Patterns & Repository (~10–12 commits)
- **TV1 (`feat/tv1-inventory-services`)**:
  - Cài `SqlUnitOfWork` + 5 Repository SQL Parameterized phía Kho.
  - Cài `FefoAllocator`, `InventoryService` (`IInventoryService`), `ProcurementService` (`BR01–BR02`), `StockDisposalService` (`BR04`), `DocumentAuditEngine` (Cross-Module LSP).
  - Cài **Factory Method** (`ReportExporterFactory`, `ExcelReportExporter`, `PdfReportExporter`) + `LowStockAlertObserver` & `NearExpiryAlertObserver`.
- **TV2 (`feat/tv2-sales-services`)**:
  - Cài 5 Repository SQL Parameterized phía Bán hàng & Báo cáo tổng hợp.
  - Cài `PrescriptionService` (`BR06`), `CustomerService` (`BR07`, `BR10`), `SalesService` (`BR08`, `BR09`), `AuthUserService` (RBAC).
  - Cài **Strategy** (`IDiscountStrategy` + 3 Concrete Strategies), **Facade** (`PharmacyCheckoutFacade` gọi `IInventoryService` + `IUnitOfWork` + `IPharmacyEventBus`) + `DashboardMetricsObserver`.
- **Mốc cuối Tuần 2**: Mở **PR #3 (TV1)** và **PR #4 (TV2)** → Review chéo (kiểm tra DIP, không SQL trong Service/Domain, không `catch {}` rỗng) → Merge `develop`.

### Tuần 3: Hoàn thiện 10 Form WinForms, Seed Data ~165 dòng & Báo cáo (~8–10 commits)
- **TV1 (`feat/tv1-winforms-reports`)**:
  - Hoàn thiện 5 Form: `frm_dm_Thuoc`, `frm_dm_NhaCungCap`, `frm_nv_PhieuNhapKho` (M-D), `frm_nv_KiemKeXuatHuy` (M-D), `frm_bc_TonKhoCanDate` (kèm `BC01`, `BC02` xuất Excel/PDF).
  - Viết phần Seed Data TV1 (khoảng 90 dòng) + bảng tính tay `BC01`, `BC02`.
- **TV2 (`feat/tv2-winforms-reports`)**:
  - Hoàn thiện 5 Form: `frm_dm_KhachHang`, `frm_nv_DonThuocRx` (M-D), `frm_nv_BanThuocHoaDon` (M-D), `frm_nv_QuanLyNguoiDung`, `frm_bc_DoanhThuLoiNhuan` (kèm `BC03`, `BC04`, `BC05` tổng hợp liên PH xuất Excel/PDF).
  - Viết phần Seed Data TV2 (khoảng 75 dòng nối khớp FK `LoThuocId`) + gộp chung 1 file `02_SeedData_120Plus.sql` + bảng tính tay `BC03–BC05`.
- **Mốc cuối Tuần 3**: Mở **PR #5 (TV1)** và **PR #6 (TV2)** → Tích hợp toàn diện trên `frm000_MainShell` → Kiểm thử End-to-End 3 vai trò → Chốt UML Tổng đồng bộ 100% code.

### Tuần 4: Bộ 30 Tests Tự động, Mutation Check, Đóng gói Clean-Room & Diễn tập Vấn đáp (~6–8 commits)
- **TV1 (`feat/tv1-tests-docs`)**:
  - Viết 10 Unit Tests (có 2 ca Mock/Stub TV2) + 5 Integration Tests (`IT01`, `IT03`, `IT05`, `IT08`, `IT09`).
  - Vẽ 3 sơ đồ Sequence/State TV1; viết chương Báo cáo + Slide phần TV1.
- **TV2 (`feat/tv2-tests-docs`)**:
  - Viết 10 Unit Tests (có 2 ca Mock `IInventoryService` TV1) + 5 Integration Tests (`IT02`, `IT04`, `IT06`, `IT07`, `IT10`).
  - Vẽ 3 sơ đồ Sequence/State TV2; viết chương Báo cáo + Slide phần TV2; hoàn thiện `README.md` & đóng gói gói thực thi.
- **Chung (2 ngày cuối — không sửa code ồ ạt!)**:
  - Chạy **Mutation Check** kiểm chứng bộ test diệt sạch đột biến.
  - Test **Clean-Room ≤ 3 phút** trên máy tính khác.
  - Quay Video Demo 4 phút + Soát `git shortlog -sn --no-merges` & `git blame` bảo đảm tỷ lệ **45%–55%**.
  - Tổ chức **2 buổi diễn tập vấn đáp 15 phút** (Live OCP tắt AI, Live Fault-Injection, Debug Call Stack & Hỏi chéo).

---

## 6. CẨM NANG CHINH PHỤC BUỔI VẤN ĐÁP 15 PHÚT (LIVE PROBES)

### 6.1. Kịch bản tập dượt Live OCP tắt AI (Mỗi TV tự làm trong 2–3 phút)
- **Kịch bản TV1 (`Factory Method` — Xuất báo cáo)**:
  - *Đề bài giả định*: Thêm định dạng xuất báo cáo mới **CSV** (hoặc **HTML**) không sửa bất kỳ dòng nào trong `InventoryReportService`, `ConsolidatedReportService` hay Form Báo cáo.
  - *3 bước thuộc lòng*:
    1. Tạo file `src/Pharmacy.Infrastructure/Exporters/CsvReportExporter.cs` implement `IReportExporter` (`FormatCode => "CSV"`, viết hàm `Export(...)` dùng `StringBuilder` + `UTF-8 BOM`).
    2. Mở `CompositionRoot.cs` (hoặc `ReportExporterFactory` đăng ký dictionary), thêm **đúng 1 dòng** đăng ký `new CsvReportExporter()`.
    3. Build (`Ctrl+Shift+B`), chạy app → Dropdown chọn định dạng tự hiện `CSV` → Xuất file thành công! (**0 dòng sửa code cũ!**)
- **Kịch bản TV2 (`Strategy` — Chính sách Giảm giá)**:
  - *Đề bài giả định*: Thêm chính sách giảm giá **15% Ngày lễ** cho hóa đơn ≥ 500.000đ (tối đa 300.000đ) không sửa `SalesService` hay `HoaDon`.
  - *3 bước thuộc lòng*:
    1. Tạo file `src/Pharmacy.Sales/Patterns/HolidayDiscountStrategy.cs` implement `IDiscountStrategy` (`Code => "HOLIDAY15"`, cài `CalculateDiscount(invoice, customer)`).
    2. Mở `CompositionRoot.cs`, thêm **đúng 1 dòng** đăng ký `new HolidayDiscountStrategy()` vào danh sách strategy.
    3. Build, chạy app → mở `frm_nv_BanThuocHoaDon` → ComboBox tự có mục `Giảm 15% Ngày lễ` → chọn và thấy tổng tiền tự giảm đúng 15%! (**0 dòng sửa code cũ!**)

### 6.2. Trả lời chuẩn câu hỏi Nhiễu loạn (Δ) & Đánh đổi (W)
| Loại câu hỏi | Câu hỏi thực tế tại buổi chấm | Đáp án chuẩn mức A (Gắn đúng lớp/code) |
| :--- | :--- | :--- |
| **Phân tích (Δ)** | Chỉ vào cột `DonGiaBanLichSu` trên `frm_nv_BanThuocHoaDon`: thuộc biểu mẫu nào? Sao không lấy từ `Thuoc.GiaBanNiemYet`? | Thuộc biểu mẫu *Hóa đơn bán lẻ nhà thuốc* (`F2.2.1`). Phải lưu snapshot giá lịch sử tại thời điểm xuất hóa đơn vì `Thuoc.GiaBanNiemYet` thay đổi theo đợt nhập/thị trường; nếu JOIN lấy giá hiện tại thì toàn bộ hóa đơn cũ và `BC05` các tháng trước bị sai lệch doanh thu/lợi nhuận. |
| **Phân tích (Δ)** | Đổi thanh toán 1 hóa đơn từ 1 phương thức (1–n) sang nhiều phương thức (n–n, VD tiền mặt + chuyển khoản) thì sửa đâu? | Tạo bảng trung gian `ThanhToanHoaDon` (`HoaDonId`, `PhuongThucTT`, `SoTien`, `MaGiaoDich`), thêm lớp Domain `ThanhToanHoaDon` (Composition trong `HoaDon` với bất biến `Σ SoTien == TongThanhToan`), cập nhật `HoaDonDto`, `SqlHoaDonRepository` (insert trong cùng `SqlUnitOfWork`) và grid thanh toán trên `frm_nv_BanThuocHoaDon`. |
| **SOLID / DIP (Δ)** | Nếu đổi `HoaDon.ChiTiet` hoặc `LoThuoc.SoLuongTon` sang `public set` thì 1 dòng code ngoài phá bất biến thế nào? | Một dòng `lo.SoLuongTon = -50;` hoặc `hoaDon.ChiTiet.Clear();` từ Form/Service sẽ bỏ qua mọi kiểm tra trong `LoThuoc.DeductStock()` và `HoaDon.AddLineItem()`, làm tồn kho âm hoặc `HoaDon.TongThanhToan` lệch tổng chi tiết. Vì vậy phải dùng `private set` và `IReadOnlyList<T>`. |
| **SOLID / DIP (Δ)** | Giả sử đổi SQL Server sang SQLite hoặc đổi WinForms sang Console, sửa đúng những dòng nào? | Tầng `Pharmacy.Shared`, `Pharmacy.Inventory`, `Pharmacy.Sales` có **0 `using SqlClient`/`WinForms`** → sửa **0 dòng**. Đổi CSDL chỉ viết lớp `Sqlite*Repository` & `SqliteUnitOfWork` rồi thay đăng ký trong `CompositionRoot.cs`. Đổi UI chỉ tạo Project `Pharmacy.Console` gọi cùng các Service/Facade. |
| **Đánh đổi (W)** | Tại sao tách 3-Layer + DTO thay vì viết SQL thẳng trong Form? | Nếu viết SQL trong Form: (1) không thể chạy Unit Test cô lập (buộc mở Form & DB thật), (2) trùng lặp quy tắc `BR03`/`BR06` nếu thêm giao diện Web/Mobile/Console, (3) vi phạm SRP nên sửa giao diện dễ làm hỏng giao dịch ACID. *Nhược điểm chấp nhận*: tăng số lớp & code ánh xạ DTO. |
| **Đánh đổi (W)** | Nêu ≥ 2 nhược điểm thực tế của các GoF Pattern đang dùng? | • **Observer (`IPharmacyEventBus`)**: (1) Khó truy vết tĩnh (phải đặt Breakpoint xem ai subscribe), (2) Rò rỉ bộ nhớ (**Memory Leak**) trong WinForms nếu Form subscribe sự kiện nhưng quên `Unsubscribe` trong `FormClosing`!<br>• **Strategy (`IDiscountStrategy`)**: Tăng số lượng class nhỏ; nếu chỉ có 1–2 nhánh cố định không đổi thì gây *over-engineering*.<br>• **Facade (`PharmacyCheckoutFacade`)**: Nguy cơ phình thành God Class nếu lập trình viên tiện tay nhồi logic nghiệp vụ vào thay vì ủy quyền cho Domain/Service. |

### 6.3. Quy trình kiểm tra nhanh trước ngày bảo vệ (15 phút diễn tập)
1. **Phút 0–3 (Clean-Room & Git Audit)**: Clone repo vào thư mục sạch → chạy `Database/ResetDatabase.ps1` → sửa 1 chuỗi kết nối duy nhất trong `appsettings.json` → `dotnet build` & chạy app (đo đồng hồ < 3 phút). Chạy `git shortlog -sn --no-merges` kiểm tỷ lệ 40–60%.
2. **Phút 3–7 (Demo End-to-End & Biên)**: Đăng nhập `Pharmacist` thử bấm/gọi duyệt hủy lô (bị chặn) → lập Hóa đơn bán thuốc Rx (nhập sai không chọn đơn Rx bị chặn 2 lớp, nhập SL > tồn bị chặn) → chọn đúng Đơn Rx & Strategy giảm giá → Lưu → mở `BC01` (tồn lô giảm đúng FEFO) & `BC05` (lợi nhuận tăng khớp tay) → xuất Excel & PDF mở kiểm tra không lỗi font.
3. **Phút 7–11 (Test Runner, Mutation & Debug)**: Chạy `dotnet test` (30/30 PASS; thử tắt dịch vụ SQL Server chạy riêng `Pharmacy.UnitTests` vẫn 20/20 PASS!). Cố ý sửa `>=` thành `>` ở `FefoAllocator` → chạy test thấy FAIL đỏ → đặt Breakpoint xem Call Stack xuyên `PharmacyCheckoutFacade → InventoryService → SqlLoThuocRepository` → sửa lại xanh 100%.
4. **Phút 11–15 (Live OCP & Hỏi chéo)**: Tắt mạng/AI, bấm giờ 3 phút: TV1 thêm `CsvReportExporter`, TV2 thêm `HolidayDiscountStrategy`; hỏi chéo nhau về 3 FK nối bảng, `IInventoryService` và `BaseDocument` LSP.
