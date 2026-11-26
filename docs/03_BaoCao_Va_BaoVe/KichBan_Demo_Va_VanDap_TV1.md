# SỔ TAY TỔNG DUYỆT VẤN ĐÁP 6/6 LIVE PROBES — THÀNH VIÊN 1 (TV1)

> Chuẩn hóa theo `huongdanchamdiem.pdf` (Phần V & VI) — Dành cho buổi bảo vệ 15 phút + Live Coding tắt AI.

---

## PROBE 1: PHÂN TÍCH & ÁNH XẠ NGƯỢC (`Δ` BIỂU MẪU ↔ BFD ↔ CODE)

- **Ánh xạ ngược cột lưới → biểu mẫu gốc → nhánh BFD**:
  - Grid `frm_nv_PhieuNhapKho` (`MaThuoc`, `TenThuoc`, `SoLo`, `NgaySanXuat`, `HanSuDung`, `SoLuong`, `DonGiaNhap`, `ThanhTien`) ↔ Biểu mẫu *Phiếu nhập kho thuốc* ↔ nhánh `F1.2.1` / `UC02`.
  - Grid `frm_nv_KiemKeXuatHuy` (`MaThuoc`, `TenThuoc`, `SoLo`, `HanSuDung`, `SoLuongHuy`, `DonGiaVonLichSu`, `GiaTriThietHai`) ↔ Biểu mẫu *Biên bản xuất hủy* ↔ nhánh `F1.3.1` / `UC03`.
- **Trả lời tình huống thay đổi (`Δ`)**:
  1. *Nếu thêm bước "Duyệt 2 cấp" (Thủ kho kiểm hàng → Kế toán xác nhận → Giám đốc phê duyệt)?*
     → Mở rộng `DocumentStatus` thêm `PendingVerification`, bổ sung trường `NguoiKiemTraId` + phương thức chuyển trạng thái có State Guard trong `PhieuNhap` và bổ sung `RoleGuard` tại `ProcurementService`. Tầng UI chỉ thêm nút xác nhận, không phá vỡ `IInventoryService`.
  2. *Nếu 1 `PhieuNhap` có thể nhập hàng từ nhiều `NhaCungCap` (1–n → n–n)?*
     → Chuyển `NhaCungCapId` từ header `PhieuNhap` xuống `ChiTietPhieuNhap` (hoặc bảng trung gian), tính tổng công nợ tăng theo `GroupBy(NhaCungCapId)` trong `ProcurementService.ApproveImport`.

---

## PROBE 2: THIẾT KẾ UML, CALL STACK BREAKPOINT & STATE GUARD

- **Đối chiếu nhanh 3 lớp TV1 khớp UML** ([UML_ClassDiagram_Tong.mmd](../Diagrams/UML_ClassDiagram_Tong.mmd)):
  - `LoThuoc` (`DeductStock`, `RestoreStock`, `DisposeStock`), `PhieuNhap` (`AddLineItem`, `Approve`, `Cancel`), `ProcurementService` (`CreateDraft`, `ApproveImport`, `CancelImport`).
- **Breakpoint Call Stack xuyên tầng khi duyệt nhập kho / trừ FEFO**:
  1. Đặt Breakpoint tại `SqlLoThuocRepo.Update(...)` (`src/Pharmacy.Infrastructure/Repositories/Inventory/SqlLoThuocRepo.cs`).
  2. Thao tác trên Form bán thuốc (hoặc chạy `IT01`) → mở cửa sổ **Call Stack** & **Watch** đọc chuỗi:
     `Form/Caller → PharmacyCheckoutFacade/InventoryService.AllocateAndDeductFefo → FefoAllocator.Allocate → LoThuoc.DeductStock → SqlLoThuocRepo.Update`.
- **Kích hoạt State Guard sống**:
  - Thử gọi `PhieuNhap.Approve()` lần thứ 2 (hoặc bấm hủy sau khi lô đã xuất bán) → Entity ném `InvalidStateTransitionException` / `BusinessRuleException` ngay tại tầng Domain trước khi chạm SQL.

---

## PROBE 3: OOP, SOLID, DIP & XỬ LÝ XÓA CHA (`Δ`)

1. *Hậu quả nếu đổi `LoThuoc.SoLuongTon` hoặc `PhieuNhap.ChiTiet` từ `private set` / `IReadOnlyList` sang `public set` / `List<T>`?*
   → UI hoặc Service bên ngoài có thể gán thẳng `batch.SoLuongTon = -5` hoặc `doc.ChiTiet.Add(...)` bỏ qua toàn bộ kiểm tra `BR01` (`HSD > +30 ngày`), `BR03` (cấm bán lô hết hạn), `BR05` (hoàn vượt ban đầu) → mất **Invariance & Encapsulation**, rơi vào Anemic Domain Model (Khóa 1).
2. *Đổi CSDL từ SQL Server sang SQLite/PostgreSQL phải sửa những tầng nào?*
   → **0 dòng sửa** trong `Pharmacy.Shared` và `Pharmacy.Inventory` (Domain, Services, GoF Patterns) vì mọi Repo/UoW đều giao tiếp qua Interface (`IThuocRepo`, `ILoThuocRepo`, `IUnitOfWork`). Chỉ cài đặt implementation mới trong `Pharmacy.Infrastructure` và đổi dòng đăng ký tại `CompositionRoot`.
3. *Tại sao toàn bộ Khóa ngoại dùng `ON DELETE NO ACTION` thay vì `CASCADE`?*
   → Một `Thuoc` hoặc `LoThuoc` của TV1 được tham chiếu bởi `ChiTietHoaDon` & `ChiTietDonThuoc` bên TV2 (FK #1, #2, #3). Nếu xóa cứng sẽ mất dấu lịch sử hóa đơn và sai lệch doanh thu/giá vốn `BC05`. Hệ thống dùng **khóa mềm (`IsActive = 0`)** tại `CatalogService` & `frm_dm_Thuoc`.

---

## PROBE 4: LIVE OCP (TẮT HOÀN TOÀN AI / MẠNG — BẤM GIỜ ≤ 3 PHÚT)

**Đề bài dự kiến**: *Thêm định dạng xuất báo cáo `CSV` UTF-8 BOM mà **không sửa bất kỳ dòng code cũ nào** của `ReportExporterFactory` hay `frm_bc_TonKhoCanDate`.*

**Công thức 3 bước làm trực tiếp trong ≤ 3 phút**:
1. Tạo file mới `src/Pharmacy.Infrastructure/Exporters/CsvReportExporter.cs`:
   ```csharp
   using System.Text;
   using Pharmacy.Shared.Contracts;
   using Pharmacy.Shared.Contracts.Dtos;

   namespace Pharmacy.Infrastructure.Exporters;

   public sealed class CsvReportExporter : IReportExporter
   {
       public string FormatCode => "CSV";
       public string DisplayName => "CSV UTF-8 (.csv)";
       public string FileExtension => ".csv";

       public void Export(ReportExportRequest request, string outputFilePath)
       {
           var sb = new StringBuilder();
           sb.AppendLine(string.Join(",", request.Headers));
           foreach (var row in request.Rows)
               sb.AppendLine(string.Join(",", row.Select(v => $"\"{v.Replace("\"", "\"\"")}\"")));
           File.WriteAllText(outputFilePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
       }
   }
   ```
2. Đăng ký **1 dòng** nơi khởi tạo `ReportExporterFactory` (`CompositionRoot` / `Program`): `factory.Register(new CsvReportExporter());`.
3. Build & mở `frm_bc_TonKhoCanDate` → dropdown tự hiển thị thêm `"CSV UTF-8 (.csv)"` nhờ `_exporterFactory.GetSupportedFormats()` (đã kiểm chứng cơ chế này trong `UT08`) → Xuất thử file `.csv` mở trên Excel sạch dấu tiếng Việt. *(Revert sau khi xong diễn tập nếu chưa cần giữ lại.)*

---

## PROBE 5: LIVE FAULT-INJECTION & DEBUGGER (≤ 3 PHÚT)

- Quy trình luyện tập cặp đôi TV1 ↔ TV2:
  1. TV2 bí mật tiêm 1 lỗi nhỏ trong code TV1 (vd: đổi dấu `>=` → `>`, sai `OrderByDescending` trong `FefoAllocator`, hoặc bỏ kiểm tra `warningDays`).
  2. TV1 chạy `dotnet test PharmacyManagement.sln` để định vị chính xác ca test FAIL đỏ (`UT04`/`UT05`/`IT01`...).
  3. Đặt Breakpoint đúng dòng hàm lỗi, đọc biến trên Locals/Watch, tìm Root Cause và sửa xanh lại toàn bộ `41/41 PASS` (`31` Unit + `10` Integration) trong `≤ 3 phút`.

---

## PROBE 6: ĐÁNH ĐỔI (`W`) & VẤN ĐÁP CHÉO KIẾN THỨC TV2

### 6.1. Đánh đổi kiến trúc (`Trade-offs — W`) của TV1
- **3-Layer + DTO + Interface**: Đánh đổi tốc độ viết code ban đầu (nhiều file/lớp ánh xạ hơn viết SQL thẳng trong Form) để đổi lấy khả năng test Headless 21 Unit Tests không cần SQL Server và cô lập thay đổi CSDL.
- **`Factory Method` (`ReportExporterFactory`)**: Nếu hệ thống chỉ xuất cố định 1 định dạng thì Factory là over-engineering; nhưng ở đây có Excel, PDF và điểm mở rộng OCP (`CSV`), Factory tách hoàn toàn thư viện `ClosedXML`/`QuestPDF` khỏi tầng `Inventory` và `WinForms`.
- **`Observer` (`IPharmacyEventBus`)**: Giảm coupling giữa `InventoryService`/`ProcurementService` với UI cảnh báo, nhưng **khó trace tĩnh bằng "Go To Definition"** và có nguy cơ **memory leak** nếu Form đăng ký mà quên gọi `Detach()`/`Unsubscribe()` trong `OnFormClosing` (TV1 đã xử lý triệt để tại `frm000_MainShell.cs` L485-L495).

### 6.2. Nắm chắc phần TV2 (`Pharmacy.Sales`) để trả lời chéo
- **5 thực thể TV2 (`PR #2`)**: `KhachHang` (kế thừa `PersonBase`, kiểm tra dị ứng `BR07` & tích điểm nâng hạng `BR10`: `<100 Standard`, `100–499 Silver`, `500–999 Gold`, `>=1000 VIP`), `DonThuoc` (`BR06` hiệu lực mặc định 5 ngày, kế thừa `BaseDocument`), `ChiTietDonThuoc` (FK #1 → `Thuoc`), `HoaDon` (kế thừa `BaseDocument`, bất biến `TongThanhToan = TamTinh - TienGiamGia` `BR08`, hủy trong 24h & chỉ Admin `BR09`), `ChiTietHoaDon` (FK #2 → `Thuoc`, FK #3 → `LoThuoc`, lưu snapshot `DonGiaBanLichSu` & `DonGiaVonLichSu`).
- **GoF Strategy TV2**: `IDiscountStrategy` với `NoDiscountStrategy`, `MemberTierDiscountStrategy`, `BulkOrderDiscountStrategy` và `DiscountStrategyResolver` (điểm Live OCP `HolidayDiscountStrategy` của TV2).
- **Cầu nối liên phân hệ TV2 → TV1**: TV2 gọi `IInventoryQueryService` để tra thuốc & tồn khả dụng, mở `IUnitOfWork.BeginTransaction()`, gọi `IInventoryService.AllocateAndDeductFefo(...)` khi bán và `RestoreBatchStock(...)` khi hủy hóa đơn trong **cùng 1 transaction ACID**.
