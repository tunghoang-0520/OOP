# Lộ Trình Ôn Tập Trắc Nghiệm Thi Cuối Kỳ — PharmCare Pro (MI4090)

> **Biên soạn cá nhân hóa cho:** **TV1 — Lâm Quý Đô (`202418868`, `lamquydo`)** — sở hữu dọc `NhaThuoc.BanHang`  
> **Học phần:** Lập trình hướng đối tượng (`MI4090` – K69, ĐHBK Hà Nội) · **Nhóm 6 — Mã lớp `174374`**  
> **Giảng viên hướng dẫn:** TS. Trần Ngọc Thăng  
> **Lịch thi:** **31/12/2026, Tiết 5–6, Phòng 202 D7** *(lộ trình 6 ngày thực chiến: tối 25/12 → 30/12 + sáng ôn nóng 31/12)*  
> **Hình thức:** **Trắc nghiệm KÈM GIẢI THÍCH NGẮN, KHÔNG sử dụng tài liệu** *(closed-book)*  
> **Tài liệu gốc đối chiếu:** [`huongdanchamdiem.md`](huongdanchamdiem.md) · [`Checklist_BTL_HTTTQL_v2026.md`](Checklist_BTL_HTTTQL_v2026.md) · [`OnTap_50_Cau_TracNghiem.md`](OnTap_50_Cau_TracNghiem.md) · [`Test_Matrix.md`](Test_Matrix.md) · `src/`, `Database/`, `tests/`

---

## Mục lục
1. [Tổng quan kỳ thi & Chiến lược điểm số](#1-tổng-quan-kỳ-thi--chiến-lược-điểm-số)
2. [Công thức viết "Giải thích ngắn" ăn trọn điểm & 10 lỗi mất điểm oan](#2-công-thức-viết-giải-thích-ngắn-ăn-trọn-điểm--10-lỗi-mất-điểm-oan)
3. [Lộ trình ôn tập chi tiết 6 ngày (25/12 – 31/12/2026)](#3-lộ-trình-ôn-tập-chi-tiết-6-ngày-2512--31122026)
4. [Sổ tay Trí nhớ Đóng-sách (4 Trụ cột khớp 100% mã nguồn)](#4-sổ-tay-trí-nhớ-đóng-sách-4-trụ-cột-khớp-100-mã-nguồn)
5. [Chương trình Thực chiến HIỂU CODE (`B→A`, Call Stack, Live OCP & Fault-Injection)](#5-chương-trình-thực-chiến-hiểu-code-ba-call-stack-live-ocp--fault-injection)
6. [Bản đồ Ôn chéo TV1 → TV2 trong 15 phút](#6-bản-đồ-ôn-chéo-tv1--tv2-trong-15-phút)
7. [Bộ 20 Câu Trắc Nghiệm Bẫy Nâng Cao Mới (Câu 51–70)](#7-bộ-20-câu-trắc-nghiệm-bẫy-nâng-cao-mới-câu-5170)
8. [Checklist sẵn sàng trước giờ G (31/12/2026)](#8-checklist-sẵn-sàng-trước-giờ-g-31122026)

---

## 1. Tổng quan kỳ thi & Chiến lược điểm số

### 1.1. Bảng kịch bản Trung bình điều hòa: $D = \dfrac{2 \cdot D_{TN} \cdot D_{Nhom}}{D_{TN} + D_{Nhom}}$

*(Nhóm 6 tự kiểm toán đạt `20/20` mục A = `10.0`; kèm kịch bản dự phòng $D_{Nhom} = 9.0$ và bước làm tròn `0.5` ĐHBK tham khảo)*

| $D_{TN}$ | Khi $D_{Nhom}=10.0$ | Làm tròn `0.5` | Hụt so với TB cộng | Khi $D_{Nhom}=9.0$ | Làm tròn `0.5` | Hụt so với TB cộng |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **10** | `10.00` | **10.0** | `0.00` | `9.47` | **9.5** | `-0.03` |
| **9** | `9.47` | **9.5** | `-0.03` | `9.00` | **9.0** | `0.00` |
| **8** | `8.89` | **9.0** | `-0.11` | `8.47` | **8.5** | `-0.03` |
| **7** | `8.24` | **8.0** | `-0.26` | `7.88` | **8.0** | `-0.13` |
| **6** | `7.50` | **7.5** | `-0.50` | `7.20` | **7.0** | `-0.30` |
| **5** | `6.67` | **6.5** | `-0.83` | `6.43` | **6.5** | `-0.57` |
| **4** | `5.71` | **5.5** | `-1.29` | `5.54` | **5.5** | `-0.96` |
| **3** | `4.62` | **4.5** | `-1.88` | `4.50` | **4.5** | `-1.50` |
| **2** | `3.33` | **3.5** | `-2.67` | `3.27` | **3.5** | `-2.23` |
| **1** | `1.82` | **2.0** | `-3.68` | `1.80` | **2.0** | `-3.20` |
| **0** | `0.00` | **0.0** | `-5.00` | `0.00` | **0.0** | `-4.50` |

> [!TIP]
> **Mục tiêu thực chiến cho TV1:**
> - **Giữ A / A+ (≥ 8.5):** bắt buộc đạt **$D_{TN} \ge 8.0$** (nếu nhóm `10.0` → **`9.0`**) hoặc **$D_{TN} \ge 8.5$** (nếu nhóm `9.0` → **`8.5–9.0`**).
> - **Vùng nguy hiểm:** tụt từ `8 → 5` mất `2.22` điểm nếu $D_{Nhom}=10.0$. Mỗi `+1.0` điểm $D_{TN}$ trong khoảng `6 → 9` kéo tổng kết lên **`+0.60` đến `+0.74` điểm**.

### 1.2. Ý nghĩa 2 Cổng chặn & 5 Khóa chặn áp vào bài thi viết

| Cơ chế | Ý nghĩa trong Rubric chấm BTL | Cách ra đề trong bài thi trắc nghiệm đóng sách (31/12) |
| :--- | :--- | :--- |
| **Cổng 1 — `G_Product`** | `PASS` (≥80% khối lượng, Clean-room ≤3p) → trần `10.0`; `WARN_SCOPE` → `6.0`; `FAIL_RUN` → `3.5`. *(Nhóm 6: **PASS**)* | Hỏi nhận diện **phạm vi thật**: vì sao bảng danh mục `≤ 40%`, `5` màn M-D là gì, `BC01–BC05` ai làm & nối bảng nào, `5` cross-FK `TV1→TV2`, vì sao lọc `TrangThai = 2`. |
| **Cổng 2 — `G_Epistemic`** | Tự tính từ 12 tiêu chí Trục II (3.1–5.3 / 6.0đ): `≥3.00` → `PASS` (`10.0`); `<3.00` → `6.5`; `<1.80` → `3.5`. *(Nhóm 6: **PASS**)* | **Tâm điểm đề thi:** phần **giải thích ngắn 2–3 câu gắn tên lớp/hàm/bảng thật + phản biện `Δ`/`W`** là bằng chứng chống học vẹt & chống AI làm hộ. |
| **Khóa 1** *(Class Bloat / Anemic)* | Chỉ đếm lớp có hành vi/bất biến; loại `*.Designer.cs`, `Program.cs`, DTO rỗng, Enum ≤2 giá trị. | Hỏi phân biệt **Rich Domain** (`private/protected set`, `IReadOnlyList`, validate trong constructor/method) vs **Anemic Model**. |
| **Khóa 2** *(Copy-paste CRUD ≤ 40%)* | Bảng danh mục đơn `6/17 = 35.3% ≤ 40%`. | Hỏi về `4` bảng trung gian `n–n` có thuộc tính lịch sử và `5` màn Master-Detail. |
| **Khóa 3** *(Gánh team / Git 40–60%)* | Git rải `5 tuần`, `124` non-merge (TV1 `60 / 48.4%`, TV2 `64 / 51.6%`). | **Lý do TV1 phải ôn chéo TV2:** kiểm tra năng lực hiểu hợp đồng Interface/Event, bảng nối và Pattern bên phân hệ `NhaThuoc.KhoThuoc`. |
| **Khóa 4** *(Vanity/Tautology Test)* | 5/5 Test Quality Gates + Mutation Check. | Bẫy `Assert.IsNotNull`, chép công thức sản phẩm vào `expected`, `Assert.Throws` thiếu `Verify`, `[Ignore]`/`catch {}` nuốt lỗi. |
| **Khóa 5** *(Dead Code / Fake Pattern)* | 5 GoF nối thật qua `CauHinhPhuThuoc.cs`, `0` `catch {}` rỗng. | Bẫy *Repository/MVC không phải GoF đa hình*, hỏi đúng Role GoF và kịch bản **Live OCP** (0 dòng sửa lớp cũ). |

### 1.3. Chẩn đoán lợi thế & điểm mù của TV1 (`Lâm Quý Đô`)
- **Điểm mạnh (đã làm trực tiếp):** `NhaThuoc.BanHang` — `ThanhToanFacade`, 4 chiến lược `IChienLuocGiamGiaStrategy`, `BoTaoChuoiVietQrBuilder`, `HoaDon` (`BR08`/`BR09`), `PhieuDoiTra` (`BR15`), `KhachHang` (`BR10`/`BR11`), `KhuyenMai` (`BR14`), `DichVuXacThucNguoiDung`, `BC03–BC05`, `QuanSatDashboardObserver`.
- **Điểm mù cần ưu tiên lấp đầy (Ngày 2 + sáng 31/12):** `NhaThuoc.KhoThuoc` (TV2 — Hoàng Vũ Tùng) — `BoPhanBoFefo`, `LoThuoc`, `DichVuNhapKho` *(file `DichVuNhapHang.cs`)*, `DichVuXuatHuy` *(file `DichVuXuatHuyKho.cs`)*, `DichVuCongNoNcc` *(file `DichVuThanhToanCongNo.cs`)*, `DichVuBaoCaoKho` (`BC01–BC02`), `NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `BoKiemToanChungTu`.

> [!WARNING]
> **Bẫy lệch nhẹ giữa Tài liệu / XML-doc cũ và Code / SQL thật (phòng thi ưu tiên theo CODE & SQL thật):**
> 1. **Số FK & Index:** `01_TaoLuocDo_3NF.sql` có **27 FK** (`ON DELETE NO ACTION`) + **33 index**; `03_BoSungQuyDoiDonViVaDinhMuc.sql` cộng thêm **+1 FK** (`FK_QuyDoiDonViThuoc_Thuoc`, `ON DELETE CASCADE`) + **+2 index** (`IX_QuyDoiDonViThuoc_IdThuoc` và `UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo`). → **Tổng thực tế = 28 FK, 35 index** *(Checklist/báo cáo ghi 27 FK / 34 index do chưa cộng file `03_`)*.
> 2. **Tên cột & biên `BR02`:** Cột giá nhập thật là **`ChiTietPhieuNhap.DonGiaNhap`** (tài liệu `chap1/chap2` ghi `GiaNhapDonVi`) và **bắt buộc `> 0`** (không phải `>= 0`). Chỉ **`ChiTietHoaDon.GiaVonLichSu`** mới cho phép `>= 0`.
> 3. **Tên thuộc tính đổi trả:** Thuộc tính thật trên `Thuoc` là **`DuocPhepDoiTra`** (không phải `ChoPhepDoiTra`).
> 4. **Phân loại UML `HoaDon – KhachHang`:** `04_UML_Class_Diagram.md` ghi **Association (`-->`)**, còn Câu 25 trong `OnTap_50_Cau_TracNghiem.md` ghi Aggregation (`o--`). Hãy ghi rõ lập luận vòng đời độc lập của `KhachHang` (khách vãng lai `IdKhachHang = NULL`) khi giải thích!
> 5. **Đảo nhãn `TV1 ↔ TV2` trong vài comment XML-doc / tên hàm test cũ:** `BoKiemToanChungTu.cs:22`, `IDichVuKho.cs:6`, `IChienLuocGiamGiaStrategy.cs:7`, `QuanSatDashboardObserver.cs:19`, `QuanSatCanHanObserver.cs:8`, `KhoKhachHangGiaLapLoi.cs:11`, hậu tố `*Tv1` trong `KiemThuTichHopRollbackAcidBanHang.cs`. **Chuẩn phân công chính thức:** **TV1 = `NhaThuoc.BanHang` (Lâm Quý Đô)** · **TV2 = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng)**.
> 6. **Tên lớp ≠ tên file ở TV2:** `DichVuNhapHang.cs` → **`DichVuNhapKho`** · `DichVuXuatHuyKho.cs` → **`DichVuXuatHuy`** *(+ `.KiemKe.cs`)* · `DichVuThanhToanCongNo.cs` → **`DichVuCongNoNcc`**.
> 7. **Chi tiết tinh vi của `BoTaoChuoiVietQrBuilder`:** Là `public sealed partial class` chỉ có hàm **`static TaoChuoi(...)`** (tính TLV EMVCo + CRC-16 offline), **không** phải fluent instance Builder (`WithXxx().Build()`), và không đăng ký DI trong `CauHinhPhuThuoc.cs`.
> 8. **Biên `HetTon → HetHan`:** `LoThuoc.HoanTonKho` khi lô đang `HetTon` mà đã quá hạn sẽ chuyển **`HetHan`**, KHÔNG quay về `DangBan` (chi tiết này chưa vẽ đủ trên `06_State_Diagrams.md`).
> 9. **Khớp `BC03` vs `BC05`:** `chap1_khaosat.tex` gộp Lợi nhuận gộp vào `BC03`, nhưng `01_BFD_Diagram.md` & code tách rõ **`BC03` = Doanh thu**, **`BC04` = Đơn thuốc Rx/OTC**, **`BC05` = Lợi nhuận gộp liên PH (chỉ `QuanTriVien`)**.

---

## 2. Công thức viết "Giải thích ngắn" ăn trọn điểm & 10 lỗi mất điểm oan

### 2.1. Khung 3 vế (2–3 câu) cho 4 dạng câu hỏi

> **Quy tắc vàng:** `[1. Định danh nguyên lý / Cơ chế] + [2. Dẫn chứng tên lớp / hàm / bảng / ràng buộc thật trong PharmCare Pro] + [3. Hệ quả / Biên / Đánh đổi thực tế]`

| Dạng câu hỏi | Công thức 2–3 câu | Ví dụ **ĐẠT** (mức A) | Ví dụ **KHÔNG ĐẠT** (mức C/D) |
| :--- | :--- | :--- | :--- |
| **1. Nguyên lý / Định nghĩa** | Định nghĩa đúng bản chất → chỉ đúng interface/class thật → phân biệt khái niệm dễ nhầm. | *"ISP yêu cầu tách interface lớn thành nhỏ để client không phụ thuộc hàm không dùng. Trong `NhaThuoc.DungChung`, dự án tách `IDichVuKho` (ghi: trừ/hoàn FEFO) khỏi `IDichVuTruyVanKho` (chỉ đọc: tìm thuốc, quy đổi ĐVT), nên service chỉ tra cứu không bị dính quyền ghi kho."* | *"ISP trong SOLID giúp code sạch, dễ bảo trì và tái sử dụng. Nhóm em có tách nhiều interface cho gọn."* |
| **2. Ánh xạ `A ↔ B` / Code** | Thành phần A (ERD/UML/BFD/BR) → tên class/field/cột/ràng buộc B trong code → lý do thiết kế. | *"Quan hệ `HoaDon *-- ChiTietHoaDon` là **Composition** vì dòng chi tiết chỉ sống theo hóa đơn cha. Trong code, `HoaDon` giữ `private readonly List<ChiTietHoaDon> _danhSachChiTiet` và xuất `IReadOnlyList` (`AsReadOnly()`), buộc thêm/xóa qua method để tính lại `TamTinh`/`TongThanhToan`."* | *"HoaDon liên kết ChiTietHoaDon là quan hệ 1–n trong UML và có khóa ngoại trong CSDL."* |
| **3. Nhiễu loạn `Δ`** *(đổi luật, tiêm lỗi, vượt UI, Live OCP)* | Cơ chế chặn/điểm gãy đầu tiên → hành vi cụ thể (Exception/HTTP/Rollback/Test đỏ) → trạng thái được bảo toàn. | *"Nếu dời `_trucSuKien.PhatSuKien(...)` lên **trước** `XacNhanGiaoDich()` trong `ThanhToanFacade.HoanTatBanHang`, khi bước sau lỗi (`KhoKhachHangGiaLapLoi`) khiến SQL `HoanTacGiaoDich()`, các observer (`QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver`) vẫn bị gọi → phát **sự kiện ma**, lệch Dashboard SSE so với DB."* | *"Không được đặt `PhatSuKien` trước commit vì sẽ bị lỗi logic và dữ liệu sai."* |
| **4. Đánh đổi `W`** *(vì sao X thay vì Y, nhược điểm thực tế)* | Lợi ích cụ thể của X so với Y → ≥1–2 **nhược điểm có thật** trong code → cách kiểm soát / khi nào không dùng. | *"Dùng `TrucSuKienNhaThuoc` (Observer) giúp `BanHang` tách rời khỏi `KhoThuoc` và Dashboard, thêm observer mới không sửa Facade. Đánh đổi là **luồng gián tiếp khó debug**, nguy cơ **memory leak** nếu quên `HuyDangKy`/`Dispose`, và `try/catch` + `Trace.TraceError` cô lập lỗi nhưng có thể che bug im lặng."* | *"Chọn Observer vì chuẩn OOP, giảm phụ thuộc và dễ mở rộng, hầu như không có nhược điểm."* |

### 2.2. 10 lỗi mất điểm oan cần tránh tuyệt đối
1. **Nhầm `Repository` / `MVC` / `Singleton` rỗng là GoF đa hình** → Chỉ kể đúng **5 mẫu GoF** của dự án: `Strategy`, `Observer`, `Facade`, `Factory Method`, `Builder`.
2. **Gọi sai tên lớp do lệch tên file bên TV2** (`DichVuNhapKho` ≠ `DichVuNhapHang.cs`, `DichVuXuatHuy` ≠ `DichVuXuatHuyKho.cs`, `DichVuCongNoNcc` ≠ `DichVuThanhToanCongNo.cs`).
3. **Viết sáo rỗng** (*"dễ bảo trì, tái sử dụng, code sạch"*) mà không kèm **ít nhất 1 tên lớp/hàm/bảng thật**.
4. **Bỏ quên phân hệ TV2 (`NhaThuoc.KhoThuoc`)** hoặc nhầm chủ sở hữu `BC05` (thuộc **TV1**, JOIN giá vốn từ **TV2**).
5. **Nhầm trạng thái `LoThuoc`:** tồn về `0` là **`HetTon`** (không phải `HetHan`/`DaHuy`); hoàn hàng từ `HetTon` khi đã quá hạn chuyển **`HetHan`** (chỉ về `DangBan` khi còn hạn).
6. **Nhầm chiều phụ thuộc project & DI:** `BanHang` **không** tham chiếu `KhoThuoc` (cả hai chỉ tham chiếu `DungChung`); Composition Root duy nhất là `CauHinhPhuThuoc.cs`.
7. **Nhầm `Composition` (`*--`) vs `Aggregation` (`o--`) vs `Realization` (`<|..`) vs `Dependency` (`..>`)**.
8. **Nhầm thuật toán băm / Middleware / RBAC:** băm **`PBKDF2-SHA256`** (`100_000` vòng, salt `16 bytes`, hash `32 bytes`, `FixedTimeEquals`); RBAC cưỡng chế ở BLL qua **`KiemTraVaiTro`** (`403`), không chỉ ẩn nút React.
9. **Bịa tên lớp tiếng Anh không có trong repo** (kiểu `OrderService`, `PdfGeneratorImpl`). Bí tên thì mô tả vai trò + project đúng thực tế.
10. **Bỏ qua chi tiết biên BVA & kiểm thử:** quên `4` nhóm Integration Test (`5.2`), quên lý do `ON DELETE NO ACTION` vs `CASCADE`, quên `Assert.Throws` thiếu `Verify` là *Vanity Test*, hoặc không chừa 10 phút cuối rà lại bài.

---

## 3. Lộ trình ôn tập chi tiết 6 ngày (25/12 – 31/12/2026)

> **Trọng số mới theo yêu cầu của thầy — 70% HIỂU CODE & HƯỚNG ĐỐI TƯỢNG (OOP/SOLID/GoF):**  
> Tổng thời lượng **~18–20 giờ** (`60–110 phút/ngày` thực hành đọc/gõ/debug code thật trên IDE, không thức khuya ngày 30/12).  
> **Nguồn câu hỏi:** [`OnTap_50_Cau_TracNghiem.md`](OnTap_50_Cau_TracNghiem.md) (**Câu 1–50**) + **8 Code-Reading Drills (Mục 5.6)** + **20 câu bẫy nâng cao (Mục 7, Câu 51–70)**.

### Phân bổ trọng số thời gian ôn tập (Chuẩn 70% Hiểu Code & OOP)

| Tỷ trọng | Nhóm nội dung | Trọng tâm ôn luyện |
| :---: | :--- | :--- |
| **45%** | **Đọc & làm chủ mã nguồn thật (`B→A`)** | 12 tệp code cốt lõi (Mục 5.1), **8 Code-Reading Drills (Mục 5.6)**, Debug Call Stack, 2 bài Live OCP tắt AI, 4 phép Fault-Injection chạy `dotnet test`. |
| **25%** | **Nguyên lý OOP, SOLID, 5 mẫu GoF & 6 quan hệ UML từ code** | Encapsulation/Bất biến (`private/protected set`, `IReadOnlyList`), Kế thừa, Đa hình Cross-Module LSP (`ChungTuCoSo`, `DoiTuongNguoiCoSo`), S-O-L-I-D, Role & đánh đổi `W` của 5 GoF, nhận diện 6 quan hệ UML trực tiếp từ code. |
| **15%** | **ACID, RBAC/Bảo mật & Kiểm thử gắn code** | `DonViCongViecSql` (`IDangKySauCommit`), `KiemTraVaiTro` (`AsyncLocal`), `PBKDF2-SHA256`, `Moq` mock chéo, 5 Test Quality Gates & Mutation Check. |
| **15%** | **Phân tích, BFD/UC/ERD 3NF & Con số vàng** | Giữ mức lõi gọn (6 nhánh BFD / 21 lá, 12 UC, 17 bảng 3NF, 4 `n–n`, 5 cross-FK, `28 FK / 35 index`) đủ trả lời chắc câu hỏi nền & `Δ/W`. |

| Ngày (Khung giờ) | Mục tiêu trọng tâm | Tệp tài liệu / Code cần mở | Cụm câu hỏi | Hoạt động Active Recall / Spaced Repetition | Thực hành Hiểu Code & OOP (60–110p/ngày) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Ngày 1 — Tối 25/12**<br>*(20:00–22:30, ~2.5h)* | **45p lõi Phân tích/ERD 3NF** → **90p OOP Encapsulation & Rich Domain trong code thật** | • `03_ERD_Diagram.md`, `Database/01_TaoLuocDo_3NF.sql` + `03_...`<br>• `HoaDon.cs`, `ChungTuCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `KhachHang.cs` | • **Câu 1–10**<br>• **Câu 51–55**<br>• **Drill #1** *(Mục 5.6)* | **Diagnostic nhanh (45p):** Quét 5 cross-FK `TV1→TV2`, 4 bảng `n–n`, lệch `28 FK / 35 index`. Viết ngắn gọn giải thích snapshot giá `BM02`. | **90p — Encapsulation & Bất biến:** Đọc `HoaDon.cs` (`L16, L29, L111, L133`), `ChungTuCoSo.cs` (`L29, L65`), `DoiTuongNguoiCoSo.cs`, `KhachHang.cs` — giải thích từng `private/protected set`, `AsReadOnly()`, hàm validate chống Anemic Model + làm **Drill #1**. |
| **Ngày 2 — 26/12**<br>*(~3.5h)* | **Code TV2 (`NhaThuoc.KhoThuoc`) + OOP State/Invariants & RBAC** | • `LoThuoc.cs`, `BoPhanBoFefo.cs`, `DichVuKho.cs`<br>• `DichVuNhapHang.cs` (`DichVuNhapKho`), `DichVuXuatHuyKho.cs` (`DichVuXuatHuy`), `DichVuThanhToanCongNo.cs` (`DichVuCongNoNcc`)<br>• `KiemTraVaiTro.cs`, `BoLocMaTranPhanQuyenFilter.cs` | • **Câu 11–20**<br>• **Câu 56–60**<br>• **Drill #3 & #7** | **Feynman Teach-back:** Tự giảng vòng đời `LoThuoc` (gồm nhánh `HetTon → HetHan`), biên `<= 30d` / `> 7d` / `> 24h`, cơ chế `PXH-RT-`. **SR-1:** Quét lại câu sai Ngày 1. | **100p — Đọc code TV2 cấm đọc comment:** `LoThuoc.cs` (`L88–L165`), `BoPhanBoFefo.cs` (`L13`), `DichVuKho.cs` (`L47, L115, L153, L336–L369`), 3 dịch vụ TV2, `KiemTraVaiTro.cs` (`L11–L71`). Chạy tay từng nhánh `if/throw` + làm **Drill #3 & #7**. |
| **Ngày 3 — 27/12**<br>*(~3.5h — **Đỉnh cao OOP**)* | **Kế thừa, Đa hình, Cross-Module LSP & 6 quan hệ UML trực tiếp từ code** | • `04_UML_Class_Diagram.md`, `07_Package_Architecture_Diagram.md`<br>• `ChungTuCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `BoKiemToanChungTu.cs`, `HoaDon.cs`, `PhieuNhap.cs`, `PhieuDoiTra.cs`, `CauHinhPhuThuoc.cs`, các `.csproj` | • **Câu 21–30**<br>• **Câu 61 & 63**<br>• **Drill #2 & #4** | **Blurting 10p:** Vẽ tay đồ thị 7 `.csproj` (0 vòng), 2 cây kế thừa LSP và 6 quan hệ UML gắn đúng tên lớp thật. **SR-2:** Quét thẻ TV2 Ngày 2. | **110p — Thực hành OOP/UML từ code:** Kiểm toán ngược `ChungTuCoSo.cs` (`L29, L65, L83–L85`), `BoKiemToanChungTu.cs` (`L26`), `HoaDon`/`PhieuNhap`/`PhieuDoiTra`, `CauHinhPhuThuoc.cs` (`L28`); soi `using`/`.csproj` xác minh `0` SQL/UI & `0` cast `is`/`as` + làm **Drill #2 & #4**. |
| **Ngày 4 — 28/12**<br>*(~3.5h — **Đỉnh cao SOLID/GoF & Live OCP**)* | **SOLID, 5 Mẫu GoF (cả TV1 & TV2), Live OCP & Phản biện `W`** | • `IDichVuKho.cs`, `IDichVuTruyVanKho.cs`, `IDonViCongViec.cs`<br>• `ThanhToanFacade.cs`, `IChienLuocGiamGiaStrategy.cs`, `BoChonChienLuocGiamGia.cs`, `TrucSuKienNhaThuoc.cs`, `BoTaoChuoiVietQrBuilder.cs`, `NhaMayXuatBaoCaoFactory.cs` | • **Câu 31–40**<br>• **Câu 62, 64, 65**<br>• **Drill #5 & #6**<br>• 🎯 **Thi thử #1** | Với mỗi GoF viết 3 dòng: *(Nhóm + Role → Live OCP 0 sửa cũ → Nhược điểm `W` thật)*.<br>**Thi thử #1 (tối 28/12, 50p, đóng sách):** 30 câu (**≥ 21 câu = 70% OOP/SOLID/GoF & đọc code**). | **100p — Đọc 5 GoF & Live OCP tắt AI (Mục 5.4):** Tự gõ 2 bài × 3p (`HolidayDiscountStrategy` TV1 & `BoXuatCsv` TV2, 0 sửa lớp cũ), đăng ký tại `CauHinhPhuThuoc.cs` (`L28`), build/test rồi dọn sạch repo + làm **Drill #5 & #6**. |
| **Ngày 5 — 29/12**<br>*(~3.5h)* | **ACID Transaction, GoF Decorator, Debug Call Stack & Fault-Injection** | • `DonViCongViecSql.cs`, `BoBamMatKhauPbkdf2.cs`, `BoXuLyNgoaiLeNghiepVuMiddleware.cs`<br>• `KhoKhachHangGiaLapLoi.cs`, `KiemThuTichHopRollbackAcidBanHang.cs`, `KiemThuThanhToanFacade.cs`, `Test_Matrix.md` | • **Câu 41–50**<br>• **Câu 66–70**<br>• **Drill #8** | **Mock Fault-Injection bằng đầu:** Nhẩm 5 phép tiêm lỗi → gọi tên ca test đỏ. **SR-3:** Làm lại mọi câu sai của Thi thử #1. | **100p — Debug Call Stack & Mutation Check (Mục 5.3 & 5.5):** Đặt 3 Breakpoint (`ThanhToanFacade.cs:L62/L117` → `DichVuKho.cs:L54` → `DonViCongViecSql.cs:L111`); đọc `KhoKhachHangGiaLapLoi.cs` (Decorator); tiêm thử 4 đột biến, chạy `dotnet test` thấy FAIL đỏ rồi `git checkout -- .` khôi phục `85/85 PASS` + làm **Drill #8**. |
| **Ngày 6 — 30/12**<br>*(~3.5h: gồm **Thi thử #2**)* | **Diễn tập giải thích code không comment** + **Thi thử #2 (70% OOP & Code)** + **Errata 1 trang** | • Chỉ mở lại tệp code của câu sai ở Thi thử #2 + 12 tệp Mục 5.1 | • 🎯 **Thi thử #2 (60p, ≥ 28/40 câu OOP & Code)** | **Thi thử #2 (full-format, 60p, đóng sách):** 40 câu (**28 câu OOP/SOLID/GoF/ACID/Code** + 12 câu Phân tích/CSDL/Test), viết giải thích ngắn **tất cả**. Chiều/tối chốt **Errata 1 trang**. Nghỉ trước 22:30. | **30p diễn tập vấn đáp/đọc code cấm đọc comment:** Chọn ngẫu nhiên 6 hàm (3 TV1: `ThanhToanFacade.ThucThiGiaoDichBanHang`, `DichVuDoiTra.TaoVaHoanTatDoiTra`, `HoaDon.ThemDongChiTiet`; 3 TV2/Infra: `BoPhanBoFefo.PhanBo`, `BoKiemToanChungTu.TaoTomTatKiemToan`, `DonViCongViecSql.XacNhanGiaoDich`), nói trôi chảy trong 2–3p/hàm. |
| **Sáng 31/12**<br>*(45–60p trước Tiết 5–6, 202 D7)* | **Ôn nóng (Warm-up)** — ưu tiên tuyệt đối **Code, OOP, GoF & UML từ code** | • **Mục 5.1 (12 tệp code)** + **Mục 5.6 (8 Drills)** + Tờ **Errata 1 trang** + **Mục 6 (TV2)** | • 10–12 câu OOP/Code hay sai nhất | 15p Active Recall: nhẩm **5 GoF + 6 quan hệ UML từ code + 3 tên lớp TV2 lệch tên file + con số vàng**. Dừng ôn trước giờ thi 30 phút. | **Quét trí nhớ 12 tệp code (Mục 5.1) + 8 Code-Reading Drills (Mục 5.6)** — không mở IDE, chỉ bật ra bất biến, State Guard, thứ tự Commit/Event & ngoại lệ ném ra. |

### Tiêu chí ĐẠT cho 2 buổi thi thử không tài liệu (tỷ trọng ≥ 70% OOP & Đọc code)

| Buổi | Cấu trúc & Thời lượng | Phân bổ giờ | Tiêu chí ĐẠT | Nếu chưa đạt |
| :--- | :--- | :--- | :--- | :--- |
| **Thi thử #1** *(28/12)* | **50p** — 30 câu (**≥ 21 câu = 70% OOP/SOLID/GoF & đọc code**) + làm nóng 2 bài trong Mục 5.6 | 30s/câu khoanh + 2–2.5p/câu viết giải thích | • TN: **≥ 24/30 (80%)**<br>• Giải thích: **≥ 8/10** nêu đúng tên lớp/hàm/dòng code thật<br>• Câu TV2: **≥ 7/10** | Sáng 29/12 mở lại đúng file code TV2/OOP tương ứng câu sai; viết tay lại 3 câu giải thích. |
| **Thi thử #2** *(30/12)* | **60p** — 40 câu (**28 câu = 70% OOP/SOLID/GoF/ACID/Code** + 12 câu Phân tích/CSDL/Test), giải thích **tất cả** | ~1.25p/câu + **10p cuối** soát tên lớp & bài bỏ trống | • TN: **≥ 34/40 (85%)**<br>• Giải thích: **≥ 80%** đủ 3 vế<br>• 0 nhầm GoF/Repository, 0 nhầm quan hệ UML, 0 nhầm TV1↔TV2 | Chiều 30/12 chỉ vá đúng mục sai vào **Errata 1 trang**, không nhồi lại toàn bộ code. |

---

## 4. Sổ tay Trí nhớ Đóng-sách (4 Trụ cột khớp 100% mã nguồn)

### Trụ cột 1 — Phân tích, BFD, Use Case, ERD 3NF & `Δ/W`
- **4W + 1H:** Nhà thuốc bán lẻ chuẩn GPP (Thông tư `02/2018/TT-BYT`, lưu hồ sơ ≥ 2 năm, cận hạn `30/60/90` ngày); 3 vai trò (`QuanTriVien`, `ThuKho`, `DuocSi`); 1 server `.NET 8 (:5000)` + `React 19` (`wwwroot` / `:5173`) + `SQL Server 3NF`.
- **4 Biểu mẫu gốc:** `BM01` Phiếu nhập (`DonGiaNhap`, `SoLo`, `NSX`, `HSD`) · `BM02` Hóa đơn POS (`DonGiaBanLichSu`, `GiaVonLichSu`, lô FEFO) · `BM03` Đơn thuốc Rx (`LaThuocKeDon`, `GhiChuDiUng`) · `BM04` Kiểm kê / Xuất hủy (duyệt 2 cấp `BR04`).
- **BFD (`6` nhánh, `21` chức năng lá):**
  - `F1` Quản trị Hệ thống (`4` lá, Shared/TV1) · `F2` Danh mục (`4` lá, TV2+TV1) · `F3` Kho thuốc (`4` lá, TV2) · `F4` Bán thuốc (`3` lá, TV1) · `F5` Báo cáo Kho (`2` lá: `BC01–BC02`, TV2) · `F6` Báo cáo Doanh thu & Tổng hợp (`4` lá: `BC03`, `BC04`, `BC05` liên PH, Dashboard SSE).
- **Use Case (`12` UC):** `7` nội bộ (`UC01–06`, `UC10`) + **`4` liên phân hệ `TV1↔TV2`**: **`UC07`** Bán POS, **`UC08`** Hủy HĐ ≤24h, **`UC09`** Đổi/Trả 7 ngày, **`UC11`** Báo cáo `BC01–BC05` (`BC05` chỉ `QuanTriVien`) + **`UC12`** Cảnh báo Realtime SSE.
- **DFD Level 0:** `5` tác nhân ngoài (`QuanTriVien`, `ThuKho`, `DuocSi`, `NhaCungCap`, `KhachHang`), `6` tiến trình (`1.0–6.0`), `5` kho dữ liệu (`D1–D5`).
- **CSDL 3NF (`17` bảng, `28` FK thực tế, `35` index thực tế):**
  - **6 bảng danh mục (`6/17 = 35.3% ≤ 40%`):** `NguoiDung`, `NhaCungCap`, `Thuoc`, `QuyDoiDonViThuoc`, `KhachHang`, `KhuyenMai`.
  - **11 bảng nghiệp vụ/hệ thống:** `MaTranPhanQuyen`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietPhieuXuatHuy`, `PhieuThanhToanCongNo`, `HoaDon`, `ChiTietHoaDon`, `PhieuDoiTra`, `ChiTietPhieuDoiTra`.
  - **4 bảng trung gian `n–n` lưu snapshot lịch sử:** `ChiTietPhieuNhap` (`DonGiaNhap`), `ChiTietPhieuXuatHuy` (`GiaVonLichSu`), `ChiTietHoaDon` (`DonGiaBanLichSu`, `GiaVonLichSu`), `ChiTietPhieuDoiTra` (`DonGiaHoanLichSu`, `HoanTonVeKho`).
  - **5 Cross-FK `TV1 → TV2`:** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdThuoc`, `ChiTietHoaDon.IdLoThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`.
  - **Chính sách xóa FK:** **27 FK** `ON DELETE NO ACTION` (bảo toàn lịch sử kiểm toán); duy nhất **`FK_QuyDoiDonViThuoc_Thuoc`** là `ON DELETE CASCADE`.
  - **Filtered Unique Indexes:** `IX_Thuoc_MaVach_Unique (WHERE MaVach IS NOT NULL)` & `UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo (WHERE LaDonViCoSo = 1)`.
  - **`CHECK` trọng yếu:** `CK_KhachHang_HangKhopDiem`, `CK_KhuyenMai_NhatQuanPhamVi`, `CK_KhuyenMai_SoLuotKhongVuotGioiHan`, `CK_HoaDon_SoTienGiam`, `CK_HoaDon_TongThanhToan (= TamTinh - SoTienGiam)`, `CK_LoThuoc_TonKhongVuotNhap`, `CK_LoThuoc_GiaVonLichSu (> 0)` vs `CK_ChiTietHoaDon_GiaVonLichSu (>= 0)`. *(Lưu ý: `dbo.PhieuNhap` không có `CHECK SoTienDaThanhToan <= TongTienNhap` ở SQL → tầng Domain/Service chặn.)*
- **Kịch bản `Δ/W` hay hỏi:** (1) Đổi `1–n → n–n` tại biên `TV1↔TV2` tách bảng trung gian nhưng `IDichVuKho`/DTO giữ nguyên; (2) Thêm bước duyệt phiếu (`ChoDuyet` + `IdNguoiDuyet`); (3) `NO ACTION` buộc xóa mềm thay vì xóa cứng; (4) Snapshot giá không vi phạm 3NF vì là thuộc tính tại thời điểm giao dịch; (5) Loại `Nhap`/`DaHuy` (`WHERE TrangThai = 2`) khỏi `BC03`/`BC05`.

### Trụ cột 2 — 15 Quy tắc `BR01–BR15`, Máy trạng thái & RBAC

| Mã | PH | Lớp / Hàm chính | Con số biên BVA cần thuộc | Ngoại lệ chính |
| :-: | :-: | :--- | :--- | :--- |
| **BR01** | TV2 | `ChiTietPhieuNhap.KiemTraHanDungKhiNhap`, `PhieuNhap.ThemDongChiTiet` | `HanSuDung.Date <= ngayNhap.Date.AddDays(30)` bị chặn (phải **> 30 ngày**); `NSX <= ngayNhap`; `HSD > NSX` | `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR02** | TV2 | `ChiTietPhieuNhap`, `LoThuoc`, `PhieuNhap.HuyPhieu` | `DonGiaNhap > 0`, `GiaVonLichSu > 0`; `CoTheHuyPhieuNhap()`: `DangBan && SoLuongTon == SoLuongNhapBanDau` | `NgoaiLeQuyTacNghiepVu`, `NgoaiLeChuyenTrangThaiKhongHopLe` |
| **BR03** | TV2 | `BoPhanBoFefo.PhanBo`, `LoThuoc.TruTonKho`, `DaHetHanTai` | `HSD <= ngayBan` → tự chuyển `HetHan` + chặn bán; khóa cận hạn `(HSD - ngayBan).Days > soNgayKhoaCanHan`; `BoQuaKhoaCanHan` chỉ `QuanTriVien` | `NgoaiLeKhongDuTonKho` (`409`), `NgoaiLeQuyTacNghiepVu` |
| **BR04** | TV2 | `PhieuXuatHuy.DuyetPhieu`, `DichVuXuatHuy.DuyetPhieuXuatHuy` | Chỉ `QuanTriVien`; **chống tự lập tự duyệt** (`idNguoiDuyet == IdNguoiLap`); `PXH-RT-` (`TuPhieuDoiTraHangLoi`) **không trừ tồn lô lần 2** | `NgoaiLeKhongCoQuyenTruyCap` (`403`), `NgoaiLeQuyTacNghiepVu` |
| **BR05** | TV2 | `ChungTuCoSo.DamBaoTrangThai`, `LoThuoc.HoanTonKho` | Trong `IDonViCongViec`; `0 < sl <= NhapBanDau - Ton`; chặn `DaHuy`; `HetTon` → `DangBan` *(hoặc **`HetHan`** nếu quá hạn)* | `NgoaiLeChuyenTrangThaiKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR06** | TV2 | `Thuoc.DinhMucTonToiThieu`, `QuanSatTonThapObserver` | `Min >= 0`, `Max > Min`; cảnh báo khi `Ton <= Min` (`0` = `NghiemTrong`) | `NgoaiLeDuLieuKhongHopLe` |
| **BR07** | TV1 | `Thuoc.LaThuocKeDon`, `DichVuBaoCaoTongHop.LayBaoCaoDonThuoc` | `boLocRx ∈ {"RX","OTC","ALL"}`; KM `TheoThuoc` bỏ qua thuốc `LaThuocKeDon == true` | `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR08** | Liên PH | `ThanhToanFacade.HoanTatBanHang`, `HoaDon` | `0 <= Giam <= TamTinh`; `Tong = TamTinh - Giam`; `DonGiaBan > 0`; `GiaVon >= 0`; `ChiTiet.Count >= 1`; `AsReadOnly()` | `NgoaiLeQuyTacNghiepVu`, `NgoaiLeKhongDuTonKho` |
| **BR09** | Liên PH | `HoaDon.Huy`, `ThanhToanFacade.HuyHoaDon` | `HoanTat`: chỉ `QuanTriVien`, `(thoiDiemHuy - NgayLap) <= 24h` (`> 24h` chặn), không có `PhieuDoiTra` active, `LyDoHuy ≤ 300` ký tự | `NgoaiLeKhongCoQuyenTruyCap`, `NgoaiLeChuyenTrangThaiKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR10** | TV1 | `KhachHang.TinhHang`, `GiamGiaHangThanhVienStrategy` | `1 điểm / 10.000đ` (`Floor`); `<100` `CoBan` (0%), `100–499` `Bac` (3%), `500–999` `Vang` (5%), `>=1000` `VIP` (8%); đổi điểm `1.000đ/điểm`, trần `50%` | `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR11** | TV1 | `KhachHang.GhiChuDiUng`, `DoiTuongNguoiCoSo` | `GioiTinh ∈ {1,2,3}`; SĐT `8–15` chữ số | `NgoaiLeDuLieuKhongHopLe` |
| **BR12** | TV2 | `LoThuoc.CanHanTai`, `QuanSatCanHanObserver` | Ngưỡng mặc định `30 ngày`: `ngay < HSD <= ngay + 30` | `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeQuyTacNghiepVu` |
| **BR13** | TV2 | `PhieuThanhToanCongNo`, `DichVuCongNoNcc` | `0 < SoTien <= CongNoHienTai`; NCC `DangHoatDong`; hủy `HoanTat`: chỉ `QuanTriVien` & `.TotalHours <= 24` | `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeQuyTacNghiepVu`, `NgoaiLeKhongCoQuyenTruyCap` |
| **BR14** | TV1 | `KhuyenMai`, `GiamGiaDonLonStrategy`, `BoApDungGiamGiaThanhToan` | `BULK_ORDER`: `>= 1.000.000đ`, giảm `5%`, trần `200.000đ`; `PhanTram ∈ (0,100]`; đoạn đóng `[BatDau, KetThuc]`; **chỉ 1 chế độ giảm giá/HĐ** | `NgoaiLeQuyTacNghiepVu` |
| **BR15** | Liên PH | `PhieuDoiTra`, `DichVuDoiTra`, `LoThuoc.TruNguocTonDaHoan` | `(NgayLap.Date - ngayGoc.Date).Days <= 7` (ngày 7 OK, ngày 8 chặn); hủy `<= 24h` (`QuanTriVien`); `DuocPhepDoiTra == true`; `SLTra <= daMua - daTra` | `NgoaiLeQuyTacNghiepVu`, `NgoaiLeKhongCoQuyenTruyCap`, `NgoaiLeKhongDuTonKho` |

- **2 Máy trạng thái:**
  - `ChungTuCoSo` (`TrangThaiChungTu`): `Nhap (1) → HoanTat (2) → DaHuy (3)` hoặc `Nhap → DaHuy`. Bảo vệ bằng **`DamBaoTrangThai`** → ném `NgoaiLeChuyenTrangThaiKhongHopLe` (`422`). Riêng `PhieuXuatHuy` chỉ hủy được từ `Nhap`.
  - `LoThuoc` (`TrangThaiLoThuoc`): `DangBan (1)`, `HetTon (2)`, `HetHan (3)`, `DaHuy (4)`. **`DaHuy` là trạng thái kết thúc** (chặn vĩnh viễn mọi thao tác). `DangBan → HetTon` khi tồn `= 0`; `HetTon → DangBan` khi hoàn còn hạn, hoặc **`HetTon → HetHan`** khi hoàn đã quá hạn.
- **RBAC 2 lớp:**
  - Web: `BoLocMaTranPhanQuyenFilter` kiểm tra `[ChucNangPhanQuyen]` & `DichVuMaTranPhanQuyen` (`KhoaQuanTriVien: true` khóa `users`/`permissions`).
  - BLL: `KiemTraVaiTro` dùng `AsyncLocal` phạm vi động; khi **`chiQuanTriVien == true` thì bỏ qua hoàn toàn phạm vi động** → chống leo thang quyền và chống vượt UI (`403`).

### Trụ cột 3 — Kiến trúc 3 tầng (7 `.csproj`), 6 Quan hệ UML, OOP/SOLID & 5 Mẫu GoF
- **Đồ thị phụ thuộc 7 `.csproj` (DAG, `0` vòng, `0` SQL/UI trong lõi):**
  - `NhaThuoc.DungChung` ← không phụ thuộc gì.
  - `NhaThuoc.KhoThuoc` (TV2, có `InternalsVisibleTo("NhaThuoc.HaTang")`) ← chỉ `DungChung`.
  - `NhaThuoc.BanHang` (TV1) ← chỉ `DungChung` (**0** tham chiếu `KhoThuoc`).
  - `NhaThuoc.HaTang` ← `DungChung`, `KhoThuoc`, `BanHang` (`14` Repo `*Sql.cs`, `DonViCongViecSql`, `BoBamMatKhauPbkdf2`, `BoXuatExcel`, `BoXuatPdf`).
  - `NhaThuoc.WebApi` (Composition Root: `CauHinhPhuThuoc.cs`) ← cả 4 project trên.
  - `NhaThuoc.KiemThuDonVi` ← `DungChung`, `KhoThuoc`, `BanHang` + `Moq` (**0** `HaTang`).
  - `NhaThuoc.KiemThuTichHop` ← `DungChung`, `KhoThuoc`, `BanHang`, `HaTang`.
- **6 Quan hệ UML chuẩn:** `Generalization (<|--)` (`ChungTuCoSo`, `DoiTuongNguoiCoSo`) · `Realization (<|..)` (`IDichVuKho <|.. DichVuKho`, `IDonViCongViec, IDangKySauCommit <|.. DonViCongViecSql`) · `Composition (*--)` (`HoaDon *-- ChiTietHoaDon`, `PhieuNhap *-- ChiTietPhieuNhap`) · `Aggregation (o--)` (`BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy`, `NhaMayXuatBaoCaoFactory o-- IBoXuatBaoCao`, `TrucSuKienNhaThuoc o-- IBoQuanSatSuKien<T>`) · `Association (-->)` (`Thuoc --> LoThuoc`, `KhachHang --> HoaDon` trong `04_UML_Class_Diagram.md`) · `Dependency (..>)` (`NguoiDung ..> IBoBamMatKhau`, `BoKiemToanChungTu ..> ChungTuCoSo`).
- **Cross-Module LSP:** `BoKiemToanChungTu.TaoTomTatKiemToan(IEnumerable<ChungTuCoSo>)` duyệt đa hình cả 5 chứng từ TV1+TV2 (`0` `is`/`as`/cast); **chỉ gọi `KiemTraBatBienNghiepVu()` khi `TrangThai == HoanTat`**. Cây thứ hai: `DoiTuongNguoiCoSo` (`NguoiDung`, `NhaCungCap`, `KhachHang`).
- **SOLID:** **S** (`BoKiemTraHopLeThanhToan`, `BoApDungGiamGiaThanhToan`, `BoPhanBoFefo`) · **O** (2 điểm Live OCP: Strategy & Factory) · **L** (`ChungTuCoSo`, `DoiTuongNguoiCoSo`) · **I** (`IDichVuKho` vs `IDichVuTruyVanKho`; `IDonViCongViec` vs `IDangKySauCommit`) · **D** (`CauHinhPhuThuoc.cs`).
- **5 Mẫu GoF đủ 3 nhóm:**

| Nhóm | Mẫu | Lớp thật | Live OCP (0 sửa cũ) | Đánh đổi (`W`) thật trong code |
| :--- | :--- | :--- | :--- | :--- |
| **Creational** | **Factory Method** | `NhaMayXuatBaoCaoFactory` → `IBoXuatBaoCao` (`BoXuatExcel`, `BoXuatPdf`) | Thêm `BoXuatCsv : IBoXuatBaoCao` + `DangKy(...)` | Indexer `_soDangKy[ma] = ...` **âm thầm ghi đè** khi trùng mã; gọi thử `boTao()` để lấy metadata. |
| **Creational** | **Builder** *(tĩnh)* | `BoTaoChuoiVietQrBuilder` → `KetQuaChuoiVietQr` | Thêm thẻ TLV trong `TaoChuoi` | Là **`static TaoChuoi(...)`** (7 tham số, không fluent instance `WithXxx().Build()`), dễ phình tham số. |
| **Structural** | **Facade** | `ThanhToanFacade` (điều phối `UC07`/`UC08`) | Đổi cài đặt `IDichVuKho` / thêm Strategy | Constructor **11 tham số** (8 bắt buộc, 3 tùy chọn); phụ thuộc concrete `BoChonChienLuocGiamGia`. |
| **Behavioral** | **Strategy** | `IChienLuocGiamGiaStrategy` (4 lớp: `KhongGiamGia`, `GiamGiaHangThanhVien`, `GiamGiaDonLon`, `GiamGiaKhuyenMai`) + `BoChonChienLuocGiamGia` | Thêm `HolidayDiscountStrategy` + đăng ký DI (`TryAdd` ném `400` nếu trùng mã!) | Interface có default members riêng cho CTKM; tăng số lớp nhỏ. |
| **Behavioral** | **Observer** | `TrucSuKienNhaThuoc` + 3 observers (`QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver`) | Đăng ký observer mới qua `DangKy(...)` | Luồng gián tiếp khó debug; nguy cơ memory leak nếu quên `HuyDangKy`/`Dispose`; `try/catch` + `Trace.TraceError` cô lập lỗi nhưng dễ che bug; `DichVuKho.cs:369` fallback phát sớm nếu UoW không cài `IDangKySauCommit`. |

### Trụ cột 4 — ACID, Bảo mật, Ngoại lệ, 85/85 Test & Mutation Check
- **ACID (`DonViCongViecSql` cài `IDonViCongViec` + `IDangKySauCommit`):** 1 `SqlConnection` + 1 `SqlTransaction` truyền xuyên các repo qua `TroGiupKhoSql.ThucThiVoiKetNoi`. `XacNhanGiaoDich()` Commit xong (`daXacNhan = true`), `finally` luôn dọn `_cacHanhDongSauCommit.Clear()` & `Dispose()`, **sau `finally` mới chạy danh sách hậu-commit**. Nếu Commit nổ `SqlException`, `daXacNhan == false` → không phát sự kiện nào. `HoanTacGiaoDich()` Rollback + xóa sạch hàng đợi.
- **Bảo mật & Ngoại lệ:**
  - `BoBamMatKhauPbkdf2`: **`PBKDF2-SHA256`**, salt **`16 bytes`**, hash **`32 bytes`**, mặc định **`100_000` vòng** (`10k–1M`), so sánh hằng thời gian **`CryptographicOperations.FixedTimeEquals`**.
  - **14/14 Repo SQL** Parameterized 100% (`0` nối chuỗi/nội suy SQL). **0** `catch {}` rỗng (chỉ 2 khối kỹ thuật có chủ đích: `TrucSuKienNhaThuoc.cs:79` log `Trace.TraceError` & `CoSoDuLieuKiemThuBanHang.cs:347` `ClearAllPools`).
  - **`BoXuLyNgoaiLeNghiepVuMiddleware` (0 lộ stack trace):** `NgoaiLeDuLieuKhongHopLe` → **`400`** · `NgoaiLeKhongCoQuyenTruyCap` → **`403`** · `NgoaiLeKhongDuTonKho` → **`409`** · `NgoaiLeChuyenTrangThaiKhongHopLe` & `NgoaiLeQuyTacNghiepVu` → **`422`** · `NgoaiLeTruyCapDuLieu` & lỗi hệ thống → **`500`** (ẩn chi tiết SQL).
- **85/85 Kiểm thử tự động (`0` Failed, `0` Skipped):**
  - **68 Unit Test Headless** (`Moq`, `~1s`, `0` DB/Infra): **30** `[TV1]` + **35** `[TV2]` + **3** `[Shared]`.
  - **17 Integration Test SQL thật** (`8` `[TV1↔TV2]` + `7` `[TV2]` + `2` `[Shared]`), đủ **4 nhóm bắt buộc**: (1) Luồng liên PH (`IT01–03, 13–15`), (2) Rollback tiêm lỗi (`IT04–06, 11, 13, 15`), (3) Báo cáo khớp tính tay (`IT07, 08, 12, 14` — loại `Nhap`/`DaHuy`), (4) RBAC 3 vai trò vượt UI (`IT09–11, 13, 16, 17`).
  - **5 Test Quality Gates:** `G1` truy vết `A↔TC↔B`, `G2` `AAA`/`F.I.R.S.T.`, `G3` Assert thực chất (`decimal`, 0 `[Ignore]`), `G4` cô lập Mock chéo 2 chiều, `G5` diệt đột biến (*Mutation Check*).
  - **Đối chứng số liệu seed (`01/09–01/12/2026`, `WHERE TrangThai = 2`):** `BC01` `104` lô / `5,591` ĐVT / vốn `392,805,375đ` · `BC02` nhập `394,273,125đ` / trả `35,000,000đ` / nợ `359,273,125đ` · `BC03` `7` HĐ, DT thuần `1,305,000đ`, LN gộp `287,250đ` · `BC04` Rx `13.73%` / OTC `86.27%` · `BC05` (gồm xuất hủy `450,000đ`) LN gộp `-162,750đ` (`-12.47%`).
  - **Bảng Mutation Check nhanh:**
    - `>= → >` (tồn/HSD/công nợ/24h/7d/30d) → `UT-01..04, 12, 13, 16, 27, 28, 39, 59` FAIL.
    - Tắt `HoanTacGiaoDich()` / lỗi qua Decorator **`KhoKhachHangGiaLapLoi`** → `UT-47, 60, 61`, **`IT04, IT06, IT13, IT15`** FAIL.
    - Lỗi công nợ qua `KhoNhaCungCapGiaLapLoi` → **`IT05, IT11`** FAIL.
    - Dời `PhatSuKien` lên trước Commit → `UT-24`, **`IT04, IT06, IT13`** FAIL.
    - Bỏ `KiemTraVaiTro` → `UT-28, 29, 50, 55, 64–68`, **`IT09–11, IT13`** FAIL.
    - Bỏ `WHERE TrangThai = 2` ở `BC01–BC05` → `UT-35`, **`IT07, IT08, IT12, IT14`** FAIL.

---

## 5. Chương trình Thực chiến HIỂU CODE (`B→A`, Call Stack, Live OCP & Fault-Injection)

> Mục tiêu: đáp ứng trực tiếp yêu cầu **hiểu sâu mã nguồn thật** của TS. Trần Ngọc Thăng — giải thích được bất kỳ dòng code cốt lõi nào **không đọc comment**, vững cả đề trắc nghiệm có trích đoạn C# lẫn vòng kiểm định sống (Trục II — 60%).

### 5.1. Bản đồ 12 tệp code "Phải thuộc lòng luồng chạy"

| # | Tệp & Dòng trọng tâm | Phân hệ | Hàm cốt lõi | Câu hỏi thầy hay chỉ thẳng vào code & cách trả lời |
| :-: | :--- | :-: | :--- | :--- |
| **1** | [`ThanhToanFacade.cs`](../src/NhaThuoc.BanHang/MauThietKe/ThanhToanFacade.cs) (`L27, L62, L80, L117, L191, L263`) | TV1 | `HoanTatBanHang`, `HuyHoaDon`, `ThucThiGiaoDichBanHang`, `PhanBoVaThemDongHoaDon`, `ThucThiCapNhatHuyTrongGiaoDich` | *“Vì sao `PhatSuKien` đặt ngoài `ThucThiGiaoDichBanHang`?”* → Để chỉ phát sau khi `XacNhanGiaoDich()` thành công, tránh sự kiện ma nếu rollback. *“Nhược điểm?”* → Constructor 11 tham số, giữ concrete `BoChonChienLuocGiamGia`. |
| **2** | [`HoaDon.cs`](../src/NhaThuoc.BanHang/MienNghiepVu/HoaDon.cs) (`L16, L29, L111, L133, L160, L173`) | TV1 | `_danhSachChiTiet`, `ChiTiet`, `ThemDongChiTiet`, `XoaDongChiTiet`, `GanKhachHang`, `DoiPhuongThucThanhToan` | *“Nếu đổi `ChiTiet` sang `public List<ChiTietHoaDon>` thì hỏng gì?”* → Code ngoài gọi `.Add()`/`.Clear()` phá bất biến `TongThanhToan == TamTinh - SoTienGiam` (`BR08`) và lọt sửa hóa đơn đã `HoanTat`. |
| **3** | [`DichVuDoiTra.cs`](../src/NhaThuoc.BanHang/DichVu/DichVuDoiTra.cs) (`L114, L162, L214, L249`) | TV1 ↔ TV2 | `TaoVaHoanTatDoiTra`, `HuyPhieuDoiTra`, `KiemTraVaNapHoaDonGoc`, `TaoCacDongDoiTra` | *“Hàng lỗi đổi trả có cộng lại vào tồn bán lẻ không?”* → Không; chỉ hàng nguyên vẹn gọi `HoanTonLoThuoc`, hàng lỗi sinh phiếu xuất hủy `PXH-RT-` (`TuPhieuDoiTraHangLoi == true`). |
| **4** | [`TrucSuKienNhaThuoc.cs`](../src/NhaThuoc.BanHang/MauThietKe/TrucSuKienNhaThuoc.cs) (`L12–L15, L35, L55, L88`) | Cầu nối | `DangKy`, `HuyDangKy`, `PhatSuKien`, `LaySoNguoiDangKy` | *“1 Observer lỗi có rollback DB không? Đa luồng có an toàn không?”* → Có `_khoaDongBo` (`lock`) và `try/catch` + `Trace.TraceError` cô lập lỗi; trade-off là có thể che bug im lặng và leak nếu quên `HuyDangKy`. |
| **5** | [`BoChonChienLuocGiamGia.cs`](../src/NhaThuoc.BanHang/MauThietKe/BoChonChienLuocGiamGia.cs) (`L19, L72, L102, L151`) | TV1 | `LayTatCaChienLuocKemKhuyenMai`, `ChonChienLuoc`, `ThuChonChienLuocKhuyenMai` | *“Đăng ký trùng `Ma` chiến lược thì sao?”* → `TryAdd` thất bại sẽ ném `NgoaiLeDuLieuKhongHopLe` ngay lúc khởi tạo; khác với Factory dùng indexer ghi đè. |
| **6** | [`LoThuoc.cs`](../src/NhaThuoc.KhoThuoc/MienNghiepVu/LoThuoc.cs) (`L88, L90, L103, L110, L117, L165`) | TV2 | `DaHetHanTai`, `CanHanTai`, `DuocPhepBanTai`, `CoTheHuyPhieuNhap`, `TruTonKho`, `HoanTonKho` | *“So sánh `>` vs `>=` ở `DaHetHanTai`?”* → `HanSuDung.Date <= ngayThamChieu.Date` (đúng ngày hết hạn đã không được bán); `HoanTonKho` khi `HetTon` mà quá hạn sẽ sang `HetHan`, không về `DangBan`. |
| **7** | [`BoPhanBoFefo.cs`](../src/NhaThuoc.KhoThuoc/DichVu/BoPhanBoFefo.cs) (`L13`) | TV2 | `PhanBo` | *“Thiếu 1 đơn vị ở lô thứ 2 thì lô thứ 1 có bị trừ trước không?”* → Không mutate lô nào khi tổng tồn khả dụng không đủ (`UT-13`); ném `NgoaiLeKhongDuTonKho` (`409`). |
| **8** | [`DichVuKho.cs`](../src/NhaThuoc.KhoThuoc/DichVu/DichVuKho.cs) (`L47–L54, L115, L153, L190, L221`) | TV2 | `PhanBoVaTruKhoFefo`, `HoanTonLoThuoc`, `TruTonLoCuThe`, `PhatBanChupChoDanhSachThuoc` + `PhatBanChupTonKho` (`L369`) | *“Vì sao dùng `if (donViCongViec is IDangKySauCommit ...)`?”* → Nếu `DonViCongViecSql` đang mở giao dịch thì hoãn phát sự kiện sau Commit; nếu UoW mock không cài `IDangKySauCommit` thì phát ngay (`UT-21` vs `UT-24`). |
| **9** | [`BoKiemToanChungTu.cs`](../src/NhaThuoc.KhoThuoc/DichVu/BoKiemToanChungTu.cs) (`L26`) & [`NhaMayXuatBaoCaoFactory.cs`](../src/NhaThuoc.KhoThuoc/MauThietKe/NhaMayXuatBaoCaoFactory.cs) (`L18, L34–L48, L76`) | TV2 / Liên PH | `TaoTomTatKiemToan`; `DangKy`, `TaoBoXuat` | *“Chứng minh Cross-Module LSP?”* → `TaoTomTatKiemToan` duyệt `IEnumerable<ChungTuCoSo>` với `0` `is`/`as`/cast, chỉ gọi `KiemTraBatBienNghiepVu()` khi `HoanTat`. *“Live OCP xuất CSV?”* → Gọi `DangKy(...)` tại DI (`0` sửa `TaoBoXuat`), lưu ý indexer `_soDangKy[ma]` ghi đè nếu trùng mã. |
| **10** | [`ChungTuCoSo.cs`](../src/NhaThuoc.DungChung/MienNghiepVu/ChungTuCoSo.cs) (`L29, L65, L83–L85`) & [`KiemTraVaiTro.cs`](../src/NhaThuoc.DungChung/BaoMat/KiemTraVaiTro.cs) (`L11, L17, L41, L71`) | Shared | `DamBaoTrangThai`, `TinhTongTien`, `KiemTraBatBienNghiepVu`, `LayTomTatSoCai`; `BatDauPhamViChucNangDong`, `YeuCauVaiTro` | *“Sửa ma trận RBAC động cho `ThuKho` toàn quyền `disposals` thì duyệt xuất hủy được không?”* → Không; `chiQuanTriVien == true` khiến `KiemTraVaiTro` bỏ qua `AsyncLocal` phạm vi động, vẫn ném `403`. |
| **11** | [`DonViCongViecSql.cs`](../src/NhaThuoc.HaTang/DuLieu/DonViCongViecSql.cs) (`L75, L96, L111, L153, L182`) | HaTang | `BatDauGiaoDich`, `DangKySauCommit`, `XacNhanGiaoDich`, `HoanTacGiaoDich`, `Dispose` | *“Commit nổ `SqlException` thì delegate hậu-commit có chạy không?”* → Không; `daXacNhan` vẫn là `false`, `finally` gọi `_cacHanhDongSauCommit.Clear()` và bọc lỗi thành `NgoaiLeTruyCapDuLieu`. |
| **12** | [`CauHinhPhuThuoc.cs`](../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs) (`L28`) & [`BoXuLyNgoaiLeNghiepVuMiddleware.cs`](../src/NhaThuoc.WebApi/TrungGian/BoXuLyNgoaiLeNghiepVuMiddleware.cs) (`L20, L32`) | WebApi | `ThemDichVuNhaThuoc`; `InvokeAsync`, `GhiPhanHoiLoiAsync` | *“Đổi SQL Server sang SQLite/InMemory sửa những đâu?”* → Đổi đăng ký tại Composition Root `CauHinhPhuThuoc.cs` (`0` sửa Domain/BLL). Middleware ánh xạ `400/403/409/422/500`, ẩn stack trace và message SQL. |

### 5.2. Phương pháp 4 bước luyện Đọc Code Cấm Đọc Comment (`B→A`)

1. **Che / bỏ qua comment:** Không nhìn XML-doc (`///`) hay chú thích dòng — chỉ đọc code thực thi *(đặc biệt hữu ích vì một số XML-doc cũ còn đảo nhãn `TV1↔TV2`)*.
2. **Đọc chữ ký & kiểu dữ liệu:** Tham số vào là Interface hay Concrete? Trả về `IReadOnlyList<T>` hay `List<T>`? Field là `private readonly` / `protected set` hay `public set`?
3. **Truy vết bất biến, State Guard & Exception:** Soi mọi câu `if (...) throw new NgoaiLe...`, đặc biệt **toán tử biên** (`<` vs `<=`, `>` vs `>=`), **thứ tự gọi hàm** (`XacNhanGiaoDich()` trước `PhatSuKien(...)`), và nhánh `if/else` (`is IDangKySauCommit`).
4. **Nối ngược về yêu cầu `BR` / sơ đồ `UML` / `ERD`:** Tự nói thành tiếng trong 2 câu: *“Đoạn này bảo vệ quy tắc `BRxx` nào, tương ứng mũi tên nào trên `SEQ`/`STATE`/`UML`, nếu xóa dòng này thì test `UT/IT` nào đỏ?”*

> **Mẹo xử lý câu trắc nghiệm có trích đoạn code C#:** Luôn kiểm tra theo thứ tự **(1) Dấu biên (`<=` vs `<`) → (2) Thứ tự Transaction & Event → (3) State Guard & `DaHuy` → (4) Kiểu ngoại lệ / HTTP status → (5) Có sửa collection trực tiếp hay `is`/`as` không.**

### 5.3. Kịch bản Thực hành Debug Call Stack xuyên phân hệ (10 phút)

Thực hiện trên Visual Studio / VS Code theo luồng **`UC07` — Bán thuốc POS (`SEQ01_BanHang_POS.pdf`)**:
1. **Đặt 3 Breakpoint vàng:**
   - **BP1:** `src/NhaThuoc.BanHang/MauThietKe/ThanhToanFacade.cs` — dòng **`L62`** (`HoanTatBanHang`) và **`L117`** (`ThucThiGiaoDichBanHang`).
   - **BP2:** `src/NhaThuoc.KhoThuoc/DichVu/DichVuKho.cs` — dòng **`L54`** (`PhanBoVaTruKhoFefo`).
   - **BP3:** `src/NhaThuoc.HaTang/DuLieu/DonViCongViecSql.cs` — dòng **`L111`** (`XacNhanGiaoDich`).
2. **Thao tác:** Lập 1 hóa đơn trên POS (chọn thuốc có ≥ 2 lô để quan sát `loop` FEFO). Khi dừng ở từng Breakpoint, mở cửa sổ **Call Stack** & **Watch** (`_danhSachChiTiet`, `_cacHanhDongSauCommit.Count`, `_giaoDich`).
3. **Thứ tự Lifelines bắt buộc đọc mượt không nhìn sơ đồ:**  
   `Controller → ThanhToanFacade → IDichVuKho / DichVuKho → BoPhanBoFefo → LoThuoc → Kho*Sql → DonViCongViecSql → TrucSuKienNhaThuoc`

### 5.4. Kịch bản Thực hành Live OCP tắt AI (≤ 3 phút/bài, 0 sửa lớp cũ)

> Tắt hoàn toàn Copilot/AI trước khi bấm giờ. Mục tiêu: **0 dòng sửa trong lớp Context/Service cũ**, biên dịch xanh và hoàn nguyên sạch repo sau khi luyện.

- **Bài 1 — TV1 (`Strategy`):** Tạo lớp tạm `HolidayDiscountStrategy : IChienLuocGiamGiaStrategy` (`Ma => "HOLIDAY15"`, giảm 15% `TamTinh`), đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (`L28`). Không đụng `ThanhToanFacade.cs` hay `BoChonChienLuocGiamGia.cs`. Chạy `dotnet build QuanLyNhaThuoc.sln` & `dotnet test QuanLyNhaThuoc.sln`.
- **Bài 2 — TV2 (`Factory Method`):** Tạo lớp tạm `BoXuatCsv : IBoXuatBaoCao` (`MaDinhDang => "CSV"`), gọi đăng ký vào `NhaMayXuatBaoCaoFactory` tại `CauHinhPhuThuoc.cs` (`L28`). Không đụng `BaoCaoController` hay `NhaMayXuatBaoCaoFactory.cs`. Chạy `dotnet build QuanLyNhaThuoc.sln` & `dotnet test QuanLyNhaThuoc.sln`.
- **Dọn dẹp bắt buộc sau khi luyện:** Xóa 2 tệp nháp vừa tạo và chạy `git checkout -- .` rồi `git status --short` để giữ repo sạch 100%.

### 5.5. Kịch bản Thực hành Live Fault-Injection / Mutation Check

Tự sửa tạm **1 dòng mỗi lần**, chạy lệnh test tương ứng để tự mắt thấy **FAIL đỏ**, đọc thông báo lỗi, rồi **hoàn nguyên ngay**:

| # | Phép tiêm lỗi (chọn 1 lỗi/lần) | Lệnh PowerShell chạy nhanh | Kết quả bắt buộc thấy |
| :-: | :--- | :--- | :--- |
| **1** | Đổi biên `<=` → `<` trong `LoThuoc.cs` (`L88` `DaHetHanTai` hoặc điều kiện trừ tồn tại `L117`) | `dotnet test tests/NhaThuoc.KiemThuDonVi --filter "KiemThuLoThuoc"` | `UT-01..UT-04` FAIL đỏ đúng biên hạn dùng / tồn kho. |
| **2** | Tạm tắt dòng `HoanTacGiaoDich()` trong `catch` của `ThanhToanFacade.cs` | `dotnet test tests/NhaThuoc.KiemThuDonVi --filter "KiemThuThanhToanFacade"` | `UT-47` (`UT20`) FAIL đỏ vì `Verify` đòi `HoanTacGiaoDich()` gọi đúng `Times.Once`. |
| **3** | Tạm bỏ kiểm tra `KiemTraVaiTro.YeuCauVaiTro(...)` trong 1 Service quản trị | `dotnet test tests/NhaThuoc.KiemThuDonVi --filter "KiemThuKiemTraVaiTro\|KiemThuBaoCaoBanHangTheoDon"` | Ca RBAC (`UT-55`, `UT-64..68`) FAIL đỏ do không ném `NgoaiLeKhongCoQuyenTruyCap`. |
| **4** | *(Nếu máy bật SQL Server)* Đổi `TrangThai = 2` trong truy vấn báo cáo | `dotnet test tests/NhaThuoc.KiemThuTichHop --filter "IT07\|IT08"` | Báo cáo lệch số liệu tính tay (`BC01–BC05`), FAIL đỏ ngay. |

**Lệnh khôi phục bắt buộc sau khi luyện Fault-Injection:**
```powershell
git checkout -- .
dotnet test QuanLyNhaThuoc.sln
```
Đảm bảo working tree sạch và kết quả trở lại **`85/85 PASS`**.

### 5.6. Bộ 8 Bài tập "Đọc Trích Đoạn Code C# & Phán Đoán OOP" (Code-Reading Drills)

> Tự đọc code, **trả lời thành tiếng hoặc viết ra giấy 2–3 câu cho mỗi câu hỏi** rồi mới mở `<details>` để đối chiếu. Đây là dạng câu hỏi sát nhất với phong cách hỏi *“hiểu code + hướng đối tượng”* của TS. Trần Ngọc Thăng.

#### Drill #1 — Encapsulation & Bất biến (`HoaDon.cs:L16, L29, L111`)
```csharp
private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();
public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();
```
1. Đây là quan hệ UML gì với `ChiTietHoaDon`, và vì sao `HoaDon` không khai báo `public List<ChiTietHoaDon> ChiTiet { get; set; }`?
2. Nếu một dòng code ngoài gọi `((List<ChiTietHoaDon>)hoaDon.ChiTiet).Add(...)` hoặc cố sửa hóa đơn đã `HoanTat` thì điều gì xảy ra?

#### Drill #2 — Cross-Module LSP (`BoKiemToanChungTu.cs:L26` & `ChungTuCoSo.cs:L83–L85`)
```csharp
foreach (ChungTuCoSo chungTu in cacChungTu)
{
    if (chungTu.TrangThai == TrangThaiChungTu.HoanTat)
        chungTu.KiemTraBatBienNghiepVu();

    TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
    decimal soTien = chungTu.TinhTongTien();
    ...
}
```
1. Vì sao đoạn code này chứng minh **Cross-Module LSP** giữa `NhaThuoc.KhoThuoc` và `NhaThuoc.BanHang`?
2. Nếu 1 lớp con mới (giả sử `PhieuTamUng : ChungTuCoSo`) ghi đè `TinhTongTien()` để luôn `throw new NotImplementedException()`, nó vi phạm nguyên lý nào và phá hỏng lời gọi nào ở trên?

#### Drill #3 — State Guard & Biên BVA (`LoThuoc.cs:L88, L117, L165`)
```csharp
public bool DaHetHanTai(DateTime ngayThamChieu) => HanSuDung.Date <= ngayThamChieu.Date;
...
if (DaHetHanTai(ngayBan)) {
    TrangThai = TrangThaiLoThuoc.HetHan;
    DanhDauCapNhat(thoiDiemHienTai);
    throw new NgoaiLeQuyTacNghiepVu(...);
}
...
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0) {
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan
        : TrangThaiLoThuoc.DangBan;
}
```
1. Giả sử lô đang `DangBan`, `SoLuongTon = 10`, `HanSuDung = 25/12/2026`. Chạy tay kết quả khi gọi `TruTonKho(10, ngayBan: 24/12/2026)` rồi sau đó gọi `HoanTonKho(3, thoiDiemHienTai: 25/12/2026)`?
2. Vì sao trong `TruTonKho`, `TrangThai` vẫn bị đổi sang `HetHan` trước khi `throw`? Có rủi ro gì nếu tầng gọi không rollback DB khi bắt ngoại lệ?

#### Drill #4 — ISP & DIP (`DichVuKho.cs:L369`, `IDichVuKho` vs `IDichVuTruyVanKho`)
```csharp
if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
{
    dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
}
else
{
    _trucSuKien.PhatSuKien(suKienTonKho);
}
```
1. Tách `IDangKySauCommit` khỏi `IDonViCongViec` (cũng như tách `IDichVuTruyVanKho` khỏi `IDichVuKho`) thể hiện nguyên lý SOLID nào?
2. So sánh hành vi dòng `if/else` trên khi chạy **thật** với `DonViCongViecSql` vs khi chạy **Unit Test** `UT-21` (`Mock<IDonViCongViec>`) và `UT-24` (`DonViCongViecGiaSauCommit`).

#### Drill #5 — OCP & GoF Strategy vs Factory (`BoChonChienLuocGiamGia.cs` vs `NhaMayXuatBaoCaoFactory.cs`)
1. Để thêm biến thể mới (`HolidayDiscountStrategy` hoặc `BoXuatCsv`), bạn **phải** sửa những lớp nào và **không được** sửa những lớp nào?
2. Hai bộ đăng ký xử lý thế nào nếu lỡ đăng ký **trùng mã** (`"BULK_ORDER"` vs `"PDF"`), và đánh đổi (`W`) nào cần nêu khi phản biện?

#### Drill #6 — Observer & Cô lập lỗi (`TrucSuKienNhaThuoc.cs:L55–L85` & `ThanhToanFacade.cs:L62`)
```csharp
IBoQuanSatSuKien<TSuKien>[] banChup;
lock (_khoaDongBo) { ... banChup = danhSach.OfType<...>().ToArray(); }
foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup)
{
    try { boQuanSat.XuLy(suKienMien); }
    catch (Exception ngoaiLe) { Trace.TraceError(...); }
}
```
1. Vì sao `TrucSuKienNhaThuoc` **sao chép ra `banChup`** bên trong `lock (_khoaDongBo)` rồi mới gọi `XuLy(...)` ở **ngoài** `lock`?
2. Nêu 1 ưu điểm và 1 nhược điểm thực tế của khối `catch (Exception)` không `throw` lại ở trên; và hậu quả nếu `ThanhToanFacade` dời `PhatSuKien` lên trước `XacNhanGiaoDich()`.

#### Drill #7 — RBAC chống vượt UI & leo thang quyền (`KiemTraVaiTro.cs:L11, L41–L64`)
```csharp
bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
bool duocPhep = chiQuanTriVien
    ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien
    : (vaiTroDong is not null
        ? vaiTroDong.Contains(nguCanh.VaiTro!.Value)
        : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value));
```
1. Tại sao `CacVaiTroChucNangDong` dùng `AsyncLocal<...>` thay vì biến `static` thường trong Web API đa luồng?
2. Nếu quản trị viên sửa ma trận động cấp `"Toàn quyền"` `disposals` cho `ThuKho`, vì sao khi `ThuKho` gọi `DuyetPhieuXuatHuy` vẫn bị chặn `403`?

#### Drill #8 — GoF Decorator & ACID Atomicity (`DonViCongViecSql.cs:L111–L151` & `KhoKhachHangGiaLapLoi.cs`)
```csharp
try {
    _giaoDich.Commit();
    daXacNhan = true;
    if (_cacHanhDongSauCommit.Count > 0) danhSachCanChay.AddRange(_cacHanhDongSauCommit);
} catch (SqlException ngoaiLe) {
    throw new NgoaiLeTruyCapDuLieu(..., ngoaiLe);
} finally {
    _cacHanhDongSauCommit.Clear();
    _giaoDich.Dispose();
    _giaoDich = null;
}
if (daXacNhan) { foreach (Action hanhDong in danhSachCanChay) hanhDong(); }
```
1. `KhoKhachHangGiaLapLoi` áp dụng mẫu GoF nào để tiêm lỗi vào `IT04`/`IT06`/`IT13`/`IT15` mà không sửa `KhoKhachHangSql`?
2. Theo đoạn code trên, chuyện gì xảy ra nếu `_giaoDich.Commit()` ném `SqlException` khi trong `_cacHanhDongSauCommit` đang có 2 delegate phát sự kiện tồn kho?

<details>
<summary><b>Đáp án gợi ý — 8 Code-Reading Drills (chuẩn OOP & Code thật)</b></summary>

1. **Drill #1:** (1) Quan hệ **Composition (`*--`)** vì `HoaDon` tự khởi tạo và làm chủ vòng đời `_danhSachChiTiet`; `IReadOnlyList` (`AsReadOnly()`) bảo vệ bất biến `BR08`, không cho code ngoài tự `.Add()`/`.Clear()` làm lệch `TamTinh`/`TongThanhToan`. (2) `ReadOnlyCollection<T>` không phải `List<T>` nên cast sang `List<T>` ném `InvalidCastException`; mọi thao tác qua method của `HoaDon` đều đi qua `DamBaoTrangThai(Nhap, ...)` nên sửa hóa đơn `HoanTat` ném `NgoaiLeChuyenTrangThaiKhongHopLe` (`422`).
2. **Drill #2:** (1) `BoKiemToanChungTu` nhận `IEnumerable<ChungTuCoSo>` và xử lý đồng nhất cả 5 chứng từ xuyên 2 phân hệ (`PhieuNhap`/`PhieuXuatHuy`/`PhieuThanhToanCongNo` ở TV2 và `HoaDon`/`PhieuDoiTra` ở TV1) với **0 `is`/`as`/cast**; chỉ gọi `KiemTraBatBienNghiepVu()` khi `HoanTat`. (2) Vi phạm **LSP** (lớp con phá hợp đồng của kiểu cha); dòng `chungTu.TinhTongTien()` sẽ nổ `NotImplementedException` làm gãy toàn bộ hàm kiểm toán đa hình.
3. **Drill #3:** (1) Sau `TruTonKho(10, 24/12)`: `SoLuongTon = 0`, `TrangThai = HetTon` (vì `25/12 <= 24/12` sai). Sau `HoanTonKho(3, 25/12)`: `SoLuongTon = 3`, `DaHetHanTai(25/12)` trả `true` (`25/12 <= 25/12`) nên `TrangThai` chuyển **`HetHan`**, KHÔNG về `DangBan`. (2) Đổi trạng thái trên bộ nhớ trước khi `throw` giúp phản ánh đúng thực tế lô đã hết hạn (nếu sau đó không lưu DB thì DB vẫn giữ `DangBan` — nhất quán với nguyên tắc chỉ ghi khi hợp lệ hoặc rollback).
4. **Drill #4:** (1) **ISP** (Interface Segregation Principle): mock/UoW không cần hook hậu-commit thì không bị ép cài `IDangKySauCommit`; client chỉ đọc không bị ép phụ thuộc quyền ghi `IDichVuKho`. (2) Với `DonViCongViecSql` (cài cả 2 interface và `DangCoGiaoDich == true`) & `UT-24` (`DonViCongViecGiaSauCommit`), sự kiện được hoãn tới sau `Commit` và hủy nếu `Rollback`; với `UT-21` (`Mock<IDonViCongViec>` không cài `IDangKySauCommit`), rơi vào nhánh `else` phát ngay lập tức.
5. **Drill #5:** (1) Chỉ tạo **1 Concrete class mới** (`HolidayDiscountStrategy : IChienLuocGiamGiaStrategy` hoặc `BoXuatCsv : IBoXuatBaoCao`) và thêm 1 dòng đăng ký ở `CauHinhPhuThuoc.cs`; **0 dòng sửa** trong `ThanhToanFacade`, `BoChonChienLuocGiamGia`, `NhaMayXuatBaoCaoFactory`, `BaoCaoController` (**OCP**). (2) `BoChonChienLuocGiamGia` dùng `TryAdd` → **ném `NgoaiLeDuLieuKhongHopLe`**; `NhaMayXuatBaoCaoFactory.DangKy` dùng indexer `_soDangKy[ma] = ...` → **âm thầm ghi đè** bản cũ (đánh đổi `W`).
6. **Drill #6:** (1) Tránh **deadlock** và lỗi `InvalidOperationException` (collection bị sửa trong lúc `foreach`) nếu 1 observer gọi `DangKy`/`HuyDangKy` bên trong `XuLy(...)`. (2) Ưu điểm: 1 observer lỗi không làm hỏng các observer còn lại hay giao dịch đã commit (`UT-45`). Nhược điểm: nuốt lỗi có thể **che bug im lặng** nếu không giám sát `Trace.TraceError`. Nếu dời `PhatSuKien` lên trước `XacNhanGiaoDich()`, rollback sau đó sẽ để lại **sự kiện ma**.
7. **Drill #7:** (1) Vì Web API xử lý nhiều request đồng thời; `AsyncLocal` cô lập phạm vi quyền động **theo từng luồng thực thi async / request**, tránh rò quyền giữa người dùng A và người dùng B (điều mà `static` thường sẽ bị). (2) `DuyetPhieuXuatHuy` chỉ cho `QuanTriVien` (`chiQuanTriVien == true`), nên `KiemTraVaiTro` **bỏ qua** `vaiTroDong` để chống leo thang quyền và ném `NgoaiLeKhongCoQuyenTruyCap` (`403`).
8. **Drill #8:** (1) **Decorator** (nhóm *Structural*): bọc quanh `IKhoKhachHang` thật, chuyển tiếp các hàm khác và chỉ ném `NgoaiLeTruyCapDuLieu` ở bước cuối `CapNhatDiemVaHang` để kiểm chứng rollback xuyên phân hệ. (2) `daXacNhan` vẫn là `false`, khối `finally` gọi `_cacHanhDongSauCommit.Clear()` và `Dispose()` giao dịch, nên **0 delegate nào chạy** (không phát sự kiện ma) và `SqlException` được bọc thành `NgoaiLeTruyCapDuLieu` (`500`).

</details>

---

## 6. Bản đồ Ôn chéo TV1 → TV2 trong 15 phút

| Phút | Khối TV2 (`NhaThuoc.KhoThuoc`) | Phải bật ra ngay (không nhìn tài liệu) | Giao diện nối về TV1 (`NhaThuoc.BanHang`) |
| :---: | :--- | :--- | :--- |
| **0–3p** | **Thuốc, ĐVT, NCC & Cross-FK** | `QuyDoiDonViThuoc → Thuoc` là FK duy nhất `ON DELETE CASCADE`; 27 FK khác `NO ACTION`. **5 cross-FK TV1→TV2:** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.(IdThuoc, IdLoThuoc)`, `ChiTietPhieuDoiTra.(IdThuoc, IdLoThuoc)`. | `IDichVuTruyVanKho` (chỉ đọc — **ISP**). |
| **3–7p** | **`LoThuoc` & `BoPhanBoFefo` (`BR03`)** | Sắp xếp `FEFO` (`HanSuDung`, `Id`) hoặc `FIFO`; khóa cận hạn `soNgayKhoaCanHan`; quá hạn tự chuyển `HetHan` + ném `NgoaiLeQuyTacNghiepVu`; tồn `= 0` → `HetTon`; hoàn từ `HetTon` khi quá hạn → `HetHan`; `CoTheHuyPhieuNhap()` đòi `DangBan && Ton == NhapBanDau`. | `IDichVuKho` (ghi — **DIP**) được `ThanhToanFacade` & `DichVuDoiTra` tiêm vào constructor. |
| **7–10p** | **3 Dịch vụ TV2 *(lệch tên file!)*** | **`DichVuNhapKho`** (`DichVuNhapHang.cs`) · **`DichVuXuatHuy`** (`DichVuXuatHuyKho.cs` + `.KiemKe.cs`, `BR04` chỉ `QuanTriVien`, chống tự duyệt, `PXH-RT-` không trừ tồn lần 2) · **`DichVuCongNoNcc`** (`DichVuThanhToanCongNo.cs`, `BR13`, hủy ≤ 24h). | Chung `IDonViCongViec`, `KiemTraVaiTro`, `ChungTuCoSo`. |
| **10–13p** | **Factory & Observers** | `NhaMayXuatBaoCaoFactory` (`_soDangKy`, indexer ghi đè nếu trùng mã!); Live OCP thêm `BoXuatCsv : IBoXuatBaoCao`. 2 observer TV2: `QuanSatTonThapObserver`, `QuanSatCanHanObserver`. | TV1 phát `SuKienHoaDonHoanTat`/`DaHuy` **sau Commit** qua `ITrucSuKienNhaThuoc`. |
| **13–15p** | **`BC01–BC02` & `BoKiemToanChungTu`** | `BC01` tồn & cận hạn, `BC02` nhập & công nợ NCC (`WHERE TrangThai = 2`). `BoKiemToanChungTu.TaoTomTatKiemToan` chạy đa hình `0` cast (`KiemTraBatBienNghiepVu` chỉ gọi khi `HoanTat`). | `BC05` (TV1) JOIN doanh thu (TV1) với `GiaVonLichSu` lô (TV2). |

---

## 7. Bộ 20 Câu Trắc Nghiệm Bẫy Nâng Cao Mới (Câu 51–70)

> Tự chọn đáp án **và tự viết giải thích ngắn 2–3 câu theo công thức Mục 2** trước khi mở `<details>` đáp án!  
> *(Không trùng với 50 câu trong [`OnTap_50_Cau_TracNghiem.md`](OnTap_50_Cau_TracNghiem.md).)*

### Phần A — Phân tích, CSDL 3NF & `Δ/W` (Câu 51–55)

#### Câu 51
Trong `Database/01_TaoLuocDo_3NF.sql` và `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql`, vì sao `dbo.Thuoc.MaVach` và `dbo.QuyDoiDonViThuoc(IdThuoc, LaDonViCoSo)` được bảo vệ bằng **filtered `UNIQUE NONCLUSTERED INDEX`** thay vì `CONSTRAINT UNIQUE` thông thường?
- **A.** Vì `CONSTRAINT UNIQUE` không chạy được trên kiểu `NVARCHAR` và `BIT`.
- **B.** Vì SQL Server cho phép nhiều dòng `MaVach = NULL` với `WHERE MaVach IS NOT NULL` (còn `UNIQUE` thường chỉ cho 1 `NULL`), và `WHERE LaDonViCoSo = 1` đảm bảo mỗi thuốc tối đa 1 đơn vị cơ sở nhưng vẫn có nhiều đơn vị quy đổi `LaDonViCoSo = 0`.
- **C.** Vì `UNIQUE INDEX` tự động bật `ON DELETE CASCADE`.
- **D.** Vì filtered index không cần cập nhật khi `INSERT`/`UPDATE`.

#### Câu 52
Trong `dbo.ChiTietHoaDon`, ràng buộc chống trùng dòng là `UQ_ChiTietHoaDon_HoaDon_LoThuoc (IdHoaDon, IdLoThuoc)` — **không** chứa `IdThuoc`. Nếu yêu cầu đổi thành: *"Trên cùng 1 hóa đơn, tách 2 dòng riêng cùng trừ từ 1 lô thuốc cho 2 đơn vị tính (1 Hộp và 2 Viên lẻ)"*, phát biểu nào **ĐÚNG**?
- **A.** Không cần sửa gì vì `IdThuoc` không nằm trong `UNIQUE`.
- **B.** Lược đồ hiện tại sẽ **chặn** `INSERT` dòng thứ 2 vì trùng `(IdHoaDon, IdLoThuoc)` — phải gộp về đơn vị cơ sở trước khi lưu, hoặc mở rộng khóa/thêm cột đơn vị vào ràng buộc `UNIQUE`.
- **C.** SQL Server tự cộng dồn `SoLuong` khi vi phạm `UNIQUE`.
- **D.** Chỉ cần xóa `FK_ChiTietHoaDon_LoThuoc` là lưu được 2 dòng.

#### Câu 53
So sánh ràng buộc `CHECK` trên các cột tiền lịch sử trong `Database/01_TaoLuocDo_3NF.sql`, nhận định nào **CHÍNH XÁC**?
- **A.** Cả `LoThuoc.GiaVonLichSu`, `ChiTietPhieuXuatHuy.GiaVonLichSu` và `ChiTietHoaDon.GiaVonLichSu` đều bắt buộc `> 0`.
- **B.** `LoThuoc.GiaVonLichSu` và `ChiTietPhieuXuatHuy.GiaVonLichSu` bắt buộc `> 0`, nhưng `ChiTietHoaDon.GiaVonLichSu` cho phép `>= 0` (trong khi `DonGiaBanLichSu > 0`), và `HoaDon` ép `TongThanhToan = TamTinh - SoTienGiam`.
- **C.** `HoaDon.SoTienGiam` được phép lớn hơn `TamTinh` để biểu diễn hoàn tiền.
- **D.** `Thuoc.GiaNiemYet` cho phép bằng `0` để làm thuốc khuyến mãi miễn phí.

#### Câu 54
Giả sử có nhiễu loạn **Δ**: *"Một dòng sản phẩm khách trả trên `PhieuDoiTra` có thể phải hoàn về nhiều lô thuốc khác nhau (phần còn nguyên `HoanTonVeKho = 1`, phần hư hỏng `HoanTonVeKho = 0` ở lô khác)"*. Nhận định kiến trúc nào đúng nhất?
- **A.** Phải xóa toàn bộ `BoPhanBoFefo` ở TV2 và gộp TV1 + TV2 thành 1 project.
- **B.** `ChiTietPhieuDoiTra` đang khóa `UQ_ChiTietPhieuDoiTra_Phieu_Lo (IdPhieuDoiTra, IdLoThuoc)` gắn trực tiếp 1 lô và 1 cờ `HoanTonVeKho`; cần tách thêm bảng trung gian `n–n`, trong khi hợp đồng `NhaThuoc.DungChung` (`YeuCauHoanTonLo`/`KetQuaPhanBoLo`) và logic FEFO TV2 gần như không đổi.
- **C.** Chỉ cần đổi `ON DELETE NO ACTION` sang `CASCADE` là tự tách được nhiều lô.
- **D.** Nhét chuỗi `'1,2'` vào cột `IdLoThuoc INT` mà không vi phạm 1NF/3NF.

#### Câu 55
Điểm khác biệt **ĐÚNG** về cách phòng thủ ở tầng CSDL giữa `dbo.KhuyenMai` và `dbo.PhieuNhap` trong `Database/01_TaoLuocDo_3NF.sql` là gì?
- **A.** `dbo.PhieuNhap` có `CHECK (SoTienDaThanhToan <= TongTienNhap)`, còn `dbo.KhuyenMai` không kiểm giới hạn lượt dùng.
- **B.** `dbo.KhuyenMai` khóa cứng ở SQL bằng `CK_KhuyenMai_SoLuotKhongVuotGioiHan (GioiHanLuotDung IS NULL OR SoLuotDaDung <= GioiHanLuotDung)`, còn `dbo.PhieuNhap` chỉ kiểm từng cột `>= 0` ở SQL nên quy tắc không trả vượt tổng tiền phải do Domain/Service kiểm soát.
- **C.** `dbo.KhuyenMai` bắt buộc `GioiHanLuotDung NOT NULL`.
- **D.** `dbo.PhieuNhap` mặc định `TrangThai = 2` (`HoanTat`) ngay khi tạo.

### Phần B — Nghiệp vụ `BR`, State Machine & RBAC (Câu 56–60)

#### Câu 56
Xét 2 ca biên ngày (BVA) đúng tại mốc mặc định: (1) Lô thuốc nhập `01/06/2026` có `HanSuDung = 01/07/2026` (còn đúng 30 ngày); (2) Hóa đơn lập `01/06/2026` và đổi trả ngày `08/06/2026` (đúng 7 ngày). Kết quả xử lý thực tế của Domain là:
- **A.** Cả hai đều được phép.
- **B.** Cả hai đều bị chặn.
- **C.** (1) **bị chặn** (`BR01`), còn (2) **được phép** (`BR15`).
- **D.** (1) được phép (`BR01`), còn (2) bị chặn (`BR15`).

#### Câu 57
Một lô thuốc của TV2 đang `HetTon` (`SoLuongTon = 0`, `SoLuongNhapBanDau = 50`). Sau khi lô **đã quá hạn sử dụng**, hệ thống gọi `LoThuoc.HoanTonKho(5)`. Trạng thái mới của lô và kết quả nếu sau đó gọi `LoThuoc.TruNguocTonDaHoan(5)` trên một lô đã `DaHuy` lần lượt là:
- **A.** Chuyển về `DangBan`; `TruNguocTonDaHoan` trừ về 0 bình thường.
- **B.** Chuyển sang **`HetHan`** (với `SoLuongTon = 5`); `TruNguocTonDaHoan` trên lô `DaHuy` ném `NgoaiLeChuyenTrangThaiKhongHopLe`.
- **C.** `HoanTonKho` ném `NgoaiLeChuyenTrangThaiKhongHopLe` vì lô đang `HetTon`.
- **D.** Chuyển sang `DaHuy`; `TruNguocTonDaHoan` trả về `false`.

#### Câu 58
Quản trị viên sửa ma trận RBAC động, cấp `"Toàn quyền"` cho vai trò **`ThuKho`** trên chức năng `disposals`. Ngay sau đó, `ThuKho` gọi API `POST` duyệt phiếu xuất hủy (`DichVuXuatHuy.DuyetPhieuXuatHuy`). Hệ thống phản hồi thế nào?
- **A.** Duyệt thành công (`200 OK`) vì ma trận đã cấp `"Toàn quyền"`.
- **B.** Bị `BoLocMaTranPhanQuyenFilter` chặn ngay với `403`.
- **C.** `BoLocMaTranPhanQuyenFilter` cho qua nhưng `KiemTraVaiTro.YeuCauVaiTro` ở tầng BLL vẫn chặn đứng bằng `NgoaiLeKhongCoQuyenTruyCap` (`403`).
- **D.** Phát sinh `NgoaiLeTruyCapDuLieu` (`500`).

#### Câu 59
Khách trả lại 2 hộp thuốc **bị hư hỏng** (`HoanTonVeKho = false`), `DichVuDoiTra` tạo `PhieuXuatHuy` nháp mã `PXH-RT-...`. Sau đó một `QuanTriVien` (khác người lập) gọi `DichVuXuatHuy.DuyetPhieuXuatHuy(...)`. Tồn kho `LoThuoc.SoLuongTon` thay đổi ra sao?
- **A.** Giảm 2 hộp vì `XuatHuyTonKho(2)` luôn được gọi.
- **B.** Bị từ chối bằng `NgoaiLeQuyTacNghiepVu` vì Dược sĩ không được lập phiếu xuất hủy.
- **C.** **Không bị trừ tồn kho** vì `phieu.TuPhieuDoiTraHangLoi == true` khiến service bỏ qua `lo.XuatHuyTonKho(...)`.
- **D.** Tăng thêm 2 hộp do hoàn kho trước khi hủy.

#### Câu 60
Giỏ hàng POS chỉ chứa 1 thuốc **kê đơn** (`LaThuocKeDon = true`, `IdThuoc = 5`, `TamTinh = 500.000đ`). Lời gọi vượt UI tới `ThanhToanFacade.HoanTatBanHang` truyền `KM:GIAM50K` trỏ tới khuyến mãi `TheoThuoc` (`IdThuocApDung = 5`, còn hạn, còn lượt, `DonHangToiThieu = 100.000đ`). Kết quả là gì?
- **A.** Vẫn giảm `50.000đ` vì khớp `IdThuoc = 5`.
- **B.** Không ném lỗi nhưng giảm `0đ`.
- **C.** Ném **`NgoaiLeQuyTacNghiepVu`** (`422`) tại `BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich` vì KM `TheoThuoc` cấm áp cho thuốc Rx.
- **D.** Ném `NgoaiLeKhongCoQuyenTruyCap` (`403`).

### Phần C — Kiến trúc, UML, SOLID & GoF (Câu 61–65)

#### Câu 61
Xét 3 khai báo thật: (1) `PhieuNhap` giữ `private readonly List<ChiTietPhieuNhap> _danhSachChiTiet = new();` và trả `IReadOnlyList<ChiTietPhieuNhap>`; (2) `BoChonChienLuocGiamGia` nhận `IEnumerable<IChienLuocGiamGiaStrategy>` từ constructor (`CauHinhPhuThuoc.cs`); (3) `NguoiDung.XacThucMatKhau(string, IBoBamMatKhau)` chỉ nhận `IBoBamMatKhau` làm tham số hàm. Bộ nhãn UML đúng theo thứ tự `(1) – (2) – (3)` là:
- **A.** Aggregation – Composition – Realization.
- **B.** Composition (`*--`) – Aggregation (`o--`) – Dependency (`..>`).
- **C.** Composition (`*--`) – Association (`-->`) – Generalization (`<|--`).
- **D.** Association (`-->`) – Dependency (`..>`) – Realization (`<|..`).

#### Câu 62
Khi demo Live OCP, một SV tạo `GiamGiaTetStrategy` trùng `Ma => "BULK_ORDER"` và tạo `BoXuatCsv` trùng `MaDinhDang => "PDF"`, rồi đăng ký cả hai ở `CauHinhPhuThuoc.cs`. Hành vi thực tế là gì?
- **A.** Cả hai đều chạy song song cả bản cũ và mới.
- **B.** Cả hai đều ném `NgoaiLeDuLieuKhongHopLe`.
- **C.** `BoChonChienLuocGiamGia` dùng `TryAdd` nên **ném `NgoaiLeDuLieuKhongHopLe`**; còn `NhaMayXuatBaoCaoFactory.DangKy` gán indexer `_soDangKy[maChuanHoa] = ...` nên **âm thầm ghi đè** `BoXuatPdf`.
- **D.** `NhaMayXuatBaoCaoFactory` ném lỗi, `BoChonChienLuocGiamGia` ghi đè.

#### Câu 63
Phát biểu nào **ĐÚNG 100%** với `BoKiemToanChungTu.TaoTomTatKiemToan(IEnumerable<ChungTuCoSo>)` trong `src/NhaThuoc.KhoThuoc/DichVu/BoKiemToanChungTu.cs`?
- **A.** Gọi `KiemTraBatBienNghiepVu()` trên mọi chứng từ (kể cả `Nhap` và `DaHuy`).
- **B.** **Chỉ** gọi `KiemTraBatBienNghiepVu()` khi `TrangThai == HoanTat`; vẫn gọi đa hình `LayTomTatSoCai()` và `TinhTongTien()` cho mọi trạng thái (`0` `is`/`as`/cast), nhưng chỉ cộng `HoanTat` vào `TongTienHoanTat`.
- **C.** Dùng `switch` trên kiểu thật (`is HoaDon`, `is PhieuNhap`).
- **D.** Chỉ chấp nhận chứng từ của `NhaThuoc.KhoThuoc`.

#### Câu 64
Vì sao `IDangKySauCommit` được tách khỏi `IDonViCongViec`, và đánh đổi (`W`) tại `DichVuKho.cs:369` là gì?
- **A.** Tuân thủ **ISP** (mock/UoW đơn giản không bị ép cài hook hậu-commit); nhưng nếu `IDonViCongViec` không cài `IDangKySauCommit`, `DichVuKho` rơi vào nhánh `else` và phát `SuKienTonKhoThayDoi` **ngay khi transaction chưa commit**.
- **B.** Vì C# cấm interface có quá 3 phương thức.
- **C.** Nếu UoW không cài `IDangKySauCommit`, `DichVuKho` bỏ qua sự kiện mãi mãi.
- **D.** `DonViCongViecSql` không cài `IDangKySauCommit`.

#### Câu 65
Khi phản biện `W` (*"Nêu ≥2 hạn chế thực tế trong cách cài đặt các mẫu GoF của PharmCare Pro"*), phát biểu nào **đúng 100% mã nguồn thật**?
- **A.** `NhaMayXuatBaoCaoFactory` viết cứng `switch`; `BoTaoChuoiVietQrBuilder` gọi HTTP bên ngoài.
- **B.** `TrucSuKienNhaThuoc` không có `try/catch` nên 1 observer lỗi sẽ rollback DB.
- **C.** `BoTaoChuoiVietQrBuilder` thực chất là **`static TaoChuoi(...)`** (không phải fluent instance Builder, dễ phình tham số); `ThanhToanFacade` nhận **11 tham số constructor** và phụ thuộc concrete `BoChonChienLuocGiamGia`.
- **D.** `IChienLuocGiamGiaStrategy` chỉ có 1 phương thức và `TrucSuKienNhaThuoc` không có `lock`.

### Phần D — ACID, Bảo mật, Middleware & Kiểm thử (Câu 66–70)

#### Câu 66
Trong `DonViCongViecSql.XacNhanGiaoDich()`, nếu `_giaoDich.Commit()` bất ngờ ném `SqlException`, điều gì xảy ra với các delegate đã đăng ký qua `IDangKySauCommit.DangKySauCommit(...)`?
- **A.** Vẫn chạy trong khối `finally`.
- **B.** Bị xóa bởi `_cacHanhDongSauCommit.Clear()` trong `finally`, `daXacNhan` vẫn là `false` nên **không delegate nào chạy**, và `SqlException` được bọc thành `NgoaiLeTruyCapDuLieu`.
- **C.** Giữ lại để chạy ở giao dịch sau.
- **D.** Bị nuốt bởi `catch {}`.

#### Câu 67
Cặp ánh xạ **(Ngoại lệ → HTTP Status & hành vi message)** nào trong `BoXuLyNgoaiLeNghiepVuMiddleware.cs` là **CHÍNH XÁC**?
- **A.** `KhongDuTonKho` → `400`, `ChuyenTrangThaiKhongHopLe` → `409`, `TruyCapDuLieu` → `500` (trả nguyên `Message`).
- **B.** `NgoaiLeKhongDuTonKho` → **`409`**, `NgoaiLeChuyenTrangThaiKhongHopLe` → **`422`**, `NgoaiLeQuyTacNghiepVu` → **`422`**, `NgoaiLeTruyCapDuLieu` → **`500`** (ghi log và thay bằng thông báo chung).
- **C.** `KhongDuTonKho` → `422`, `ChuyenTrangThaiKhongHopLe` → `400`, `KhongCoQuyenTruyCap` → `401`.
- **D.** Mọi ngoại lệ đều trả `400 Bad Request`.

#### Câu 68
Trong `KiemThuPhieuNhapVaMauThietKe.cs`, vì sao `UT-21` (dùng `Mock<IDonViCongViec>`) vẫn `Verify` được `PhatSuKien` gọi đúng 1 lần dù không gọi `XacNhanGiaoDich()`, còn `UT-24` phải dùng `DonViCongViecGiaSauCommit`?
- **A.** Vì `DichVuKho` luôn phát sự kiện trước khi trừ kho.
- **B.** Vì `DichVuKho.PhatBanChupTonKho` kiểm tra pattern matching `is IDangKySauCommit`; gặp `Mock<IDonViCongViec>` thường nên rơi vào nhánh `else` phát ngay, còn `UT-24` mới kiểm chứng cơ chế hoãn tới `XacNhanGiaoDich()` và hủy khi `HoanTacGiaoDich()`.
- **C.** Vì `Moq` tự gọi `XacNhanGiaoDich()`.
- **D.** Vì `UT-21` bỏ qua `InvalidCastException`.

#### Câu 69
Một unit test cho `ThanhToanFacade.HoanTatBanHang` khi thiếu tồn chỉ viết `Assert.Throws<NgoaiLeKhongDuTonKho>(...)` mà không `Verify` `IDonViCongViec`, `IKhoHoaDon`, `ITrucSuKienNhaThuoc`. Nếu xóa dòng `HoanTacGiaoDich()`, test đó ra sao và vi phạm Gate nào?
- **A.** FAIL đỏ ngay, đạt G3 và G5.
- **B.** Vẫn **PASS xanh** (*Vanity/Tautology Test*), vi phạm **G3** (assertion không thực chất) và **G5** (không diệt được đột biến Rollback).
- **C.** Lỗi biên dịch C#.
- **D.** Chỉ vi phạm G2.

#### Câu 70
Trong `IT06`, `KhoKhachHangGiaLapLoi` (Decorator) ném `NgoaiLeTruyCapDuLieu` ở bước cuối `CapNhatDiemVaHang` sau khi `HuyHoaDon` đã chuyển `HoaDon #8` sang `DaHuy` và hoàn lô `#62` (`45 → 50`). Nếu `KhoHoaDonSql.CapNhatTrangThaiVaHuy` bị sửa để tự mở `SqlConnection` riêng (không truyền `donViCongViec`), điều gì xảy ra?
- **A.** `DonViCongViecSql.HoanTacGiaoDich()` vẫn rollback được `HoaDon #8` qua `TrucSuKienNhaThuoc`.
- **B.** `HoaDon #8` bị commit riêng và **kẹt vĩnh viễn ở `DaHuy`** dù lô `#62` rollback về `45` và điểm KH `#2` vẫn `240` → phá Atomicity, **`IT06` FAIL đỏ** ngay.
- **C.** SQL Server tự gộp mọi `SqlConnection` cùng process vào 1 transaction ngầm.
- **D.** `IT06` vẫn PASS.

---

<details>
<summary><b>Đáp án & Giải thích ngắn mẫu (Câu 51–70)</b></summary>

| Câu | ĐA | Giải thích ngắn mẫu (gắn code / SQL thật) |
| :-: | :-: | :--- |
| 51 | **B** | `IX_Thuoc_MaVach_Unique` lọc `WHERE MaVach IS NOT NULL` cho phép nhiều thuốc chưa có mã vạch; `UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo` lọc `WHERE LaDonViCoSo = 1` đảm bảo tối đa 1 đơn vị cơ sở nhưng cho nhiều đơn vị quy đổi (`LaDonViCoSo = 0`). |
| 52 | **B** | Bình thường `IdLoThuoc` xác định duy nhất `IdThuoc` (3NF) nên `UQ_ChiTietHoaDon_HoaDon_LoThuoc` chống trùng lô. Tách 2 dòng theo ĐVT trên cùng lô sẽ vi phạm duplicate key trừ khi gộp về đơn vị cơ sở hoặc sửa cấu trúc/khóa `UNIQUE`. |
| 53 | **B** | `CK_LoThuoc_GiaVonLichSu` và `CK_ChiTietPhieuXuatHuy_GiaVonLichSu` ép `> 0`, còn `CK_ChiTietHoaDon_GiaVonLichSu` cho `>= 0` (`DonGiaBanLichSu > 0`). Bảng cha `HoaDon` ép `0 <= SoTienGiam <= TamTinh` và `TongThanhToan = TamTinh - SoTienGiam`. |
| 54 | **B** | `ChiTietPhieuDoiTra` hiện khóa `(IdPhieuDoiTra, IdLoThuoc)` gắn 1 lô và 1 cờ `HoanTonVeKho`; muốn tách nhiều lô/trạng thái phải tách bảng trung gian `n–n` mới chuẩn 3NF, còn hợp đồng `YeuCauHoanTonLo`/`KetQuaPhanBoLo` và FEFO TV2 hầu như không đổi. |
| 55 | **B** | `dbo.KhuyenMai` chặn vượt lượt ngay ở SQL qua `CK_KhuyenMai_SoLuotKhongVuotGioiHan` (`GioiHanLuotDung` có thể `NULL`); `dbo.PhieuNhap` mặc định `TrangThai = 1` và chỉ `CHECK >= 0` từng cột nên không trả vượt tổng tiền do Domain/Service kiểm soát. |
| 56 | **C** | `ChiTietPhieuNhap.KiemTraHanDungKhiNhap` dùng `<= AddDays(30)` nên đúng 30 ngày vẫn bị chặn (`BR01`). Ngược lại, `PhieuDoiTra.DamBaoTrongThoiHanDoiTra` dùng `.Days > 7` nên đúng ngày thứ 7 vẫn hợp lệ (`BR15`). |
| 57 | **B** | Trong `LoThuoc.HoanTonKho`, khi `HetTon` và `SoLuongTon > 0`, code kiểm `DaHetHanTai(...)` — quá hạn thì chuyển `HetTon → HetHan`. `LoThuoc.TruNguocTonDaHoan` chặn cứng lô `DaHuy` bằng `NgoaiLeChuyenTrangThaiKhongHopLe`. |
| 58 | **C** | `BoLocMaTranPhanQuyenFilter` mở phạm vi động cho `ThuKho`, nhưng trong `KiemTraVaiTro.YeuCauVaiTro`, khi `chiQuanTriVien == true` hệ thống **bỏ qua** `AsyncLocal` phạm vi động để chống leo thang quyền → vẫn ném `NgoaiLeKhongCoQuyenTruyCap` (`403`). |
| 59 | **C** | Hàng lỗi đổi trả gọi `DichVuKho.GhiNhanHangLoiChoXuatHuy` sinh `PXH-RT-` (chưa từng hoàn lại tồn bán lẻ). Khi duyệt, `DichVuXuatHuy.DuyetPhieuXuatHuy` kiểm `if (!phieu.TuPhieuDoiTraHangLoi)` nên không trừ tồn lô lần 2. |
| 60 | **C** | `BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich` đòi KM ngoài `ToanHoaDon` phải có ít nhất 1 thuốc `!LaThuocKeDon`; `KhuyenMai.TinhSoTienGiamChoDanhSachHang` cũng bỏ qua thuốc Rx (`BR07`/`BR14`) → ném `NgoaiLeQuyTacNghiepVu` (`422`). |
| 61 | **B** | `PhieuNhap` tự khởi tạo/sở hữu vòng đời `_danhSachChiTiet` (**Composition `*--`**); `BoChonChienLuocGiamGia` tập hợp strategy tạo ngoài ở `CauHinhPhuThuoc.cs` (**Aggregation `o--`**); `NguoiDung` chỉ nhận `IBoBamMatKhau` tạm trong tham số hàm (**Dependency `..>`**). |
| 62 | **C** | `BoChonChienLuocGiamGia` dùng `!traCuu.TryAdd(...)` nên ném `NgoaiLeDuLieuKhongHopLe` khi trùng mã; còn `NhaMayXuatBaoCaoFactory.DangKy` gán `_soDangKy[maChuanHoa] = ...` nên âm thầm ghi đè `BoXuatPdf`. |
| 63 | **B** | `BoKiemToanChungTu.cs` chỉ gọi `KiemTraBatBienNghiepVu()` khi `TrangThai == HoanTat`, còn `LayTomTatSoCai()` & `TinhTongTien()` gọi đa hình (`0` `is`/`as`/cast) cho mọi trạng thái và chỉ cộng `HoanTat` vào `TongTienHoanTat`. |
| 64 | **A** | Tách `IDangKySauCommit` khỏi `IDonViCongViec` theo **ISP**; đổi lại nhánh `else` ở `DichVuKho.cs:369` phát trực tiếp `SuKienTonKhoThayDoi` nếu UoW khác không cài `IDangKySauCommit`, tiềm ẩn sự kiện ma khi rollback. |
| 65 | **C** | Đúng code thật: `BoTaoChuoiVietQrBuilder` chỉ có `static TaoChuoi(...)` (chạy offline EMVCo + CRC-16, không fluent); `ThanhToanFacade` có 11 tham số constructor và giữ field concrete `BoChonChienLuocGiamGia`. |
| 66 | **B** | `DonViCongViecSql.XacNhanGiaoDich()` chỉ chép danh sách hậu-commit sau khi `Commit()` thành công (`daXacNhan = true`); `SqlException` làm `daXacNhan` giữ `false`, `finally` dọn sạch `_cacHanhDongSauCommit` nên không delegate nào chạy và ném `NgoaiLeTruyCapDuLieu`. |
| 67 | **B** | `BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ `KhongDuTonKho` → `409`, `ChuyenTrangThaiKhongHopLe`/`QuyTacNghiepVu` → `422`, `TruyCapDuLieu` → `500` (ghi log, ẩn chi tiết SQL khỏi JSON). |
| 68 | **B** | `DichVuKho.PhatBanChupTonKho` dùng pattern matching `is IDangKySauCommit`; `Mock<IDonViCongViec>` không cài interface này nên phát ngay, còn `UT-24` dùng fake `DonViCongViecGiaSauCommit` mới test được hoãn/hủy sau commit. |
| 69 | **B** | `Assert.Throws` đơn lẻ vẫn PASS dù bỏ `HoanTacGiaoDich()`, lưu hóa đơn rác hoặc phát event ma — vi phạm **G3** & **G5**. Ngược lại, `UT-47` (`UT20`) `Verify` chặt `HoanTacGiaoDich` = `Times.Once` và các thao tác ghi/phát = `Times.Never`. |
| 70 | **B** | `TroGiupKhoSql.ThucThiVoiKetNoi` chỉ gắn `SqlTransaction` khi Repository dùng chung `DonViCongViecSql`; kết nối riêng tự commit khiến `HoaDon #8` kẹt ở `DaHuy` trong khi lô `#62` rollback về `45` → `IT06` bắt đỏ ngay. |

</details>

---

## 8. Checklist sẵn sàng trước giờ G (31/12/2026)

- [ ] Thuộc ngưỡng điểm điều hòa ($D_{Nhom}=10 \Rightarrow D_{TN} \ge 8.0$ mới giữ `~9.0`).
- [ ] Thuộc con số vàng + lưu ý thực tế: `6` nhánh BFD (`21` lá) · `12` UC (`07,08,09,11` liên PH + `12` SSE) · `21` màn React (`5` M-D) · `5` BC + Dashboard SSE · `17` bảng 3NF (`6/17 = 35.3% ≤ 40%`, `4` n–n, `5` cross-FK, thực tế `28` FK / `35` index) · `19` Rich Domain / `50` UML · `5` GoF · `85` test (`68` Unit + `17` Int) · `151` commits (`124` non-merge: TV1 `48.4%` / TV2 `51.6%`).
- [ ] Nắm vững **phân hệ TV1** (`ThanhToanFacade`, 4 Strategy, `BoTaoChuoiVietQrBuilder`, `HoaDon`, `DichVuDoiTra`, `KhachHang`, `KhuyenMai`, `BC03–BC05`, `QuanSatDashboardObserver`).
- [ ] Đã lấp **điểm mù TV2** (`BoPhanBoFefo`, `LoThuoc`, `DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc`, `BC01–BC02`, `NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `BoKiemToanChungTu`).
- [ ] Tự vẽ lại không nhìn tài liệu: 7 `.csproj` (0 vòng), 2 cây LSP, `CauHinhPhuThuoc.cs`, `DonViCongViecSql`, `BoBamMatKhauPbkdf2`, `KiemTraVaiTro`, `BoXuLyNgoaiLeNghiepVuMiddleware`.
- [ ] **Hiểu code (`B→A`):** Giải thích trôi chảy bất kỳ hàm nào trong **12 tệp code cốt lõi (Mục 5.1)** mà **không đọc comment**.
- [ ] **8 Code-Reading Drills (Mục 5.6):** Đã tự giải độc lập trọn bộ **8 bài đọc trích đoạn code & phán đoán OOP** không mở đáp án.
- [ ] **Debug Call Stack:** Đã tự đặt 3 Breakpoint (`ThanhToanFacade.cs` → `DichVuKho.cs` → `DonViCongViecSql.cs`) và đọc mượt thứ tự Lifelines `UC07` khớp `SEQ01`.
- [ ] **Live OCP tắt AI:** Đã tự gõ & build xanh 2 bài (`HolidayDiscountStrategy` TV1 + `BoXuatCsv` TV2) với **0 sửa lớp cũ**, sau đó đã dọn sạch repo.
- [ ] **Live Fault-Injection:** Đã tự tiêm thử ≥ 3 lỗi biên/Rollback/RBAC, thấy `dotnet test` FAIL đỏ, rồi `git checkout -- .` xác nhận trở lại **`85/85 PASS`**.
- [ ] Trả lời mượt 5 kịch bản **Fault-Injection / Mutation**, và lưu ý **9 bẫy lệch tài liệu vs code thật** (Mục 1.3).
- [ ] Đạt **Thi thử #1 ≥ 80%** (≥ 70% câu OOP & code) và **Thi thử #2 ≥ 85%** (28/40 câu OOP & code), hoàn tất **Errata 1 trang**.
- [ ] Sáng **31/12 (Tiết 5–6, 202 D7)**: thẻ SV, 2 bút xanh + bút chì, có mặt trước 15 phút, chừa 10 phút cuối soát toàn bài.
