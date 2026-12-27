# Đề 07 — Ôn tập Nhập môn OOP & Nguyên lý SOLID (PharmCare Pro)

> **Mức độ:** Cơ bản / Nhập môn (MI4090 – TS. Trần Ngọc Thăng, Nhóm 6 – PharmCare Pro)  
> **Ánh xạ Checklist:** `Tiêu chí 4.5` (SRP, ISP, DIP/DI & hợp đồng TV1↔TV2), `Tiêu chí 4.4` (LSP xuyên phân hệ), `Tiêu chí 4.3` (kiến trúc phân tầng, 0 Circular Dep), `Tiêu chí 4.6` (GoF & Live OCP)  
> **Trọng tâm:** 5 nguyên lý SOLID (`S-O-L-I-D`), Constructor Injection và Composition Root (`CauHinhPhuThuoc.cs`)  
> **Cấu trúc:** 50 câu trắc nghiệm (100% gắn code thật `PharmCare Pro`, có 16 câu kèm trích đoạn C# ngắn 2–4 dòng)

---

## Phần 1: SRP — Đơn trách nhiệm (Câu 1–7) · Tiêu chí 4.5

### Câu 1
Trong `PharmCare Pro`, nguyên lý **SRP** (chữ **S** của SOLID) khuyên mỗi lớp như `BoPhanBoFefo` nên làm gì?
- **A.** Chứa thật nhiều hàm tiện ích khác nhau để các phân hệ gọi cho nhanh.
- **B.** Chỉ đảm nhận một trách nhiệm chính, tức một lý do duy nhất để đổi.
- **C.** Chia nhỏ thành nhiều tệp `.cs` nhưng vẫn gộp chung việc in lẫn SQL.
- **D.** Chỉ được phép khai báo đúng một phương thức công khai trong toàn lớp.

### Câu 2
Trong `PharmCare Pro`, dấu hiệu nào cho thấy một lớp nghiệp vụ (như `BoApDungGiamGiaThanhToan`) đang vi phạm **SRP**?
- **A.** Lớp có tên tiếng Việt rõ nghĩa và nằm trong thư mục `MauThietKe`.
- **B.** Lớp nhận các phụ thuộc cần thiết thông qua tham số của hàm tạo.
- **C.** Lớp dùng từ khóa `static` hoặc `sealed` để giới hạn cách kế thừa.
- **D.** Lớp vừa tính giảm giá, vừa mở kết nối SQL, vừa xuất báo cáo PDF.

### Câu 3
Vì sao lớp `BoPhanBoFefo` trong `NhaThuoc.KhoThuoc` tuân thủ tốt nguyên lý **SRP**?
- **A.** Lớp chỉ làm một việc là phân bổ lô thuốc xuất kho theo FEFO/FIFO.
- **B.** Lớp tự mở kết nối SQL Server để đọc trực tiếp bảng lô thuốc về.
- **C.** Lớp kiêm luôn nhiệm vụ in hóa đơn bán lẻ và gửi email cảnh báo.
- **D.** Lớp quản lý toàn bộ thông tin tài khoản và phân quyền kho thuốc.

### Câu 4
Xem trích đoạn code sau trong `BoPhanBoFefo.cs`:
```csharp
public sealed class BoPhanBoFefo
{
    public IReadOnlyList<KetQuaPhanBoLo> PhanBo(...)
}
```
Nếu sau này phải sửa cách truy vấn lô thuốc từ SQL, lớp `BoPhanBoFefo` có cần sửa không?
- **A.** Có, vì mọi thay đổi ở tầng dữ liệu đều buộc phải sửa lại lớp này.
- **B.** Có, vì lớp này trực tiếp chứa câu lệnh `SELECT` đọc từng lô thuốc.
- **C.** Không, vì lớp này chỉ chạy thuật toán trên danh sách lô truyền vào.
- **D.** Không, vì từ khóa `sealed` tự đồng bộ lại mã lệnh với SQL Server.

### Câu 5
Lợi ích dễ thấy nhất khi tách riêng `BoPhanBoFefo` chỉ làm đúng việc phân bổ lô thuốc của `PharmCare Pro` là gì?
- **A.** Hệ thống không cần sử dụng cơ sở dữ liệu SQL Server để lưu kho nữa.
- **B.** Dễ đọc, dễ kiểm thử riêng lẻ và ít gây lỗi dây chuyền khi thay đổi.
- **C.** Số lượng tệp `.cs` trong giải pháp sẽ rút gọn lại còn đúng một tệp.
- **D.** Dữ liệu tồn kho được tự động mã hóa theo chuẩn bảo mật PBKDF2 mới.

### Câu 6
Khi áp dụng **SRP** cho lớp `BoApDungGiamGiaThanhToan` ở `NhaThuoc.BanHang`, phát biểu nào sau đây **không đúng**?
- **A.** Lớp này chỉ được phép viết tối đa khoảng ba mươi dòng mã lệnh thôi.
- **B.** Tách logic giảm giá khỏi việc lưu SQL giúp mã nguồn dễ bảo trì hơn.
- **C.** Nhét thêm việc xuất Excel vào lớp này sẽ làm tăng rủi ro lỗi chéo.
- **D.** Lớp có thể gồm nhiều hàm nhỏ miễn cùng phục vụ việc áp giảm giá.

### Câu 7
Giả sử ai đó thêm hàm `XuatBaoCaoPdf()` vào ngay trong lớp `BoPhanBoFefo` (`NhaThuoc.KhoThuoc`). Việc này gây ra vấn đề gì?
- **A.** Vi phạm cú pháp C# vì lớp `sealed` không cho phép khai báo thêm hàm.
- **B.** Làm giải pháp bị lỗi biên dịch khi chạy API trong `NhaThuoc.WebApi`.
- **C.** Làm lớp không còn nhận được tham số `DateTime ngayBan` từ bên ngoài.
- **D.** Làm lớp ôm thêm trách nhiệm trình bày báo cáo, vi phạm nguyên lý SRP.

---

## Phần 2: OCP — Đóng/Mở & Live OCP (Câu 8–15) · Tiêu chí 4.6 & 4.5

### Câu 8
Trong `PharmCare Pro`, nguyên lý **OCP** (chữ **O** của SOLID) hướng dẫn thiết kế `IChienLuocGiamGiaStrategy` và `NhaMayXuatBaoCaoFactory` như thế nào?
- **A.** Mở để sửa trực tiếp code cũ, đóng không cho phép tạo thêm lớp mới.
- **B.** Mở mọi thành viên thành `public`, đóng hết các trường kiểu `private`.
- **C.** Mở cho mở rộng tính năng mới, đóng việc sửa đổi mã cũ đã ổn định.
- **D.** Mở rộng bằng cách sao chép toàn bộ tệp cũ rồi đổi tên lớp bên trong.

### Câu 9
Trong `NhaThuoc.BanHang`, dấu hiệu nào cho thấy cách xử lý giảm giá đang vi phạm nguyên lý **OCP**?
- **A.** Mỗi lần thêm ưu đãi mới lại phải sửa chuỗi `if/else` ở code cũ.
- **B.** Mỗi loại ưu đãi mới được tách thành một lớp cài đặt interface riêng.
- **C.** Các chiến lược giảm giá cùng cài đặt `IChienLuocGiamGiaStrategy`.
- **D.** Danh sách chiến lược mới được đăng ký tại `CauHinhPhuThuoc.cs`.

### Câu 10
Xem giao diện `IChienLuocGiamGiaStrategy` của phân hệ `NhaThuoc.BanHang`:
```csharp
public interface IChienLuocGiamGiaStrategy
{
    string Ma { get; }
    decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang);
}
```
Giao diện này giúp áp dụng nguyên lý nào dễ nhất khi thêm ưu đãi mới?
- **A.** Giúp tự động giấu mật khẩu người dùng khỏi mã nguồn nghiệp vụ kho.
- **B.** Dùng để bắt buộc mọi lớp giảm giá phải kế thừa từ `ChungTuCoSo`.
- **C.** Giúp loại bỏ hoàn toàn nhu cầu viết hàm khởi tạo cho mọi lớp con.
- **D.** Nguyên lý OCP vì chỉ cần thêm lớp mới cài đặt giao diện chung này.

### Câu 11
Xem lớp `KhongGiamGiaStrategy` trong `ChienLuocKhongGiamGiaStrategy.cs`:
```csharp
public sealed class KhongGiamGiaStrategy : IChienLuocGiamGiaStrategy
{
    public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) => 0m;
}
```
Khi cần thêm ưu đãi "Sinh viên 10%" (Live OCP #2), cách làm chuẩn **OCP** là gì?
- **A.** Mở lại `KhongGiamGiaStrategy` rồi sửa thẳng số `0m` thành `10%`.
- **B.** Sửa đổi hàm `TinhGiamGia` nằm trong `GiamGiaHangThanhVienStrategy`.
- **C.** Tạo lớp mới cài đặt `IChienLuocGiamGiaStrategy` rồi đăng ký DI.
- **D.** Xóa bỏ `IChienLuocGiamGiaStrategy` để gom vào một hàm `switch`.

### Câu 12
Lớp `BoChonChienLuocGiamGia` trong `NhaThuoc.BanHang` nhận danh sách chiến lược qua kiểu nào để tuân thủ **OCP**?
- **A.** Khai báo riêng từng trường `KhongGiamGiaStrategy` và `DonLon` cố định.
- **B.** Nhận qua tập hợp trừu tượng `IEnumerable<IChienLuocGiamGiaStrategy>`.
- **C.** Đọc danh sách tên tệp `.cs` rồi yêu cầu trình biên dịch nạp lại.
- **D.** Lưu cứng một mảng chuỗi `string[]` chứa công thức tính phần trăm.

### Câu 13
Xem đoạn đăng ký trong `CauHinhPhuThuoc.cs`:
```csharp
services.AddScoped(sp => new BoChonChienLuocGiamGia([
    new KhongGiamGiaStrategy(),
    new GiamGiaHangThanhVienStrategy(),
    new GiamGiaDonLonStrategy(sp.GetRequiredService<ICungCapCauHinhHeThong>())
], sp.GetRequiredService<IKhoKhuyenMai>()));
```
Vì sao thêm một lớp giảm giá mới tại đây được gọi là điểm mở **OCP**?
- **A.** Vì trình biên dịch tự động xóa bỏ các chiến lược cũ khi ứng dụng chạy.
- **B.** Vì lập trình viên không cần tạo tệp `.cs` hay khai báo lớp mới nào.
- **C.** Vì đoạn code giúp gộp chung `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc`.
- **D.** Vì chỉ thêm 1 dòng đăng ký mới mà không sửa code tính giảm giá cũ.

### Câu 14
Rủi ro lớn nhất nếu cứ sửa trực tiếp `BoApDungGiamGiaThanhToan.cs` mỗi khi nhà thuốc thêm chương trình giảm giá mới là gì?
- **A.** Dễ vô tình làm hỏng các cách giảm giá cũ vốn đang chạy ổn định rồi.
- **B.** Dự án sẽ không còn biên dịch được trên hệ điều hành Windows nữa.
- **C.** Toàn bộ khóa ngoại của bảng `HoaDon` trong SQL Server sẽ bị mất.
- **D.** Các lớp giảm giá không thể dùng được kiểu tiền tệ `decimal` chuẩn.

### Câu 15
Trong `PharmCare Pro`, vì sao `IChienLuocGiamGiaStrategy` trả về kiểu `decimal` cho tiền giảm giá?
- **A.** Vì `decimal` là kiểu số duy nhất dùng được trong mọi interface C#.
- **B.** Vì `decimal` tự động chuyển đổi thẳng sang mã thanh toán VietQR.
- **C.** Vì `decimal` tính tiền VNĐ chính xác, tránh sai số số thực dấu phẩy.
- **D.** Vì `decimal` tốn ít bộ nhớ RAM hơn cả kiểu `int` trên máy chủ web.

---

## Phần 3: LSP — Thay thế Liskov xuyên phân hệ (Câu 16–22) · Tiêu chí 4.4

### Câu 16
Khi nói hệ thống chứng từ `ChungTuCoSo` của `PharmCare Pro` tuân thủ **LSP** (chữ **L**), điều đó nghĩa là gì?
- **A.** Mọi lớp trong `NhaThuoc.DungChung` đều phải có ít nhất một lớp con.
- **B.** Lớp con như `HoaDon` thay thế `ChungTuCoSo` mà không gây lỗi sai.
- **C.** Lớp cha `ChungTuCoSo` phải biết trước tên của toàn bộ lớp con kế thừa.
- **D.** Lớp con không được phép ghi đè phương thức trừu tượng của lớp cha.

### Câu 17
Xem lớp trừu tượng `ChungTuCoSo` trong `NhaThuoc.DungChung`:
```csharp
public abstract class ChungTuCoSo : ThucTheCoSo
{
    public abstract string MaLoaiChungTu { get; }
    public abstract decimal TinhTongTien();
    public abstract TomTatSoCaiChungTu LayTomTatSoCai();
}
```
Khi `HoaDon` (TV1) và `PhieuNhap` (TV2) kế thừa `ChungTuCoSo`, yêu cầu **LSP** là gì?
- **A.** Cả hai lớp phải có số dòng lệnh trong tệp `.cs` dài đúng bằng nhau.
- **B.** Cả hai thay thế được `ChungTuCoSo` và thực thi đúng hàm trừu tượng.
- **C.** Cả hai không được phép thêm bất kỳ thuộc tính nghiệp vụ riêng nào.
- **D.** Cả hai bắt buộc đặt chung trong cùng một dự án `NhaThuoc.BanHang`.

### Câu 18
Hành vi nào khi cài đặt lớp con kế thừa `ChungTuCoSo` (như `HoaDon` hay `PhieuNhap`) vi phạm rõ nguyên lý **LSP**?
- **A.** Ghi đè hàm `TinhTongTien()` theo đúng công thức của từng chứng từ.
- **B.** Gọi hàm tạo `base(...)` để tái sử dụng kiểm tra chung của lớp cha.
- **C.** Bổ sung thêm phương thức nghiệp vụ riêng phục vụ bán lẻ hoặc nhập.
- **D.** Ghi đè `TinhTongTien()` nhưng lại ném lỗi `NotImplementedException`.

### Câu 19
Xem vòng lặp kiểm toán trong `BoKiemToanChungTu.cs` (`NhaThuoc.KhoThuoc`):
```csharp
foreach (ChungTuCoSo chungTu in cacChungTu)
{
    TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
    decimal soTien = chungTu.TinhTongTien();
}
```
Điểm nào cho thấy đoạn code này đạt **Cross-Module LSP** (Tiêu chí 4.4)?
- **A.** Gọi chung hàm qua `ChungTuCoSo`, không cần ép kiểu `if (is)`.
- **B.** Kiểm tra tên lớp bằng chuỗi ký tự trước khi gọi hàm tính tiền.
- **C.** Chỉ nhận riêng danh sách `HoaDon` từ phân hệ `NhaThuoc.BanHang`.
- **D.** Chuyển mọi chứng từ sang kiểu `object` rồi mới đọc dữ liệu ra.

### Câu 20
Nếu trong `BoKiemToanChungTu`, ta phải chèn `if (chungTu is PhieuNhap pn) ...` để tránh lỗi khi kiểm toán, điều đó báo hiệu gì?
- **A.** Lớp `PhieuNhap` đang bảo vệ rất tốt tính đóng gói của hướng đối tượng.
- **B.** Vòng lặp `foreach` trong C# không hỗ trợ duyệt các lớp `abstract`.
- **C.** Hợp đồng `ChungTuCoSo` hoặc lớp con có dấu hiệu vi phạm chuẩn LSP.
- **D.** Trình biên dịch bắt buộc ép kiểu mới gọi được hàm `TinhTongTien()`.

### Câu 21
Tại sao phương thức `DamBaoTrangThai(...)` trong `ChungTuCoSo` (`NhaThuoc.DungChung`) dùng từ khóa `protected`?
- **A.** Để chỉ `ChungTuCoSo` và các lớp con chứng từ mới gọi dùng được.
- **B.** Để mọi controller trong `NhaThuoc.WebApi` đều tự đổi trạng thái.
- **C.** Để ngăn không cho lớp con như `HoaDon` hay `PhieuNhap` dùng lại.
- **D.** Để biến nó thành hàm tĩnh dùng chung mà không cần tạo đối tượng.

### Câu 22
Xem dòng khai báo trong `ChungTuCoSo.cs`:
```csharp
public abstract class ChungTuCoSo : ThucTheCoSo
```
Vì sao các dịch vụ trong `PharmCare Pro` không thể viết trực tiếp `new ChungTuCoSo(...)`?
- **A.** Vì lớp này không có bất kỳ hàm khởi tạo nào khai báo bên trong.
- **B.** Vì thuộc tính `MaChungTu` chỉ cho phép đọc từ bảng SQL Server.
- **C.** Vì nó nằm trong không gian tên `NhaThuoc.DungChung.MienNghiepVu`.
- **D.** Vì `ChungTuCoSo` là lớp `abstract`, chỉ dùng làm khuôn kế thừa.

---

## Phần 4: ISP — Tách nhỏ giao diện (Câu 23–29) · Tiêu chí 4.5

### Câu 23
Trong `PharmCare Pro`, nguyên lý **ISP** (chữ **I**) khuyên cách thiết kế các giao diện như `IDichVuKho` và `IDichVuTruyVanKho` thế nào?
- **A.** Gộp tất cả phương thức kho vào một interface duy nhất cho dễ nhớ.
- **B.** Chia nhỏ interface để nơi dùng không phải cài đặt hàm thừa thãi.
- **C.** Không nên tạo interface mới nếu lớp cài có ít hơn năm phương thức.
- **D.** Mọi lớp trong `NhaThuoc.KhoThuoc` chỉ được cài đúng một interface.

### Câu 24
Khi cài đặt một interface trong `NhaThuoc.DungChung`, dấu hiệu nào dễ nhận ra nhất là vi phạm nguyên lý **ISP**?
- **A.** Dự án tách hai giao diện nhỏ cho việc đọc và ghi dữ liệu tồn kho.
- **B.** Lớp `DichVuKho` cài đặt cùng lúc hai giao diện nhỏ có liên quan.
- **C.** Một lớp bị ép cài hàm không dùng đến rồi ném lỗi để lướt qua.
- **D.** Giao diện `IDichVuTruyVanKho` chỉ khai báo đúng ba hàm chỉ đọc.

### Câu 25
Trong `NhaThuoc.DungChung`, vì sao tách thành `IDichVuTruyVanKho` (chỉ đọc) và `IDichVuKho` (ghi/trừ kho)?
- **A.** Áp dụng ISP để nơi chỉ tra cứu thuốc không phụ thuộc vào hàm ghi.
- **B.** Vì C# không cho phép một interface khai báo hơn năm phương thức.
- **C.** Vì lớp `DichVuKho` không thể thực hiện cùng lúc cả đọc lẫn ghi.
- **D.** Vì `IDichVuTruyVanKho` bắt buộc phải triển khai ở máy chủ khác.

### Câu 26
Xem trích đoạn `IDichVuTruyVanKho.cs`:
```csharp
public interface IDichVuTruyVanKho
{
    ThongTinTomTatThuocDto? LayThongTinThuoc(int idThuoc);
    IReadOnlyList<ThongTinTomTatThuocDto> TimKiemThuocKhaDung(string? tuKhoa = null);
}
```
Một màn hình trong `PharmCare Pro` chỉ cần tìm và xem danh mục thuốc thì nên tiêm interface nào?
- **A.** Tiêm thẳng lớp cụ thể `KhoLoThuocSql` nằm trong tầng hạ tầng.
- **B.** Tiêm `IDichVuKho` để có sẵn luôn các hàm trừ kho và hủy hàng.
- **C.** Tiêm cùng lúc cả hai lớp `IDonViCongViec` và `ThanhToanFacade`.
- **D.** Tiêm `IDichVuTruyVanKho` vì màn hình này chỉ cần thao tác đọc.

### Câu 27
Xem khai báo lớp `DichVuKho` trong `NhaThuoc.KhoThuoc`:
```csharp
public sealed class DichVuKho : IDichVuKho, IDichVuTruyVanKho
```
Đoạn code trên thể hiện đặc điểm nào của C# rất hữu ích khi áp dụng **ISP**?
- **A.** Một lớp có thể kế thừa cùng lúc nhiều lớp cha cụ thể khác nhau.
- **B.** Một interface có thể tự tạo đối tượng mà không cần lớp cài đặt.
- **C.** Một lớp có thể cài đặt đồng thời nhiều interface nhỏ gọn cùng lúc.
- **D.** Một hàm có thể chạy bình thường mà không cần khai báo kiểu trả về.

### Câu 28
Nếu ta gộp `IDichVuKho` và `IDichVuTruyVanKho` thành một `ISieuDichVuKho` duy nhất, nhược điểm gì sẽ xảy ra?
- **A.** Lớp `DichVuKho` sẽ không biên dịch được trên nền tảng .NET hiện tại.
- **B.** Lớp chỉ cần đọc cũng bị buộc biết tới hàm trừ tồn và hủy hàng lỗi.
- **C.** Dữ liệu tồn kho trên SQL Server tự động bị xóa sau mỗi lần truy vấn.
- **D.** Phân hệ `NhaThuoc.BanHang` không thể tạo được hóa đơn bán lẻ nữa.

### Câu 29
Trong `NhaThuoc.DungChung`, nếu `IDichVuTruyVanKho` bị phình lên 10 hàm nhưng `DichVuBaoCaoKho` chỉ cần 2 hàm, cách sửa đúng **ISP** là gì?
- **A.** Xóa bớt 8 phương thức kia khỏi dự án để mã nguồn gọn nhẹ hơn nhiều.
- **B.** Chuyển cả 10 phương thức đó thành `static` để lớp không phải cài.
- **C.** Cho `DichVuBaoCaoKho` kế thừa `ChungTuCoSo` thay vì dùng interface.
- **D.** Tách 2 phương thức đang dùng thành một interface nhỏ gọn hơn riêng.

---

## Phần 5: DIP — Đảo ngược phụ thuộc & Ranh giới tầng (Câu 30–36) · Tiêu chí 4.5 & 4.3

### Câu 30
Theo nguyên lý **DIP** (chữ **D**), lớp cấp cao như `ThanhToanFacade` trong `PharmCare Pro` nên phụ thuộc vào gì?
- **A.** Phụ thuộc các interface trừu tượng, tránh gắn cứng vào lớp cụ thể.
- **B.** Tự dùng từ khóa `new` để tạo các lớp SQL cụ thể ngay bên trong nó.
- **C.** Để lớp SQL cấp thấp quyết định thiết kế hàm của tầng nghiệp vụ.
- **D.** Chỉ dùng các kiểu dữ liệu nguyên thủy để kết nối giữa các tầng.

### Câu 31
Xem hai dòng khai báo trường trong `ThanhToanFacade.cs`:
```csharp
private readonly IDichVuKho _dichVuKho;
private readonly IKhoHoaDon _khoHoaDon;
```
Cách khai báo trên giúp `ThanhToanFacade` tuân thủ nguyên lý nào rõ rệt nhất?
- **A.** Không tuân thủ SOLID vì thiếu từ khóa `new` ngay phía sau mỗi biến.
- **B.** Chỉ phục vụ tính đóng gói đơn thuần, không liên quan đến SOLID.
- **C.** Nguyên lý DIP vì lớp điều phối chỉ phụ thuộc vào các interface.
- **D.** Nguyên lý SRP vì lớp chỉ được chứa tối đa đúng hai trường dữ liệu.

### Câu 32
Nếu `ThanhToanFacade` (`NhaThuoc.BanHang`) khai báo thẳng `private readonly KhoHoaDonSql _kho;` từ `NhaThuoc.HaTang` thì điều gì xảy ra?
- **A.** Chương trình dễ thay đổi hơn khi cần đổi hệ quản trị cơ sở dữ liệu.
- **B.** Lớp bị gắn chặt vào SQL cụ thể, vi phạm DIP và ranh giới tầng 4.3.
- **C.** Việc viết kiểm thử đơn vị giả lập (mock) sẽ trở nên nhanh gọn hơn.
- **D.** Tuân thủ trọn vẹn DIP vì gọi thẳng lớp thực thi sẽ chạy nhanh hơn.

### Câu 33
Trong `PharmCare Pro`, khi `NhaThuoc.BanHang` (TV1) cần gọi sang `NhaThuoc.KhoThuoc` (TV2), nó giao tiếp qua gì để giữ đúng **DIP**?
- **A.** Qua các interface dùng chung như `IDichVuKho` và `IDichVuTruyVanKho`.
- **B.** Bằng cách `new DichVuKho(...)` trực tiếp bên trong từng controller.
- **C.** Bằng cách sao chép tệp `BoPhanBoFefo.cs` sang dự án `BanHang` dùng.
- **D.** Bằng cách mở kết nối SQL trực tiếp tới bảng lô thuốc của phân hệ kho.

### Câu 34
Lợi ích lớn nhất của nguyên lý **DIP** khi TV1 (`NhaThuoc.BanHang`) và TV2 (`NhaThuoc.KhoThuoc`) làm song song trong `PharmCare Pro` là gì?
- **A.** Hai thành viên không cần thống nhất tên hàm hay kiểu tham số trước.
- **B.** Cả nhóm có thể bỏ qua bước thiết kế lớp và sơ đồ cơ sở dữ liệu.
- **C.** Giảm bớt số lượng tệp interface nằm trong dự án `NhaThuoc.DungChung`.
- **D.** TV1 làm việc theo interface, không phải chờ TV2 viết xong code SQL.

### Câu 35
Một cách ngắn gọn để phân biệt **ISP** (`IDichVuTruyVanKho`) và **DIP** (`ThanhToanFacade`) trong `PharmCare Pro` là gì?
- **A.** ISP bàn về kế thừa lớp cha; DIP bàn về cách dùng từ khóa `sealed`.
- **B.** ISP dùng cho phương thức `static`; DIP chỉ dùng ở giao diện React.
- **C.** ISP khuyên tách nhỏ interface; DIP khuyên phụ thuộc vào trừu tượng.
- **D.** ISP cấm tạo hơn hai giao diện; DIP cấm viết hàm khởi tạo công khai.

### Câu 36
Khi kiểm thử đơn vị, nếu muốn thay `KhoHoaDonSql` bằng bản giả lưu trên RAM, nhờ tuân thủ **DIP** ở `ThanhToanFacade` ta làm gì?
- **A.** Viết lớp giả cài đặt `IKhoHoaDon` rồi truyền vào thay thế bản thật.
- **B.** Viết lại toàn bộ logic tính tiền bên trong lớp `ThanhToanFacade`.
- **C.** Sửa đổi hàng loạt nhánh `if/else` bên trong các controller Web API.
- **D.** Xóa bỏ hoàn toàn giao diện `IKhoHoaDon` để dùng mảng tĩnh toàn cục.

---

## Phần 6: Constructor Injection & Composition Root (Câu 37–50) · Tiêu chí 4.5 & 4.6

### Câu 37
Trong `PharmCare Pro`, kỹ thuật **Constructor Injection** áp dụng cho `ThanhToanFacade` và `DichVuKho` được hiểu đơn giản là gì?
- **A.** Lớp tự tạo đối tượng phụ thuộc bằng toán tử `new` ngay trong thân hàm.
- **B.** Truyền các đối tượng phụ thuộc từ bên ngoài vào qua hàm khởi tạo lớp.
- **C.** Lưu tất cả phụ thuộc vào các biến toàn cục `public static` dùng chung.
- **D.** Đọc trực tiếp tệp cấu hình JSON ở bên trong mỗi phương thức nghiệp vụ.

### Câu 38
Xem đoạn code giả định sau nếu đặt trong `ThanhToanFacade`:
```csharp
public sealed class ThanhToanFacade
{
    private readonly IKhoHoaDon _kho = new KhoHoaDonSql();
}
```
Nhược điểm lớn nhất của cách tự `new` cứng như trên là gì?
- **A.** Đoạn code này chắc chắn bị lỗi cú pháp khi biên dịch trong C#.
- **B.** Từ khóa `readonly` không được phép viết cùng với toán tử `new`.
- **C.** Biến `_kho` sẽ luôn bị gán giá trị `null` khi chương trình chạy.
- **D.** Khó thay thế bằng bản giả khi kiểm thử vì gắn cứng lớp SQL thật.

### Câu 39
Xem hàm khởi tạo của `DichVuKho.cs` (`NhaThuoc.KhoThuoc`):
```csharp
public DichVuKho(IKhoThuoc khoThuoc, IKhoLoThuoc khoLoThuoc, ...)
{
    ArgumentNullException.ThrowIfNull(khoThuoc);
    _khoThuoc = khoThuoc;
}
```
Dòng `ArgumentNullException.ThrowIfNull(khoThuoc);` nhằm mục đích gì?
- **A.** Tự động khởi tạo một bản `KhoThuocSql` mới nếu tham số bị rỗng.
- **B.** Lờ đi lỗi thiếu phụ thuộc để chương trình không bị ngắt quãng.
- **C.** Báo lỗi ngay lúc khởi tạo nếu nơi gọi truyền phụ thuộc bằng `null`.
- **D.** Ép kiểu dữ liệu từ giao diện `IKhoThuoc` sang lớp SQL nhanh hơn.

### Câu 40
Tại sao các trường phụ thuộc tiêm qua constructor trong `ThanhToanFacade` đều khai báo `private readonly`?
- **A.** Để các lớp bên ngoài có thể gán lại phụ thuộc mới bất kỳ lúc nào.
- **B.** Để giữ kín phụ thuộc và chỉ cho phép gán đúng lúc khởi tạo lớp.
- **C.** Để trình biên dịch tự sinh giao diện tương ứng cho mỗi trường đó.
- **D.** Để tiết kiệm RAM vì `readonly` chỉ giữ duy nhất một bản cả app.

### Câu 41
Xem hàm khởi tạo của `BoChonChienLuocGiamGia` (`NhaThuoc.BanHang`):
```csharp
public BoChonChienLuocGiamGia(
    IEnumerable<IChienLuocGiamGiaStrategy> danhSachChienLuoc,
    IKhoKhuyenMai? khoKhuyenMai = null)
```
Dấu `?` và `= null` ở tham số `IKhoKhuyenMai? khoKhuyenMai = null` có ý nghĩa gì?
- **A.** Đây là phụ thuộc tùy chọn, người gọi có thể không cần truyền vào.
- **B.** Đây là tham số bắt buộc phải khác `null` mỗi khi gọi hàm khởi tạo.
- **C.** Đây là cú pháp giải phóng lớp `IKhoKhuyenMai` khỏi bộ nhớ máy chủ.
- **D.** Đây là cách khai báo biến cục bộ chỉ tồn tại bên trong vòng lặp.

### Câu 42
Khi viết Unit Test cho `ThanhToanFacade` (Tiêu chí 5.1), vì sao Constructor Injection giúp test không cần DB thật?
- **A.** Vì bài test không cần gọi hàm khởi tạo của `ThanhToanFacade` nữa.
- **B.** Vì bài test tự động dựng sẵn máy chủ SQL Server thật trên ổ đĩa.
- **C.** Vì nó giúp bỏ qua việc kiểm tra các quy tắc giảm giá trên hóa đơn.
- **D.** Vì dễ truyền bản giả (fake/mock) của `IDichVuKho` và `IKhoHoaDon`.

### Câu 43
So sánh việc tiêm `IDichVuKho` qua hàm tạo của `ThanhToanFacade` với tự viết `new DichVuKho(...)`. Cách nào dễ bảo trì hơn?
- **A.** Tự `new DichVuKho(...)` dễ hơn vì giấu kín mọi chi tiết vào trong.
- **B.** Cả hai cách đều giống hệt nhau về khả năng thay thế và kiểm thử.
- **C.** Tiêm qua hàm tạo dễ hơn vì tách rời nơi dùng với nơi tạo đối tượng.
- **D.** Tự `new DichVuKho(...)` giúp dự án tự thỏa mãn đủ 5 nguyên lý SOLID.

### Câu 44
Trong kiến trúc DI của `PharmCare Pro`, tệp **Composition Root** (`CauHinhPhuThuoc.cs`) giữ vai trò gì?
- **A.** Nơi viết toàn bộ các câu lệnh truy vấn SQL lấy danh sách lô thuốc.
- **B.** Nơi duy nhất lắp ráp và đăng ký các phụ thuộc cho toàn ứng dụng.
- **C.** Lớp cha trừu tượng cao nhất của mọi thực thể trong cơ sở dữ liệu.
- **D.** Thư mục chứa mã giao diện React và tệp CSS của nhà thuốc GPP.

### Câu 45
Xem hai dòng đăng ký trong `CauHinhPhuThuoc.cs`:
```csharp
services.AddScoped<DichVuKho>();
services.AddScoped<IDichVuKho>(sp => sp.GetRequiredService<DichVuKho>());
```
Đoạn code trên bảo đảm điều gì trong mỗi HTTP request của `PharmCare Pro`?
- **A.** Tạo hai đối tượng `DichVuKho` tách biệt không liên quan gì nhau.
- **B.** Biến lớp `DichVuKho` thành lớp tĩnh tồn tại suốt vòng đời máy chủ.
- **C.** Chặn không cho phân hệ `BanHang` gọi tới giao diện `IDichVuKho`.
- **D.** Khi nơi nào cần `IDichVuKho`, hệ thống trả về đúng bản `DichVuKho` đó.

### Câu 46
Xem cách đăng ký trong `CauHinhPhuThuoc.cs`:
```csharp
services.AddSingleton<BoPhanBoFefo>();
services.AddScoped<ThanhToanFacade>();
```
Sự khác nhau cơ bản giữa `AddSingleton` và `AddScoped` ở đây là gì?
- **A.** Singleton dùng chung 1 bản cả app; Scoped tạo 1 bản mỗi request.
- **B.** Singleton tạo mới mỗi lần gọi; Scoped dùng chung cho cả máy chủ.
- **C.** Singleton chỉ nhận interface; Scoped chỉ nhận các lớp cụ thể thôi.
- **D.** Singleton tự lưu dữ liệu xuống SQL; Scoped chỉ lưu tạm trên RAM.

### Câu 47
Tại sao `BoPhanBoFefo` đăng ký `AddSingleton` trong `CauHinhPhuThuoc.cs` lại hoàn toàn an toàn?
- **A.** Vì nó trực tiếp giữ kết nối giao dịch SQL đang mở của từng khách.
- **B.** Vì nó lưu biến đếm giỏ hàng của từng nhân viên ngay trong trường.
- **C.** Vì nó không lưu trạng thái (stateless), chỉ chạy thuật toán thuần.
- **D.** Vì mọi lớp có từ khóa `sealed` đều bắt buộc phải dùng `AddSingleton`.

### Câu 48
Xem cặp hợp đồng `IDonViCongViec` và `IDangKySauCommit` do `DonViCongViecSql` cài đặt (`CauHinhPhuThuoc.cs`):
```csharp
services.AddScoped<IDonViCongViec, DonViCongViecSql>();
```
Tại sao `DonViCongViecSql` phải đăng ký `AddScoped` thay vì `AddSingleton`?
- **A.** Vì `DonViCongViecSql` không khai báo phương thức khởi tạo công khai.
- **B.** Vì mỗi HTTP request cần phiên giao dịch và hàng đợi sau commit riêng.
- **C.** Vì `AddSingleton` không hỗ trợ đăng ký các lớp có tên tiếng Việt.
- **D.** Vì `AddScoped` lúc nào cũng tiêu tốn ít bộ nhớ RAM hơn `AddSingleton`.

### Câu 49
Vì sao `PharmCare Pro` gom toàn bộ lệnh đăng ký DI vào đúng một tệp `CauHinhPhuThuoc.cs`?
- **A.** Vì ngôn ngữ C# cấm gọi `AddScoped` quá một lần trong một dự án nhỏ.
- **B.** Vì ASP.NET Core chỉ biên dịch được duy nhất một tệp đăng ký dịch vụ.
- **C.** Vì gom chung giúp bỏ qua bước tiêm phụ thuộc qua các hàm khởi tạo.
- **D.** Vì dễ nhìn toàn cảnh lắp ráp, đổi bản cài đặt mà không bị bỏ sót.

### Câu 50
Khi thêm lớp `BoXuatCsv` mới cho `NhaMayXuatBaoCaoFactory` (Live OCP #1 của TV2), ta chỉ cần sửa ở đâu?
- **A.** Sửa trực tiếp mã nguồn trong mọi controller xuất báo cáo kho thuốc.
- **B.** Sửa lại thuật toán bên trong hai lớp `BoXuatExcel` và `BoXuatPdf`.
- **C.** Thêm 1 dòng đăng ký `new BoXuatCsv()` tại `CauHinhPhuThuoc.cs`.
- **D.** Sửa lại hàm khởi tạo của lớp cha `ChungTuCoSo` ở `DungChung`.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | SRP khuyên mỗi lớp như `BoPhanBoFefo` chỉ giữ một trách nhiệm chính, tức một lý do duy nhất để thay đổi. |
| 2 | **D** | Một lớp ôm cả tính tiền, SQL và xuất PDF là dấu hiệu kinh điển của vi phạm SRP. |
| 3 | **A** | `BoPhanBoFefo` chỉ tập trung phân bổ lô thuốc (FEFO/FIFO), không ôm việc SQL hay in ấn. |
| 4 | **C** | Lớp nhận danh sách lô từ ngoài nên khi đổi câu truy vấn SQL, code phân bổ vẫn giữ nguyên. |
| 5 | **B** | Tách riêng trách nhiệm giúp lớp ngắn gọn, dễ viết unit test và hạn chế lỗi dây chuyền. |
| 6 | **A** | SRP không ép cứng số dòng code; miễn mọi hàm trong lớp cùng phục vụ đúng một công việc chính. |
| 7 | **D** | Xuất PDF thuộc việc trình bày báo cáo, khác hẳn thuật toán phân bổ lô nên làm vi phạm SRP. |
| 8 | **C** | OCP khuyên mở rộng bằng cách thêm lớp mới thay vì sửa trực tiếp mã nguồn cũ đang chạy tốt. |
| 9 | **A** | Chuỗi `if/else` phải mở ra sửa mỗi khi thêm khuyến mãi mới là dấu hiệu vi phạm OCP rõ nhất. |
| 10 | **D** | `IChienLuocGiamGiaStrategy` là điểm mở OCP: chỉ cần viết lớp mới cài interface này. |
| 11 | **C** | Để bảo toàn các lớp cũ ổn định, ta tạo lớp mới cài `IChienLuocGiamGiaStrategy` rồi đăng ký DI. |
| 12 | **B** | Nhận `IEnumerable<IChienLuocGiamGiaStrategy>` giúp bộ chọn nạp thêm chiến lược mới tự nhiên. |
| 13 | **D** | Thêm chiến lược mới chỉ cần thêm 1 dòng tại `CauHinhPhuThuoc.cs`, 0 sửa code tính toán cũ. |
| 14 | **A** | Sửa thẳng code cũ đang chạy ổn định rất dễ gây lỗi hồi quy cho các khuyến mãi đã có. |
| 15 | **C** | Trong C#, `decimal` tránh sai số dấu phẩy động của `float/double`, an toàn cho tiền VNĐ. |
| 16 | **B** | LSP yêu cầu mọi lớp con (`HoaDon`, `PhieuNhap`...) thay thế được `ChungTuCoSo` mà không sai lệch. |
| 17 | **B** | Cả `HoaDon` và `PhieuNhap` đều phải chạy đúng hợp đồng trừu tượng khi xử lý qua `ChungTuCoSo`. |
| 18 | **D** | Ghi đè hàm của lớp cha rồi ném `NotImplementedException` làm gãy chương trình khi thay thế, sai LSP. |
| 19 | **A** | `BoKiemToanChungTu` chỉ gọi hàm chung qua `ChungTuCoSo`, không dùng `is`/`as`/cast nào cả. |
| 20 | **C** | Phải kiểm tra `is PhieuNhap` để tránh lỗi chứng tỏ lớp con chưa thay thế trơn tru cho lớp cha. |
| 21 | **A** | `protected` cho phép `ChungTuCoSo` và các lớp con kế thừa gọi dùng, nhưng ẩn với bên ngoài. |
| 22 | **D** | Lớp `abstract` là khuôn thiết kế chưa hoàn chỉnh nên chỉ khởi tạo được các lớp con cụ thể. |
| 23 | **B** | ISP khuyên tách interface lớn thành các interface nhỏ gọn đúng nhu cầu của từng bên sử dụng. |
| 24 | **C** | Lớp bị buộc cài phương thức không dùng tới rồi ném lỗi là dấu hiệu rõ rệt vi phạm ISP. |
| 25 | **A** | Tách `IDichVuTruyVanKho` (chỉ đọc) khỏi `IDichVuKho` (ghi kho) để nơi đọc không thấy hàm ghi. |
| 26 | **D** | Màn hình chỉ xem danh mục thuốc thì tiêm `IDichVuTruyVanKho` là vừa đủ và an toàn nhất. |
| 27 | **C** | C# cho phép một lớp như `DichVuKho` cài đặt cùng lúc nhiều interface nhỏ gọn theo chuẩn ISP. |
| 28 | **B** | Gộp thành interface "béo" khiến nơi chỉ tra cứu thuốc cũng bị dính các hàm trừ tồn và hủy lô. |
| 29 | **D** | Tách riêng 2 phương thức cần dùng thành interface nhỏ giúp `DichVuBaoCaoKho` bỏ qua 8 hàm thừa. |
| 30 | **A** | DIP khuyên lớp cấp cao giao tiếp qua interface/trừu tượng thay vì phụ thuộc cứng vào lớp cụ thể. |
| 31 | **C** | `ThanhToanFacade` khai báo các trường kiểu interface (`IDichVuKho`, `IKhoHoaDon`), đúng chuẩn DIP. |
| 32 | **B** | Gọi thẳng `KhoHoaDonSql` làm nghiệp vụ dính chặt hạ tầng SQL, vi phạm cả DIP lẫn phân tầng 4.3. |
| 33 | **A** | `BanHang` (TV1) chỉ gọi `KhoThuoc` (TV2) thông qua các hợp đồng ở `NhaThuoc.DungChung`. |
| 34 | **D** | Nhờ chốt interface trước, TV1 code phần bán hàng song song mà không chờ TV2 xong phần SQL. |
| 35 | **C** | ISP bàn về chia nhỏ interface; DIP bàn về hướng phụ thuộc vào trừu tượng thay vì lớp cụ thể. |
| 36 | **A** | Nhờ phụ thuộc `IKhoHoaDon`, ta chỉ cần tạo bản giả cài interface này để truyền khi test. |
| 37 | **B** | Constructor Injection truyền sẵn phụ thuộc qua tham số hàm tạo thay vì lớp tự `new` bên trong. |
| 38 | **D** | Tự `new KhoHoaDonSql()` khóa chặt lớp vào SQL thật, rất khó thay bằng bản giả khi kiểm thử. |
| 39 | **C** | `ThrowIfNull` giúp phát hiện và báo lỗi thiếu phụ thuộc ngay lúc khởi tạo đối tượng (fail fast). |
| 40 | **B** | `private readonly` giữ kín phụ thuộc và khóa tham chiếu không cho gán đè sau khi tạo xong. |
| 41 | **A** | Kiểu nullable `?` kèm mặc định `= null` biến tham số thành tùy chọn khi nơi gọi khởi tạo lớp. |
| 42 | **D** | Khi test `ThanhToanFacade`, ta dễ truyền fake/mock của `IDichVuKho` và `IKhoHoaDon` không cần SQL. |
| 43 | **C** | Tiêm qua hàm tạo tách bạch việc tạo và việc dùng, dễ đổi bản cài đặt và kiểm thử hơn tự `new`. |
| 44 | **B** | Composition Root (`CauHinhPhuThuoc.cs`) là nơi tập trung duy nhất để lắp ghép DI toàn ứng dụng. |
| 45 | **D** | Dòng chuyển tiếp ánh xạ `IDichVuKho` về đúng instance `DichVuKho` đã tạo trong cùng request đó. |
| 46 | **A** | `AddSingleton` tạo 1 bản dùng chung toàn app; `AddScoped` tạo 1 bản riêng cho mỗi HTTP request. |
| 47 | **C** | `BoPhanBoFefo` không giữ trạng thái dùng chung nên tái sử dụng 1 instance là hoàn toàn an toàn. |
| 48 | **B** | Mỗi request cần một giao dịch SQL và danh sách hook sau commit (`IDangKySauCommit`) tách biệt. |
| 49 | **D** | Tập trung đăng ký DI tại một tệp duy nhất giúp dễ kiểm soát, đổi bản cài đặt không sợ sót. |
| 50 | **C** | Nhờ Factory Method kết hợp OCP, chỉ cần thêm 1 dòng `new BoXuatCsv()` tại `CauHinhPhuThuoc.cs`. |

</details>
