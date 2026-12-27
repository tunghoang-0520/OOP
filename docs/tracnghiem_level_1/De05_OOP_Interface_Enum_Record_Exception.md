# Đề 05: Trắc nghiệm OOP Nhập môn — Interface, Enum, Record, Exception & IDisposable

> **Học phần:** Lập trình hướng đối tượng (MI4090) — **Dự án:** PharmCare Pro (Nhóm 6)
> **Ánh xạ Checklist:** `Tiêu chí 4.5, 2.2, 3.2, 4.2 — Hợp đồng Interface, Enum trạng thái, CustomException 0 catch {}`
> **Mục tiêu:** Ôn nhanh các khái niệm C# OOP nền tảng gắn 100% với mã nguồn thật (`NhaThuoc.DungChung`, `NhaThuoc.HaTang`, `NhaThuoc.WebApi`).
> **Cấu trúc:** 50 câu nhập môn ngắn gọn, dễ hiểu (gồm 17 câu có trích đoạn mã C# 2–4 dòng).

---

## Phần 1: Hợp đồng Interface & Abstract Class (Câu 1–18) — Tiêu chí 4.5

### Câu 1

Trong `PharmCare Pro`, các `interface` như `IDichVuKho` hay `IBoXuatBaoCao` được hiểu đơn giản nhất là gì?

- **A.** Một lớp hoàn chỉnh lưu dữ liệu trực tiếp trong cơ sở dữ liệu
- **B.** Một hợp đồng quy định các thành viên mà lớp cài đặt cần có
- **C.** Một kiểu dữ liệu dùng lưu danh sách hằng số nguyên cố định
- **D.** Một hàm đặc biệt tự động chạy ngay khi chương trình kết thúc

### Câu 2

Trong thư mục `NhaThuoc.DungChung/HopDong/`, tên các `interface` như `IDichVuKho`, `IDonViCongViec` bắt đầu bằng chữ cái nào?

- **A.** Chữ `C` (Contract) để phân biệt với các hàm xử lý dữ liệu
- **B.** Chữ `A` (Abstract) để báo hiệu không thể tạo đối tượng mới
- **C.** Chữ `E` (Entity) để biểu diễn các bảng trong cơ sở dữ liệu
- **D.** Chữ `I` (Interface) giúp nhận ra ngay đây là một hợp đồng

### Câu 3

Xem khai báo hợp đồng `IBoXuatBaoCao` trong `PharmCare Pro`:

```csharp
public interface IBoXuatBaoCao
{
    string MaDinhDang { get; }
    void XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat);
}
```

Lớp nào cài đặt `IBoXuatBaoCao` (như `BoXuatExcel`, `BoXuatPdf`) thì bắt buộc phải làm gì?

- **A.** Cung cấp thuộc tính `MaDinhDang` và cài đặt hàm `XuatBaoCao`
- **B.** Chuyển toàn bộ mã nguồn của lớp đó sang thư mục `NhaThuoc.HaTang`
- **C.** Kế thừa thêm từ lớp `NgoaiLeNghiepVuNhaThuoc` để bắt lỗi tệp tin
- **D.** Đánh dấu lớp đó bằng từ khóa `abstract` để cấm khởi tạo đối tượng

### Câu 4

Điều gì xảy ra nếu ta viết `var x = new IBoXuatBaoCao();` trong mã nguồn `PharmCare Pro`?

- **A.** Tạo ra một đối tượng xuất báo cáo mặc định dưới dạng tệp CSV
- **B.** Chương trình chạy bình thường nhưng bỏ qua mọi lời gọi hàm
- **C.** Trình biên dịch báo lỗi vì không khởi tạo được `interface`
- **D.** Hệ thống tự tìm lớp bất kỳ trong dự án rồi gán vào biến `x`

### Câu 5

Trong `PharmCare Pro`, chữ cái đầu `I` ở `IBoXuatBaoCao` giúp ích gì cho lập trình viên?

- **A.** Nhận biết nhanh hợp đồng để dễ thay thế bộ xuất báo cáo
- **B.** Giúp trình biên dịch tự động tăng gấp đôi tốc độ xuất tệp
- **C.** Bắt buộc mọi phương thức bên trong đều trả về kiểu số nguyên
- **D.** Cho phép truy cập trực tiếp các biến `private` của mọi lớp khác

### Câu 6

Tại sao `PharmCare Pro` tách riêng hợp đồng `IDichVuKho` khỏi lớp cài đặt cụ thể giữa `NhaThuoc.BanHang` (TV1) và `NhaThuoc.KhoThuoc` (TV2)?

- **A.** Để tránh phải viết chú thích tài liệu cho từng hàm nghiệp vụ kho
- **B.** Để TV1 chỉ phụ thuộc hợp đồng, dễ đổi cài đặt và kiểm thử giả
- **C.** Để trình biên dịch bỏ qua bước kiểm tra kiểu tham số truyền vào
- **D.** Để mọi dữ liệu lô thuốc tự động được lưu trữ trong bộ nhớ tạm

### Câu 7

Xem đoạn mã sau trích từ `IDichVuKho.cs`:

```csharp
public interface IDichVuKho
{
    void HoanTonLoThuoc(
        IReadOnlyList<YeuCauHoanTonLo> danhSachLo, IDonViCongViec donViCongViec);
}
```

Các thành viên không có thân hàm trong `IDichVuKho` mặc định có phạm vi truy cập nào?

- **A.** `private` — chỉ dùng nội bộ bên trong chính tệp hợp đồng đó
- **B.** `protected` — chỉ các lớp nằm cùng tệp mã nguồn mới thấy được
- **C.** `internal` — ẩn hoàn toàn đối với mọi lớp nằm ở dự án khác
- **D.** `public` — mọi lớp cài đặt và nơi gọi đều sử dụng được

### Câu 8

Từ C# 8 trở đi, `IDichVuKho` có thể chứa phương thức có sẵn thân hàm mặc định như sau:

```csharp
IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(
    int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec dv, bool boQuaKhoaCanHan)
    => PhanBoVaTruKhoFefo(idThuoc, soLuong, ngayBan, dv);
```

Mục đích chính của đoạn mã này là gì?

- **A.** Xóa bỏ hoàn toàn yêu cầu phải cài đặt lại các phương thức khác
- **B.** Ép mọi lớp cài đặt phải kế thừa biến trạng thái trong CSDL
- **C.** Thêm hàm nạp chồng mới mà không làm gãy lớp cài đặt cũ
- **D.** Biến `IDichVuKho` thành một `enum` để lưu trạng thái khóa lô

### Câu 9

`PharmCare Pro` tách riêng hợp đồng chỉ đọc `IDichVuTruyVanKho.cs` (3 hàm đọc) khỏi hợp đồng ghi `IDichVuKho.cs`. Lợi ích lớn nhất theo nguyên lý ISP là gì?

- **A.** Tăng số lượng dòng mã nguồn để báo cáo đồ án trông đầy đặn hơn
- **B.** Giao diện gọn rõ, tránh ép lớp chỉ đọc cài đặt hàm ghi thừa
- **C.** Bắt buộc toàn bộ giao diện React phải viết chung một tệp duy nhất
- **D.** Loại bỏ nhu cầu kiểm tra dữ liệu đầu vào ở các dịch vụ kho

### Câu 10

Trong `PharmCare Pro`, cách khai báo lớp `BoXuatExcel` cài đặt `IBoXuatBaoCao` nào đúng cú pháp C#?

- **A.** `public sealed class BoXuatExcel : IBoXuatBaoCao`
- **B.** `public sealed class BoXuatExcel -> IBoXuatBaoCao`
- **C.** `public sealed class BoXuatExcel using IBoXuatBaoCao`
- **D.** `public sealed class BoXuatExcel new IBoXuatBaoCao`

### Câu 11

Trong `PharmCare Pro`, điểm khác biệt nổi bật giữa `interface` (như `IDichVuKho`) và `abstract class` (như `ChungTuCoSo`) về kế thừa là gì?

- **A.** Cả hai đều cho phép một lớp kế thừa đồng thời nhiều lớp cha
- **B.** Một lớp chỉ dùng một `interface` nhưng kế thừa nhiều `abstract class`
- **C.** Một lớp cài nhiều `interface` nhưng kế thừa một `abstract class`
- **D.** Một lớp không thể vừa kế thừa `abstract class` vừa dùng `interface`

### Câu 12

Xem khai báo lớp `DonViCongViecSql` trong `PharmCare Pro`:

```csharp
public sealed class DonViCongViecSql : IDonViCongViec, IDangKySauCommit
```

Đoạn mã trên minh họa tính chất nào của ngôn ngữ C#?

- **A.** Một lớp kế thừa đồng thời hai lớp trừu tượng ở tầng hạ tầng
- **B.** Một lớp không được phép chứa bất kỳ trường dữ liệu `private` nào
- **C.** Một `interface` có thể tự tạo bản sao của lớp khác khi biên dịch
- **D.** Một lớp có thể cài đặt cùng lúc nhiều `interface` khác nhau

### Câu 13

Giữa `IBoXuatBaoCao` (`interface`) và `ChungTuCoSo` (`abstract class`), loại nào có sẵn trường dữ liệu đối tượng và hàm khởi tạo (constructor)?

- **A.** Chỉ `IBoXuatBaoCao` mới được khai báo trường dữ liệu và constructor
- **B.** Chỉ `ChungTuCoSo` mới có trường dữ liệu đối tượng và constructor
- **C.** Cả hai đều bị cấm tuyệt đối không được khai báo thuộc tính nào
- **D.** Cả hai đều bắt buộc có constructor công khai để gọi với `new`

### Câu 14

Xem khai báo lớp gốc ngoại lệ trong `PharmCare Pro`:

```csharp
public abstract class NgoaiLeNghiepVuNhaThuoc : Exception
{
    public string MaLoi { get; }
    protected NgoaiLeNghiepVuNhaThuoc(string maLoi, string thongBao) : base(thongBao) { ... }
}
```

Vì sao `NgoaiLeNghiepVuNhaThuoc` dùng `abstract class` thay vì `interface`?

- **A.** Vì cần kế thừa `Exception`, có `MaLoi` và constructor chung
- **B.** Vì `interface` trong C# không cho phép thuộc tính chỉ đọc
- **C.** Vì `abstract class` có thể gọi trực tiếp bằng từ khóa `new`
- **D.** Vì `interface` không thể sử dụng trong các dự án tầng hạ tầng

### Câu 15

Một `interface` có thể kế thừa một `interface` khác như trong `IDonViCongViec.cs`:

```csharp
public interface IDonViCongViec : IDisposable
{
    bool DangCoGiaoDich { get; }
}
```

Điều này có ý nghĩa gì đối với lớp cài đặt `IDonViCongViec`?

- **A.** Chỉ cần viết thuộc tính `DangCoGiaoDich` rồi bỏ qua phần còn lại
- **B.** Không được phép sử dụng đối tượng trong câu lệnh `using` của C#
- **C.** Phải cài đặt cả thành viên `IDonViCongViec` lẫn `IDisposable`
- **D.** Tự động kế thừa mọi phương thức từ lớp gốc `System.Object`

### Câu 16

Trong `PharmCare Pro`, khi nào nên chọn `interface` (như `IBoXuatBaoCao`) thay vì `abstract class` (như `ChungTuCoSo`)?

- **A.** Khi cần chia sẻ sẵn nhiều biến `private` cho một họ chứng từ
- **B.** Khi cần hàm khởi tạo `protected` gán giá trị ban đầu bắt buộc
- **C.** Khi muốn ngăn mọi lớp khác trong toàn dự án kế thừa lại nó
- **D.** Khi chỉ cần định nghĩa hành vi chung cho các lớp khác nguồn gốc

### Câu 17

Phát biểu nào sau đây ĐÚNG khi so sánh việc dùng `new` với `IDichVuKho` (`interface`) và `ChungTuCoSo` (`abstract class`)?

- **A.** Cả hai đều không tạo trực tiếp đối tượng bằng từ khóa `new`
- **B.** Có thể dùng `new` với `ChungTuCoSo` nhưng cấm dùng với `IDichVuKho`
- **C.** Có thể dùng `new` với `IDichVuKho` nhưng cấm dùng với `ChungTuCoSo`
- **D.** Cả hai đều cho phép dùng `new` khi đã thêm từ khóa `sealed`

### Câu 18

Khi `HoaDon` hoặc `PhieuNhap` kế thừa `abstract class ChungTuCoSo`, từ khóa nào hoàn thiện phương thức trừu tượng `TinhTongTien()`?

- **A.** `virtual` — dùng để đánh dấu phương thức chưa có nội dung xử lý
- **B.** `override` — dùng để ghi đè phần cài đặt cho hàm của lớp cha
- **C.** `sealed` — dùng để chuyển lớp trừu tượng sang hợp đồng `interface`
- **D.** `static` — dùng để gọi phương thức mà không cần tạo đối tượng

---

## Phần 2: Kiểu liệt kê Enum & Trạng thái nghiệp vụ (Câu 19–26) — Tiêu chí 3.2 & 4.2

### Câu 19

Trong tệp `CacLietKe.cs` của `PharmCare Pro`, kiểu `enum` (kiểu liệt kê) được dùng để làm gì?

- **A.** Lưu trữ văn bản mô tả dài của các hóa đơn bán lẻ trong nhà thuốc
- **B.** Lưu trữ danh sách kết nối mạng đang mở tới máy chủ SQL Server
- **C.** Lưu trữ thông tin mật khẩu người dùng sau khi băm bằng PBKDF2
- **D.** Định nghĩa tập hữu hạn các hằng số có tên rõ ràng, dễ hiểu

### Câu 20

Xem `enum` trạng thái chứng từ trong `CacLietKe.cs`:

```csharp
public enum TrangThaiChungTu
{
    Nhap = 1,
    HoanTat = 2,
    DaHuy = 3
}
```

Viết `if (tt == TrangThaiChungTu.HoanTat)` tốt hơn `if (tt == 2)` ở điểm nào?

- **A.** Tự động mã hóa dữ liệu hóa đơn trước khi gửi sang máy in nhiệt
- **B.** Cho phép gán giá trị chữ bất kỳ như `"Đang chờ"` vào biến `tt`
- **C.** Đọc hiểu ngay ý nghĩa và tránh nhầm lẫn các số ma thuật
- **D.** Làm giảm một nửa dung lượng RAM của máy tính chạy ứng dụng

### Câu 21

Trong `CacLietKe.cs`, `VaiTroNguoiDung` gồm `QuanTriVien = 1`, `ThuKho = 2`, `DuocSi = 3`. Nếu dùng số ma thuật `1, 2, 3` rải rác trong code thì dễ gặp vấn đề gì?

- **A.** Khó nhớ số nào ứng với vai trò nào và rất dễ gõ sai số
- **B.** Trình biên dịch C# không hỗ trợ so sánh số nguyên bằng `==`
- **C.** Các số nguyên tự động đổi giá trị mỗi khi tắt mở máy tính
- **D.** Câu lệnh `if` hoặc `switch` báo lỗi cú pháp với số nguyên nhỏ

### Câu 22

Xem `enum` lô thuốc trong `CacLietKe.cs`:

```csharp
public enum TrangThaiLoThuoc
{
    DangBan = 1,
    HetTon = 2,
    HetHan = 3,
    DaHuy = 4
}
```

Giá trị số nguyên nền của `TrangThaiLoThuoc.HetHan` là bao nhiêu?

- **A.** `2` vì chỉ số các phần tử `enum` luôn đếm bắt đầu từ số không
- **B.** `3` vì mã nguồn gán rõ `HetHan = 3` ngay trong khai báo
- **C.** `4` vì `HetHan` đứng ở vị trí cuối cùng trong tập liệt kê này
- **D.** `0` vì C# tự đặt mọi phần tử ở giữa về giá trị mặc định

### Câu 23

Trong `CacLietKe.cs`, kiểu dữ liệu nền (underlying type) mặc định của `enum TrangThaiLoThuoc` khi không chỉ định rõ là kiểu nào?

- **A.** `string` — lưu trực tiếp tên chữ của từng phần tử trong bộ nhớ
- **B.** `bool` — chỉ cho phép kiểu liệt kê chứa tối đa hai trạng thái
- **C.** `double` — hỗ trợ gán số thập phân cho mỗi hằng số bên trong
- **D.** `int` — kiểu số nguyên có dấu 32-bit quen thuộc trong C#

### Câu 24

Trong `CacLietKe.cs`, `PhuongThucThanhToan` khai báo `TienMat = 1, ChuyenKhoan = 2`. Nếu bỏ hết `= 1`, `= 2`, giá trị mặc định của `TienMat` là gì?

- **A.** `0`, sau đó phần tử kế tiếp tự động tăng thêm 1 đơn vị
- **B.** `1`, vì trong C# mọi kiểu liệt kê đều bắt đầu đếm từ một
- **C.** `-1`, để tránh trùng với mã trạng thái thành công trong SQL
- **D.** `null`, cho tới khi lập trình viên gán số nguyên trong `Main`

### Câu 25

Khi lưu các hạng khách hàng (`CoBan`, `Bac`, `Vang`, `VIP`), `PharmCare Pro` chọn `enum HangKhachHang` thay vì chuỗi `string` tự do vì sao?

- **A.** Để khách hàng tự gõ thêm tên hạng mới tùy ý khi thanh toán
- **B.** Để ép mỗi khách hàng chỉ mua tối đa bốn hộp thuốc một tháng
- **C.** Tránh lỗi chính tả như `"vang"` và được kiểm tra khi biên dịch
- **D.** Để phần mềm tính điểm tích lũy mà không cần dùng phép cộng

### Câu 26

Đoạn mã nào sau đây sử dụng đúng `TrangThaiChungTu` của `CacLietKe.cs` trong câu lệnh `switch`?

- **A.** `case "TrangThaiChungTu.Nhap": break;`
- **B.** `case TrangThaiChungTu.Nhap: break;`
- **C.** `case new TrangThaiChungTu(1): break;`
- **D.** `case enum.Nhap: break;`

---

## Phần 3: Record DTO & Dữ liệu truyền tải bất biến (Câu 27–33) — Tiêu chí 3.2 & 4.5

### Câu 27

Trong thư mục `NhaThuoc.DungChung/HopDong/DuLieuTruyen/`, kiểu `record` như `ThongTinTomTatThuocDto` phục vụ mục đích chính nào?

- **A.** Đọc trực tiếp tệp cấu hình và tự động khởi động lại Windows
- **B.** Thay thế hoàn toàn câu lệnh SQL khi truy vấn dữ liệu từ CSDL
- **C.** Gói gọn dữ liệu đơn giản để truyền qua lại giữa các tầng
- **D.** Quản lý vòng đời mở và đóng của kết nối trong `IDisposable`

### Câu 28

Xem đoạn mã thật trong `YeuCauHoanTonLo.cs`:

```csharp
public sealed record YeuCauHoanTonLo(
    int IdLoThuoc,
    int SoLuong);
```

Kết quả so sánh `new YeuCauHoanTonLo(5, 10) == new YeuCauHoanTonLo(5, 10)` là gì?

- **A.** Báo lỗi biên dịch vì `record` không hỗ trợ toán tử `==`
- **B.** `false` vì hai đối tượng nằm tại hai vùng nhớ khác nhau
- **C.** `null` vì chưa gán tên thuộc tính bằng chuỗi văn bản
- **D.** `true` vì `record` so sánh bằng theo giá trị các thuộc tính

### Câu 29

Với cú pháp `public sealed record YeuCauHoanTonLo(int IdLoThuoc, int SoLuong);`, hai thuộc tính `IdLoThuoc` và `SoLuong` mặc định có tính chất gì?

- **A.** Chỉ đọc (`init`-only), tránh sửa dữ liệu ngoài ý muốn
- **B.** Cho phép mọi hàm gán lại giá trị mới bất cứ lúc nào
- **C.** Luôn bị ẩn ở mức `private` nên không đọc được bên ngoài
- **D.** Tự động nhận giá trị âm nếu thiếu tham số khi khởi tạo

### Câu 30

Trong `KetQuaPhanBoLo.cs`, `PharmCare Pro` viết:

```csharp
public sealed record KetQuaPhanBoLo(
    int IdLoThuoc, int IdThuoc, string SoLo,
    DateTime HanSuDung, int SoLuongPhanBo, decimal GiaVonLichSu);
```

Từ khóa `sealed` đứng trước `record` có tác dụng gì?

- **A.** Cho phép mọi lớp khác thoải mái kế thừa và ghi đè thuộc tính
- **B.** Ngăn các kiểu `record` hoặc lớp khác kế thừa từ nó nữa
- **C.** Xóa dữ liệu của đối tượng khỏi bộ nhớ ngay sau khi đọc xong
- **D.** Biến `KetQuaPhanBoLo` thành kiểu liệt kê giống hệt từ khóa `enum`

### Câu 31

Giả sử có `var a = new YeuCauHoanTonLo(5, 10);`. Muốn tạo bản sao chỉ đổi `SoLuong` thành `20` mà giữ nguyên `IdLoThuoc`, ta viết cách nào?

- **A.** `var b = a.Set(SoLuong = 20);`
- **B.** `var b = clone a (SoLuong: 20);`
- **C.** `var b = new a { SoLuong = 20 };`
- **D.** `var b = a with { SoLuong = 20 };`

### Câu 32

Trong `ThongTinTomTatThuocDto.cs` và `ThongTinQuyDoiDonViDto.cs`, vì sao dự án thêm hậu tố `Dto` (Data Transfer Object)?

- **A.** Vì trình biên dịch C# bắt mọi `record` phải kết thúc bằng `Dto`
- **B.** Vì hậu tố `Dto` tự động giúp đối tượng lưu thẳng vào SQL Server
- **C.** Báo rõ đây là gói dữ liệu thuần truyền giữa các tầng ứng dụng
- **D.** Đánh dấu đối tượng chứa các khóa bí mật của tài khoản hệ thống

### Câu 33

Xem khai báo trong `YeuCauXuatBaoCao.cs`:

```csharp
public sealed record YeuCauXuatBaoCao(
    string TieuDeBaoCao, string PhuDe, DateTime ThoiDiemTao,
    string NguoiTao, IReadOnlyList<string> TieuDeCot,
    IReadOnlyList<IReadOnlyList<string>> CacDong,
    IReadOnlyDictionary<string, string>? TongHopSoLieu = null);
```

Phần `= null` ở tham số cuối `TongHopSoLieu` có ý nghĩa gì?

- **A.** Tham số này bị cấm truyền dữ liệu vào khi gọi hàm khởi tạo
- **B.** Tham số này tùy chọn, bỏ qua được nếu không có dòng tổng hợp
- **C.** Chương trình tự động ném ngoại lệ nếu biến này có giá trị thật
- **D.** Mọi thuộc tính đứng trước đều mặc định chuyển sang giá trị `null`

---

## Phần 4: Ngoại lệ CustomException & IDisposable (Câu 34–50) — Tiêu chí 2.2 & 4.2

### Câu 34

Trong các hàm xử lý giao dịch `try - catch - finally` của `DonViCongViecSql.cs`, khối `try` dùng để làm gì?

- **A.** Chứa đoạn mã có nguy cơ phát sinh lỗi cần theo dõi khi chạy
- **B.** Chứa đoạn mã ghi thông báo lỗi sau khi ứng dụng đã ngừng hẳn
- **C.** Chứa đoạn mã chỉ chạy khi người dùng nhập đúng mật khẩu hợp lệ
- **D.** Chứa đoạn mã bắt buộc chạy sau cùng dù có lỗi hay không có lỗi

### Câu 35

Trong `DonViCongViecSql.cs` (khi gọi `Commit()` hoặc `Rollback()`), đặc điểm quan trọng nhất của khối `finally` là gì?

- **A.** Chỉ chạy khi trong khối `try` không có ngoại lệ nào phát sinh
- **B.** Chỉ chạy khi ngoại lệ bị ném lại bằng `throw` bên trong `catch`
- **C.** Tự động xóa sạch toàn bộ nhật ký lỗi trước khi đóng ứng dụng
- **D.** Luôn được thực thi dù khối `try` chạy xong hay có xảy ra lỗi

### Câu 36

Xem đoạn mã xử lý lỗi trong `DonViCongViecSql.cs`:

```csharp
catch (SqlException ngoaiLe)
{
    throw new NgoaiLeTruyCapDuLieu($"Không thể mở kết nối: {ngoaiLe.Message}", ngoaiLe);
}
```

Việc truyền `ngoaiLe` làm tham số thứ hai (`ngoaiLeTrong`) có tác dụng gì?

- **A.** Xóa bỏ hoàn toàn thông tin về lỗi gốc SQL Server khỏi bộ nhớ
- **B.** Giữ lại lỗi gốc (`InnerException`) để dễ truy vết nguyên nhân
- **C.** Tự động sửa lại câu lệnh SQL sai rồi chạy lại truy vấn lần nữa
- **D.** Ngăn không cho khối `finally` thực thi khi mạng bị ngắt quãng

### Câu 37

Theo Tiêu chí 2.2 của `PharmCare Pro` (`0 catch {}` rỗng), vì sao cấm viết đoạn mã như sau?

```csharp
try { LuuHoaDon(); }
catch { }
```

- **A.** Vì C# cấm dấu ngoặc nhọn trống nên sẽ báo lỗi biên dịch ngay
- **B.** Vì khối `catch` rỗng làm dung lượng tệp chạy tăng gấp mười lần
- **C.** Nó âm thầm "nuốt lỗi" nên rất khó tìm chỗ hỏng khi chạy
- **D.** Vì nó khiến ứng dụng luôn tự động khởi động lại sau mỗi lần chạy

### Câu 38

Xem đoạn mã từ `DonViCongViecSql.cs`:

```csharp
if (_giaoDich is not null)
    throw new NgoaiLeQuyTacNghiepVu("Đã tồn tại một giao dịch CSDL đang mở.");
```

Từ khóa `throw` trong câu lệnh trên làm nhiệm vụ gì?

- **A.** Chủ động ném ngoại lệ để dừng ngay thao tác vi phạm quy tắc
- **B.** Ghi thông báo ra màn hình rồi tiếp tục mở giao dịch thứ hai
- **C.** Tự động bắt và bỏ qua mọi lỗi kết nối mạng đến cơ sở dữ liệu
- **D.** Chuyển chương trình sang trạng thái chờ cho tới khi xong việc

### Câu 39

Trong `CacNgoaiLeNghiepVu.cs`, lớp nào dùng báo lỗi khi tồn kho khả dụng theo FEFO không đủ cho số lượng khách mua?

- **A.** `NgoaiLeDuLieuKhongHopLe` — báo dữ liệu nhập sai định dạng đầu vào
- **B.** `NgoaiLeKhongCoQuyenTruyCap` — báo tài khoản thiếu quyền thực thi
- **C.** `NgoaiLeTruyCapDuLieu` — báo mất kết nối tới máy chủ SQL Server
- **D.** `NgoaiLeKhongDuTonKho` — báo mã thuốc, số yêu cầu và số khả dụng

### Câu 40

Khi bắt nhiều loại ngoại lệ của `PharmCare Pro` nối tiếp nhau (ví dụ `NgoaiLeDuLieuKhongHopLe` và `Exception`), nên xếp thứ tự thế nào?

- **A.** Đặt ngoại lệ chung `Exception` lên đầu rồi mới đến các lớp con
- **B.** Đặt tùy ý vì trình biên dịch tự chọn khối có tên dài hơn cả
- **C.** Đặt ngoại lệ cụ thể lên trước, ngoại lệ chung `Exception` ở sau
- **D.** Chỉ được phép viết duy nhất một khối `catch` trong mỗi hàm

### Câu 41

Trong `CacNgoaiLeNghiepVu.cs`, mọi lỗi nghiệp vụ đều kế thừa từ `NgoaiLeNghiepVuNhaThuoc`. Lợi ích chính khi xử lý tại tầng trên (như `BoXuLyNgoaiLeNghiepVuMiddleware`) là gì?

- **A.** Bắt gom thống nhất toàn bộ lỗi nghiệp vụ theo cùng một lớp gốc
- **B.** Ngăn các lớp con tự khai báo thêm thuộc tính riêng như `IdThuoc`
- **C.** Tự động biến mọi ngoại lệ thành kiểu số nguyên lưu trong `enum`
- **D.** Giúp dự án không cần phải sử dụng khối `try - catch` nào nữa

### Câu 42

Nếu một hàm truy vấn của `PharmCare Pro` có `catch (SqlException ex) { GhiLog(ex); throw; }`, điều gì xảy ra tiếp theo?

- **A.** Lỗi bị bỏ qua hoàn toàn và hàm trả giá trị mặc định cho nơi gọi
- **B.** Chương trình tự động xóa kết nối SQL rồi chạy lại hàm từ đầu
- **C.** Ngoại lệ được ném tiếp và giữ nguyên dấu vết stack trace gốc
- **D.** Toàn bộ các dòng lệnh nằm trong khối `finally` bị hủy không chạy

### Câu 43

Xem lớp `NgoaiLeChuyenTrangThaiKhongHopLe` trong `CacNgoaiLeNghiepVu.cs`:

```csharp
public sealed class NgoaiLeChuyenTrangThaiKhongHopLe : NgoaiLeNghiepVuNhaThuoc
{
    public string TrangThaiHienTai { get; }
    public string TrangThaiMucTieu { get; }
}
```

Lợi ích của việc lưu hai thuộc tính này thay vì chỉ báo chữ `"Lỗi"` là gì?

- **A.** Giúp lớp ngoại lệ chạy nhanh hơn so với dùng `Exception` chuẩn
- **B.** Cho biết rõ bước chuyển từ trạng thái nào sang trạng thái nào
- **C.** Tự đổi trạng thái hóa đơn về `Nhap` ngay khi bị ném ngoại lệ
- **D.** Bỏ qua bước kiểm tra quyền của người dùng khi sửa chứng từ

### Câu 44

Trong khai báo `IDonViCongViec : IDisposable` của `PharmCare Pro`, giao diện `IDisposable` chứa duy nhất phương thức nào?

- **A.** `void CloseConnection()` để ngắt mạng với máy chủ SQL Server
- **B.** `void Rollback()` để hoàn tác các thay đổi trong bảng dữ liệu
- **C.** `void Clear()` để xóa sạch toàn bộ phần tử trong danh sách
- **D.** `void Dispose()` để giải phóng tài nguyên không do GC tự dọn

### Câu 45

Trong `DonViCongViecSql.cs`, vì sao lớp này cần cài đặt `IDisposable` (thông qua hợp đồng `IDonViCongViec`)?

- **A.** Vì nó giữ `SqlConnection` và `SqlTransaction` cần đóng đúng lúc
- **B.** Vì C# bắt buộc mọi lớp trong thư mục `HaTang` phải có `Dispose`
- **C.** Vì nó giúp câu lệnh SQL tự chạy song song trên nhiều luồng CPU
- **D.** Vì `IDisposable` là điều kiện duy nhất để dùng `record` trong hàm

### Câu 46

Xem đoạn mã gọi `DonViCongViecSql` trong `PharmCare Pro`:

```csharp
using var donVi = new DonViCongViecSql(nhaMayKetNoi);
donVi.BatDauGiaoDich();
// ... xử lý lưu hóa đơn và trừ tồn kho ...
```

Từ khóa `using` ở dòng đầu tiên mang lại lợi ích gì?

- **A.** Tự động gọi `BatDauGiaoDich()` ngay trước khi thoát hàm hiện tại
- **B.** Tự động gọi `donVi.Dispose()` khi ra khỏi phạm vi, kể cả lúc lỗi
- **C.** Tự động giữ kết nối SQL mở mãi cho tới khi tắt hẳn máy tính
- **D.** Tự động bắt và ẩn mọi lỗi nghiệp vụ nếu mở giao dịch thất bại

### Câu 47

Nếu dùng `DonViCongViecSql` (nắm giữ `SqlConnection`) mà quên gọi `Dispose()` hoặc quên `using`, hậu quả dễ gặp nhất là gì?

- **A.** Mã nguồn không thể biên dịch thành công trên hệ điều hành Windows
- **B.** Toàn bộ dữ liệu các bảng thuốc trong SQL Server bị xóa sạch ngay
- **C.** Mọi kiểu `enum` trong `CacLietKe.cs` tự chuyển về giá trị `0`
- **D.** Rò rỉ tài nguyên, cạn kết nối trong pool và gây chậm hoặc lỗi

### Câu 48

Xem phương thức `Dispose()` trong `DonViCongViecSql.cs`:

```csharp
public void Dispose()
{
    if (_daGiaiPhong) return;
    _giaoDich?.Dispose();
    _ketNoi?.Dispose();
    _daGiaiPhong = true;
}
```

Biến cờ `_daGiaiPhong` ở đây có tác dụng gì?

- **A.** Ngăn không cho mở bất kỳ kết nối mới nào trên toàn máy tính
- **B.** Báo cho SQL Server biết cần sao lưu toàn bộ cơ sở dữ liệu ngay
- **C.** Đảm bảo gọi `Dispose()` nhiều lần vẫn an toàn, không dọn lặp lại
- **D.** Cho phép dùng lại biến `_ketNoi` cũ sau khi đối tượng đã đóng

### Câu 49

Khi `DonViCongViecSql` mở `SqlConnection`, vì sao ta dùng `using` thay vì chỉ chờ trình gom rác (Garbage Collector)?

- **A.** Kết nối CSDL là tài nguyên ngoài cần trả ngay, không chờ GC dọn
- **B.** Trình gom rác C# hoàn toàn không dọn được biến kiểu `string`
- **C.** `using` tự động tăng tốc độ duyệt vòng lặp `foreach` trong RAM
- **D.** Không dùng `using` thì C# cấm khai báo biến cục bộ trong hàm

### Câu 50

Trong `DonViCongViecSql.cs`, lệnh `ObjectDisposedException.ThrowIf(_daGiaiPhong, this);` nhằm mục đích gì?

- **A.** Tự tạo lại một `DonViCongViecSql` mới nếu đối tượng cũ đã đóng
- **B.** Báo lỗi rõ nếu lỡ gọi lại đối tượng sau khi đã `Dispose()`
- **C.** Ẩn mọi lỗi SQL phát sinh trong quá trình hoàn tác giao dịch
- **D.** Đánh dấu đối tượng không còn tuân theo hợp đồng `IDonViCongViec`

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | `interface` giống bản hợp đồng liệt kê tên thuộc tính và phương thức mà lớp cài đặt phải tuân theo. |
| 2 | **D** | Quy ước C# đặt chữ `I` ở đầu (ví dụ `IDichVuKho`, `IDonViCongViec`) để nhận biết nhanh đây là `interface`. |
| 3 | **A** | Lớp cài đặt `IBoXuatBaoCao` bắt buộc phải thực hiện đủ `MaDinhDang` và phương thức `XuatBaoCao` (cùng các thành viên còn lại của hợp đồng). |
| 4 | **C** | `interface` chỉ là bản hợp đồng chưa có cài đặt hoàn chỉnh nên không thể dùng `new` tạo đối tượng trực tiếp. |
| 5 | **A** | Nhìn tiền tố `I` biết ngay đang làm việc với hợp đồng trừu tượng, dễ hoán đổi giữa `BoXuatExcel` và `BoXuatPdf`. |
| 6 | **B** | Phụ thuộc vào `IDichVuKho` giúp TV1 (`NhaThuoc.BanHang`) tách rời cài đặt của TV2 (`NhaThuoc.KhoThuoc`), dễ đổi cách làm và mock khi kiểm thử. |
| 7 | **D** | Theo mặc định, các thành viên không có thân hàm trong `interface` đều là `public` để bên ngoài gọi qua hợp đồng. |
| 8 | **C** | Phương thức mặc định trong `interface` giúp thêm hàm nạp chồng mới mà không bắt các lớp cũ đang chạy phải sửa ngay. |
| 9 | **B** | Tách `IDichVuTruyVanKho` (chỉ đọc) khỏi `IDichVuKho` (ghi) đúng nguyên lý ISP, giúp lớp chỉ đọc không phải cài hàm ghi thừa. |
| 10 | **A** | Trong C#, dùng dấu hai chấm `:` để khai báo lớp cài đặt một `interface`. |
| 11 | **C** | C# chỉ cho đơn kế thừa lớp (`ChungTuCoSo`) nhưng cho phép một lớp cài đặt đồng thời nhiều `interface`. |
| 12 | **D** | `DonViCongViecSql` cài đặt cùng lúc hai hợp đồng là `IDonViCongViec` và `IDangKySauCommit`. |
| 13 | **B** | `abstract class` (`ChungTuCoSo`) giữ được field trạng thái đối tượng và constructor, còn `interface` truyền thống thì không. |
| 14 | **A** | `NgoaiLeNghiepVuNhaThuoc` cần kế thừa `Exception`, lưu `MaLoi` và có constructor `protected` dùng chung cho các lớp lỗi con. |
| 15 | **C** | Khi `IDonViCongViec : IDisposable`, lớp cài đặt phải thực hiện đủ cả hai hợp đồng, tức phải có cả `Dispose()`. |
| 16 | **D** | Nên dùng `interface` khi chỉ cần mô tả hành vi chung cho các lớp có thể không cùng cây kế thừa. |
| 17 | **A** | Cả `interface` lẫn `abstract class` đều là kiểu trừu tượng nên đều không được khởi tạo trực tiếp bằng `new`. |
| 18 | **B** | Từ khóa `override` được lớp con (`HoaDon`, `PhieuNhap`) dùng để cài đặt phương thức `abstract` của `ChungTuCoSo`. |
| 19 | **D** | `enum` trong `CacLietKe.cs` gom tập cố định các giá trị có tên gọi rõ ràng như vai trò hay trạng thái chứng từ. |
| 20 | **C** | Dùng `TrangThaiChungTu.HoanTat` đọc dễ hiểu ngay và tránh lỗi nhầm lẫn do các số ma thuật `1, 2, 3`. |
| 21 | **A** | Số ma thuật không tự nói lên ý nghĩa khiến người đọc khó nhớ và dễ gõ sai giá trị khi phân quyền. |
| 22 | **B** | Mã nguồn gán tường minh `HetHan = 3` nên giá trị số nguyên tương ứng của nó là `3`. |
| 23 | **D** | Nếu không ghi kiểu nền khác, C# mặc định dùng `int` cho các phần tử bên trong `enum`. |
| 24 | **A** | Không gán số thì phần tử đầu tiên của `enum` bắt đầu từ `0`, các phần tử sau tăng dần lên 1. |
| 25 | **C** | `enum` chặn lỗi gõ sai chính tả chuỗi tự do ngay lúc biên dịch vì chỉ chấp nhận giá trị đã khai báo. |
| 26 | **B** | Khi `switch` trên biến kiểu `enum`, ta viết `case TrangThaiChungTu.Nhap:`. |
| 27 | **C** | `record` / DTO rất hợp để đóng gói gọn dữ liệu truyền giữa các tầng như `ThongTinTomTatThuocDto`. |
| 28 | **D** | Khác với `class` thường so sánh theo địa chỉ nhớ, `record` tự so sánh bằng nhau theo giá trị các thuộc tính. |
| 29 | **A** | Tham số vị trí của `record` tạo ra thuộc tính `init`-only, giúp dữ liệu bất biến an toàn sau khi tạo. |
| 30 | **B** | Từ khóa `sealed` khóa lại không cho kiểu khác kế thừa từ `KetQuaPhanBoLo`. |
| 31 | **D** | Biểu thức `with` tạo một bản sao `record` mới và chỉ thay đổi các thuộc tính được nêu tên. |
| 32 | **C** | Hậu tố `Dto` báo rõ đây là gói dữ liệu thuần để trao đổi giữa các tầng, không chứa logic nghiệp vụ phức tạp. |
| 33 | **B** | Gán `= null` ở tham số cuối biến `TongHopSoLieu` thành tham số tùy chọn, người gọi có thể bỏ qua. |
| 34 | **A** | Khối `try` bao quanh đoạn mã có khả năng xảy ra lỗi để runtime chuyển sang `catch` nếu lỗi phát sinh. |
| 35 | **D** | `finally` luôn chạy sau `try`/`catch` (dù thành công hay lỗi), rất hợp để dọn giao dịch như `_giaoDich.Dispose()`. |
| 36 | **B** | Truyền `ngoaiLe` làm `InnerException` giúp giữ lại lỗi gốc của SQL để dễ chẩn đoán nguyên nhân thật. |
| 37 | **C** | `catch { }` rỗng âm thầm nuốt mất lỗi, làm chương trình chạy tiếp trong trạng thái sai và cực khó debug. |
| 38 | **A** | `throw` dùng để chủ động ném một đối tượng ngoại lệ ra ngoài khi phát hiện trạng thái vi phạm quy tắc. |
| 39 | **D** | `NgoaiLeKhongDuTonKho` được thiết kế riêng cho lỗi thiếu tồn kho FEFO, kèm `IdThuoc`, số yêu cầu và khả dụng. |
| 40 | **C** | C# kiểm tra `catch` từ trên xuống nên phải đặt lớp ngoại lệ cụ thể trước lớp cha chung (`Exception`). |
| 41 | **A** | Gom chung lớp gốc `NgoaiLeNghiepVuNhaThuoc` giúp tầng trên (như `BoXuLyNgoaiLeNghiepVuMiddleware`) bắt và ánh xạ lỗi thống nhất. |
| 42 | **C** | Dùng `throw;` (không kèm biến) ném tiếp ngoại lệ hiện tại lên tầng trên và bảo toàn nguyên vẹn stack trace gốc. |
| 43 | **B** | Thuộc tính `TrangThaiHienTai` và `TrangThaiMucTieu` giúp biết chính xác bước chuyển trạng thái nào bị chặn. |
| 44 | **D** | `IDisposable` định nghĩa duy nhất hàm `void Dispose()` để giải phóng tài nguyên không được GC thu dọn ngay. |
| 45 | **A** | `DonViCongViecSql` nắm giữ `SqlConnection` và `SqlTransaction`, nên cần `IDisposable` để đóng đúng thời điểm. |
| 46 | **B** | `using` đảm bảo `Dispose()` tự động được gọi khi thoát khỏi phạm vi biến, ngay cả khi có ngoại lệ xảy ra. |
| 47 | **D** | Quên giải phóng kết nối SQL gây rò rỉ tài nguyên, dần cạn pool kết nối và làm hệ thống chậm hoặc báo lỗi. |
| 48 | **C** | Cờ `_daGiaiPhong` giúp `Dispose()` an toàn khi gọi lặp: tài nguyên chỉ được giải phóng đúng một lần. |
| 49 | **A** | Kết nối CSDL là tài nguyên hệ thống giới hạn; dùng `using` trả lại ngay thay vì chờ GC chạy. |
| 50 | **B** | `ObjectDisposedException.ThrowIf` ngăn lỗi âm thầm bằng cách báo lỗi rõ ngay khi gọi lại đối tượng đã `Dispose()`. |

</details>
