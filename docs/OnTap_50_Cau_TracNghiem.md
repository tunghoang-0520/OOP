# Bộ 50 Câu Hỏi Trắc Nghiệm Ôn Tập Cuối Kỳ — PharmCare Pro (MI4090)

> **Bám sát thông báo thi (31/12, Tiết 5–6, 202 D7):** Trắc nghiệm **kèm giải thích ngắn**, **không sử dụng tài liệu**, kiểm tra nguyên lý OOP và mối liên hệ giữa Phân tích – Thiết kế – Kiểm thử với mã nguồn thật của **Nhóm 6 (PharmCare Pro)**.  
> **Cấu trúc:** 5 phần × 10 câu = **50 câu**, tương ứng 5 nhóm trong [Checklist_BTL_HTTTQL_v2026.md](./Checklist_BTL_HTTTQL_v2026.md).  
> **Mẹo ôn:** Che phần **Đáp án & Giải thích ngắn mẫu** ở cuối file, tự chọn đáp án và tự viết 1–2 câu giải thích gắn với **tên lớp / hàm / bảng thật** trong code rồi mới đối chiếu.

---

## Phần 1 — Phân tích, BFD, Use Case, ERD 3NF & Thuộc tính lịch sử (Câu 1–10)

### Câu 1
Thanh menu chính `KhungGiaoDienChinh.tsx` của PharmCare Pro hiện chia thành 6 nhóm chức năng (`SAL`, `INV`, `CAT`, `RPT_INV`, `RPT_REV`, `SYS`). Trong sơ đồ phân rã chức năng (BFD), hai nhánh **Báo cáo Kho** và **Báo cáo Doanh Thu** thuộc về ai?
- **A.** Cả hai chỉ do TV1 phụ trách.
- **B.** Báo cáo Kho (`BC01–BC02`) thuộc TV2; Báo cáo Doanh Thu (`BC03–BC05`) thuộc TV1 (riêng `BC05` nối dữ liệu TV1↔TV2).
- **C.** Cả hai chỉ là bảng tĩnh không kết nối CSDL.
- **D.** Báo cáo Doanh Thu thuộc `NhaThuoc.HaTang`.

### Câu 2
Trong sơ đồ Use Case (`02_UseCase_Diagram.md`), nhóm có 4 UC liên phân hệ chính `TV1 ↔ TV2`. Nhóm nào sau đây **đều** là giao dịch/chức năng liên phân hệ?
- **A.** `UC01` (Đăng nhập), `UC02` (Quản lý tài khoản), `UC03` (Danh mục thuốc).
- **B.** `UC07` (Bán thuốc POS), `UC08` (Hủy hóa đơn), `UC09` (Đổi/Trả hàng), `UC11` (Báo cáo tổng hợp `BC01–BC05`).
- **C.** `UC04` (Nhập kho), `UC05` (Xuất hủy), `UC06` (Công nợ NCC).
- **D.** Chỉ có duy nhất `UC01`.

### Câu 3
Hệ thống có tổng cộng **17 bảng CSDL chuẩn 3NF** (tỷ lệ bảng danh mục đơn `6/17 ≈ 35.3% ≤ 40%`). Vì sao tỷ lệ bảng danh mục đơn phải giới hạn ≤ 40%?
- **A.** Vì SQL Server không cho phép tạo quá 7 bảng danh mục.
- **B.** Để đảm bảo bài tập lớn tập trung vào nghiệp vụ giao dịch đa thực thể (Master-Detail, n–n), tránh thổi phồng bằng nhiều bảng CRUD đơn giản.
- **C.** Vì React không thể hiển thị nhiều hơn 6 trang danh mục.
- **D.** Để tiết kiệm dung lượng ổ cứng khi seed 120 bản ghi.

### Câu 4
Trong `dbo.ChiTietHoaDon`, vì sao hệ thống lưu cả `DonGiaBanLichSu` và `GiaVonLichSu` thay vì luôn `JOIN` sang `dbo.Thuoc.GiaNiemYet` và `dbo.LoThuoc.GiaVonLichSu`?
- **A.** Vì `JOIN` sang `dbo.Thuoc` sẽ gây lỗi biên dịch C#.
- **B.** Để lưu **snapshot giá lịch sử** tại thời điểm bán, tránh sai lệch doanh thu (`BC03`) và lợi nhuận gộp/COGS (`BC05`) khi giá niêm yết thay đổi về sau.
- **C.** Vì SQL Server không cho phép `FOREIGN KEY` tới `dbo.Thuoc`.
- **D.** Để cho phép nhân viên sửa lại giá hóa đơn cũ đã hoàn tất.

### Câu 5
Bốn bảng trung gian thể hiện quan hệ nhiều–nhiều (`n–n`) có thuộc tính lịch sử trong ERD (`03_ERD_Diagram.md`) là:
- **A.** `NguoiDung`, `NhaCungCap`, `KhachHang`, `KhuyenMai`.
- **B.** `ChiTietPhieuNhap`, `ChiTietPhieuXuatHuy`, `ChiTietHoaDon`, `ChiTietPhieuDoiTra`.
- **C.** `Thuoc`, `LoThuoc`, `HoaDon`, `PhieuDoiTra`.
- **D.** `MaTranPhanQuyen`, `QuyDoiDonViThuoc`, `PhieuThanhToanCongNo`, `KhachHang`.

### Câu 6
Trong `Database/01_TaoLuocDo_3NF.sql`, hầu hết khóa ngoại (FK) đều dùng `ON DELETE NO ACTION` (chỉ riêng `QuyDoiDonViThuoc → Thuoc` dùng `ON DELETE CASCADE`). Mục đích chính là gì?
- **A.** Để không bao giờ cho phép thêm dữ liệu mới vào bảng con.
- **B.** Để bảo toàn **lịch sử kiểm toán xuyên phân hệ** — không thể vô tình xóa `Thuoc` hoặc `LoThuoc` ở TV2 làm mất dữ liệu `ChiTietHoaDon` / `ChiTietPhieuDoiTra` ở TV1.
- **C.** Để tăng tốc độ câu lệnh `DROP DATABASE`.
- **D.** Vì `ON DELETE CASCADE` bị cấm trên mọi bảng có `INT IDENTITY`.

### Câu 7
Trong `dbo.KhachHang`, ràng buộc `CK_KhachHang_HangKhopDiem` kiểm tra điều gì?
- **A.** Số điện thoại khách hàng phải có đúng 10 chữ số.
- **B.** Tính nhất quán giữa `DiemTichLuy` và `HangKhachHang` (`<100` Standard, `100–499` Silver, `500–999` Gold, `>=1000` VIP) ngay cả ở tầng CSDL.
- **C.** Mỗi khách hàng chỉ được mua 1 hóa đơn mỗi tháng.
- **D.** Mật khẩu khách hàng không được để trống.

### Câu 8
Năm khóa ngoại xuyên phân hệ từ **TV1 → TV2** (`Cross-Module FKs`) gồm:
- **A.** `IdNguoiDung` trên tất cả các bảng.
- **B.** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdThuoc`, `ChiTietHoaDon.IdLoThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`.
- **C.** `IdNhaCungCap` trên `PhieuNhap` và `PhieuThanhToanCongNo`.
- **D.** `IdHoaDonGoc` trên `PhieuDoiTra` và `IdKhachHang` trên `HoaDon`.

### Câu 9
Trong `dbo.KhuyenMai`, ràng buộc `CK_KhuyenMai_NhatQuanPhamVi` đảm bảo quy tắc nào?
- **A.** `GiaTriGiam` luôn phải bằng `0`.
- **B.** Khi `PhamViApDung = 1` (toàn đơn) thì `IdThuocApDung` phải là `NULL`; khi `PhamViApDung = 2` (theo thuốc) thì `IdThuocApDung` phải `NOT NULL`.
- **C.** Ngày bắt đầu phải lớn hơn ngày kết thúc.
- **D.** Mọi khuyến mãi chỉ áp dụng cho khách hàng VIP.

### Câu 10
Vì sao khi lập báo cáo doanh thu (`BC03`) và lợi nhuận (`BC05`), hệ thống chỉ tổng hợp hóa đơn có `TrangThai = 2` (`HoanTat`) và loại trừ `Nhap`/`DaHuy`?
- **A.** Vì hóa đơn `Nhap` chưa chốt và hóa đơn `DaHuy` đã hoàn tiền/hoàn kho — cộng vào sẽ làm sai lệch số liệu tài chính.
- **B.** Vì SQL Server không thể tính `SUM()` khi có giá trị `TrangThai = 1` hoặc `3`.
- **C.** Để bảng báo cáo luôn có ít dòng hơn cho đẹp.
- **D.** Vì `Nhap` không có cột `NgayLap`.

---

## Phần 2 — Quy tắc nghiệp vụ (BR), State Guards & RBAC (Câu 11–20)

### Câu 11
Quy tắc **FEFO** (`First Expired, First Out (FEFO)` — `BR03`) trong `BoPhanBoFefo` / `LoThuoc` ưu tiên xuất lô thuốc theo tiêu chí nào?
- **A.** Lô có giá nhập rẻ nhất trước.
- **B.** Lô còn hạn sử dụng, đang `DangBan`, còn tồn (`SoLuongTon > 0`) và có **ngày hết hạn (`HanSuDung`) gần nhất** trước.
- **C.** Lô mới nhập gần đây nhất trước (LIFO).
- **D.** Lô có số lượng tồn lớn nhất trước.

### Câu 12
Khi gọi `LoThuoc.TruTonKho(soLuong, ngayBan)` với một lô đang ở trạng thái `DangBan` nhưng `HanSuDung <= ngayBan`, lớp `LoThuoc` sẽ xử lý thế nào?
- **A.** Vẫn cho trừ kho bình thường rồi in cảnh báo ra màn hình console.
- **B.** Tự chuyển `TrangThai = TrangThaiLoThuoc.HetHan`, gọi `DanhDauCapNhat(now)` và ném `NgoaiLeQuyTacNghiepVu` để chặn xuất bán.
- **C.** Xóa thẳng bản ghi lô đó khỏi CSDL.
- **D.** Trả về số âm `-1` mà không ném ngoại lệ.

### Câu 13
Trong `LoThuoc.TruTonKho(...)`, khi `SoLuongTon` sau khi trừ đúng bằng `0`, trạng thái lô thuốc sẽ chuyển thành:
- **A.** `DangBan`
- **B.** `HetTon`
- **C.** `HetHan`
- **D.** `DaHuy`

### Câu 14
Khi hoàn kho do hủy hóa đơn hoặc đổi/trả hàng nguyên vẹn (`HoanTonVeKho = true`), nếu một lô đang ở trạng thái `HetTon` được `HoanTonKho(soLuong)` hợp lệ (`soLuong <= SoLuongNhapBanDau`), trạng thái của lô sẽ:
- **A.** Vẫn giữ nguyên `HetTon` vĩnh viễn.
- **B.** Chuyển ngược về `DangBan` để có thể xuất bán trở lại.
- **C.** Chuyển sang `DaHuy`.
- **D.** Chuyển sang `Nhap`.

### Câu 15
Điều kiện `CoTheHuyPhieuNhap()` trên `LoThuoc` trả về `true` khi nào?
- **A.** Bất cứ khi nào nhân viên kho muốn hủy.
- **B.** Chỉ khi `TrangThai == TrangThaiLoThuoc.DangBan` **và** `SoLuongTon == SoLuongNhapBanDau` (lô chưa bị xuất bán hay xuất hủy).
- **C.** Khi `SoLuongTon == 0`.
- **D.** Khi lô đã hết hạn sử dụng.

### Câu 16
Trong `HoaDon.Huy(...)` (`BR09`), để hủy một hóa đơn đang ở trạng thái `HoanTat`, cần thỏa **đồng thời** những điều kiện nào?
- **A.** Bất kỳ tài khoản nào đã đăng nhập cũng hủy được bất kỳ lúc nào.
- **B.** Vai trò phải là `QuanTriVien`, nằm trong cửa sổ thời gian cho phép (`≤ 24 giờ` theo mặc định/cấu hình), có lý do hủy, chưa từng bị hủy trước đó, và không còn `PhieuDoiTra` đang hoạt động.
- **C.** Chỉ cần hóa đơn có `TongThanhToan > 0`.
- **D.** Phải xóa hết các dòng `ChiTietHoaDon` trước khi gọi `Huy`.

### Câu 17
Trong `ChungTuCoSo`, phương thức `protected void DamBaoTrangThai(TrangThaiChungTu expected, string tenHanhDong)` có vai trò gì?
- **A.** Ghi log vào file text.
- **B.** Cài đặt **State Guard** — nếu chứng từ không ở đúng trạng thái yêu cầu thì ném `NgoaiLeChuyenTrangThaiKhongHopLe`, chặn chuyển trạng thái cấm.
- **C.** Kết nối lại SQL Server nếu bị mất mạng.
- **D.** Tự động đổi `TrangThai` sang `HoanTat`.

### Câu 18
Vì sao việc kiểm tra phân quyền (RBAC 3 vai trò: `QuanTriVien`, `ThuKho`, `DuocSi`) **phải đặt ở cả `KiemTraVaiTro` trong tầng Service** chứ không chỉ ẩn nút trên giao diện React?
- **A.** Vì React không có câu lệnh `if`.
- **B.** Để chống **vượt mặt UI (Bypass UI)** — nếu ai đó gọi thẳng API (curl/Postman) hoặc gọi trực tiếp Service mà không đủ quyền thì tầng BLL vẫn chặn đứng bằng `NgoaiLeKhongCoQuyenTruyCap` (HTTP `403`).
- **C.** Vì ẩn nút trên UI làm chậm trình duyệt.
- **D.** Để bỏ qua kiểm tra đăng nhập JWT/Cookie.

### Câu 19
Hành vi nào sau đây là dấu hiệu của **Anemic Domain Model** (mô hình miền nghèo nàn) mà đồ án PharmCare Pro đã tránh được?
- **A.** Lớp Domain có `private set` / `protected set` và kiểm tra bất biến trong constructor/method.
- **B.** Lớp Domain chỉ chứa toàn `public { get; set; }` trần trụi, không có phương thức hành vi hay validate; mọi logic bị đẩy ra ngoài Service/Controller.
- **C.** Lớp Domain kế thừa `ThucTheCoSo` hoặc `ChungTuCoSo`.
- **D.** Lớp Domain trả ra `IReadOnlyList<T>` để bảo vệ collection nội bộ.

### Câu 20
Trên `HoaDon.ThemDongChiTiet(...)`, vì sao dòng code `public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();` lại quan trọng để bảo toàn bất biến `BR08`?
- **A.** Giúp `ChiTiet` chạy nhanh hơn gấp 10 lần khi vòng lặp `foreach`.
- **B.** Ngăn code bên ngoài gọi `invoice.ChiTiet.Add(...)` hoặc `Clear()` trực tiếp làm sai lệch `TamTinh` và `TongThanhToan` mà không đi qua hàm kiểm soát của `HoaDon`.
- **C.** Vì JSON serializer chỉ đọc được `IReadOnlyList`.
- **D.** Vì C# không cho phép khai báo thuộc tính kiểu `List<T>`.

---

## Phần 3 — Kiến trúc phân tầng, UML 6 quan hệ & Đa hình LSP (Câu 21–30)

### Câu 21
Theo `07_Package_Architecture_Diagram.md` và các tệp `.csproj`, phát biểu nào sau đây **ĐÚNG** về quan hệ phụ thuộc giữa các project lõi?
- **A.** `NhaThuoc.BanHang` tham chiếu trực tiếp `NhaThuoc.KhoThuoc` để gọi `LoThuoc`.
- **B.** Cả `NhaThuoc.KhoThuoc` và `NhaThuoc.BanHang` **chỉ** tham chiếu `NhaThuoc.DungChung` (**0** circular dependency, **0** tham chiếu `NhaThuoc.HaTang` hay `NhaThuoc.WebApi`).
- **C.** `NhaThuoc.DungChung` tham chiếu `NhaThuoc.HaTang` để dùng `DonViCongViecSql`.
- **D.** `NhaThuoc.KiemThuDonVi` tham chiếu `NhaThuoc.HaTang` để kết nối SQL Server thật.

### Câu 22
Trong tầng lõi Domain/BLL (`NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang`), kết quả kiểm tra `using` cho thấy **0** `using Microsoft.Data`, `System.Data`, `Microsoft.AspNetCore`. Lợi ích lớn nhất là gì?
- **A.** Không cần cài đặt .NET SDK khi chạy ứng dụng.
- **B.** Lõi nghiệp vụ hoàn toàn độc lập với CSDL và framework Web: dễ chạy **Headless Unit Test** nhanh (~150 ms), dễ thay đổi DB hoặc UI (Web/Desktop/Console) mà không phải sửa Domain/Service.
- **C.** Tự động dịch mã C# sang JavaScript.
- **D.** Không cần viết câu lệnh SQL ở bất kỳ đâu trong toàn bộ Solution.

### Câu 23
Trong `04_UML_Class_Diagram.md`, quan hệ giữa `HoaDon` và `ChiTietHoaDon` (`HoaDon *-- ChiTietHoaDon`) là quan hệ gì?
- **A.** Inheritance (Kế thừa).
- **B.** Realization (Cài đặt interface).
- **C.** Composition (Hợp thành chặt — `ChiTietHoaDon` thuộc vòng đời của `HoaDon`, không tồn tại độc lập).
- **D.** Dependency yếu (chỉ dùng tạm làm tham số hàm).

### Câu 24
Trong `04_UML_Class_Diagram.md`, quan hệ `DichVuKho` cài đặt `IDichVuKho` (`IDichVuKho <|.. DichVuKho`) là quan hệ UML nào?
- **A.** Realization (Cài đặt giao diện).
- **B.** Composition (Hợp thành).
- **C.** Aggregation (Kết tập).
- **D.** Generalization (Kế thừa giữa hai class).

### Câu 25
Quan hệ giữa `HoaDon` và `KhachHang` (`HoaDon o-- KhachHang`, với `IdKhachHang` có thể `NULL` cho khách vãng lai) là quan hệ gì?
- **A.** Composition chặt (xóa `HoaDon` thì xóa luôn `KhachHang`).
- **B.** Aggregation (Kết tập lỏng — `KhachHang` tồn tại độc lập với `HoaDon`).
- **C.** Inheritance (`HoaDon` kế thừa `KhachHang`).
- **D.** Realization.

### Câu 26
Hai cây kế thừa đa hình thỏa **Liskov Substitution Principle (LSP)** trong Shared Kernel của dự án là:
- **A.** `LoThuoc` và `BoPhanBoFefo`.
- **B.** `ChungTuCoSo` (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `HoaDon`, `PhieuDoiTra`) và `DoiTuongNguoiCoSo` (`NhaCungCap`, `KhachHang`, `NguoiDung`).
- **C.** `BanHangController` và `PhieuNhapController`.
- **D.** `DonViCongViecSql` và `BoBamMatKhauPbkdf2`.

### Câu 27
Trong `BoKiemToanChungTu.TaoTomTatKiemToan(...)`, vì sao đây được gọi là minh chứng **Cross-Module LSP**?
- **A.** Vì nó chỉ kiểm tra duy nhất lớp `PhieuNhap`.
- **B.** Vì phương thức nhận kiểu cha `ChungTuCoSo` (`NhaThuoc.DungChung`) và xử lý đồng nhất cả lớp con của **TV2** (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`) lẫn **TV1** (`HoaDon`, `PhieuDoiTra`) mà không dùng `is`/`as`/cast.
- **C.** Vì nó tự động convert JSON sang XML.
- **D.** Vì nó dùng câu lệnh `switch` trên tên class.

### Câu 28
Nếu trong tương lai `PhieuDoiTra` (lớp con của `ChungTuCoSo`) lại ghi đè `TinhTongTien()` để **luôn ném `NotImplementedException`**, điều đó vi phạm nguyên lý nào?
- **A.** Single Responsibility Principle (SRP) chỉ áp dụng cho Controller.
- **B.** Liskov Substitution Principle (LSP) — lớp con không thể thay thế an toàn cho lớp cha `ChungTuCoSo`.
- **C.** Dry Principle.
- **D.** Encapsulation của CSS.

### Câu 29
Trong `DoiTuongNguoiCoSo`, thuộc tính `HoTen`, `SoDienThoai`, `Email` được validate thông qua các hàm `private static` (`KiemTraHoTen`, `KiemTraSoDienThoai`, `KiemTraEmail`) thay vì để `public set`. Điều này thể hiện tính chất OOP nào?
- **A.** Overloading.
- **B.** Encapsulation (Đóng gói) và bảo toàn bất biến dữ liệu đối tượng.
- **C.** Multiple Inheritance.
- **D.** Boxing/Unboxing.

### Câu 30
Tầng `NhaThuoc.WebApi` đóng vai trò **Composition Root** tại tệp nào?
- **A.** `Database/01_TaoLuocDo_3NF.sql`
- **B.** `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`
- **C.** `src/pharmacy-web/src/App.tsx`
- **D.** `tests/NhaThuoc.KiemThuDonVi/HeThong/KiemThuKiemTraVaiTro.cs`

---

## Phần 4 — SOLID, Design Patterns GoF & Live OCP (Câu 31–40)

### Câu 31
Hệ thống tách riêng **`IDichVuKho`** (ghi: trừ kho FEFO, hoàn kho, hủy lô lỗi) và **`IDichVuTruyVanKho`** (chỉ đọc: lấy thông tin thuốc, tìm thuốc, quy đổi ĐVT). Đây là ứng dụng trực tiếp của nguyên lý SOLID nào?
- **A.** Interface Segregation Principle (ISP) — client không phải phụ thuộc vào những method nó không sử dụng.
- **B.** Singleton.
- **C.** Prototype.
- **D.** Law of Demeter.

### Câu 32
Nếu giảng viên yêu cầu **thêm một chiến lược giảm giá ngày lễ 15%** mà **không được sửa** `ThanhToanFacade`, bạn chỉ cần:
- **A.** Thêm nhánh `if (code == "HOLIDAY")` vào trong `ThanhToanFacade.HoanTatBanHang`.
- **B.** Tạo lớp `HolidayDiscountStrategy : IChienLuocGiamGiaStrategy` mới và đăng ký vào DI/`BoChonChienLuocGiamGia` — tuân thủ **Open/Closed Principle (OCP)**.
- **C.** Sửa trực tiếp bảng `dbo.HoaDon` trong SQL Server.
- **D.** Sao chép toàn bộ `ThanhToanFacade` thành một file mới.

### Câu 33
Mẫu thiết kế **Strategy** (`IChienLuocGiamGiaStrategy`) trong `NhaThuoc.BanHang\MauThietKe\` thuộc nhóm GoF nào, và có những lớp cài đặt (Concrete Strategies) nào?
- **A.** *Creational* — `BoXuatExcel`, `BoXuatPdf`.
- **B.** *Behavioral* — `KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`.
- **C.** *Structural* — `QuanSatTonThapObserver`, `QuanSatCanHanObserver`.
- **D.** *Architectural* — `XacThucController`, `NguoiDungController`.

### Câu 34
Mẫu thiết kế **Factory** (`NhaMayXuatBaoCaoFactory` + `IBoXuatBaoCao`) trong `NhaThuoc.KhoThuoc\MauThietKe\` giúp làm gì khi thêm định dạng xuất mới (VD: `CsvReportExporter`)?
- **A.** Phải viết lại toàn bộ `BaoCaoController` và `DichVuBaoCaoKho`.
- **B.** Chỉ cần tạo lớp `CsvReportExporter : IBoXuatBaoCao` và gọi `DangKy(...)` tại `CauHinhPhuThuoc.cs`; logic xuất báo cáo cũ không cần sửa.
- **C.** Tự động xóa `BoXuatExcel`.
- **D.** Chạy SQL trực tiếp từ frontend React.

### Câu 35
Trong mẫu **Observer** cầu nối `TV1 ↔ TV2`, đối tượng nào đóng vai trò *Subject / Event Bus* và các đối tượng nào đóng vai trò *Concrete Observers*?
- **A.** Subject: `TrucSuKienNhaThuoc` (`ITrucSuKienNhaThuoc`); Observers: `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver`.
- **B.** Subject: `KhungGiaoDienChinh.tsx`; Observers: `Thuoc`, `NhaCungCap`.
- **C.** Subject: `DonViCongViecSql`; Observers: `HoaDon`, `KhachHang`.
- **D.** Subject: `KiemTraVaiTro`; Observers: `NguoiDung`, `KhuyenMai`.

### Câu 36
Nhược điểm thực tế (trade-off) nào của **Observer Pattern** mà nhóm cần lưu ý khi phản biện đánh đổi (`W`)?
- **A.** Không thể biên dịch trong .NET 8.
- **B.** Luồng xử lý khó truy vết hơn gọi trực tiếp (indirect flow) và có nguy cơ **rò rỉ bộ nhớ (memory leak)** nếu Observer không gọi `HuyDangKy(...)`/`Dispose()` khi hết vòng đời.
- **C.** Chỉ hỗ trợ tối đa 1 Observer cho mỗi sự kiện.
- **D.** Làm tăng số lượng bảng trong CSDL 3NF.

### Câu 37
`ThanhToanFacade` thuộc mẫu **Facade** (nhóm *Structural*). Vai trò chính của nó trong `UC07` (Bán thuốc POS) là gì?
- **A.** Thay thế hoàn toàn SQL Server bằng bộ nhớ RAM.
- **B.** Cung cấp **một giao diện đơn giản** (`HoanTatBanHang`, `HuyHoaDon`) để che giấu sự điều phối phức tạp giữa `IDichVuKho`, `BoChonChienLuocGiamGia`, `IKhoHoaDon`, `IKhoKhachHang`, `IKhoKhuyenMai`, `IDonViCongViec` và `ITrucSuKienNhaThuoc`.
- **C.** Băm mật khẩu người dùng bằng PBKDF2.
- **D.** Tạo giao diện React tự động.

### Câu 38
Trong câu hỏi phản biện **"Vì sao không dùng Repository trực tiếp trong Controller mà phải qua Service/Facade?"**, câu trả lời chính xác nhất là:
- **A.** Vì C# không cho Controller gọi Interface.
- **B.** Để tránh **lặp lại quy tắc nghiệp vụ, Validation, RBAC và Transaction** ở nhiều nơi, đồng thời giữ Controller mỏng (chỉ nhận/trả HTTP) và kiểm thử logic độc lập mà không cần HTTP pipeline hay DB.
- **C.** Vì Repository luôn chậm hơn Service.
- **D.** Vì `appsettings.json` chỉ đọc được từ Service.

### Câu 39
Phát biểu nào sau đây **SAI** về việc phân biệt các mẫu GoF (theo khóa chống nhầm lẫn của rubric)?
- **A.** `Strategy` thuộc nhóm *Behavioral*.
- **B.** `Facade` thuộc nhóm *Structural*.
- **C.** `Factory` thuộc nhóm *Creational*.
- **D.** `Repository` và `MVC` là 2 mẫu GoF đa hình lõi thay thế được cho `Strategy`/`Observer`.

### Câu 40
Trong `ThanhToanFacade.HoanTatBanHang(...)`, nếu ta muốn **thay đổi cài đặt nội bộ** của `BoPhanBoFefo` trong `NhaThuoc.KhoThuoc` (nhưng giữ nguyên chữ ký `IDichVuKho`), project `NhaThuoc.BanHang` sẽ chịu ảnh hưởng gì?
- **A.** Không cần sửa bất kỳ dòng code nào và không gãy biên dịch, vì `NhaThuoc.BanHang` chỉ phụ thuộc hợp đồng `IDichVuKho`.
- **B.** Phải viết lại toàn bộ `HoaDon.cs`.
- **C.** Mất toàn bộ dữ liệu trong `dbo.KhachHang`.
- **D.** Phải sửa lại `IChienLuocGiamGiaStrategy`.

---

## Phần 5 — ACID Transaction, Ngoại lệ/Bảo mật & Kiểm thử (Câu 41–50)

### Câu 41
`DonViCongViecSql` trong `NhaThuoc.HaTang` đảm bảo tính chất **ACID (Atomicity)** xuyên phân hệ `TV2 ↔ TV1` bằng cách nào?
- **A.** Mỗi Repository tự mở một `SqlConnection` riêng và tự `XacNhanGiaoDich()` ngay lập tức.
- **B.** Dùng chung **một `SqlConnection` và một `SqlTransaction`** truyền qua `IDonViCongViec` cho tất cả bước (trừ kho FEFO → lưu hóa đơn → cập nhật điểm/lượt dùng KM); nếu có bất kỳ lỗi nào thì gọi `HoanTacGiaoDich()` toàn bộ.
- **C.** Lưu tạm dữ liệu vào `localStorage` của trình duyệt.
- **D.** Bỏ qua mọi ngoại lệ bằng khối `catch {}` rỗng.

### Câu 42
Trong `ThanhToanFacade.HoanTatBanHang(...)`, vì sao `_trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(...))` **bắt buộc phải đặt SAU** `_donViCongViec.XacNhanGiaoDich()`?
- **A.** Vì `ITrucSuKienNhaThuoc` chỉ chạy được khi `SqlTransaction` đã đóng.
- **B.** Để đảm bảo không phát sự kiện "ma" cho `QuanSatTonThapObserver`, `QuanSatCanHanObserver` và `QuanSatDashboardObserver` nếu transaction bị lỗi và `HoanTacGiaoDich()`.
- **C.** Vì `XacNhanGiaoDich()` sẽ xóa dữ liệu của `HoaDon`.
- **D.** Để tiết kiệm bộ nhớ CPU.

### Câu 43
Trong toàn bộ mã nguồn C# của dự án, mật khẩu người dùng được lưu trữ theo cơ chế nào?
- **A.** Văn bản thuần (Plaintext) trong `dbo.[NguoiDung]`.
- **B.** Mã hóa Base64 đảo ngược được.
- **C.** Băm một chiều có salt bằng **`PBKDF2-SHA256`** qua `BoBamMatKhauPbkdf2`.
- **D.** Hard-code cố định trong `TrangDangNhap.tsx`.

### Câu 44
Vì sao toàn bộ SQL Repositories trong `NhaThuoc.HaTang` phải dùng **Parameterized SQL** (`SqlParameter`) thay vì nối chuỗi `$ "SELECT ... '{keyword}'"`?
- **A.** Để câu lệnh SQL ngắn hơn.
- **B.** Để chống lỗ hổng **SQL Injection** và giúp SQL Server tái sử dụng execution plan.
- **C.** Vì C# không hỗ trợ nối chuỗi `string` chứa chữ tiếng Việt.
- **D.** Để không cần dùng `SqlConnection`.

### Câu 45
Trong `NhaThuoc.WebApi`, `BoXuLyNgoaiLeNghiepVuMiddleware` đóng vai trò gì khi Service ném `NgoaiLeDuLieuKhongHopLe`, `NgoaiLeKhongCoQuyenTruyCap`, hoặc `NgoaiLeQuyTacNghiepVu`?
- **A.** Nuốt luôn lỗi và trả về HTTP `200 OK`.
- **B.** Bắt ngoại lệ tập trung từ cây `NgoaiLeNghiepVuNhaThuoc`, ánh xạ sang **HTTP status code chuẩn** (`400`, `403`, `409`, ...) và trả thông báo thân thiện mà **không lộ stack trace** ra ngoài.
- **C.** Tự động khởi động lại SQL Server.
- **D.** Ghi đè mọi mật khẩu về mặc định.

### Câu 46
Trong `tests/NhaThuoc.KiemThuDonVi/`, vì sao TV1 có thể chạy pass các unit test của mình **mà không cần SQL Server và không cần code thật của TV2**?
- **A.** Vì TV1 bỏ qua toàn bộ bài test bằng `[Ignore]`.
- **B.** Nhờ dùng `Moq` để tạo **Mock/Stub** cho các Repository và Interface chéo (`ITrucSuKienNhaThuoc`, `IDonViCongViec`, ...) theo đúng chuẩn cô lập (F.I.R.S.T. / AAA).
- **C.** Vì Unit Test luôn chạy trên Google Cloud.
- **D.** Vì `NhaThuoc.KiemThuDonVi` tự tạo một database `LocalDB` mới cho mỗi hàm test.

### Câu 47
Đúng **4 nhóm ca kiểm thử bắt buộc** của bộ `NhaThuoc.KiemThuTichHop` (`17/17 PASS`, tiêu chí `5.2`) gồm:
- **A.** Test màu nút, test font chữ, test kích thước cửa sổ, test logo.
- **B.** (1) Luồng xuyên phân hệ `TV1 ↔ TV2`, (2) **Rollback tiêm lỗi** xuyên phân hệ, (3) Báo cáo liên phân hệ khớp tính tay, (4) **RBAC 3 vai trò** chặn ở tầng Service.
- **C.** Chỉ test chức năng đăng nhập và đổi mật khẩu.
- **D.** Chỉ test CRUD 1 bảng danh mục.

### Câu 48
`KhoKhachHangGiaLapLoi` trong `tests/NhaThuoc.KiemThuTichHop/BanHang/` dùng để kiểm chứng điều gì?
- **A.** Tốc độ render của React.
- **B.** Kịch bản **tiêm lỗi giả lập ở bước cập nhật điểm khách hàng** (TV1) sau khi đã trừ kho lô thuốc (TV2) để chứng minh `DonViCongViecSql.HoanTacGiaoDich()` hoàn tác sạch 100% tồn kho và không để lại hóa đơn mồ côi.
- **C.** Kiểm tra giao diện khi mất Wi-Fi.
- **D.** Tự động thêm 120 bản ghi seed data.

### Câu 49
Trong bài **Mutation Check / Live Fault-Injection** (`5.3`), nếu giảng viên cố ý sửa `>=` thành `>` trong điều kiện kiểm tra tồn kho hoặc tạm tắt `HoanTacGiaoDich()` trong `HoanTatBanHang`, điều gì **phải** xảy ra với một bộ test chất lượng tốt?
- **A.** Toàn bộ 85/85 test vẫn tiếp tục PASS xanh bình thường.
- **B.** Ít nhất **1 ca test phải chuyển sang FAIL đỏ** đúng bản chất (diệt đột biến), chứng minh test không phải *Vanity/Tautology Test*.
- **C.** Trình biên dịch C# phải báo lỗi cú pháp.
- **D.** Visual Studio phải tự đóng lại.

### Câu 50
Điểm cuối kỳ theo thông báo của thầy được tính theo **trung bình điều hòa**: `D = 2 * DTN * DNhom / (DTN + DNhom)`. Nhận xét nào sau đây là **đúng về mặt bản chất**?
- **A.** Chỉ cần `DNhom = 10` và `DTN = 0` thì vẫn được `5.0` điểm qua môn.
- **B.** Trung bình điều hòa **kéo điểm xuống rất mạnh nếu một trong hai đầu điểm bị thấp** (VD: `DNhom = 10`, `DTN = 4` → `D ≈ 5.7`), nên hiểu thật code của nhóm để đạt điểm cao cả `DTN` lẫn `DNhom` là yếu tố quyết định.
- **C.** `DTN` không ảnh hưởng gì tới điểm cuối kỳ.
- **D.** `2 * DTN * DNhom / (DTN + DNhom)` luôn lớn hơn trung bình cộng `(DTN + DNhom) / 2`.

---

<details>
<summary><b>Đáp án & Giải thích ngắn mẫu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn mẫu |
| :-: | :-: | :--- |
| 1 | **B** | `RPT_INV` (`BC01–BC02`) thuộc TV2; `RPT_REV` (`BC03–BC05`) thuộc TV1, trong đó `BC05` nối doanh thu (TV1) với giá vốn lô (TV2). |
| 2 | **B** | Cả 4 UC `07`, `08`, `09`, `11` đều đọc/ghi hoặc tổng hợp dữ liệu xuyên `NhaThuoc.BanHang` ↔ `NhaThuoc.KhoThuoc`. |
| 3 | **B** | Rubric Khóa 2 chặn việc nhân bản bảng/Form CRUD danh mục đơn để thổi phồng khối lượng thay cho nghiệp vụ đa thực thể. |
| 4 | **B** | Snapshot `DonGiaBanLichSu`/`GiaVonLichSu` giúp báo cáo cũ không bị biến động khi `Thuoc.GiaNiemYet` đổi giá mới. |
| 5 | **B** | Đây là 4 bảng Master-Detail trung gian n–n có mang thuộc tính lịch sử (đơn giá nhập, giá vốn, giá bán, giá hoàn). |
| 6 | **B** | `ON DELETE NO ACTION` chặn xóa bản ghi cha ở TV2 khi đã phát sinh chứng từ liên kết ở TV1, giữ nguyên vẹn kiểm toán. |
| 7 | **B** | Bảo toàn quy tắc đồng bộ điểm tích lũy và hạng thành viên ở cả tầng Domain (`KhachHang`) lẫn CSDL (`CHECK`). |
| 8 | **B** | 5 khóa ngoại nối trực tiếp các bảng của TV1 (`KhuyenMai`, `ChiTietHoaDon`, `ChiTietPhieuDoiTra`) sang `Thuoc`/`LoThuoc` của TV2. |
| 9 | **B** | Khuyến mãi toàn đơn không được gắn `IdThuocApDung`; khuyến mãi theo thuốc bắt buộc chỉ rõ `IdThuocApDung`. |
| 10 | **A** | Chỉ giao dịch `HoanTat` mới là doanh thu thực tế; đưa `Nhap`/`DaHuy` vào sẽ làm sai lệch báo cáo tài chính. |
| 11 | **B** | FEFO bắt buộc xuất lô còn hạn, trạng thái `DangBan`, còn tồn và có `HanSuDung` gần nhất trước để tránh hết hạn tồn kho. |
| 12 | **B** | `LoThuoc.TruTonKho` tự cập nhật `HetHan` và ném `NgoaiLeQuyTacNghiepVu` (`BR03`), ngăn bán thuốc quá hạn. |
| 13 | **B** | Khi tồn thực tế về `0`, lô hết hàng nên chuyển `DangBan → HetTon` (khác với `HetHan` hay `DaHuy`). |
| 14 | **B** | Hàng nguyên vẹn trả về kho giúp lô có lại tồn khả dụng nên chuyển `HetTon → DangBan`. |
| 15 | **B** | Chỉ hủy nhập được khi toàn bộ số lượng lô vẫn còn nguyên vẹn (chưa bán hoặc hủy bớt). |
| 16 | **B** | `HoaDon.Huy` khóa chặt đồng thời RBAC `QuanTriVien`, hạn `≤ 24h`, lý do hủy, chưa hủy lần 2 và chưa có phiếu đổi/trả active. |
| 17 | **B** | `ChungTuCoSo.DamBaoTrangThai` là State Guard dùng chung, ném `NgoaiLeChuyenTrangThaiKhongHopLe` khi thao tác sai trạng thái. |
| 18 | **B** | Bảo vệ ở tầng Service (`KiemTraVaiTro`) chống trường hợp vượt qua UI gọi thẳng API/Service để thực hiện quyền cấm (`403`). |
| 19 | **B** | Anemic Model là lớp rỗng toàn `get/set` công khai, không có bất biến/hành vi. |
| 20 | **B** | `AsReadOnly()` ngăn code ngoài sửa thẳng `_danhSachChiTiet`, buộc phải đi qua `ThemDongChiTiet`/`XoaDongChiTiet` để tính lại tiền. |
| 21 | **B** | `NhaThuoc.KhoThuoc` và `NhaThuoc.BanHang` chỉ trỏ tới `NhaThuoc.DungChung` → 0 phụ thuộc vòng giữa 2 phân hệ và 0 phụ thuộc hạ tầng. |
| 22 | **B** | Tách sạch lõi giúp chạy Headless Unit Test không cần DB và thay đổi UI/DB mà không phải đụng vào Domain/Service. |
| 23 | **C** | `ChiTietHoaDon` gắn chặt vòng đời với `HoaDon` (nếu không có hóa đơn cha thì không có dòng chi tiết hóa đơn). |
| 24 | **A** | Lớp `DichVuKho` thực thi hợp đồng giao diện `IDichVuKho` là quan hệ Realization (`<\|..`). |
| 25 | **B** | `KhachHang` tồn tại độc lập với `HoaDon` (khách vãng lai không cần `IdKhachHang`), nên là Aggregation. |
| 26 | **B** | 2 cây kế thừa chính của `NhaThuoc.DungChung` là `ChungTuCoSo` (chứng từ) và `DoiTuongNguoiCoSo` (con người/đối tác). |
| 27 | **B** | `BoKiemToanChungTu` chạy đa hình trên `ChungTuCoSo` cho cả chứng từ TV1 & TV2 mà không kiểm tra kiểu `is`/`as`. |
| 28 | **B** | Lớp con phá vỡ hợp đồng của kiểu cha (ném ngoại lệ khi gọi hàm cha hứa hoạt động) là vi phạm LSP kinh điển. |
| 29 | **B** | `protected set` + validate qua hàm nội bộ đảm bảo không tạo/cập nhật được đối tượng sai định dạng. |
| 30 | **B** | `CauHinhPhuThuoc.cs` là nơi duy nhất lắp ráp/đăng ký DI cho toàn bộ hệ thống. |
| 31 | **A** | Tách interface đọc và ghi giúp bên chỉ tra cứu (`IDichVuTruyVanKho`) không phụ thuộc vào quyền trừ/hoàn kho. |
| 32 | **B** | Thêm Concrete class mới cài đặt `IChienLuocGiamGiaStrategy` mà không sửa code cũ chính là tuân thủ OCP. |
| 33 | **B** | `Strategy` thuộc *Behavioral*; dự án có 4 chiến lược giảm giá cài đặt `IChienLuocGiamGiaStrategy`. |
| 34 | **B** | `NhaMayXuatBaoCaoFactory` đóng gói việc chọn/tạo exporter theo `maDinhDang`, thêm định dạng mới chỉ cần `DangKy(...)`. |
| 35 | **A** | `TrucSuKienNhaThuoc` quản lý đăng ký/phát sự kiện; 3 Observer phản ứng cập nhật cảnh báo tồn thấp, cận hạn và Dashboard. |
| 36 | **B** | Trade-off thực tế của Observer là khó debug luồng gián tiếp và rò rỉ bộ nhớ nếu quên hủy đăng ký (`HuyDangKy(...)`/`Dispose`). |
| 37 | **B** | Facade gom toàn bộ quy trình bán hàng nhiều bước sau 1 hàm gọn gàng `HoanTatBanHang` / `HuyHoaDon`. |
| 38 | **B** | Tách Service/Facade tránh lặp logic nghiệp vụ, giữ Controller mỏng và giúp unit test không phụ thuộc HTTP/DB. |
| 39 | **D** | Rubric quy định rõ Repository/MVC không được tính thay thế cho mẫu GoF đa hình. |
| 40 | **A** | Nhờ DIP (`NhaThuoc.BanHang` chỉ gọi `IDichVuKho`), thay đổi nội bộ của `NhaThuoc.KhoThuoc` không làm gãy `NhaThuoc.BanHang`. |
| 41 | **B** | Dùng chung 1 `SqlConnection` + `SqlTransaction` trong `DonViCongViecSql` đảm bảo mọi bước cùng thành công hoặc cùng hủy bỏ. |
| 42 | **B** | Tránh thông báo sự kiện sai lệch cho các Observer khi DB thực tế đã `HoanTacGiaoDich()`. |
| 43 | **C** | Mật khẩu được băm 1 chiều có salt bằng `PBKDF2-SHA256`, không lưu plaintext. |
| 44 | **B** | Parameterized SQL tách biệt lệnh SQL và dữ liệu người dùng, chống SQL Injection triệt để. |
| 45 | **B** | `BoXuLyNgoaiLeNghiepVuMiddleware` chuyển ngoại lệ miền sang HTTP status chuẩn, giấu stack trace nhạy cảm. |
| 46 | **B** | `Moq` thay thế interface phụ thuộc bằng Fake/Stub/Mock nên test chạy độc lập trong bộ nhớ, 0 cần DB. |
| 47 | **B** | 4 nhóm Integration Test bắt buộc của mục `5.2`: luồng liên PH, Rollback tiêm lỗi, báo cáo khớp tay, RBAC 3 vai trò. |
| 48 | **B** | Mô phỏng lỗi ở bước TV1 để xác nhận `DonViCongViecSql.HoanTacGiaoDich()` hoàn tác sạch dữ liệu TV2. |
| 49 | **B** | Nếu tiêm lỗi mà test vẫn xanh thì test không bắt được lỗi thực chất (Vanity/Tautology Test). |
| 50 | **B** | Với trung bình điều hòa, nếu `DTN = 0` thì `D = 0` dù `DNhom = 10`; cần vững cả bài nhóm lẫn hiểu code cá nhân. |

</details>
