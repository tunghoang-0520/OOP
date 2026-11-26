# PHÂN TÍCH NGHIỆP VỤ PHÂN HỆ KHO THUỐC, LÔ FEFO, NHẬP HÀNG & XUẤT HỦY (TV1)
## Đề tài: Hệ thống Thông tin Quản lý Nhà thuốc (MI4090 — Nhóm 02 sinh viên)

> **Tài liệu liên kết**:
> - [PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md](PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md)
> - [NhiemVu_TV1_KhoThuoc_LoFEFO_NhapHang.md](NhiemVu_TV1_KhoThuoc_LoFEFO_NhapHang.md)
> - [BFD_TongHop.mmd](../Diagrams/BFD_TongHop.mmd)
> - **Mục tiêu kiểm định**: Đáp ứng toàn diện **Tiêu chí 3.1** (Khảo sát 4W+1H, Biểu mẫu gốc, BFD ≥ 6 nhánh, ≥ 8 UC ↔ Code) và hỗ trợ câu hỏi nhiễu loạn `Δ` cho **Tiêu chí 4.1** ở mức **A (0.50/0.50)**.

---

## 1. KHẢO SÁT NGHIỆP VỤ KHO NHÀ THUỐC GPP (4W + 1H)

| Trục khảo sát | Nội dung khảo sát thực tế tại Nhà thuốc đạt chuẩn GPP | Phản ánh vào Thiết kế Hệ thống |
| :--- | :--- | :--- |
| **Who (Ai tham gia?)** | 1. **Chủ nhà thuốc / Quản trị (`Admin`)**: phê duyệt cuối cùng các nghiệp vụ nhạy cảm về tài chính & tiêu hủy hàng hóa, cấu hình hệ thống, xem báo cáo tổng hợp.<br>2. **Dược sĩ Quản lý kho (`WarehouseManager`)**: quản lý danh mục thuốc/NCC, lập & duyệt phiếu nhập kho, theo dõi công nợ NCC, kiểm kê lô cận date, lập phiếu đề xuất xuất hủy.<br>3. **Dược sĩ Bán hàng (`Pharmacist`)**: tra cứu tồn kho khả dụng, hoạt chất, thuốc kê đơn (`IsPrescriptionOnly`) khi bán tại quầy (chỉ đọc kho, bị chặn mọi thao tác nhập/duyệt hủy).<br>4. **Nhà cung cấp (`NhaCungCap`)**: đối tác giao lô thuốc kèm hóa đơn/chứng từ và phát sinh công nợ. | Cài đặt 3 vai trò `UserRole` (`Admin`, `WarehouseManager`, `Pharmacist`) trong `Pharmacy.Shared.Domain.Enums`, chặn tại Service qua `RoleGuard.RequireRoles(...)`. |
| **What (Quản lý cái gì?)** | - **Thuốc & Nhóm thuốc**: mã thuốc, tên thương mại, hoạt chất (để kiểm tra dị ứng), đơn vị tính, giá bán niêm yết, định mức tồn tối thiểu, cờ phân loại OTC/Rx.<br>- **Lô thuốc (`LoThuoc`)**: số lô sản xuất, ngày sản xuất (NSX), hạn sử dụng (HSD), số lượng nhập ban đầu, số lượng tồn hiện tại, giá nhập lịch sử, trạng thái (`Active`, `Depleted`, `Expired`, `Disposed`).<br>- **Chứng từ Kho**: Phiếu nhập kho (`PhieuNhap`), Phiếu xuất hủy (`PhieuXuatHuy`), Công nợ NCC. | Tách rõ `Thuoc` (ở `Pharmacy.Shared`) với `LoThuoc`, `PhieuNhap`, `PhieuXuatHuy` (ở `Pharmacy.Inventory`); giữ nguyên `GiaNhapLichSu` trên từng lô để tính đúng giá vốn COGS & thiệt hại xuất hủy. |
| **When (Khi nào diễn ra?)** | - **Khi nhập hàng từ NCC**: kiểm tra `HSD > NSX` và `HSD > NgayNhap + 30 ngày`, ghi nhận lô mới & tăng công nợ NCC.<br>- **Tức thời khi quầy bán xuất hóa đơn / hủy hóa đơn**: tự động trừ tồn theo thứ tự **FEFO** (hạn dùng gần nhất xuất trước) hoặc hoàn tồn về đúng lô ban đầu trong cùng giao dịch ACID.<br>- **Định kỳ / Hằng ngày**: rà soát thuốc dưới định mức, lô cận date mốc 30/60/90 ngày, lô đã hết hạn để lập biên bản xuất hủy. | Áp dụng **FEFO** (`FefoAllocator`) ngay tại thời điểm bán (`saleDate`), phát `StockChangedEvent` qua `IPharmacyEventBus` để `LowStockAlertObserver` & `NearExpiryAlertObserver` cập nhật cảnh báo tức thì. |
| **Where (Ở đâu?)** | - **Kho bảo quản thuốc**: tiếp nhận hàng, phân lô theo kệ/HSD, kiểm kê định kỳ, cách ly hàng hết hạn chờ hủy.<br>- **Quầy bán lẻ (POS)**: gọi kiểm tra tồn khả dụng & trừ lô qua hợp đồng giao tiếp liên phân hệ. | Tách kiến trúc phân hệ `Pharmacy.Inventory` (TV1) và `Pharmacy.Sales` (TV2) giao tiếp 100% qua `IInventoryService`, `IInventoryQueryService`, `IUnitOfWork`, `IPharmacyEventBus`. |
| **Why (Tại sao phải số hóa?)** | Quản lý thủ công bằng sổ sách/Excel rời rạc dễ gây 4 rủi ro lớn: (1) xuất nhầm lô mới trước khiến lô cũ quá hạn phải bỏ; (2) bán nhầm thuốc đã hết hạn gây nguy hiểm sức khỏe & vi phạm GPP; (3) sai lệch công nợ NCC khi hủy/sửa phiếu nhập; (4) không tính được lợi nhuận gộp chính xác theo từng lô nhập giá khác nhau. | Cưỡng chế bất biến ngay trong Domain (`private set`, `IReadOnlyList<T>`, `BR01`–`BR05`), giao dịch nguyên tử `IUnitOfWork` (ACID Rollback), và lưu snapshot `GiaNhapLichSu` xuyên tới `ChiTietHoaDon`. |
| **How (Vận hành thế nào?)** | Vận hành theo mô hình **3 tầng + Hợp đồng Interface**: WinForms chỉ thu thập/hiển thị (Validation lớp 1 với `ErrorProvider`), Domain/Service kiểm tra quy tắc nghiệp vụ & phân quyền (Validation lớp 2 + `RoleGuard`), Repository thực thi ADO.NET 100% `SqlParameter` trong `SqlUnitOfWork`. | Chia 5 project nguồn không tham chiếu vòng (`Shared`, `Inventory`, `Sales`, `Infrastructure`, `WinForms`), chuẩn hóa định dạng tiền `#,##0` và ngày `dd/MM/yyyy`. |

---

## 2. MÔ PHỎNG CHI TIẾT 02 BIỂU MẪU GỐC GPP (PHẦN TV1)

### 2.1. Biểu mẫu `BM01` — Phiếu Nhập Kho Thuốc (Kiêm Biên bản Kiểm nhập GPP)

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                     Mẫu số: BM01-GPP
Địa chỉ: ..............................          Số phiếu: PN-202611-001
                                                 Ngày nhập: 22/11/2026
                     PHIẾU NHẬP KHO THUỐC

Nhà cung cấp : [NCC01] Công ty CP Dược phẩm TW1    SĐT: 024-3825-xxxx
Địa chỉ      : ................................... Công nợ hiện tại: 12,500,000 VNĐ
Người lập    : DS. Kho (kho01)                     Trạng thái: Draft / Completed / Cancelled
Ghi chú      : Nhập bổ sung nhóm kháng sinh & hạ sốt tháng 11/2026

+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
| STT | Mã thuốc | Tên thuốc         | Hoạt chất    | ĐVT | Số lô    | NSX        | HSD        | SL nhập  | Đơn giá nhập | Thành tiền    |
+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
|  1  | TH001    | Hapacol 500mg     | Paracetamol  | Hộp | LO2611A  | 15/08/2026 | 15/08/2028 |       50 |       18,000 |       900,000 |
|  2  | TH002    | Augmentin 1g      | Amoxicillin  | Hộp | LO2611B  | 01/09/2026 | 01/09/2028 |       30 |      185,000 |     5,550,000 |
+-----+----------+-------------------+--------------+-----+----------+------------+------------+----------+--------------+---------------+
                                                              TỔNG GIÁ TRỊ PHIẾU NHẬP:     6,450,000 VNĐ

   Người lập phiếu              Thủ kho kiểm nhập              Nhà cung cấp / Kế toán
   (Ký, ghi rõ họ tên)           (Ký, ghi rõ họ tên)               (Ký, ghi rõ họ tên)
```

| Vùng biểu mẫu | Trường trên `BM01` | Kiểu dữ liệu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số phiếu (`MaChungTu`) | `string` (`PN-YYYYMM-XXX`) | `PhieuNhap.MaPhieuNhap` | Không rỗng, duy nhất |
| Header | Ngày nhập (`NgayLap`) | `DateTime` (`dd/MM/yyyy`) | `PhieuNhap.NgayLap` | Hợp lệ (`!= default`) |
| Header | Nhà cung cấp | `int` + Hiển thị `Ma + Ten` | `PhieuNhap.NhaCungCapId` → `NhaCungCap` | Phải tồn tại & `IsActive = 1` |
| Header | Trạng thái | `DocumentStatus` | `PhieuNhap.TrangThai` | `Draft` → `Completed` / `Cancelled` (`BR02`) |
| Grid | Mã thuốc / Tên / Hoạt chất / ĐVT | `string` (chỉ đọc từ `Thuoc`) | `ChiTietPhieuNhap.ThuocId` → `Thuoc` | Thuốc đang `IsActive = 1` |
| Grid | Số lô (`SoLo`) | `string` | `ChiTietPhieuNhap.SoLo` & `LoThuoc.SoLo` | Không rỗng |
| Grid | NSX / HSD | `DateTime` (`dd/MM/yyyy`) | `ChiTietPhieuNhap.NgaySanXuat`, `HanSuDung` | `HSD > NSX` & `HSD > NgayNhap + 30 ngày` (`BR01`) |
| Grid | SL nhập / Đơn giá nhập | `int` / `decimal` (`#,##0`) | `ChiTietPhieuNhap.SoLuong`, `DonGiaNhap` | `SL > 0`, `DonGiaNhap > 0` (`BR01`) |
| Grid & Footer | Thành tiền / Tổng tiền | `decimal` (`#,##0` VNĐ) | Tính động = `Σ (SL * DonGiaNhap)` | Bất biến tổng hợp (`PhieuNhap.CalculateTotalAmount()`) |

---

### 2.2. Biểu mẫu `BM02` — Biên Bản Kiểm Kê & Xuất Hủy Thuốc Quá Hạn / Hỏng

```text
NHÀ THUỐC THỰC HÀNH TỐT GPP                     Mẫu số: BM02-GPP
                                                 Số biên bản: PXH-202611-001
                                                 Ngày lập: 22/11/2026
         BIÊN BẢN KIỂM KÊ & ĐỀ XUẤT XUẤT HỦY THUỐC HẾT HẠN / HỎNG

Người lập đề xuất : DS. Kho (kho01)               Người phê duyệt: Chủ nhà thuốc (Admin)
Lý do xuất hủy    : Thuốc hết hạn sử dụng theo kiểm kê định kỳ tháng 11/2026
Trạng thái        : Draft / Completed / Cancelled

+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
| STT | Mã thuốc | Tên thuốc        | Số lô    | HSD        | TT trước    | SL tồn | SL hủy  | Giá nhập lịch sử | Giá trị thiệt hại|
+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
|  1  | TH005    | Siro Ho Bảo Thanh| LO2410X  | 10/11/2026 | Expired     |     12 |      12 |           42,000 |          504,000 |
+-----+----------+------------------+----------+------------+-------------+--------+---------+------------------+------------------+
                                                              TỔNG GIÁ TRỊ THIỆT HẠI:       504,000 VNĐ

   Người lập biên bản                 Hội đồng kiểm kê                  Chủ nhà thuốc phê duyệt (Admin)
   (Ký, ghi rõ họ tên)                (Ký, ghi rõ họ tên)                   (Ký, đóng dấu, duyệt hệ thống)
```

| Vùng biểu mẫu | Trường trên `BM02` | Kiểu dữ liệu & Định dạng | Bảng / Cột CSDL ánh xạ | Quy tắc kiểm tra |
| :--- | :--- | :--- | :--- | :--- |
| Header | Số biên bản (`MaChungTu`) | `string` (`PXH-YYYYMM-XXX`) | `PhieuXuatHuy.MaPhieuXuatHuy` | Không rỗng, duy nhất |
| Header | Ngày lập (`NgayLap`) | `DateTime` (`dd/MM/yyyy`) | `PhieuXuatHuy.NgayLap` | Hợp lệ (`!= default`) |
| Header | Lý do xuất hủy | `string` | `PhieuXuatHuy.LyDoHuy` | Bắt buộc nhập trước khi duyệt |
| Header | Trạng thái | `DocumentStatus` | `PhieuXuatHuy.TrangThai` | Chỉ `Admin` được duyệt (`BR04`) |
| Grid | Mã lô / Số lô / Tên thuốc / HSD | `int` + Hiển thị | `ChiTietXuatHuy.LoThuocId` → `LoThuoc` | Lô chưa `Disposed` |
| Grid | SL tồn / SL xuất hủy | `int` (`#,##0`) | `LoThuoc.SoLuongTon`, `ChiTietXuatHuy.SoLuongHuy` | `0 < SL hủy ≤ SL tồn` |
| Grid | Giá nhập lịch sử (`GiaNhapLichSu`) | `decimal` (`#,##0` VNĐ) | `ChiTietXuatHuy.DonGiaVonLichSu` ← `LoThuoc.GiaNhapLichSu` | Chỉ đọc từ lô gốc, chống sửa tay |
| Grid & Footer | Thiệt hại / Tổng thiệt hại | `decimal` (`#,##0` VNĐ) | Tính động = `Σ (SL hủy * GiaNhapLichSu)` | Tự cộng vào chi phí thiệt hại trên `BC05` |

---

## 3. SƠ ĐỒ PHÂN RÃ CHỨC NĂNG BFD (`F1.1–F1.3` & HỢP NHẤT 6 NHÁNH)

Chi tiết sơ đồ Mermaid nằm tại [BFD_TongHop.mmd](../Diagrams/BFD_TongHop.mmd):

```mermaid
flowchart TD
    F0["F0: Hệ thống Quản lý Nhà thuốc (GPP)"]
    F1["F1: Phân hệ Kho thuốc, Lô FEFO & Nhập/Hủy [TV1]"]
    F2["F2: Phân hệ Bán thuốc POS, Đơn Rx & Tổng hợp [TV2]"]
    F0 --> F1
    F0 --> F2

    F1_1["F1.1: Danh mục Thuốc, Nhóm thuốc & NCC"]
    F1_2["F1.2: Nhập kho & Quản lý Lô - HSD (FEFO)"]
    F1_3["F1.3: Kiểm kê, Xuất hủy & Báo cáo Kho"]
    F1 --> F1_1
    F1 --> F1_2
    F1 --> F1_3

    F2_1["F2.1: Khách hàng & Tiếp nhận Đơn Rx"]
    F2_2["F2.2: Bán thuốc POS & Hủy Hóa đơn"]
    F2_3["F2.3: Quản trị RBAC & Báo cáo Tổng hợp"]
    F2 --> F2_1
    F2 --> F2_2
    F2 --> F2_3
```

| Mã nút BFD | Tên chức năng cấp 2 / cấp 3 | Form WinForms tương ứng | Service / Lớp lõi xử lý |
| :---: | :--- | :--- | :--- |
| **F1.1.1** | Quản lý Nhóm thuốc & Danh mục Thuốc | `frm_dm_Thuoc` | `Thuoc` (`Pharmacy.Shared`), `IThuocRepo` |
| **F1.1.2** | Lọc đa tiêu chí Thuốc & Cảnh báo dưới định mức | `frm_dm_Thuoc` | `InventoryService` (`IInventoryQueryService`) |
| **F1.1.3** | Quản lý Nhà cung cấp & Công nợ NCC | `frm_dm_NhaCungCap` | `NhaCungCap`, `INhaCungCapRepo` |
| **F1.2.1** | Lập Phiếu nhập kho (Master-Detail) | `frm_nv_PhieuNhapKho` | `PhieuNhap`, `ChiTietPhieuNhap`, `ProcurementService` |
| **F1.2.2** | Duyệt nhập kho, Sinh Lô FEFO & Tăng công nợ NCC | `frm_nv_PhieuNhapKho` | `ProcurementService.Approve`, `LoThuoc`, `SqlUnitOfWork` |
| **F1.2.3** | Hủy Phiếu nhập hợp lệ & Giảm công nợ NCC | `frm_nv_PhieuNhapKho` | `ProcurementService.Cancel`, `NhaCungCap.DecreaseDebt` |
| **F1.2.4** | Phân bổ & Hoàn tồn kho Lô FEFO liên phân hệ | Gọi gián tiếp từ `frm_nv_BanThuocHoaDon` (TV2) | `FefoAllocator`, `InventoryService` (`IInventoryService`) |
| **F1.3.1** | Kiểm kê Lô cận date (30/60/90 ngày) & Lô hết hạn | `frm_bc_TonKhoCanDate` | `InventoryReportService`, `ILoThuocRepo` |
| **F1.3.2** | Lập & Duyệt Phiếu Xuất hủy lô hết hạn/hỏng | `frm_nv_KiemKeXuatHuy` | `PhieuXuatHuy`, `StockDisposalService` (`Admin` RBAC) |
| **F1.3.3** | Cảnh báo Tồn tối thiểu & Cận date thời gian thực | `frm000_MainShell` | `LowStockAlertObserver`, `NearExpiryAlertObserver`, `IPharmacyEventBus` |
| **F1.3.4** | Xem & Xuất `BC01`, `BC02` ra Excel / PDF | `frm_bc_TonKhoCanDate` | `InventoryReportService`, `ReportExporterFactory`, `Excel/PdfReportExporter` |

---

## 4. ĐẶC TẢ CHI TIẾT 05 USE CASES CỦA TV1 (`UC01–UC05`) & LUỒNG LIÊN PHÂN HỆ (`UC07–UC08`)

### 4.1. `UC01` — Quản lý Danh mục Thuốc, Nhóm thuốc & Nhà cung cấp
* **Mã BFD**: `F1.1.1`, `F1.1.2`, `F1.1.3` | **Form**: `frm_dm_Thuoc`, `frm_dm_NhaCungCap`.
* **Actor hợp lệ**: `Admin`, `WarehouseManager` (Thêm/Sửa/Khóa mềm); `Pharmacist` (Chỉ xem/lọc tra cứu).
* **Tiền điều kiện**: Người dùng đã đăng nhập (`ICurrentUserContext.IsAuthenticated == true`).
* **Hậu điều kiện**: Bản ghi `Thuoc` / `NhomThuoc` / `NhaCungCap` hợp lệ được lưu hoặc cập nhật trạng thái `IsActive`; các dữ liệu hóa đơn/lô lịch sử giữ nguyên vẹn.
* **Luồng sự kiện chính**:
  1. Người dùng mở `frm_dm_Thuoc` hoặc `frm_dm_NhaCungCap` từ `frm000_MainShell`.
  2. Nhập từ khóa/tiêu chí lọc đa điều kiện (tên thuốc, hoạt chất, nhóm thuốc, Rx/OTC, tồn ≤ định mức) để nạp danh sách qua `IInventoryQueryService` / Repo.
  3. Nhập hoặc sửa thông tin, UI kiểm tra lớp 1 qua `FormValidationHelper` (`ErrorProvider`), gọi tầng Service kiểm `RoleGuard.RequireRoles(Admin, WarehouseManager)` và khởi tạo/cập nhật Rich Entity (`Thuoc`, `NhaCungCap`) trước khi lưu qua Repository.
  4. Khi bấm "Ngừng kinh doanh / Khóa", hệ thống gọi `Thuoc.Deactivate()` / `NhaCungCap.Deactivate()` (`IsActive = 0`), tuyệt đối không `DELETE` vật lý nếu đã phát sinh lô/hóa đơn.
* **Luồng ngoại lệ**:
  * `Pharmacist` gọi thẳng hàm tạo/sửa/khóa ở Service → ném `UnauthorizedAccessDomainException`.
  * Dữ liệu sai biên (`GiaBanNiemYet <= 0`, `DinhMucTonToiThieu < 0`, email/SĐT sai định dạng, thiếu tên) → ném `ValidationDomainException`.

### 4.2. `UC02` — Lập, Duyệt & Hủy Phiếu Nhập Kho (`PhieuNhap`) *(Giao dịch phức hợp)*
* **Mã BFD**: `F1.2.1`, `F1.2.2`, `F1.2.3` | **Form**: `frm_nv_PhieuNhapKho` **[Master-Detail #1]**.
* **Actor hợp lệ**: `Admin`, `WarehouseManager` (`Pharmacist` bị chặn tại Service).
* **Tiền điều kiện**: `NhaCungCap` và các `Thuoc` được chọn đang ở trạng thái `IsActive == true`.
* **Hậu điều kiện**:
  * Khi **Lưu nháp**: tạo `PhieuNhap` (`Draft`) và các `ChiTietPhieuNhap`; chưa sinh `LoThuoc`, chưa cộng công nợ NCC.
  * Khi **Duyệt (`Approve`)**: trong **1 `IUnitOfWork` Transaction**, chuyển `PhieuNhap` → `Completed`, sinh tương ứng các bản ghi `LoThuoc` (`SoLuongTon = SoLuongNhapBanDau = SL`, `GiaNhapLichSu = DonGiaNhap`, `TrangThai = Active`), cộng `NhaCungCap.CongNoHienTai += TongTien`, phát `StockChangedEvent`.
  * Khi **Hủy (`Cancel`)**: nếu phiếu đang `Completed` mà toàn bộ lô thuộc phiếu chưa từng xuất bán (`SoLuongTon == SoLuongNhapBanDau` và chưa có dòng bán/hủy), chuyển phiếu → `Cancelled`, hủy lô & giảm công nợ NCC tương ứng.
* **Luồng ngoại lệ**:
  * Vi phạm **`BR01`** (`HanSuDung <= NgaySanXuat`, `HanSuDung <= NgayNhap.AddDays(30)`, `SL <= 0`, `DonGiaNhap <= 0`) → ném `ValidationDomainException` / `BusinessRuleException`.
  * Vi phạm **`BR02`** (duyệt phiếu đã `Completed`/`Cancelled`, hoặc hủy phiếu đã có lô xuất bán) → ném `InvalidStateTransitionException` / `BusinessRuleException`.
  * Lỗi SQL ở bước cập nhật công nợ sau khi đã insert `LoThuoc` → `SqlUnitOfWork.Rollback()` hoàn nguyên 100%, ném `DataAccessException`.

### 4.3. `UC03` — Kiểm kê & Lập/Duyệt Phiếu Xuất Hủy Lô Hết Hạn/Hỏng *(Giao dịch phức hợp)*
* **Mã BFD**: `F1.3.1`, `F1.3.2` | **Form**: `frm_nv_KiemKeXuatHuy` **[Master-Detail #2]**.
* **Actor hợp lệ**: `Admin`, `WarehouseManager` được phép **Lập phiếu (`Create`)**; **chỉ `Admin`** được phép **Duyệt xuất hủy (`Approve`)** (`BR04`).
* **Tiền điều kiện**: Có ít nhất 1 `LoThuoc` chưa ở trạng thái `Disposed` và còn `SoLuongTon > 0`.
* **Hậu điều kiện**: Trong cùng `IUnitOfWork` Transaction, `PhieuXuatHuy` chuyển `Completed`; mỗi `LoThuoc` được trừ `SoLuongTon`, chuyển sang `BatchStatus.Disposed` nếu tồn về `0` (hoặc khi hủy toàn bộ lô hết hạn), ghi nhận `DonGiaVonLichSu = LoThuoc.GiaNhapLichSu`, phát `StockChangedEvent`.
* **Luồng ngoại lệ**:
  * `WarehouseManager` hoặc `Pharmacist` gọi thẳng `StockDisposalService.Approve(...)` → dòng đầu tiên `RoleGuard.RequireRoles(UserRole.Admin)` chặn đứng bằng `UnauthorizedAccessDomainException`.
  * Nhập `SoLuongHuy <= 0` hoặc `SoLuongHuy > LoThuoc.SoLuongTon` → ném `ValidationDomainException` / `InsufficientStockException`.
  * Duyệt lại phiếu đã `Completed` hoặc hủy lô đã `Disposed` → ném `InvalidStateTransitionException`.

### 4.4. `UC04` — Phân bổ Xuất Kho & Hoàn Tồn Theo Lô FEFO *(Luồng liên phân hệ TV1 ↔ TV2)*
* **Mã BFD**: `F1.2.4` | **Giao diện gọi**: `IInventoryService` (từ `PharmacyCheckoutFacade` / `SalesService` bên TV2).
* **Actor hợp lệ**: Hệ thống TV2 thay mặt `Admin` / `Pharmacist` trong giao dịch bán hoặc hủy hóa đơn.
* **Tiền điều kiện**: Đã mở sẵn `IUnitOfWork` Transaction từ phía TV2 (`uow.HasActiveTransaction == true`).
* **Hậu điều kiện**:
  * `AllocateAndDeductFefo`: trả danh sách `BatchAllocationResult` (gồm `LoThuocId`, `SoLo`, `HanSuDung`, `SoLuongXuat`, `GiaNhapLichSu`) theo thứ tự `HanSuDung ASC`, trừ tồn từng `LoThuoc` trong `uow`, phát `StockChangedEvent`.
  * `RestoreBatchStock`: cộng trả `SoLuongHoan` về đúng từng `LoThuocId`, chuyển lại `Active` nếu trước đó là `Depleted`.
* **Luồng ngoại lệ**:
  * Vi phạm **`BR03`**: tổng tồn các lô `Active` và `HanSuDung > saleDate` nhỏ hơn `quantity` → ném `InsufficientStockException` (TV2 nhận lỗi và `Rollback()` toàn bộ giao dịch).
  * Vi phạm **`BR05`**: `SoLuongTon + SoLuongHoan > SoLuongNhapBanDau` hoặc lô đang `Disposed` → ném `BusinessRuleException` / `InvalidStateTransitionException`.

### 4.5. `UC05` — Cảnh Báo Kho Thời Gian Thực & Báo Cáo `BC01`, `BC02`
* **Mã BFD**: `F1.3.3`, `F1.3.4` | **Form**: `frm000_MainShell`, `frm_bc_TonKhoCanDate`.
* **Actor hợp lệ**: `Admin`, `WarehouseManager` (`Pharmacist` chỉ được tra cứu tồn cơ bản, không xem `BC02` Công nợ NCC).
* **Luồng sự kiện chính**:
  1. `LowStockAlertObserver` và `NearExpiryAlertObserver` lắng nghe `StockChangedEvent` & `InvoiceCompletedEvent` từ `IPharmacyEventBus` để cập nhật danh sách cảnh báo trên `frm000_MainShell` (gỡ đăng ký qua `Unsubscribe` tại `FormClosing`).
  2. Trên `frm_bc_TonKhoCanDate`, người dùng lọc `BC01` (Tồn kho theo lô & Cận date 30/60/90 ngày) hoặc `BC02` (Nhập hàng theo khoảng ngày & Công nợ NCC).
  3. Chọn định dạng từ `ReportExporterFactory` (`EXCEL` / `PDF`), hệ thống gọi `ExcelReportExporter` (`ClosedXML`) hoặc `PdfReportExporter` (`QuestPDF` nhúng font Unicode trong `Resource/Fonts/`).
* **Luồng ngoại lệ**: Mã định dạng không được hỗ trợ → `ReportExporterFactory` ném `BusinessRuleException` / `ValidationDomainException`; lỗi ghi file → ném `DataAccessException`.

### 4.6. Tóm tắt Luồng Đầu–Cuối 02 Use Cases Liên Phân Hệ Trọng Tâm (`UC07` & `UC08` — TV1 nắm chắc)
* **`UC07` — Bán thuốc OTC/Rx FEFO (TV2 ↔ TV1)**:
  `frm_nv_BanThuocHoaDon` (TV2) → `PharmacyCheckoutFacade.CompleteSale` (TV2) mở `IUnitOfWork.BeginTransaction()` → gọi `IInventoryQueryService.GetDrugInfo` kiểm `IsPrescriptionOnly` (`BR06`) & `HoatChat` dị ứng (`BR07`) → gọi **`IInventoryService.AllocateAndDeductFefo(..., uow)`** (TV1 trừ `LoThuoc` theo FEFO, trả `LoThuocId` + `GiaNhapLichSu`) → TV2 tính giảm giá `IDiscountStrategy`, lưu `HoaDon` + `ChiTietHoaDon` (snapshot `DonGiaBanLichSu` & `DonGiaVonLichSu`), cộng điểm `KhachHang` → `uow.Commit()` → `IPharmacyEventBus.Publish(StockChangedEvent, InvoiceCompletedEvent)` cập nhật cảnh báo kho bên TV1. Nếu bước lưu TV2 lỗi → `uow.Rollback()` khôi phục sạch `LoThuoc` TV1.
* **`UC08` — Hủy Hóa đơn & Hoàn tồn kho (TV2 ↔ TV1)**:
  `SalesService.CancelInvoice` (TV2) kiểm `RoleGuard(Admin)` (`BR09`) + kiểm hạn 24h & State Guard `HoaDon` → mở `IUnitOfWork.BeginTransaction()` → gọi **`IInventoryService.RestoreBatchStock(items, uow)`** (TV1 kiểm `BR05` và cộng lại đúng từng `LoThuocId`) → TV2 trừ điểm `KhachHang` (`BR10`) & đổi `HoaDon` → `Cancelled` → `uow.Commit()` → phát `InvoiceCancelledEvent`.

---

## 5. MA TRẬN TRUY VẾT HAI CHIỀU `A ↔ B` (BIỂU MẪU ↔ BFD ↔ FORM/CỘT GRID ↔ CSDL ↔ CODE)

| Biểu mẫu gốc | Nút BFD | UC | Form WinForms | Cột hiển thị / Control trên UI | Bảng & Cột CSDL 3NF | Lớp Domain / Service / DTO ánh xạ |
| :--- | :---: | :---: | :--- | :--- | :--- | :--- |
| Danh mục GPP | `F1.1.1` | `UC01` | `frm_dm_Thuoc` | `colMaThuoc`, `colTenThuoc`, `colHoatChat`, `colDVT`, `colGiaBan`, `colDinhMuc`, `colKeDon` | `Thuoc(MaThuoc, TenThuoc, HoatChat, DonViTinh, GiaBanNiemYet, DinhMucTonToiThieu, IsPrescriptionOnly, IsActive)` | `Thuoc` (`Pharmacy.Shared.Domain`), `ThuocSummaryDto`, `IThuocRepo` |
| Danh mục GPP | `F1.1.3` | `UC01` | `frm_dm_NhaCungCap` | `colMaNCC`, `colTenNCC`, `colSDT`, `colEmail`, `colDiaChi`, `colCongNo` | `NhaCungCap(MaDoiTuong, HoTen, SoDienThoai, Email, DiaChi, CongNoHienTai, IsActive)` | `NhaCungCap : PersonBase`, `INhaCungCapRepo` |
| `BM01` Header | `F1.2.1` | `UC02` | `frm_nv_PhieuNhapKho` | `txtMaPhieu`, `dtpNgayNhap`, `cboNhaCungCap`, `lblTrangThai`, `lblTongTien` | `PhieuNhap(MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId, TrangThai, GhiChu)` | `PhieuNhap : BaseDocument`, `ProcurementService` |
| `BM01` Chi tiết | `F1.2.2` | `UC02` | `frm_nv_PhieuNhapKho` | `colThuoc`, `colSoLo`, `colNSX`, `colHSD`, `colSoLuong`, `colDonGiaNhap`, `colThanhTien` | `ChiTietPhieuNhap(PhieuNhapId, ThuocId, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap)` → sinh `LoThuoc` | `ChiTietPhieuNhap`, `LoThuoc` (`BR01`, `BR02`) |
| `BM02` Header | `F1.3.2` | `UC03` | `frm_nv_KiemKeXuatHuy` | `txtMaPhieuHuy`, `dtpNgayHuy`, `txtLyDoHuy`, `lblTrangThai`, `lblTongThietHai` | `PhieuXuatHuy(MaPhieuXuatHuy, NgayLap, NguoiLapId, LyDoHuy, TrangThai)` | `PhieuXuatHuy : BaseDocument`, `StockDisposalService` |
| `BM02` Chi tiết | `F1.3.2` | `UC03` | `frm_nv_KiemKeXuatHuy` | `colSoLo`, `colTenThuoc`, `colHSD`, `colTonHienTai`, `colSLHuy`, `colGiaVonLichSu`, `colThietHai` | `ChiTietXuatHuy(PhieuXuatHuyId, LoThuocId, SoLuongHuy, DonGiaVonLichSu)` | `ChiTietXuatHuy`, `LoThuoc.DisposeStock()` (`BR04`) |
| Sổ theo dõi HSD | `F1.3.1`, `F1.3.4` | `UC05` | `frm_bc_TonKhoCanDate` | Tab `BC01`: `colThuoc`, `colSoLo`, `colHSD`, `colSoNgayConLai`, `colSLTon`, `colGiaTriTon` | JOIN `Thuoc` + `LoThuoc(HanSuDung, SoLuongTon, GiaNhapLichSu, TrangThai)` | `InventoryReportService`, `ReportExporterFactory`, `IReportExporter` |
| Sổ công nợ NCC | `F1.3.4` | `UC05` | `frm_bc_TonKhoCanDate` | Tab `BC02`: `colMaNCC`, `colTenNCC`, `colSoPhieuNhap`, `colTongNhapKy`, `colCongNo` | JOIN `NhaCungCap` + `PhieuNhap` + `ChiTietPhieuNhap` | `InventoryReportService`, `ExcelReportExporter`, `PdfReportExporter` |

---

## 6. CHUẨN BỊ PHẢN BIỆN CÂU HỎI NHIỄU LOẠN (`Δ`) & ĐÁNH ĐỔI (`W`) CHO TV1

1. **`Δ1` — Thêm bước Duyệt 2 cấp cho Phiếu nhập giá trị > 50.000.000đ (`Draft → PendingApproval → Completed`)**:
   * **Sửa Enum (`Pharmacy.Shared/Domain/Enums.cs`)**: thêm `PendingApproval` vào `DocumentStatus`.
   * **Sửa CSDL (`01_CreateSchema_3NF.sql`)**: cập nhật `CHECK` của `PhieuNhap.TrangThai`, bổ sung cột `NguoiDuyetId INT NULL` FK → `NguoiDung`.
   * **Sửa Domain (`PhieuNhap.cs`)**: tách hàm `SubmitForApproval()` (`Draft → PendingApproval`) và `Approve(...)` kiểm điều kiện chuyển trạng thái (`TongTien > 50_000_000m` bắt buộc qua `PendingApproval`).
   * **Sửa Service (`ProcurementService.cs`)**: `Submit` cho `WarehouseManager`/`Admin`; `Approve` nếu vượt ngưỡng `50_000_000m` thì gọi `RoleGuard.RequireRoles(UserRole.Admin)`.
   * **Sửa DAL & UI**: cập nhật `SqlPhieuNhapRepo` và thêm nút "Trình duyệt" trên `frm_nv_PhieuNhapKho`.
2. **`Δ2` — Đổi thanh toán công nợ NCC từ 1 cục sang nhiều đợt (`1–n → n–n`)**:
   * Tạo bảng `PhieuChiTraNoNCC(PhieuChiId, NhaCungCapId, NgayChi, SoTienTra, PhuongThucTT, NguoiLapId)` (hoặc thêm bảng nối `PhanBoTraNo(PhieuChiId, PhieuNhapId, SoTienPhanBo)` nếu chi tiết từng phiếu), thêm Entity `PhieuChiTraNoNCC`, Repo `IPhieuChiTraNoRepo`, Service trừ `NhaCungCap.DecreaseDebt(soTien)` trong `IUnitOfWork` và cập nhật Tab `BC02` trên `frm_bc_TonKhoCanDate`.
3. **`Δ3` — Xóa cha xuyên phân hệ (`4.1`): Xóa `Thuoc` hoặc `LoThuoc` bên TV1 khi TV2 đã có `ChiTietDonThuoc` / `ChiTietHoaDon` thì xử lý thế nào?**
   * **CSDL**: Các khóa ngoại `ChiTietDonThuoc.ThuocId → Thuoc`, `ChiTietHoaDon.ThuocId → Thuoc`, `ChiTietHoaDon.LoThuocId → LoThuoc` bắt buộc đặt `ON DELETE NO ACTION` (cấm `CASCADE` vì sẽ xóa mất lịch sử hóa đơn và làm sai lệch báo cáo doanh thu/lợi nhuận `BC05` các tháng trước).
   * **Nghiệp vụ & Code**: Thực hiện **khóa mềm (`Soft Delete`)** qua `Thuoc.Deactivate()` (`IsActive = 0`), vẫn hiển thị được tên/hoạt chất trên hóa đơn cũ và báo cáo lịch sử nhưng ẩn khỏi danh sách chọn bán/nhập mới.
4. **`Δ4` — Vì sao giữ nguyên dòng chảy giá lịch sử `ChiTietPhieuNhap.DonGiaNhap` → `LoThuoc.GiaNhapLichSu` → `ChiTietHoaDon.DonGiaVonLichSu`?**
   * Giá nhập thay đổi theo từng đợt nhập. Nếu `ChiTietHoaDon` hoặc `ChiTietXuatHuy` không snapshot `GiaNhapLichSu` từ đúng `LoThuoc` mà lấy giá nhập mới nhất của `Thuoc`, toàn bộ giá vốn COGS, thiệt hại xuất hủy và lợi nhuận gộp (`BC05`) của các hóa đơn đã xuất sẽ bị biến dạng mỗi lần có phiếu nhập mới.
