# HỒ SƠ BÁO CÁO, ĐỀ CƯƠNG SLIDE & KỊCH BẢN DEMO — THÀNH VIÊN 1 (TV1)

> Tài liệu này tổng hợp đầy đủ nội dung phần **TV1 (Phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy — `Pharmacy.Inventory`)** để ghép vào Báo cáo Word cuối kỳ, Slide thuyết trình và Video Demo 4 phút của nhóm.

---

## 1. PHẦN ĐÓNG GÓP VÀO BÁO CÁO CHÍNH (ÁNH XẠ TIÊU CHÍ `1.1–5.3`)

### Chương 1 — Khảo sát & Phân tích nghiệp vụ Kho GPP (`1.1`, `3.1`)
- **4W+1H quy trình kho nhà thuốc**: xem chi tiết tại [PhanTich_TV1_KhoNhapHuy.md](../01_PhanTich_Va_PhanCong/PhanTich_TV1_KhoNhapHuy.md).
- **2 Biểu mẫu gốc & ánh xạ ngược**: *Phiếu nhập kho thuốc* và *Biên bản kiểm kê xuất hủy thuốc hết hạn*.
- **3 Nhánh BFD (`F1.1–F1.3`) & 5 Use Cases (`UC01–UC05`)**: Danh mục Thuốc/NCC (`frm_dm_Thuoc`, `frm_dm_NhaCungCap`), Nhập kho (`frm_nv_PhieuNhapKho`), Xuất hủy (`frm_nv_KiemKeXuatHuy`), Trừ/Hoàn tồn FEFO (`InventoryService`/`FefoAllocator`), Báo cáo `BC01–BC02` (`frm_bc_TonKhoCanDate`).

### Chương 2 — Thiết kế CSDL 3NF & Kiến trúc Modular (`2.3`, `3.2`, `4.1`, `4.3`)
- **8 bảng TV1 + 1 bảng dùng chung (`dbo.NguoiDung`)** trong [01_CreateSchema_3NF.sql](../../Database/01_CreateSchema_3NF.sql): bảo toàn lịch sử xuyên phân hệ bằng `ON DELETE NO ACTION` + khóa mềm `IsActive = 0` và bảng trung gian `n-n` (`ChiTietPhieuNhap`, `ChiTietXuatHuy`) lưu cứng giá nhập/vốn lịch sử.
- **Kiến trúc 3 tầng tách `Shared` / `Inventory` / `Sales`**: [PackageDiagram_3Layer.mmd](../Diagrams/PackageDiagram_3Layer.mmd) — `Pharmacy.Inventory` chỉ tham chiếu `Pharmacy.Shared`, `0` phụ thuộc `SqlClient`/`WinForms`/`Pharmacy.Sales`.

### Chương 3 — Thiết kế OOP, SOLID & GoF Patterns (`3.3`, `4.4`, `4.5`, `4.6`)
- **7 Rich Domain Entities** (`NhomThuoc`, `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietXuatHuy`): `0` `public set`, đóng gói bộ sưu tập bằng `IReadOnlyList<T>`, cài `BR01–BR05` & State Guard ngay trong Domain.
- **2 Cây kế thừa LSP + Cross-Module LSP**: `PhieuNhap` & `PhieuXuatHuy` kế thừa `BaseDocument`, chạy đa hình chung với `HoaDon`/`DonThuoc` (TV2) qua [DocumentAuditEngine.cs](../../src/Pharmacy.Inventory/Services/DocumentAuditEngine.cs) với **0 cast**; `NhaCungCap` kế thừa `PersonBase` (cùng cây với `KhachHang`, `NguoiDung`).
- **ISP & DIP**: Tách giao tiếp kho thành [IInventoryService.cs](../../src/Pharmacy.Shared/Contracts/IInventoryService.cs) (ghi FEFO trong `IUnitOfWork`) và [IInventoryQueryService.cs](../../src/Pharmacy.Shared/Contracts/IInventoryQueryService.cs) (đọc danh mục).
- **2 GoF Patterns phía TV1**:
  1. `Factory Method`: [ReportExporterFactory.cs](../../src/Pharmacy.Inventory/Patterns/ReportExporterFactory.cs) → [ExcelReportExporter.cs](../../src/Pharmacy.Infrastructure/Exporters/ExcelReportExporter.cs) (`ClosedXML`) & [PdfReportExporter.cs](../../src/Pharmacy.Infrastructure/Exporters/PdfReportExporter.cs) (`QuestPDF` nhúng `arial.ttf`/`arialbd.ttf`).
  2. `Observer`: [LowStockAlertObserver.cs](../../src/Pharmacy.Inventory/Patterns/LowStockAlertObserver.cs) & [NearExpiryAlertObserver.cs](../../src/Pharmacy.Inventory/Patterns/NearExpiryAlertObserver.cs) lắng nghe `StockChangedEvent`/`InvoiceCompletedEvent` qua `IPharmacyEventBus` và gỡ trong `frm000_MainShell.OnFormClosing`.

### Chương 4 — Kiểm thử tự động & Đảm bảo chất lượng (`5.1`, `5.2`, `5.3`)
- **10 ca Unit Test (`UT01–UT10`, 21 test methods PASS Headless)**: gồm [Mock `IPharmacyEventBus` (`UT09`)](../../tests/Pharmacy.UnitTests/Inventory/PhieuNhapAndPatternsTests.cs#L152) và [Stub `BaseDocument` (`UT10`)](../../tests/Pharmacy.UnitTests/Inventory/PhieuNhapAndPatternsTests.cs#L196).
- **5 ca Integration Test (`IT01`, `IT03`, `IT05`, `IT08`, `IT09` PASS trên `.\SQLEXPRESS`)**: luồng liên PH Nhập → FEFO, Xuất hủy chặn bán, ACID Rollback khi tiêm lỗi công nợ NCC, đối chứng `BC01/BC02` khớp 100% bảng tính tay & xuất Excel/PDF, RBAC Service vượt UI.
- **Mutation Check**: Đã tiêm & diệt `3/3` đột biến thật trong [MutationCheck_Log.md](../02_DuLieu_Va_KiemThu/MutationCheck_Log.md).

---

## 2. ĐỀ CƯƠNG SLIDE THUYẾT TRÌNH (PHẦN TV1 — 6 SLIDE)

1. **Slide 1 — Bài toán & Phân rã Kho GPP (TV1)**: 4W+1H, 3 nhánh BFD `F1.1–F1.3`, 5 quy tắc `BR01–BR05` & hợp đồng FEFO với TV2.
2. **Slide 2 — Thiết kế CSDL 3NF & Bảo toàn lịch sử**: 8 bảng TV1 + 3 FK từ TV2, lý do `ON DELETE NO ACTION` + `IsActive = 0`.
3. **Slide 3 — Kiến trúc Modular Monolith & ISP/DIP**: Hình chụp `PackageDiagram_3Layer`, `IInventoryService` vs `IInventoryQueryService`, `SqlUnitOfWork` ACID dùng chung.
4. **Slide 4 — Rich Domain Model, LSP & GoF TV1**: `LoThuoc`, `PhieuNhap`, `DocumentAuditEngine` (`0` cast), `ReportExporterFactory` (`Open/Closed`), `LowStock/NearExpiryAlertObserver`.
5. **Slide 5 — Demo giao diện WinForms đồng bộ TV1**: `frm000_MainShell` + 2 Master-Detail (`frm_nv_PhieuNhapKho`, `frm_nv_KiemKeXuatHuy`) + `frm_bc_TonKhoCanDate` xuất Excel/PDF sạch font.
6. **Slide 6 — Kiểm thử 5 Gates & Mutation Check**: 21 Unit Tests Headless PASS + 5 Integration Tests SQL PASS + bảng kết quả diệt `3/3` đột biến.

---

## 3. KỊCH BẢN DEMO PHẦN TV1 (~2 PHÚT CHO VIDEO NHÓM 4 PHÚT)

| Thời lượng | Thao tác trực tiếp trên app / IDE | Lời thuyết minh trọng tâm |
| :---: | :--- | :--- |
| `0:00 – 0:25` | Mở `frm000_MainShell` bằng `kho01`, chỉ thanh menu ẩn/hiện theo RBAC và chuông cảnh báo góc phải (`3` thuốc dưới định mức từ Seed Data). | *"Toàn hệ thống dùng chung 1 Shell, phân quyền RBAC đồng bộ giữa UI và tầng Service, nhận cảnh báo kho tức thì qua Observer."* |
| `0:25 – 1:00` | Mở `frm_nv_PhieuNhapKho`, tạo phiếu nhập thử `HSD <= NgayNhap + 30 ngày` cho thấy Validation 2 lớp (`ErrorProvider` + `BR01`), sửa hợp lệ, tính tổng động tức thì và bấm **Duyệt nhập kho**. | *"Duyệt phiếu nhập chạy trong 1 `SqlUnitOfWork` ACID: cập nhật phiếu `Completed`, sinh lô `LoThuoc` mới phục vụ FEFO và tăng công nợ NCC."* |
| `1:00 – 1:30` | Mở `frm_nv_KiemKeXuatHuy` khi đăng nhập `kho01` → nút **Duyệt xuất hủy (Admin)** bị khóa kèm cảnh báo `BR04`; chuyển sang `admin` duyệt phiếu `PXH-202611-002`. | *"Nghiệp vụ xuất hủy chỉ Admin được duyệt theo `BR04`; nếu gọi thẳng Service bằng tài khoản Kho/Dược sĩ đều bị `RoleGuard` chặn (`IT09`)."* |
| `1:30 – 2:00` | Mở `frm_bc_TonKhoCanDate`, lọc `BC01` mốc `01/12/2026` (30/60/90 ngày), xem `BC02` (`51,593,000 VNĐ`), xuất `.xlsx` & `.pdf` mở kiểm tra font tiếng Việt; kết bằng `dotnet test` xanh 26/26 ca TV1. | *"Báo cáo dùng Factory Method (`ReportExporterFactory`) xuất Excel/PDF Unicode nhúng font Arial, số liệu khớp 100% bảng tính tay và bộ test + Mutation Check."* |
