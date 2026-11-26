# PHÂN TÍCH ĐỐI CHIẾU `BFD.pdf` & KẾ HOẠCH PHÂN CÔNG NHIỆM VỤ 50/50 (TV1 – TV2)
## Đề tài: Hệ thống Quản lý Nhà thuốc GPP (`PharmacyManagement` — MI4090)

> **Căn cứ đối chiếu**:
> - Sơ đồ phân cấp chức năng chuẩn: [`BFD.pdf`](../Diagrams/BFD.pdf) · Nguồn sơ đồ: [`diagram.drawio`](../Diagrams/diagram.drawio)
> - Bộ tiêu chí chấm điểm & Rubric mức A: [`huongdanchamdiem.pdf`](../huongdanchamdiem.pdf) · [`phieudanhgia.pdf`](../phieudanhgia.pdf)
> - **Hiện trạng mã nguồn nhánh `main`**: `14` bảng 3NF ([`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql)), `178` dòng dữ liệu mẫu ([`02_SeedData_120Plus.sql`](../../Database/02_SeedData_120Plus.sql)), `13` Form WinForms (`2` Shell/Login + `11` Form nghiệp vụ), **45/45 tests PASS** (`35` Unit `UT01–UT24` + `10` Integration `IT01–IT10`), `44` non-merge commits (`Tung`: `24` [54.5%] / `Lam Quy Do`: `20` [45.5%]).

---

## 1. ĐỐI CHIẾU 18 CHỨC NĂNG TRONG `BFD.pdf` VS HỆ THỐNG HIỆN TẠI

[`BFD.pdf`](../Diagrams/BFD.pdf) có **5 nhánh cấp 1** và **18 chức năng lá cấp 2**. So với mã nguồn hiện tại:
- **✅ 11/18 chức năng** đã hoàn thiện đầy đủ đầu–cuối (Domain, Repository, Service, WinForms, Test).
- **⚠️ 4/18 chức năng** đã có lõi nghiệp vụ nhưng cần hoàn thiện UI/luồng hoặc đồng bộ dữ liệu (`1.3`, `3.2`, `5.3`, `5.4`).
- **❌ 3/18 chức năng** chưa được cài đặt (`2.4`, `3.4`, `4.3`).

| STT | Nhánh BFD (Cấp 1) | Chức năng lá (`BFD.pdf` — Cấp 2) | Trạng thái | Thành phần hiện có trong hệ thống | Khoảng trống (Gap) cần xử lý | Phụ trách |
| :-: | :--- | :--- | :---: | :--- | :--- | :---: |
| 1 | **1. Quản trị hệ thống** | **1.1 Quản lý tài khoản** | ✅ Đủ | `NguoiDung`, `AuthUserService`, `SqlNguoiDungRepository`, `frm_nv_QuanLyNguoiDung` (CRUD, PBKDF2, khóa/mở, reset MK) | Không | **TV2** |
| 2 | | **1.2 Phân quyền** | ✅ Đủ | `UserRole` (`Admin`, `WarehouseManager`, `Pharmacist`), `RoleGuard` tại Service (`IT09`, `IT10`), RBAC menu tại `frm000_MainShell` | Bổ sung phân quyền RBAC cho các Form/Service mới | **TV2 + TV1** |
| 3 | | **1.3 Đăng nhập / Đăng xuất** | ⚠️ Thiếu Logout UI | `frm000_Login`, `AuthUserService.Login` & `AuthUserService.Logout()` | `frm000_MainShell` chưa có nút **Đăng xuất / Đổi tài khoản**; `Program.cs` chưa có vòng lặp mở lại `frm000_Login` sau khi Logout | **TV1 + TV2** |
| 4 | **2. Quản lý thông tin danh mục** | **2.1 Quản lý danh mục thuốc** | ✅ Đủ | `NhomThuoc`, `Thuoc`, `CatalogService`, `SqlThuocRepo`, `frm_dm_Thuoc` (lọc đa tiêu chí, khóa mềm) | Không | **TV1** |
| 5 | | **2.2 Quản lý danh mục nhà cung cấp** | ✅ Đủ | `NhaCungCap`, `CatalogService`, `SqlNhaCungCapRepo`, `frm_dm_NhaCungCap` | Không | **TV1** |
| 6 | | **2.3 Quản lý danh mục khách hàng** | ✅ Đủ | `KhachHang`, `CustomerService`, `SqlKhachHangRepository`, `frm_dm_KhachHang` (dị ứng `BR07`, 4 hạng `BR10`) | Không | **TV2** |
| 7 | | **2.4 Quản lý danh mục khuyến mãi** | ❌ Chưa có | Mới có 4 lớp GoF `IDiscountStrategy` cố định trong code (`NoDiscount`, `MemberTier`, `BulkOrder`, `NearExpiryClearance`) | Chưa có bảng `dbo.KhuyenMai`, Entity `KhuyenMai`, `PromotionService`, `frm_dm_KhuyenMai` (CRUD, hiệu lực ngày, ngưỡng đơn, mức giảm) & cầu nối chọn CTKM trên POS | **TV2** |
| 8 | **3. Quản lý kho thuốc** | **3.1 Quản lý nhập kho** | ✅ Đủ | `PhieuNhap`, `ChiTietPhieuNhap`, `ProcurementService`, `SqlPhieuNhapRepo`, `frm_nv_PhieuNhapKho` (M-D #1, `BR01`/`BR02`) | Không | **TV1** |
| 9 | | **3.2 Quản lý lô thuốc** | ⚠️ Thiếu Form riêng | Đã có `LoThuoc`, `SqlLoThuocRepo`, `FefoAllocator`, `InventoryService`; hiện mới xem bị động ở Tab `BC01` | Thiếu màn hình tác nghiệp chuyên biệt `frm_nv_QuanLyLoThuoc` (lọc lô theo thuốc/HSD/trạng thái, quét đánh dấu lô `Expired`, xem nguồn phiếu nhập) | **TV1** |
| 10 | | **3.3 Kiểm kê và xuất hủy thuốc** | ✅ Đủ | `PhieuXuatHuy`, `ChiTietXuatHuy`, `StockDisposalService`, `SqlPhieuXuatHuyRepo`, `frm_nv_KiemKeXuatHuy` (M-D #2, `BR04`) | Không | **TV1** |
| 11 | | **3.4 Thanh toán công nợ** | ❌ Chưa có | `NhaCungCap` mới có `CongNoHienTai` & `DecreaseDebt()` (hiện chỉ gọi khi hủy phiếu nhập) | Chưa có bảng `dbo.PhieuThanhToanCongNo`, Entity `PhieuThanhToanCongNo : BaseDocument`, `SupplierDebtPaymentService` (ACID trừ công nợ NCC), `frm_nv_ThanhToanCongNo` | **TV1** |
| 12 | **4. Quản lý bán thuốc** | **4.1 Quản lý đơn thuốc** | ✅ Đủ | `DonThuoc`, `ChiTietDonThuoc`, `PrescriptionService`, `SqlDonThuocRepository`, `frm_nv_DonThuocRx` (M-D #3, `BR06`) | Không | **TV2** |
| 13 | | **4.2 Lập hóa đơn và thanh toán** | ✅ Đủ | `HoaDon`, `ChiTietHoaDon`, `PharmacyCheckoutFacade`, `SalesService`, `ClinicalSafetyAdvisor`, `frm_nv_BanThuocHoaDon` (M-D #4) | Tích hợp chọn thêm CTKM từ danh mục `KhuyenMai` (`2.4`) song song 4 Strategy OCP hiện có | **TV2** |
| 14 | | **4.3 Quản lý đổi trả** | ❌ Chưa có | Mới chỉ có `CancelInvoice` (Admin hủy toàn bộ hóa đơn trong 24h) | Chưa có luồng Đổi/Trả từng phần hoặc toàn phần: `dbo.PhieuDoiTra` + `dbo.ChiTietDoiTra`, `PhieuDoiTra : BaseDocument`, `ReturnExchangeService` (ACID hoàn kho TV1 qua `IInventoryService.RestoreBatchStock` + hoàn tiền + trừ điểm KH), `frm_nv_DoiTraThuoc` (M-D #5) | **TV2** |
| 15 | **5. Báo cáo thống kê** | **5.1 Báo cáo doanh thu và lợi nhuận** | ✅ Đủ | `ConsolidatedReportService` (`BC03`, `BC04`, `BC05`), `frm_bc_DoanhThuLoiNhuan`, xuất Excel/PDF | Đồng bộ trừ tiền hoàn đổi trả (`4.3`) vào doanh thu thuần & lợi nhuận gộp trong `BC03`/`BC05` | **TV2** |
| 16 | | **5.2 Báo cáo tồn kho và cận date** | ✅ Đủ | `InventoryReportService` (`BC01`), Tab 1 `frm_bc_TonKhoCanDate`, xuất Excel/PDF | Không | **TV1** |
| 17 | | **5.3 Báo cáo nhập hàng và công nợ** | ⚠️ Thiếu số chi nợ | `InventoryReportService` (`BC02`), Tab 2 `frm_bc_TonKhoCanDate` | Khi có `3.4`, bổ sung cột **Đã thanh toán trong kỳ** & đối chiếu công nợ; gắn nút mở nhanh từ Sidebar | **TV1** |
| 18 | | **5.4 Dự báo nhập hàng, xả kho** | ⚠️ Thiếu Export & menu | `SmartReorderForecastService`, `NearExpiryClearanceStrategy` (`BR12`), Tab 2–3 `frm_nv_TroLyLamSangVaDuBao` | Bổ sung xuất Excel/PDF qua `ReportExporterFactory`; tổ chức menu Sidebar vào nhóm Báo cáo thống kê khớp `BFD.pdf` | **TV2** |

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
| **Kiểm thử tự động** | `45` (`35` Unit + `10` Int) | **`57`** (`43` Unit + `14` Int) | ≥ 26 (`≥ 18` Unit + `≥ 8` Int) |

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

### 3.1. Nhiệm vụ Thành viên 1 (TV1 — Phân hệ Kho, Lô, Công nợ NCC & Báo cáo Kho)

| Gói việc | Mục BFD | Nhánh Git đề xuất | Hạng mục triển khai chi tiết | Sản phẩm bàn giao |
| :--- | :---: | :--- | :--- | :--- |
| **TV1-1: Thanh toán công nợ NCC** | `3.4` | `feat/tv1-debt-payment` | - Bổ sung `dbo.PhieuThanhToanCongNo` + Seed Data (`2–3` phiếu chi mẫu).<br>- Viết `PhieuThanhToanCongNo : BaseDocument` (`BR13`), `IPhieuThanhToanCongNoRepo`, `SqlPhieuThanhToanCongNoRepo`.<br>- Viết `SupplierDebtPaymentService` (ACID `IUnitOfWork` + `RoleGuard` Admin/WarehouseManager).<br>- Tạo Form `frm_nv_ThanhToanCongNo` chuẩn `UITheme` & Validation 2 lớp. | `01_CreateSchema_3NF.sql`, `02_SeedData_120Plus.sql`, `PhieuThanhToanCongNo.cs`, `SupplierDebtPaymentService.cs`, `SqlPhieuThanhToanCongNoRepo.cs`, `frm_nv_ThanhToanCongNo.cs` |
| **TV1-2: Quản lý lô thuốc chuyên biệt** | `3.2` | `feat/tv1-batch-management` | - Viết `InventoryBatchService`: lọc lô đa tiêu chí (thuốc, nhóm, trạng thái, sắp hết hạn, tồn > 0), xem nguồn phiếu nhập của lô, quét cập nhật tự động lô quá hạn `Active → Expired` theo ngày tham chiếu.<br>- Tạo Form `frm_nv_QuanLyLoThuoc` tô màu cảnh báo Đỏ hết hạn / Vàng cận date ≤ 30 ngày / Xanh an toàn. | `InventoryBatchService.cs`, `frm_nv_QuanLyLoThuoc.cs` |
| **TV1-3: Đồng bộ `BC02` & Sidebar Shell** | `5.3`, `1.3` | `feat/tv1-batch-management` | - Nâng cấp `InventoryReportService.GetProcurementAndDebtReport` (`BC02`) bổ sung cột `TongDaThanhToanTrongKy`.<br>- Sắp xếp lại nhóm menu Sidebar trong `frm000_MainShell` khớp 5 nhánh `BFD.pdf` + thêm nút **Đăng xuất** trên Header/Sidebar. | `InventoryReportService.cs`, `frm_bc_TonKhoCanDate.cs`, `frm000_MainShell.cs` |
| **TV1-4: Kiểm thử & Sơ đồ phần TV1** | `5.1–5.3` | `feat/tv1-tests` | - Viết **4 Unit Tests (`UT25–UT28`)**: `PhieuThanhToanCongNo` (`BR13` biên vượt công nợ / hủy trong 24h), `InventoryBatchService` (quét `Expired`), và Cross-Module LSP trên `DocumentAuditEngine`.<br>- Viết **2 Integration Tests (`IT11–IT12`)**: ACID thanh toán công nợ + Fault-Injection Rollback + đối chứng `BC02`.<br>- Cập nhật `SeedData_ExpectedReports.md` (`BC01`, `BC02`) & phần Kho trong `diagram.drawio`. | `tests/Pharmacy.UnitTests/Inventory/*`, `tests/Pharmacy.IntegrationTests/Inventory/*`, `SeedData_ExpectedReports.md`, `diagram.drawio` |

### 3.2. Nhiệm vụ Thành viên 2 (TV2 — Quản trị, Khuyến mãi, POS, Đổi trả & Báo cáo/Dự báo)

| Gói việc | Mục BFD | Nhánh Git đề xuất | Hạng mục triển khai chi tiết | Sản phẩm bàn giao |
| :--- | :---: | :--- | :--- | :--- |
| **TV2-1: Quản lý danh mục khuyến mãi** | `2.4`, `4.2` | `feat/tv2-promotions` | - Bổ sung `dbo.KhuyenMai` + Seed Data (`3–4` CTKM đang chạy/hết hạn).<br>- Viết `KhuyenMai : BaseEntity` (`BR14`), `IKhuyenMaiRepository`, `SqlKhuyenMaiRepository`, `PromotionService` (`Admin` CRUD, `Pharmacist` xem).<br>- Tạo `CatalogPromotionDiscountStrategy : IDiscountStrategy` tích hợp vào `frm_nv_BanThuocHoaDon` (song song 4 Strategy OCP).<br>- Tạo Form `frm_dm_KhuyenMai`. | `01_CreateSchema_3NF.sql`, `02_SeedData_120Plus.sql`, `KhuyenMai.cs`, `PromotionService.cs`, `SqlKhuyenMaiRepository.cs`, `CatalogPromotionDiscountStrategy.cs`, `frm_dm_KhuyenMai.cs`, `frm_nv_BanThuocHoaDon.cs` |
| **TV2-2: Quản lý đổi trả thuốc (Liên PH)** | `4.3` | `feat/tv2-returns` | - Bổ sung `dbo.PhieuDoiTra` & `dbo.ChiTietDoiTra` (bảng `n-n` #5, FK → `HoaDon`, `Thuoc`, `LoThuoc`) + Seed Data.<br>- Viết `PhieuDoiTra : BaseDocument`, `ChiTietDoiTra` (`BR15`), `IPhieuDoiTraRepository`, `SqlPhieuDoiTraRepository`.<br>- Viết `ReturnExchangeService` (ACID `IUnitOfWork`: gọi `IInventoryService.RestoreBatchStock` của TV1 nếu `CoHoanKho = true`, trừ điểm KH tương ứng).<br>- Tạo Form Master-Detail #5 `frm_nv_DoiTraThuoc`. | `01_CreateSchema_3NF.sql`, `02_SeedData_120Plus.sql`, `PhieuDoiTra.cs`, `ChiTietDoiTra.cs`, `ReturnExchangeService.cs`, `SqlPhieuDoiTraRepository.cs`, `frm_nv_DoiTraThuoc.cs` |
| **TV2-3: Vòng lặp Logout/Login & Báo cáo/Dự báo** | `1.3`, `5.1`, `5.4` | `feat/tv2-reports-logout` | - Cập nhật `Program.cs` & `CompositionRoot.cs` hỗ trợ vòng lặp `Login ↔ MainShell (Logout)` và đăng ký DI toàn bộ Service/Form mới.<br>- Đồng bộ `SqlConsolidatedReportRepository` & `ConsolidatedReportService` (`BC03`, `BC05`) trừ phần tiền hoàn đổi trả.<br>- Bổ sung nút xuất Excel/PDF (`ReportExporterFactory`) cho Tab Dự báo nhập & Tab Xả kho trên `frm_nv_TroLyLamSangVaDuBao`. | `Program.cs`, `CompositionRoot.cs`, `SqlConsolidatedReportRepository.cs`, `ConsolidatedReportService.cs`, `frm_nv_TroLyLamSangVaDuBao.cs` |
| **TV2-4: Kiểm thử & Sơ đồ phần TV2** | `5.1–5.3` | `feat/tv2-tests` | - Viết **4 Unit Tests (`UT29–UT32`)**: `KhuyenMai` (`BR14` biên ngày, trần giảm), `PhieuDoiTra` (`BR15` vượt SL mua / quá 7 ngày), và Mock `IInventoryService` cho `ReturnExchangeService`.<br>- Viết **2 Integration Tests (`IT13–IT14`)**: ACID đổi trả hoàn kho TV1 + Fault-Injection Rollback + đối chứng `BC05` có đổi trả.<br>- Cập nhật `SeedData_ExpectedReports.md` (`BC03–BC05`) & phần Sales trong `diagram.drawio`. | `tests/Pharmacy.UnitTests/Sales/*`, `tests/Pharmacy.IntegrationTests/Sales/*`, `SeedData_ExpectedReports.md`, `diagram.drawio` |

---

## 4. KIỂM SOÁT 5 KHÓA CHẶN & LỘ TRÌNH THỰC HIỆN

1. **Khóa 1 (Chống Anemic Model & Class Bloat)**: Mọi lớp mới (`PhieuThanhToanCongNo`, `KhuyenMai`, `PhieuDoiTra`, `ChiTietDoiTra`) bắt buộc dùng `private set`, `IReadOnlyList<T>`, validate ngay tại Constructor/Method và thực thi `BR13–BR15` trong Domain/Service.
2. **Khóa 2 (Chống Copy-paste CRUD đơn)**: Đưa tỷ lệ bảng danh mục đơn xuống **27.8%** (`5/18`) và Form danh mục đơn xuống **26.7%** (`4/15`), bổ sung Form Master-Detail #5 (`frm_nv_DoiTraThuoc`) và quy tắc liên phân hệ `BR15`.
3. **Khóa 3 (Chống Gánh team & Rửa commit)**: Hai thành viên tách PR theo bảng trên, giữ đóng góp logic trong khoảng **40%–60%** (`git shortlog -sn --no-merges HEAD`), không dồn commit 48h cuối, có review comment chéo trên từng PR.
4. **Khóa 4 (Chống Unit Test hình thức)**: `UT25–UT32` & `IT11–IT14` phải viết theo chuẩn AAA, dùng `decimal` cho tiền tệ, có giá trị đối chứng tính tay, phủ biên/ngoại lệ/Mock chéo và chạy lại Mutation Check.
5. **Khóa 5 (Chống Dead Code / Fake Pattern)**: Mọi Service, Form và Strategy mới đều lắp ráp tại `CompositionRoot.cs` và đi qua Call Stack thực tế của `frm000_MainShell`; cả hai thành viên vẫn giữ nguyên điểm diễn tập Live OCP tắt AI ≤ 3 phút (`CsvReportExporter` cho TV1, `HolidayDiscountStrategy` cho TV2).
