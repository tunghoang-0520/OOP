# Đề 10 — Trắc nghiệm Cơ bản: Kiến trúc 3 tầng, ACID, RBAC, Bảo mật & Kiểm thử tự động

> **Phạm vi:** 50 câu nhập môn, ngắn gọn, bám sát mã nguồn thật của **PharmCare Pro** (MI4090 – Nhóm 6).
> **Ánh xạ Checklist:** Tiêu chí `4.3`, `2.2`, `3.3`, `5.1–5.3` & Khóa 3–4 — 3 tầng 0 vòng, ACID, RBAC, 85/85 Test, 5 Quality Gates.
> **Trọng tâm:** 30% kiến trúc & OOP cơ bản (~15 câu) · 70% code hệ thống & Unit Test đơn giản (~35 câu).
> **Cách học:** Tự chọn đáp án trước, sau đó mở khung `<details>` ở cuối tệp để xem đáp án và giải thích.

---

## Phần 1 — Kiến trúc 3 tầng & Nguyên lý OOP cơ bản (Câu 1–10) · [Tiêu chí 4.3]

### Câu 1
Trong kiến trúc 3 tầng của PharmCare Pro, dự án nào đóng vai trò là tầng Trình diễn (Presentation Layer)?
- **A.** `NhaThuoc.HaTang` vì dự án này chứa các lớp kết nối và truy vấn SQL.
- **B.** `NhaThuoc.WebApi` cùng giao diện web `pharmacy-web` chạy bằng React.
- **C.** `NhaThuoc.DungChung` vì dự án này định nghĩa các thực thể nền tảng.
- **D.** `NhaThuoc.KiemThuDonVi` vì dự án này chạy kiểm thử hành vi hệ thống.

### Câu 2
Vì sao dự án `NhaThuoc.DungChung` không tham chiếu tới bất kỳ dự án nào khác?
- **A.** Để làm hạt nhân dùng chung thuần C#, không bị phụ thuộc ngược.
- **B.** Để cho phép các controller gọi thẳng câu lệnh SQL tới máy chủ.
- **C.** Để biên dịch riêng phần giao diện React mà không cần trình duyệt.
- **D.** Để tự động xóa toàn bộ bảng dữ liệu mỗi khi ứng dụng khởi động.

### Câu 3
Theo sơ đồ phụ thuộc `.csproj`, hai phân hệ `NhaThuoc.KhoThuoc` (TV2) và `NhaThuoc.BanHang` (TV1) có quan hệ thế nào?
- **A.** `NhaThuoc.BanHang` tham chiếu trực tiếp vào `NhaThuoc.KhoThuoc`.
- **B.** `NhaThuoc.KhoThuoc` tham chiếu trực tiếp vào `NhaThuoc.BanHang`.
- **C.** Hai phân hệ tham chiếu chéo nhau để dùng chung các lớp dữ liệu SQL.
- **D.** Cả hai chỉ tham chiếu `NhaThuoc.DungChung`, không phụ thuộc nhau.

### Câu 4
Trong `PharmCare Pro`, việc không để `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc` gọi chéo nhau giúp tránh lỗi nào?
- **A.** Lỗi tràn bộ nhớ khi tạo quá nhiều chuỗi văn bản trong vòng lặp.
- **B.** Lỗi sai mật khẩu khi người dùng đăng nhập vào giao diện web.
- **C.** Lỗi phụ thuộc vòng (Circular Dependency) khiến khó tách và bảo trì.
- **D.** Lỗi mất kết nối mạng khi máy khách tải tệp hình ảnh trên trình duyệt.

### Câu 5
Lợi ích chính của việc không viết câu lệnh SQL trong `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc` là gì?
- **A.** Dễ kiểm thử nghiệp vụ độc lập và dễ đổi loại CSDL về sau.
- **B.** Giúp câu lệnh SQL luôn chạy nhanh hơn gấp mười lần bình thường.
- **C.** Không cần phải cài đặt công cụ biên dịch .NET khi chạy ứng dụng.
- **D.** Loại bỏ hoàn toàn nhu cầu phân quyền người dùng trên máy chủ.

### Câu 6
Trong PharmCare Pro, dự án nào chịu trách nhiệm cài đặt kết nối SQL Server và băm mật khẩu?
- **A.** `NhaThuoc.DungChung` vì chứa các giao diện hợp đồng dùng chung.
- **B.** `NhaThuoc.HaTang` vì đây là tầng Hạ tầng dữ liệu và kỹ thuật.
- **C.** `NhaThuoc.KhoThuoc` vì phân hệ này quản lý trực tiếp các lô thuốc.
- **D.** `NhaThuoc.KiemThuDonVi` vì đây là nơi lưu trữ dữ liệu mẫu thử.

### Câu 7
Quan sát khai báo sau của `ThanhToanFacade`, việc nhận `IDichVuKho` qua constructor thể hiện nguyên lý nào?

```csharp
public ThanhToanFacade(
    IDichVuKho dichVuKho,
    IDonViCongViec donViCongViec)
```

- **A.** Kế thừa đa cấp giữa các thực thể hóa đơn và lô thuốc ở trong kho.
- **B.** Nạp chồng toán tử để cộng trừ số lượng tồn kho nhanh gọn hơn.
- **C.** Phụ thuộc vào interface trừu tượng thay vì lớp cụ thể của TV2.
- **D.** Đóng gói toàn bộ dữ liệu vào biến toàn cục tĩnh để dễ truy cập.

### Câu 8
Từ khóa `sealed` trong khai báo `public sealed class DonViCongViecSql` có ý nghĩa cơ bản là gì?
- **A.** Biến lớp này thành lớp trừu tượng bắt buộc lớp con ghi đè hàm.
- **B.** Cho phép mọi dự án tự do kế thừa và sửa đổi hành vi của lớp.
- **C.** Tự động khóa bảng dữ liệu trên SQL Server khi tạo đối tượng mới.
- **D.** Ngăn không cho các lớp khác kế thừa trực tiếp từ lớp này nữa.

### Câu 9
Vì sao `NhaThuoc.WebApi` cần tham chiếu tới cả `DungChung`, `BanHang`, `KhoThuoc` và `HaTang`?
- **A.** Để gộp tất cả các lớp nghiệp vụ thành một tệp mã nguồn duy nhất.
- **B.** Để làm nơi lắp ráp phụ thuộc (Composition Root) và mở các API.
- **C.** Để viết thêm các câu lệnh SQL trực tiếp bên trong mỗi controller.
- **D.** Để chạy trực tiếp các bài kiểm thử đơn vị mỗi khi có request tới.

### Câu 10
Sự khác nhau cơ bản nhất giữa `NhaThuoc.KiemThuDonVi` và `NhaThuoc.KiemThuTichHop` là gì?
- **A.** Kiểm thử đơn vị dùng Mock không cần SQL; tích hợp có dùng `HaTang`.
- **B.** Kiểm thử đơn vị chỉ chạy trên trình duyệt; tích hợp chạy bằng Excel.
- **C.** Kiểm thử đơn vị chỉ kiểm tra giao diện web; tích hợp chỉ kiểm tra CSS.
- **D.** Cả hai dự án đều bắt buộc kết nối trực tiếp tới SQL Server thật.

---

## Phần 2 — Giao dịch ACID & `DonViCongViecSql` (Câu 11–20) · [Tiêu chí 2.2]

### Câu 11
Trong `PharmCare Pro`, `DonViCongViecSql` bảo đảm tính nguyên tử (**A** trong ACID) khi `ThanhToanFacade` bán thuốc nghĩa là gì?
- **A.** Dữ liệu hóa đơn luôn được nén tự động trước khi gửi qua mạng cho khách.
- **B.** Mọi nhân viên đều có quyền giống nhau khi xem báo cáo doanh thu tuần.
- **C.** Trừ `LoThuoc` và lưu `HoaDon` cùng thành công hoặc cùng hoàn tác.
- **D.** Hệ thống chỉ cho phép lưu đúng một hóa đơn trong cả một ngày bán.

### Câu 12
Trong `DonViCongViecSql`, phương thức `BatDauGiaoDich()` thực hiện lời gọi ADO.NET nào?
- **A.** Gọi `_giaoDich.Commit()` để lưu ngay mọi thay đổi xuống ổ cứng.
- **B.** Gọi `_ketNoi.Close()` để đóng kết nối SQL Server đang mở sẵn.
- **C.** Gọi `_giaoDich.Rollback()` để hoàn tác các thao tác vừa thực thi.
- **D.** Gọi `ketNoi.BeginTransaction()` để mở một giao dịch CSDL mới.

### Câu 13
Xem đoạn code sau trong `DonViCongViecSql.cs`. Điều gì xảy ra nếu đã có giao dịch đang mở?

```csharp
if (_giaoDich is not null)
    throw new NgoaiLeQuyTacNghiepVu("Đã tồn tại một giao dịch CSDL...");
```

- **A.** Ném ngoại lệ quy tắc nghiệp vụ để cấm mở giao dịch lồng nhau.
- **B.** Tự động đóng giao dịch cũ rồi ghi đè bằng giao dịch mới nhất.
- **C.** Bỏ qua lời gọi mới và tự động gọi `Commit()` cho dữ liệu cũ.
- **D.** Sao chép giao dịch hiện tại sang một cơ sở dữ liệu dự phòng khác.

### Câu 14
Khi lưu hóa đơn lỗi giữa chừng sau khi đã trừ tồn kho, `ThanhToanFacade` cần gọi hàm nào?
- **A.** Gọi `XacNhanGiaoDich()` để giữ nguyên phần tồn kho vừa bị trừ ra.
- **B.** Gọi `HoanTacGiaoDich()` để trả dữ liệu về trước giao dịch.
- **C.** Gọi `BatDauGiaoDich()` lần nữa để chạy lại từ bước tạo kết nối.
- **D.** Gọi `DangKySauCommit()` để ghi đè thông báo lỗi vào hóa đơn cũ.

### Câu 15
Xem đoạn code `try / catch` trong `ThanhToanFacade.HuyHoaDon`. Vì sao có lệnh `throw;` ở dòng cuối?

```csharp
catch
{
    _donViCongViec.HoanTacGiaoDich();
    throw;
}
```

- **A.** Để nuốt hoàn toàn lỗi và trả về hóa đơn thành công cho máy khách.
- **B.** Để đổi mọi lỗi bất kỳ thành mã trạng thái HTTP 200 ở tầng API.
- **C.** Để xóa hết bộ nhớ RAM tạm của ứng dụng ngay sau khi hoàn tác.
- **D.** Để hoàn tác giao dịch xong vẫn báo lỗi gốc lên tầng xử lý trên.

### Câu 16
Trong `DonViCongViecSql.TaoLenh()`, dòng `lenhSql.Transaction = _giaoDich;` có tác dụng gì?
- **A.** Mã hóa toàn bộ chuỗi câu lệnh SQL bằng thuật toán SHA256 mạnh.
- **B.** Buộc câu lệnh SQL tự động chạy ở chế độ chỉ đọc dữ liệu cũ.
- **C.** Gắn câu lệnh vào giao dịch để có thể Commit hoặc Rollback.
- **D.** Xóa toàn bộ tham số đầu vào của câu lệnh trước khi gửi máy chủ.

### Câu 17
Quan sát `DonViCongViecSql.XacNhanGiaoDich()` dưới đây. Các hành động trong `danhSachCanChay` được thực thi khi nào?

```csharp
_giaoDich.Commit();
daXacNhan = true;
if (daXacNhan)
    foreach (Action hanhDong in danhSachCanChay) hanhDong();
```

- **A.** Chỉ sau khi `_giaoDich.Commit()` đã xác nhận thành công vào CSDL.
- **B.** Ngay trước khi bắt đầu mở kết nối tới máy chủ SQL Server thật.
- **C.** Song song cùng lúc trước khi kiểm tra các quy tắc trừ tồn kho.
- **D.** Ngay cả khi `_giaoDich.Commit()` ném ngoại lệ lỗi truy cập dữ liệu.

### Câu 18
Vì sao `ThanhToanFacade` chỉ gọi `_trucSuKien.PhatSuKien(...)` sau khi giao dịch đã Commit xong?
- **A.** Để làm tăng tốc độ truy vấn các bảng sản phẩm bên trong SQL Server.
- **B.** Vì sự kiện trong C# không thể khai báo nếu chưa đóng kết nối DB.
- **C.** Để tránh báo sự kiện hoàn tất sai nếu giao dịch bị Rollback sau đó.
- **D.** Để giảm dung lượng tệp cài đặt của giao diện web phía người dùng.

### Câu 19
Hàm `Dispose()` trong `DonViCongViecSql` được gọi ở cuối phạm vi `using` nhằm mục đích gì?
- **A.** Tự động lưu vĩnh viễn mọi hóa đơn chưa kịp gọi `XacNhanGiaoDich()`.
- **B.** Giải phóng `_giaoDich` và `_ketNoi`, tránh rò rỉ kết nối SQL.
- **C.** Phát lại toàn bộ sự kiện bán hàng đã lưu trong phiên làm việc cũ.
- **D.** Nâng cấp quyền người dùng hiện tại lên vai trò `QuanTriVien` mới.

### Câu 20
Trong `DonViCongViecSql`, nếu gọi `DangKySauCommit(hanhDong)` khi không có giao dịch mở (`_giaoDich` là `null`) thì sao?
- **A.** Hệ thống bỏ qua hành động và không thực thi bất kỳ lệnh nào cả.
- **B.** Hệ thống ném ngoại lệ `NgoaiLeDuLieuKhongHopLe` dừng chương trình.
- **C.** Hệ thống tự động mở một giao dịch mới rồi chờ đến khi tắt máy.
- **D.** Hệ thống thực thi trực tiếp `hanhDong()` ngay tại thời điểm gọi.

---

## Phần 3 — Phân quyền RBAC tại Service (Câu 21–28) · [Tiêu chí 3.3]

### Câu 21
Trong `PharmCare Pro`, cơ chế **RBAC** qua `KiemTraVaiTro` kiểm tra quyền truy cập dựa trên yếu tố nào?
- **A.** Dựa trên tốc độ mạng và dung lượng ổ cứng của máy tính đang dùng.
- **B.** Dựa trên 3 vai trò `QuanTriVien`, `DuocSi` và `ThuKho`.
- **C.** Dựa trên màu sắc giao diện sáng hoặc tối mà người dùng chọn.
- **D.** Dựa trên thời gian máy tính khởi động từ lần cập nhật gần nhất.

### Câu 22
Vì sao phải kiểm tra quyền bằng `KiemTraVaiTro` trong Service thay vì chỉ ẩn nút trên giao diện UI?
- **A.** Vì kẻ xấu vẫn có thể gọi thẳng HTTP API bỏ qua giao diện web.
- **B.** Vì trình duyệt web không hỗ trợ thuộc tính ẩn hoặc khóa các nút.
- **C.** Vì mã JavaScript không thể hiển thị tên vai trò trên màn hình.
- **D.** Vì ẩn nút trên UI sẽ làm hỏng câu lệnh băm mật khẩu ở máy chủ.

### Câu 23
Xem đoạn code trong `KiemTraVaiTro.YeuCauDaDangNhap`. Hàm này sẽ làm gì khi `!nguCanh.DaDangNhap`?

```csharp
if (!nguCanh.DaDangNhap || nguCanh.IdNguoiDung is null or <= 0)
    throw new NgoaiLeKhongCoQuyenTruyCap(...);
```

- **A.** Tự động đăng nhập tạm bằng tài khoản quản trị viên mặc định sẵn.
- **B.** Trả về giá trị `0` để Service tiếp tục xử lý hóa đơn bình thường.
- **C.** Ném `NgoaiLeKhongCoQuyenTruyCap` chặn ngay ở đầu phương thức.
- **D.** Lưu yêu cầu lại vào bộ nhớ đệm chờ người dùng đăng nhập ngày mai.

### Câu 24
Sự khác nhau giữa `KiemTraVaiTro.YeuCauVaiTro` và `KiemTraVaiTro.CoBatKyVaiTroNao` là gì?
- **A.** Một hàm chạy ở giao diện React, còn hàm kia chỉ chạy ở SQL Server.
- **B.** Hai hàm hoàn toàn giống nhau và đều luôn ném ngoại lệ khi sai quyền.
- **C.** `CoBatKyVaiTroNao` tự động nâng quyền người dùng lên vai trò hợp lệ.
- **D.** `YeuCauVaiTro` ném ngoại lệ khi sai; `CoBatKyVaiTroNao` trả `bool`.

### Câu 25
Đọc dòng chú thích và code trong `KiemTraVaiTro.YeuCauVaiTro`. Biến `chiQuanTriVien` dùng để bảo vệ điều gì?

```csharp
bool chiQuanTriVien = cacVaiTroDuocPhep.All(v => v == VaiTroNguoiDung.QuanTriVien);
bool duocPhep = chiQuanTriVien
    ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien : ...;
```

- **A.** Cấm ma trận quyền động nâng quyền chốt chỉ dành cho `QuanTriVien`.
- **B.** Cho phép mọi dược sĩ tự cấp quyền quản trị viên khi bán hàng đêm.
- **C.** Tự động xóa tài khoản quản trị viên nếu có nhiều người đăng nhập.
- **D.** Tắt toàn bộ cơ chế kiểm tra quyền khi ứng dụng chạy ở môi trường thật.

### Câu 26
Phương thức `KiemTraVaiTro.YeuCauIdNguoiDungHienTai(nguCanh)` giúp ích gì cho các chứng từ?
- **A.** Tạo ngẫu nhiên một mã khách hàng mới cho mỗi lần xuất hóa đơn.
- **B.** Lấy mật khẩu dạng văn bản thuần để ghi trực tiếp vào tệp nhật ký.
- **C.** Xác thực đã đăng nhập và trả `IdNguoiDung` hợp lệ để gán người lập.
- **D.** Đổi vai trò người dùng hiện tại sang tài khoản không có mật khẩu.

### Câu 27
Trong `KiemTraVaiTro.cs`, khai báo `private static readonly AsyncLocal<...> CacVaiTroChucNangDong` giúp đảm bảo điều gì?
- **A.** Lưu trữ vĩnh viễn danh sách quyền xuống tệp văn bản trên ổ cứng.
- **B.** Cô lập phạm vi quyền động theo từng luồng xử lý request bất đồng bộ.
- **C.** Dùng chung một biến quyền duy nhất cho tất cả khách truy cập cùng lúc.
- **D.** Tự động mã hóa toàn bộ tên vai trò trước khi gửi sang trình duyệt.

### Câu 28
Trong lớp `KiemTraVaiTro`, khi đối tượng trả về từ `BatDauPhamViChucNangDong` được gọi `Dispose()`, điều gì xảy ra?
- **A.** Xóa toàn bộ người dùng đang hoạt động khỏi cơ sở dữ liệu máy chủ.
- **B.** Đóng kết nối SQL Server và hủy bỏ giao dịch đang mở trong kho.
- **C.** Nâng cấp phạm vi hiện tại sang chế độ không kiểm tra phân quyền nữa.
- **D.** Khôi phục giá trị quyền động về trạng thái `_truocDo` ban đầu.

---

## Phần 4 — Bảo mật cơ bản: Băm mật khẩu & Parameterized SQL (Câu 29–35) · [Tiêu chí 2.2]

### Câu 29
Trong `PharmCare Pro`, vì sao bảng `dbo.NguoiDung` lưu cột `MatKhauBam` qua `BoBamMatKhauPbkdf2` thay vì mật khẩu thuần?
- **A.** Để quản trị viên dễ dàng đọc lại mật khẩu khi khách hàng hỏi qua điện thoại.
- **B.** Để làm ngắn dung lượng ổ cứng của toàn bộ máy chủ cơ sở dữ liệu hơn.
- **C.** Để nếu lộ bảng dữ liệu thì kẻ xấu vẫn không đọc được mật khẩu gốc.
- **D.** Để người dùng không cần nhập mật khẩu mỗi lần đăng nhập lại hệ thống.

### Câu 30
Trong `BoBamMatKhauPbkdf2`, việc thêm **salt** (`muoi`) ngẫu nhiên 16 byte có tác dụng chính là gì?
- **A.** Hai mật khẩu giống nhau cho chuỗi băm khác nhau, chống Rainbow Table.
- **B.** Giúp giải mã ngược từ chuỗi băm về lại đúng mật khẩu gốc ban đầu.
- **C.** Giúp giảm số vòng lặp thuật toán xuống còn một để chạy nhanh nhất.
- **D.** Thay thế hoàn toàn vai trò của tên đăng nhập trong bảng người dùng.

### Câu 31
Quan sát chuỗi định dạng được `BoBamMatKhauPbkdf2.BamMatKhau` ghép lại bằng ký tự `$`. Nó gồm 4 phần nào?

```csharp
return string.Join(KyTuPhanCach, DinhDanhThuatToan,
    _soVongLap.ToString(...), Convert.ToBase64String(muoi),
    Convert.ToBase64String(khoaDanXuat));
```

- **A.** Tên người dùng, vai trò, mật khẩu gốc và ngày tạo tài khoản mới.
- **B.** Tên thuật toán, số vòng lặp, muối Base64 và khóa dẫn xuất Base64.
- **C.** Địa chỉ IP máy chủ, tên bảng SQL, tên cột và thời gian đăng nhập.
- **D.** Mã hóa đơn, số tiền giảm giá, tên thuốc và chữ ký số Base64.

### Câu 32
Xem dòng kiểm tra trong constructor của `BoBamMatKhauPbkdf2`. Điều gì xảy ra nếu truyền `soVongLap = 500`?

```csharp
if (soVongLap < SoVongLapToiThieu) // 10_000
    throw new NgoaiLeDuLieuKhongHopLe("Số vòng lặp PBKDF2 phải tối thiểu...");
```

- **A.** Hệ thống tự động đổi thành `100_000` mà không thông báo cho người gọi.
- **B.** Hệ thống vẫn chấp nhận `500` và ghi cảnh báo vào giao diện trình duyệt.
- **C.** Hệ thống bỏ qua bước băm và lưu thẳng mật khẩu thuần vào bộ nhớ.
- **D.** Ném `NgoaiLeDuLieuKhongHopLe` vì dưới ngưỡng an toàn `10_000` vòng.

### Câu 33
Trong `BoBamMatKhauPbkdf2.XacThucMatKhau`, vì sao dùng `CryptographicOperations.FixedTimeEquals`?
- **A.** So sánh thời gian cố định, chống đo thời gian (Timing Attack).
- **B.** Để tự động sửa lại các ký tự gõ sai nhẹ trong mật khẩu của người dùng.
- **C.** Để chuyển đổi chuỗi chữ hoa và chữ thường coi như bằng nhau hoàn toàn.
- **D.** Để so sánh mật khẩu nhanh hơn bằng cách dừng ngay ở byte đầu tiên lệch.

### Câu 34
Xem câu lệnh SQL trong `KhoLoThuocSql.cs`. Cách viết `@IdLoThuoc` giúp chống loại tấn công nào?

```csharp
WHERE IdLoThuoc = @IdLoThuoc;
...
TroGiupKhoSql.ThemThamSo(lenhSql, "@IdLoThuoc", SqlDbType.Int, idLoThuoc);
```

- **A.** Tấn công làm tràn bộ nhớ RAM do hình ảnh sản phẩm quá nặng.
- **B.** Tấn công SQL Injection nhờ tách riêng dữ liệu với mã lệnh SQL.
- **C.** Tấn công giả mạo chứng chỉ SSL trên trình duyệt của khách hàng.
- **D.** Tấn công làm mất điện đột ngột tại máy chủ cơ sở dữ liệu kho.

### Câu 35
Trong `TroGiupKhoSql.ThemThamSo`, dòng `thamSo.Value = giaTri ?? DBNull.Value;` dùng để xử lý tình huống nào?
- **A.** Khi số lượng thuốc trong kho vượt quá giới hạn kiểu số nguyên `int`.
- **B.** Khi chuỗi tên thuốc có chứa dấu tiếng Việt hoặc khoảng trắng thừa.
- **C.** Khi giá trị C# là `null`, chuyển sang `DBNull.Value` đúng chuẩn SQL.
- **D.** Khi máy chủ từ chối mật khẩu kết nối và yêu cầu nhập lại ngay.

---

## Phần 5 — HTTP Status & `BoXuLyNgoaiLeNghiepVuMiddleware` (Câu 36–40) · [Tiêu chí 2.2]

### Câu 36
Trong `BoXuLyNgoaiLeNghiepVuMiddleware`, ngoại lệ `NgoaiLeDuLieuKhongHopLe` được ánh xạ sang mã HTTP nào?
- **A.** `403 Forbidden` (không đủ quyền thực hiện thao tác).
- **B.** `409 Conflict` (xung đột dữ liệu tồn kho khả dụng).
- **C.** `500 Internal Server Error` (lỗi hệ thống bất ngờ).
- **D.** `400 Bad Request` (dữ liệu đầu vào chưa hợp lệ).

### Câu 37
Khi dược sĩ gọi API vượt quyền, `BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ `NgoaiLeKhongCoQuyenTruyCap` sang mã HTTP nào?
- **A.** `400 Bad Request` báo dữ liệu đầu vào sai định dạng.
- **B.** `403 Forbidden` báo không có quyền truy cập chức năng.
- **C.** `409 Conflict` báo xung đột số lượng tồn kho trong từng lô.
- **D.** `422 Unprocessable Entity` báo sai quy tắc nghiệp vụ.

### Câu 38
Khi bán thuốc vượt tồn kho, `BoXuLyNgoaiLeNghiepVuMiddleware` trả `NgoaiLeKhongDuTonKho` về mã HTTP nào?
- **A.** `400 Bad Request` kèm danh sách các vai trò yêu cầu.
- **B.** `403 Forbidden` kèm địa chỉ IP của máy khách gửi lên.
- **C.** `409 Conflict` kèm `idThuoc`, số lượng yêu cầu và khả dụng.
- **D.** `500 Internal Server Error` kèm toàn bộ stack trace chi tiết.

### Câu 39
Trong `BoXuLyNgoaiLeNghiepVuMiddleware`, `NgoaiLeChuyenTrangThaiKhongHopLe` và `NgoaiLeQuyTacNghiepVu` trả mã HTTP nào?
- **A.** `422 Unprocessable Entity` báo lỗi quy tắc hoặc trạng thái.
- **B.** `403 Forbidden` báo tài khoản hiện tại chưa đăng nhập hệ thống.
- **C.** `400 Bad Request` do thiếu đường dẫn địa chỉ URL yêu cầu.
- **D.** `500 Internal Server Error` do máy chủ SQL bị ngừng chạy.

### Câu 40
Xem nhánh `default` trong `BoXuLyNgoaiLeNghiepVuMiddleware`. Vì sao không trả thẳng `ngoaiLe.StackTrace` về JSON?

```csharp
_nhatKy.LogError(ngoaiLe, "Lỗi hệ thống không mong muốn: {Message}", ngoaiLe.Message);
maTrangThai = StatusCodes.Status500InternalServerError;
thongBao = "Đã xảy ra lỗi hệ thống không mong muốn...";
```

- **A.** Vì kiểu dữ liệu JSON không thể chứa chuỗi ký tự dài quá một dòng.
- **B.** Vì trình duyệt sẽ tự động tắt nếu nhận phản hồi mã lỗi HTTP 500.
- **C.** Vì stack trace luôn rỗng khi ứng dụng chạy trên nền tảng .NET 8.
- **D.** Để ghi log nội bộ mà không lộ chi tiết mã nguồn nhạy cảm ra ngoài.

---

## Phần 6 — Đọc hiểu Unit Test cơ bản (Câu 41–50) · [Tiêu chí 5.1, 5.2, 5.3 & Khóa 3–4]

### Câu 41
Trong bộ `85/85` test (Gate `G2` của 5 Quality Gates), các bài trong `KiemThuLoThuoc.cs` theo mô hình **AAA** nào?
- **A.** Add – Apply – Archive (thêm dữ liệu, áp dụng, lưu trữ).
- **B.** Auth – Audit – Alert (xác thực, kiểm toán, cảnh báo).
- **C.** Arrange – Act – Assert (chuẩn bị, thực thi, kiểm chứng).
- **D.** Async – Await – Abort (bất đồng bộ, chờ đợi, hủy bỏ).

### Câu 42
Thuộc tính `[Fact]` trong xUnit (thấy trong `KiemThuLoThuoc.cs`) dùng để đánh dấu loại hàm kiểm thử nào?
- **A.** Một ca kiểm thử độc lập duy nhất, không nhận tham số đầu vào.
- **B.** Một ca kiểm thử chạy lặp lại vô tận cho đến khi nhấn dừng.
- **C.** Một hàm hỗ trợ tạo dữ liệu giả mà không thực hiện kiểm tra.
- **D.** Một hàm chỉ chạy khi đã kết nối thành công tới SQL Server.

### Câu 43
Quan sát đoạn code trong `KiemThuLoThuoc.cs`. Vì sao bài test này dùng `[Theory]` và `[InlineData]`?

```csharp
[Theory]
[InlineData("2026-12-01")]
[InlineData("2026-11-30")]
public void UT02_TruTonKho_KhiLoHetHan...(string chuoiHanSuDung)
```

- **A.** Để gộp hai hàm khởi tạo lớp thành một hàm dựng duy nhất.
- **B.** Để chạy cùng lúc với dữ liệu thật lấy trực tiếp từ SQL Server.
- **C.** Để bỏ qua toàn bộ lỗi ngoại lệ phát sinh trong lúc chạy test.
- **D.** Để chạy lại một kịch bản test với nhiều bộ dữ liệu đầu vào.

### Câu 44
Xem phần `Assert` sau trong `KiemThuLoThuoc.cs`. Lệnh `Assert.Equal(0, lo.SoLuongTon);` kiểm tra điều gì?

```csharp
lo.TruTonKho(soLuong: 20, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh);
Assert.Equal(0, lo.SoLuongTon);
Assert.Equal(TrangThaiLoThuoc.HetTon, lo.TrangThai);
```

- **A.** Kiểm tra `lo.SoLuongTon` khác `0` sau khi gọi hàm trừ tồn kho.
- **B.** Kiểm tra `lo.SoLuongTon` bằng đúng giá trị kỳ vọng là `0`.
- **C.** Gán giá trị `0` trực tiếp vào thuộc tính `lo.SoLuongTon` mới.
- **D.** Bỏ qua kiểm tra số lượng tồn và chỉ kiểm tra trạng thái lô.

### Câu 45
Trong `KiemThuLoThuoc.cs`, ý nghĩa của đoạn code `Assert.Throws<NgoaiLeKhongDuTonKho>(...)` là gì?

```csharp
NgoaiLeKhongDuTonKho ngoaiLe = Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
    lo.TruTonKho(soLuong: 21, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh));
```

- **A.** Khẳng định hàm phải ném đúng loại ngoại lệ `NgoaiLeKhongDuTonKho`.
- **B.** Ngăn không cho hàm `TruTonKho` ném ra bất kỳ ngoại lệ nào cả.
- **C.** Chuyển đổi lỗi thiếu tồn thành thông báo thành công màu xanh.
- **D.** Bắt ngoại lệ để tự động tăng số lượng tồn kho lên đúng `21`.

### Câu 46
Trong `KiemThuLoThuoc.cs`, lệnh `Assert.Contains("BR03", ngoaiLe.Message);` sẽ **Pass** khi nào?
- **A.** Khi thông báo lỗi `ngoaiLe.Message` hoàn toàn rỗng hoặc là `null`.
- **B.** Khi thông báo lỗi có độ dài chính xác đúng bốn ký tự bất kỳ.
- **C.** Khi thông báo lỗi có chứa chuỗi con `"BR03"` ở bên trong nó.
- **D.** Khi thông báo lỗi không chứa ký tự chữ cái in hoa nào cả.

### Câu 47
Trong `KiemThuThanhToanFacade.cs` (mock chéo `Moq` chống Khóa 4), `new Mock<IDichVuKho>()` tạo ra đối tượng gì?
- **A.** Một kết nối trực tiếp tới bảng `dbo.LoThuoc` trên SQL Server.
- **B.** Một giao diện người dùng tạm thời để bấm thử trên trình duyệt.
- **C.** Một tệp báo cáo Excel chứa danh sách toàn bộ thuốc sắp hết.
- **D.** Một đối tượng giả lập thay thế `IDichVuKho` để test độc lập.

### Câu 48
Xem đoạn cấu hình Moq trong `KiemThuThanhToanFacade.cs`. Phương thức `.Setup(...).Returns(...)` dùng để làm gì?

```csharp
khoKhachHangGia
    .Setup(kho => kho.LayTheoId(2, donViCongViecGia.Object))
    .Returns(khachHang);
```

- **A.** Xóa khách hàng có mã `2` khỏi cơ sở dữ liệu thật sau khi test.
- **B.** Quy định sẵn kết quả `khachHang` khi hàm `LayTheoId` được gọi.
- **C.** Kiểm tra xem hàm `LayTheoId` có được gọi đúng hai lần hay chưa.
- **D.** Chặn không cho bài kiểm thử tạo mới đối tượng `KhachHang` nữa.

### Câu 49
Trong ca kiểm thử `UT19` của `KiemThuThanhToanFacade.cs`, hai dòng `Verify` dưới đây khẳng định điều gì?

```csharp
donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Never);
```

- **A.** Giao dịch được xác nhận đúng 1 lần và không bị hoàn tác lần nào.
- **B.** Giao dịch bị hoàn tác đúng 1 lần và không được xác nhận lần nào.
- **C.** Cả hai hàm xác nhận và hoàn tác đều phải được gọi đúng 2 lần.
- **D.** Không kiểm tra số lần gọi hàm, chỉ trả về giá trị mặc định.

### Câu 50
Trong ca kiểm thử `UT20` (thiếu tồn kho) của `KiemThuThanhToanFacade.cs`, dòng nào chứng minh hệ thống **không** lưu hóa đơn?

```csharp
khoHoaDonGia.Verify(
    kho => kho.ThemMoi(It.IsAny<HoaDon>(), It.IsAny<IDonViCongViec?>()),
    Times.Never);
```

- **A.** Nhờ `It.IsAny<HoaDon>()` buộc hóa đơn phải được lưu thành công.
- **B.** Nhờ tham số `IDonViCongViec?` tự động mở kết nối mới tới kho.
- **C.** Nhờ `Times.Never` khẳng định `ThemMoi` không được gọi lần nào cả.
- **D.** Nhờ `khoHoaDonGia` tự động xóa mọi hóa đơn đã có sẵn trong SQL.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Theo sơ đồ gói, tầng Trình diễn gồm `pharmacy-web` (React) và `NhaThuoc.WebApi` (Controllers/API). |
| 2 | **A** | `NhaThuoc.DungChung` là Shared Kernel thuần C# không tham chiếu dự án khác để tránh phụ thuộc ngược. |
| 3 | **D** | `NhaThuoc.KhoThuoc` (TV2) và `NhaThuoc.BanHang` (TV1) đều chỉ tham chiếu `NhaThuoc.DungChung`. |
| 4 | **C** | Không gọi chéo giúp 0 Circular Dependency, hai thành viên code và kiểm thử độc lập nhau. |
| 5 | **A** | Tách SQL khỏi tầng lõi giúp nghiệp vụ thuần C#, dễ viết Unit Test và dễ đổi hạ tầng lưu trữ. |
| 6 | **B** | `NhaThuoc.HaTang` là tầng Hạ tầng chứa 14 `Kho*Sql`, `DonViCongViecSql` và `BoBamMatKhauPbkdf2`. |
| 7 | **C** | Truyền interface (`IDichVuKho`, `IDonViCongViec`) là nguyên lý Đảo ngược phụ thuộc (DIP). |
| 8 | **D** | Từ khóa `sealed` trong C# khóa không cho lớp khác kế thừa từ lớp đó. |
| 9 | **B** | `NhaThuoc.WebApi` là Composition Root nên cần thấy mọi tầng để đăng ký DI và mở endpoint. |
| 10 | **A** | `KiemThuDonVi` cô lập bằng Mock (0 SQL), còn `KiemThuTichHop` tham chiếu `NhaThuoc.HaTang`. |
| 11 | **C** | Atomicity trong `DonViCongViecSql` đảm bảo trừ tồn `LoThuoc` và lưu `HoaDon` cùng thành công hoặc cùng Rollback (Tiêu chí `2.2`). |
| 12 | **D** | `BatDauGiaoDich()` mở kết nối nếu cần rồi gọi `ketNoi.BeginTransaction()` để bắt đầu giao dịch. |
| 13 | **A** | `DonViCongViecSql` chỉ quản lý 1 giao dịch mỗi lần, nếu đang mở sẵn thì ném `NgoaiLeQuyTacNghiepVu`. |
| 14 | **B** | `HoanTacGiaoDich()` gọi `Rollback()` để trả lại tồn kho như trước khi lỗi xảy ra. |
| 15 | **D** | `throw;` (không kèm biến) giữ nguyên ngoại lệ gốc và stack trace để tầng trên (middleware) xử lý. |
| 16 | **C** | Mọi `SqlCommand` muốn nằm chung một giao dịch ACID thì phải gắn `lenhSql.Transaction = _giaoDich`. |
| 17 | **A** | Trong `DonViCongViecSql.XacNhanGiaoDich()`, các callback sau commit chỉ chạy khi `daXacNhan = true` (đã Commit xong). |
| 18 | **C** | Nếu giao dịch Rollback mà đã phát sự kiện thì các bên nghe (Observer) sẽ nhận dữ liệu sai. |
| 19 | **B** | `Dispose()` đóng và giải phóng `_giaoDich` và `_ketNoi` để tránh cạn kiệt kết nối SQL Server. |
| 20 | **D** | Trong `DonViCongViecSql`, khi `_giaoDich is null`, `DangKySauCommit` thực thi ngay `hanhDong()`. |
| 21 | **B** | `KiemTraVaiTro` thực thi RBAC theo enum `VaiTroNguoiDung` gồm 3 vai trò `QuanTriVien`, `DuocSi`, `ThuKho` (Tiêu chí `3.3`). |
| 22 | **A** | Giao diện chỉ giúp dễ dùng; người khác vẫn có thể dùng Postman/curl gọi API thẳng nên phải chặn ở Service. |
| 23 | **C** | `YeuCauDaDangNhap` kiểm tra trạng thái phiên và ID hợp lệ, nếu sai sẽ ném `NgoaiLeKhongCoQuyenTruyCap`. |
| 24 | **D** | `YeuCauVaiTro` dùng để chặn (ném ngoại lệ), còn `CoBatKyVaiTroNao` chỉ hỏi nhanh trả `true`/`false`. |
| 25 | **A** | Dù có cấu hình ma trận quyền động, chốt bảo vệ chỉ dành riêng cho `QuanTriVien` không bao giờ bị nới lỏng. |
| 26 | **C** | Hàm vừa kiểm tra đăng nhập vừa trả về `IdNguoiDung` kiểu `int` để gán chính xác `IdNguoiLap`/`IdNguoiHuy`. |
| 27 | **B** | `AsyncLocal` giữ giá trị riêng cho từng luồng async/request, không làm lẫn quyền giữa hai người dùng. |
| 28 | **D** | Trong `TayCamPhamViDong.Dispose()`, giá trị cũ `_truocDo` được khôi phục lại an toàn. |
| 29 | **C** | `BoBamMatKhauPbkdf2` băm một chiều để lưu `MatKhauBam` trong `dbo.NguoiDung`, bảo vệ khi lộ CSDL (Tiêu chí `2.2`). |
| 30 | **A** | Muối ngẫu nhiên (`muoi`) đảm bảo hai người đặt cùng mật khẩu vẫn có chuỗi băm khác nhau hoàn toàn. |
| 31 | **B** | Chuỗi băm lưu dạng `PBKDF2-SHA256$<số vòng lặp>$<salt Base64>$<hash Base64>`. |
| 32 | **D** | Constructor kiểm tra tối thiểu `10_000` vòng lặp để tránh cấu hình băm quá yếu dễ bị dò. |
| 33 | **A** | `FixedTimeEquals` luôn so sánh hết độ dài mảng để kẻ tấn công không đoán từng byte qua độ trễ. |
| 34 | **B** | Parameterized SQL truyền `@IdLoThuoc` như dữ liệu thuần, không ghép chuỗi nên chặn đứng SQL Injection. |
| 35 | **C** | Trong ADO.NET, giá trị rỗng của CSDL phải truyền `DBNull.Value` chứ không thể truyền `null` của C#. |
| 36 | **D** | `NgoaiLeDuLieuKhongHopLe` được ánh xạ sang `400 Bad Request` (lỗi dữ liệu gửi lên sai/thiếu). |
| 37 | **B** | `NgoaiLeKhongCoQuyenTruyCap` ánh xạ sang `403 Forbidden` kèm vai trò yêu cầu và vai trò thực tế. |
| 38 | **C** | `NgoaiLeKhongDuTonKho` ánh xạ sang `409 Conflict` kèm thông tin thuốc, số lượng cần và số lượng còn. |
| 39 | **A** | Cả hai ngoại lệ nghiệp vụ và chuyển trạng thái đều ánh xạ sang `422 Unprocessable Entity`. |
| 40 | **D** | Ghi chi tiết lỗi bằng `_nhatKy.LogError` để dev xem, còn client chỉ nhận thông báo chung không lộ code. |
| 41 | **C** | Chuẩn viết Unit Test AAA (Gate `G2`) gồm: Arrange (chuẩn bị), Act (thực thi), Assert (kiểm chứng) trong bộ `85/85` test. |
| 42 | **A** | `[Fact]` đánh dấu một ca kiểm thử cố định, đơn lẻ, không nhận tham số. |
| 43 | **D** | `[Theory]` kết hợp `[InlineData]` cho phép dùng chung 1 hàm test với nhiều dữ liệu đầu vào khác nhau. |
| 44 | **B** | `Assert.Equal(expected, actual)` kiểm tra giá trị thực tế bằng đúng giá trị kỳ vọng. |
| 45 | **A** | `Assert.Throws<T>(...)` pass khi đoạn lệnh bên trong ném đúng ngoại lệ kiểu `T` và trả nó ra để kiểm tra tiếp. |
| 46 | **C** | `Assert.Contains(sub, full)` pass khi chuỗi con `"BR03"` có mặt trong `ngoaiLe.Message`. |
| 47 | **D** | `Mock<IDichVuKho>` (thư viện `Moq`, Gate `G4`) giả lập phân hệ TV2 để test độc lập `ThanhToanFacade` của TV1. |
| 48 | **B** | `.Setup(...).Returns(...)` lập trình trước giá trị trả về của đối tượng giả khi được gọi với tham số tương ứng. |
| 49 | **A** | `Times.Once` nghĩa là được gọi đúng 1 lần; `Times.Never` nghĩa là không được gọi lần nào. |
| 50 | **C** | `Times.Never` kiểm tra `khoHoaDonGia.ThemMoi(...)` tuyệt đối không được gọi khi kho thiếu hàng. |

</details>
