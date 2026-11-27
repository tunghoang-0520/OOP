# PHÂN TÍCH ĐỐI CHIẾU `BFD.pdf` & KẾ HOẠCH PHÂN CÔNG NHIỆM VỤ 50/50 (TV1 – TV2)
## Đề tài: Hệ thống Quản lý Nhà thuốc GPP (`PharmacyManagement` — MI4090)

> **Căn cứ đối chiếu**:
> - Sơ đồ phân cấp chức năng chuẩn: [`BFD.pdf`](../Diagrams/BFD.pdf) · Nguồn sơ đồ: [`diagram.drawio`](../Diagrams/diagram.drawio)
> - Bộ tiêu chí chấm điểm & Rubric mức A: [`huongdanchamdiem.pdf`](../huongdanchamdiem.pdf) · [`phieudanhgia.pdf`](../phieudanhgia.pdf)
> - **Hiện trạng mã nguồn**: **`18`** bảng 3NF ([`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql)), **`190`** dòng dữ liệu mẫu ([`02_SeedData_120Plus.sql`](../../Database/02_SeedData_120Plus.sql)), **`17`** Form WinForms (`2` Shell/Login + `15` Form nghiệp vụ gồm `5` Master-Detail — **đã hoàn thành 100% cả TV1 và TV2: 18/18 chức năng `BFD.pdf`**), **59/59 tests PASS** (`45` Unit `UT01–UT32` + `14` Integration `IT01–IT14`).

---

## 1. ĐỐI CHIẾU 18 CHỨC NĂNG TRONG `BFD.pdf` VS HỆ THỐNG HIỆN TẠI

[`BFD.pdf`](../Diagrams/BFD.pdf) có **5 nhánh cấp 1** và **18 chức năng lá cấp 2**. Sau khi hoàn thành toàn bộ gói công việc **TV1 (`1.3`, `3.2`, `3.4`, `5.3`)** và **TV2 (`2.4`, `4.2`, `4.3`, `5.1`, `5.4`)**:
- **✅ 18/18 chức năng (100% DONE)** đã hoàn thiện đầy đủ đầu–cuối từ CSDL 3NF → Domain → Service (RBAC/ACID) → ADO.NET Repository → WinForms → Unit & Integration Tests.

| STT | Nhánh BFD (Cấp 1) | Chức năng lá (`BFD.pdf` — Cấp 2) | Trạng thái | Thành phần hiện có trong hệ thống | Khoảng trống (Gap) cần xử lý | Phụ trách |
| :-: | :--- | :--- | :---: | :--- | :--- | :---: |
| 1 | **1. Quản trị hệ thống** | **1.1 Quản lý tài khoản** | ✅ DONE | `NguoiDung`, `AuthUserService`, `SqlNguoiDungRepository`, `frm_nv_QuanLyNguoiDung` (CRUD, PBKDF2, khóa/mở, reset MK) | Đã hoàn thành | **TV2** |
| 2 | | **1.2 Phân quyền** | ✅ DONE | `UserRole` (`Admin`, `WarehouseManager`, `Pharmacist`), `RoleGuard` tại mọi Service (`IT09`, `IT10`, `IT11`, `IT13`, `IT14`), RBAC menu tại `frm000_MainShell` | Đã hoàn thành | **TV2 + TV1** |
| 3 | | **1.3 Đăng nhập / Đăng xuất** | ✅ DONE | `frm000_Login`, `AuthUserService`, nút **Đăng xuất** trên `frm000_MainShell` & vòng lặp `Login ↔ MainShell` kèm reset session/Observer trong `Program.cs` | Đã hoàn thành | **TV1 + TV2** |
| 4 | **2. Quản lý thông tin danh mục** | **2.1 Quản lý danh mục thuốc** | ✅ DONE | `NhomThuoc`, `Thuoc`, `CatalogService`, `SqlThuocRepo`, `frm_dm_Thuoc` (lọc đa tiêu chí, khóa mềm) | Đã hoàn thành | **TV1** |
| 5 | | **2.2 Quản lý danh mục nhà cung cấp** | ✅ DONE | `NhaCungCap`, `CatalogService`, `SqlNhaCungCapRepo`, `frm_dm_NhaCungCap` | Đã hoàn thành | **TV1** |
| 6 | | **2.3 Quản lý danh mục khách hàng** | ✅ DONE | `KhachHang`, `CustomerService`, `SqlKhachHangRepository`, `frm_dm_KhachHang` (dị ứng `BR07+`, 4 hạng `BR10`) | Đã hoàn thành | **TV2** |
| 7 | | **2.4 Quản lý danh mục khuyến mãi** | ✅ DONE | `dbo.KhuyenMai`, `KhuyenMai : BaseEntity` (`BR14`), `PromotionService`, `SqlKhuyenMaiRepository`, `CatalogPromotionDiscountStrategy`, `frm_dm_KhuyenMai` (`UT29–UT30`, `IT14`) | Đã hoàn thành | **TV2** |
| 8 | **3. Quản lý kho thuốc** | **3.1 Quản lý nhập kho** | ✅ DONE | `PhieuNhap`, `ChiTietPhieuNhap`, `ProcurementService`, `SqlPhieuNhapRepo`, `frm_nv_PhieuNhapKho` (M-D #1, `BR01`/`BR02`) | Đã hoàn thành | **TV1** |
| 9 | | **3.2 Quản lý lô thuốc** | ✅ DONE | `LoThuoc`, `SqlLoThuocRepo`, `InventoryBatchService` (`SearchBatches`, `MarkExpiredBatches`), `frm_nv_QuanLyLoThuoc` (`UT27`, `IT12`) | Đã hoàn thành | **TV1** |
| 10 | | **3.3 Kiểm kê và xuất hủy thuốc** | ✅ DONE | `PhieuXuatHuy`, `ChiTietXuatHuy`, `StockDisposalService`, `SqlPhieuXuatHuyRepo`, `frm_nv_KiemKeXuatHuy` (M-D #2, `BR04`) | Đã hoàn thành | **TV1** |
| 11 | | **3.4 Thanh toán công nợ** | ✅ DONE | `dbo.PhieuThanhToanCongNo`, `PhieuThanhToanCongNo : BaseDocument` (`BR13`), `SqlPhieuThanhToanCongNoRepo`, `SupplierDebtPaymentService` (ACID + RBAC), `frm_nv_ThanhToanCongNo` (`UT25–UT26`, `UT28`, `IT11`) | Đã hoàn thành | **TV1** |
| 12 | **4. Quản lý bán thuốc** | **4.1 Quản lý đơn thuốc** | ✅ DONE | `DonThuoc`, `ChiTietDonThuoc`, `PrescriptionService`, `SqlDonThuocRepository`, `frm_nv_DonThuocRx` (M-D #3, `BR06`) | Đã hoàn thành | **TV2** |
| 13 | | **4.2 Lập hóa đơn và thanh toán** | ✅ DONE | `HoaDon`, `ChiTietHoaDon`, `PharmacyCheckoutFacade`, `SalesService`, `ClinicalSafetyAdvisor`, tích hợp chọn CTKM từ `dbo.KhuyenMai` song song 4 Strategy OCP trên `frm_nv_BanThuocHoaDon` (M-D #4) | Đã hoàn thành | **TV2** |
| 14 | | **4.3 Quản lý đổi trả** | ✅ DONE | `dbo.PhieuDoiTra`, `dbo.ChiTietDoiTra` (`n-n` #5, FK #4–#5 TV2→TV1), `PhieuDoiTra : BaseDocument` (`BR15`), `ReturnExchangeService` (ACID gọi `IInventoryService.RestoreBatchStock` + trừ điểm KH), `frm_nv_DoiTraThuoc` (M-D #5, `UT31–UT32`, `IT13`) | Đã hoàn thành | **TV2** |
| 15 | **5. Báo cáo thống kê** | **5.1 Báo cáo doanh thu và lợi nhuận** | ✅ DONE | `ConsolidatedReportService` (`BC03`, `BC04`, `BC05` đồng bộ trừ hoàn đổi trả & giá vốn hoàn kho `CoHoanKho = 1`), `frm_bc_DoanhThuLoiNhuan`, xuất Excel/PDF (`IT07`, `IT14`) | Đã hoàn thành | **TV2** |
| 16 | | **5.2 Báo cáo tồn kho và cận date** | ✅ DONE | `InventoryReportService` (`BC01`), Tab 1 `frm_bc_TonKhoCanDate`, xuất Excel/PDF | Đã hoàn thành | **TV1** |
| 17 | | **5.3 Báo cáo nhập hàng và công nợ** | ✅ DONE | `InventoryReportService` (`BC02` + `TotalPaidInPeriod`), `frm_bc_TonKhoCanDate` (mở trực tiếp Tab 2 từ Sidebar + xuất Excel/PDF cột Đã thanh toán kỳ), `IT08`, `IT12` | Đã hoàn thành | **TV1** |
| 18 | | **5.4 Dự báo nhập hàng, xả kho** | ✅ DONE | `SmartReorderForecastService`, `NearExpiryClearanceStrategy` (`BR12`), `frm_nv_TroLyLamSangVaDuBao` (nhóm `RPT` trên Sidebar, xuất Excel/PDF trực tiếp qua `ReportExporterFactory`, `IT14`) | Đã hoàn thành | **TV2** |

---

## 2. THIẾT KẾ MỞ RỘNG KIẾN TRÚC & HỢP ĐỒNG TV1 ↔ TV2

### 2.1. Tổng quan CSDL 3NF & Form sau khi hoàn thiện đủ `BFD.pdf`
| Chỉ số kiến trúc | Hiện trạng nhánh `main` | Sau khi hoàn thiện 18/18 CN `BFD.pdf` | Ngưỡng chuẩn Rubric mức A |
| :--- | :---: | :---: | :--- |
| **Bảng CSDL 3NF** | `14` (`1` Shared + `8` TV1 + `5` TV2) | **`18`** (`1` Shared + `9` TV1 + `8` TV2) | ≥ 11 bảng |
| **Bảng `n-n` & FK nối TV2→TV1** | `4` `n-n`, `3` FK nối PH | **`5`** `n-n`, **`5`** FK nối PH | ≥ 3 `n-n`, ≥ 2 FK nối |
| **Tỷ lệ bảng danh mục đơn** | `4 / 14 = 28.6%` | **`5 / 18 = 27.8%`** | ≤ 40% (Khóa 2) |
| **Số Form WinForms** | `13` (`2` Shell/Login + `11` Form NV) | **`17`** (`2` Shell/Login + `15` Form NV) | ≥ 9 Form NV (≥ 4 M-D) |
| **Form Master-Detail** | `4` (`2` TV1 + `2` TV2) | **`5`** (`2` TV1 + `3` TV2) | ≥ 4 Form M-D |
| **Tỷ lệ Form danh mục đơn** | `3 / 11 = 27.3%` | **`4 / 15 = 26.7%`** | ≤ 40% (Khóa 2) |
| **Lớp Domain / GoF / LSP** | `17` Domain, `4` GoF, `2` cây LSP | **`21`** Domain, `4` GoF, `2` cây LSP | ≥ 13 Entity, ≥ 3 GoF, 0 Anemic |
| **Kiểm thử tự động** | `45` (`35` Unit + `10` Int) | **`59`** (`45` Unit + `14` Int — **100% PASS**) | ≥ 26 (`≥ 18` Unit + `≥ 8` Int) |

### 2.2. Thiết kế 4 Bảng CSDL 3NF & 3 Quy tắc Nghiệp vụ Mới (`BR13–BR15`)

1. **`dbo.PhieuThanhToanCongNo` (TV1 — Mục `3.4`, `BR13`)**:
   - Cột chính: `PhieuThanhToanId PK`, `MaPhieuChi UQ`, `NhaCungCapId FK → dbo.NhaCungCap`, `NguoiLapId FK → dbo.NguoiDung`, `NgayThanhToan`, `SoTienThanhToan DECIMAL(18,2) CHECK (> 0)`, `PhuongThucThanhToan TINYINT (1..3)`, `SoThamChieu`, `TrangThai TINYINT (1=Draft, 2=Completed, 3=Cancelled)`, `GhiChu`.
   - Quy tắc **`BR13`**: Số tiền thanh toán phải `> 0` và `<= NhaCungCap.CongNoHienTai`; khi hoàn tất trong `IUnitOfWork` gọi `NhaCungCap.DecreaseDebt(soTien)`; chỉ `Admin` được hủy phiếu thanh toán công nợ trong 24h để cộng hoàn công nợ lại (`IncreaseDebt`).
   - Entity `PhieuThanhToanCongNo : BaseDocument` → chạy đa hình qua `DocumentAuditEngine` (Cross-Module LSP).

2. **`dbo.KhuyenMai` (TV2 — Mục `2.4`, `BR14`)**:
   - Cột chính: `KhuyenMaiId PK`, `MaKhuyenMai UQ`, `TenChuongTrinh`, `LoaiGiamGia TINYINT (1=PhanTram, 2=TienCoDinh)`, `GiaTriGiam DECIMAL(18,2) CHECK (> 0)`, `GiamToiDa DECIMAL(18,2) NULL`, `DonToiThieu DECIMAL(18,2) DEFAULT 0`, `NgayBatDau DATE`, `NgayKetThuc DATE`, `IsActive BIT`, `MoTa`.
   - Quy tắc **`BR14`**: `NgayKetThuc >= NgayBatDau`; nếu `LoaiGiamGia == PhanTram` thì `0 < GiaTriGiam <= 100`; chỉ áp dụng khi `IsActive == true`, `NgayBatDau <= saleDate.Date <= NgayKetThuc` và `TamTinh >= DonToiThieu`; tính giảm theo `decimal` (`MidpointRounding.AwayFromZero`), chặn trần `GiamToiDa` và không vượt `TamTinh`.
   - Tích hợp qua `CatalogPromotionDiscountStrategy : IDiscountStrategy` trong `Pharmacy.Sales` (giữ nguyên 4 Strategy OCP hiện tại và điểm Live OCP `HolidayDiscountStrategy`).

3. **`dbo.PhieuDoiTra` & `dbo.ChiTietDoiTra` (TV2 — Mục `4.3`, `BR15`, Bảng `n-n` #5)**:
   - `dbo.PhieuDoiTra`: `PhieuDoiTraId PK`, `MaPhieuDoiTra UQ`, `HoaDonGocId FK → dbo.HoaDon`, `KhachHangId FK → dbo.KhachHang NULL`, `NguoiLapId FK → dbo.NguoiDung`, `NgayLap`, `LoaiGiaoDich TINYINT (1=TraHang, 2=DoiHang)`, `LyDo`, `TongTienHoan DECIMAL(18,2) CHECK (>= 0)`, `TrangThai TINYINT (1=Draft, 2=Completed, 3=Cancelled)`.
   - `dbo.ChiTietDoiTra`: `ChiTietDoiTraId PK`, `PhieuDoiTraId FK → dbo.PhieuDoiTra`, `ThuocId FK → dbo.Thuoc` (**FK nối #4 TV2→TV1**), `LoThuocId FK → dbo.LoThuoc` (**FK nối #5 TV2→TV1**), `SoLuongTra INT CHECK (> 0)`, `DonGiaHoanLichSu DECIMAL(18,2)`, `CoHoanKho BIT`.
   - Quy tắc **`BR15`**: Chỉ lập đổi trả cho hóa đơn gốc đang `Completed` trong vòng **≤ 7 ngày** kể từ `HoaDon.NgayLap`; tổng `SoLuongTra` trên các phiếu đổi trả hoàn tất của từng dòng `(ThuocId, LoThuocId)` không được vượt `ChiTietHoaDon.SoLuong`; nếu `CoHoanKho == true` thì `ReturnExchangeService` gọi **`IInventoryService.RestoreBatchStock`** trong cùng `IUnitOfWork` (0 phụ thuộc trực tiếp `Pharmacy.Inventory`) và trừ điểm tích lũy tương ứng trên `KhachHang`.
   - Entity `PhieuDoiTra : BaseDocument` → chạy đa hình qua `DocumentAuditEngine` (Cross-Module LSP).

### 2.3. Hợp đồng giao tiếp & chống Coupling chéo
- **0 Circular Dependency**: `Pharmacy.Sales` **chỉ** tham chiếu `Pharmacy.Shared`; `ReturnExchangeService` gọi `IInventoryService.RestoreBatchStock` & `IInventoryQueryService` qua Constructor Injection.
- **0 `SqlClient` / `WinForms` trong lõi**: Mọi `Sql*Repo` nằm trong `Pharmacy.Infrastructure/Repositories/Inventory/` (TV1) và `.../Sales/` (TV2).

---

## 3. KẾ HOẠCH PHÂN CÔNG NHIỆM VỤ DỌC 50/50 (TV1 – TV2)

> **Cân bằng phạm vi theo `BFD.pdf`**:
> - **TV1 phụ trách 9/18 chức năng**: `2.1`, `2.2`, `3.1`, `3.2`, `3.3`, `3.4`, `5.2`, `5.3` + nút Logout trên `frm000_MainShell`.
> - **TV2 phụ trách 9/18 chức năng**: `1.1`, `1.2`, `1.3`, `2.3`, `2.4`, `4.1`, `4.2`, `4.3`, `5.1`, `5.4`.
> - **Kỷ luật Git (Khóa 3)**: Chia nhánh dọc `feat/tv1-*` và `feat/tv2-*`, mỗi thành viên tự code đủ **Database → Domain → Service → Infrastructure → WinForms → Unit/Integration Tests** và mở PR review chéo trước khi merge `main`.

### 3.1. Nhiệm vụ Thành viên 1 (TV1 — Phân hệ Kho, Lô, Công nợ NCC & Báo cáo Kho — **ĐÃ HOÀN THÀNH**)

| Gói việc | Mục BFD | Nhánh Git | Hạng mục triển khai chi tiết | Trạng thái |
| :--- | :---: | :--- | :--- | :---: |
| **TV1-1: Thanh toán công nợ NCC** | `3.4` | `feat/tv1-debt-payment` | `dbo.PhieuThanhToanCongNo` + Seed Data; `PhieuThanhToanCongNo : BaseDocument` (`BR13`), `IPhieuThanhToanCongNoRepo`, `SqlPhieuThanhToanCongNoRepo`, `SupplierDebtPaymentService` (ACID + RBAC), `frm_nv_ThanhToanCongNo` | **DONE** |
| **TV1-2: Quản lý lô thuốc chuyên biệt** | `3.2` | `feat/tv1-batch-management` | `BatchManagementRow`, `ILoThuocRepo`/`SqlLoThuocRepo` (`GetBatchManagementRows`, `GetActiveExpiredBatches`), `InventoryBatchService` (`SearchBatches`, `MarkExpiredBatches`), `frm_nv_QuanLyLoThuoc` | **DONE** |
| **TV1-3: Đồng bộ `BC02` & Sidebar Shell** | `5.3`, `1.3` | `feat/tv1-batch-management` | Nâng cấp `BC02` thêm `TotalPaidInPeriod` + Export Excel/PDF; tổ chức Sidebar `frm000_MainShell` 5 nhánh `BFD.pdf` + nút Đăng xuất + vòng lặp `Program.cs` | **DONE** |
| **TV1-4: Kiểm thử & Tài liệu TV1** | `5.1–5.3` | `feat/tv1-tests` | `UT25–UT28` (PASS), `IT11–IT12` (PASS trên SQL Server), cập nhật `SeedData_ExpectedReports.md` (`15` bảng, `182` dòng) & `TestMatrix_Chung.md` (`53/53 PASS`) | **DONE** *(Còn vẽ bổ sung phần Kho trong `diagram.drawio`)* |

### 3.2. Nhiệm vụ Thành viên 2 (TV2 — Quản trị, Khuyến mãi, POS, Đổi trả & Báo cáo/Dự báo — **ĐÃ HOÀN THÀNH**)

| Gói việc | Mục BFD | Nhánh Git | Hạng mục triển khai chi tiết | Trạng thái |
| :--- | :---: | :--- | :--- | :---: |
| **TV2-1: Quản lý danh mục khuyến mãi** | `2.4`, `4.2` | `feat/tv2-promotions` | `dbo.KhuyenMai` + 4 dòng Seed Data; `KhuyenMai : BaseEntity` (`BR14`), `IKhuyenMaiRepository`, `SqlKhuyenMaiRepository`, `PromotionService` (`Admin` CRUD, `Pharmacist`/`WarehouseManager` xem), `CatalogPromotionDiscountStrategy`, `frm_dm_KhuyenMai` & tích hợp POS `frm_nv_BanThuocHoaDon` (`UT29–UT30`) | **DONE** |
| **TV2-2: Quản lý đổi trả thuốc (Liên PH)** | `4.3` | `feat/tv2-promotions` | `dbo.PhieuDoiTra` & `dbo.ChiTietDoiTra` (`n-n` #5, FK #4–#5 → `Thuoc`, `LoThuoc`) + Seed Data; `PhieuDoiTra : BaseDocument`, `ChiTietDoiTra` (`BR15`), `IPhieuDoiTraRepository`, `SqlPhieuDoiTraRepository`, `ReturnExchangeService` (ACID gọi `IInventoryService.RestoreBatchStock` + trừ điểm KH), `frm_nv_DoiTraThuoc` (M-D #5, `UT31–UT32`) | **DONE** |
| **TV2-3: Vòng lặp Logout/Login & Báo cáo/Dự báo** | `1.3`, `5.1`, `5.4` | `feat/tv2-promotions` | Đồng bộ `SqlConsolidatedReportRepository`, `ConsolidatedReportService` & `frm_bc_DoanhThuLoiNhuan` (`BC03`/`BC05`) trừ tiền hoàn đổi trả & giá vốn hoàn kho (`CoHoanKho = 1`); bổ sung xuất Excel/PDF (`ReportExporterFactory`) trên Tab 2–3 `frm_nv_TroLyLamSangVaDuBao`; chuẩn hóa Logout/Login & `Dispose(bool)` Unsubscribe Observer trên 17 Form | **DONE** |
| **TV2-4: Kiểm thử & Tài liệu/Sơ đồ phần TV2** | `5.1–5.3` | `feat/tv2-promotions` | `UT29–UT32` (PASS), `IT13–IT14` (PASS trên SQL Server thật: ACID đổi trả + Fault-Injection Rollback + CRUD KM + `BC03`/`BC05` + xuất `.xlsx`/`.pdf`); cập nhật 0% drift `SeedData_ExpectedReports.md` (`18` bảng, `190` dòng), `TestMatrix_Chung.md` (`59/59 PASS`), `Phieu_TuKeKhai`, `README.md` & `diagram.drawio` | **DONE** |

---

## 4. KIỂM SOÁT 5 KHÓA CHẶN & LỘ TRÌNH THỰC HIỆN

1. **Khóa 1 (Chống Anemic Model & Class Bloat)**: Mọi lớp mới (`PhieuThanhToanCongNo`, `KhuyenMai`, `PhieuDoiTra`, `ChiTietDoiTra`) bắt buộc dùng `private set`, `IReadOnlyList<T>`, validate ngay tại Constructor/Method và thực thi `BR13–BR15` trong Domain/Service.
2. **Khóa 2 (Chống Copy-paste CRUD đơn)**: Đưa tỷ lệ bảng danh mục đơn xuống **27.8%** (`5/18`) và Form danh mục đơn xuống **26.7%** (`4/15`), bổ sung Form Master-Detail #5 (`frm_nv_DoiTraThuoc`) và quy tắc liên phân hệ `BR15`.
3. **Khóa 3 (Chống Gánh team & Rửa commit)**: Hai thành viên tách PR theo bảng trên, giữ đóng góp logic trong khoảng **40%–60%** (`git shortlog -sn --no-merges HEAD`), không dồn commit 48h cuối, có review comment chéo trên từng PR.
4. **Khóa 4 (Chống Unit Test hình thức)**: `UT25–UT32` & `IT11–IT14` phải viết theo chuẩn AAA, dùng `decimal` cho tiền tệ, có giá trị đối chứng tính tay, phủ biên/ngoại lệ/Mock chéo và chạy lại Mutation Check.
5. **Khóa 5 (Chống Dead Code / Fake Pattern)**: Mọi Service, Form và Strategy mới đều lắp ráp tại `CompositionRoot.cs` và đi qua Call Stack thực tế của `frm000_MainShell`; cả hai thành viên vẫn giữ nguyên điểm diễn tập Live OCP tắt AI ≤ 3 phút (`CsvReportExporter` cho TV1, `HolidayDiscountStrategy` cho TV2).
