# Đề 03 — Trắc nghiệm OOP Nhập môn: Kế thừa và Lớp trừu tượng (`PharmCare Pro`)

- **Học phần:** Lập trình hướng đối tượng (MI4090) — Nhóm 6 (`PharmCare Pro`)
- **Mức độ:** Cơ bản / Nhập môn (60% lý thuyết nền tảng, 40% đọc đoạn code C# ngắn 2–4 dòng)
- **Ánh xạ Checklist:** Tiêu chí `4.4`, `4.1`, `3.2` — Hai cây kế thừa `ChungTuCoSo` & `DoiTuongNguoiCoSo` (gốc `ThucTheCoSo`)
- **Số câu hỏi:** 50 câu (100% gắn trực tiếp với mã nguồn `PharmCare Pro`; đáp án và giải thích ngắn ở cuối tệp)
- **Tệp tham chiếu chính:** `ThucTheCoSo.cs`, `ChungTuCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `NguoiDung.cs`, `HoaDon.cs`, `PhieuDoiTra.cs`, `KhachHang.cs`, `PhieuNhap.cs`, `PhieuXuatHuy.cs`, `PhieuThanhToanCongNo.cs`, `NhaCungCap.cs`, `BoKiemToanChungTu.cs`

---

## Phần 1: Khái niệm Kế thừa & Quan hệ `is-a` (Câu 1–10) — Tiêu chí `4.4`, `3.2`

### Câu 1
Trong `PharmCare Pro`, cơ chế kế thừa giúp lớp con `PhieuDoiTra` làm được điều gì với lớp cha `ChungTuCoSo`?
- **A.** Dùng lại thuộc tính và hành vi chung từ lớp cha `ChungTuCoSo`
- **B.** Buộc `ChungTuCoSo` tự sao chép mọi hàm riêng của `PhieuDoiTra`
- **C.** Chia sẻ tự do các biến cục bộ nằm bên trong hàm của lớp khác
- **D.** Tự động xóa bỏ lớp `ChungTuCoSo` ngay sau khi tạo `PhieuDoiTra`

### Câu 2
Quan hệ kế thừa giữa `NguoiDung` và `DoiTuongNguoiCoSo` trong `PharmCare Pro` thuộc loại quan hệ nào?
- **A.** Quan hệ "có chứa" (`has-a`) giữa hai lớp nằm ngang hàng nhau
- **B.** Quan hệ "gọi hàm" (`uses-a`) khi một lớp mượn tạm hàm tĩnh
- **C.** Quan hệ "là một" (`is-a`) giữa lớp cụ thể và lớp tổng quát
- **D.** Quan hệ "phụ thuộc" (`depends-on`) do hai tệp đặt cùng thư mục

### Câu 3
Trong `PharmCare Pro`, cặp lớp nào thể hiện đúng quan hệ `is-a`?
- **A.** Một `HoaDon` là một `KhachHang` trong phân hệ bán thuốc
- **B.** Một `HoaDon` là một `ChungTuCoSo` trong hệ thống nhà thuốc
- **C.** Một `ChungTuCoSo` là một `HoaDon` khi lưu vào cơ sở dữ liệu
- **D.** Một `NhaCungCap` là một `PhieuNhap` ở phân hệ kho thuốc

### Câu 4
Quan sát đoạn khai báo sau, phát biểu nào là đúng?

```csharp
public sealed class KhachHang : DoiTuongNguoiCoSo
{
    public string MaKhachHang => MaDoiTuong;
}
```

- **A.** `DoiTuongNguoiCoSo` là lớp con được kế thừa từ `KhachHang`
- **B.** `KhachHang` chỉ là biến cục bộ khai báo trong `DoiTuongNguoiCoSo`
- **C.** Hai lớp này độc lập hoàn toàn và không có quan hệ gì với nhau
- **D.** `KhachHang` là lớp con kế thừa trực tiếp từ `DoiTuongNguoiCoSo`

### Câu 5
Tại sao `KhachHang` và `NhaCungCap` đều kế thừa `DoiTuongNguoiCoSo`?
- **A.** Để tái sử dụng thông tin chung như họ tên, SĐT và địa chỉ
- **B.** Để buộc cả hai lớp phải quản lý công nợ nhà cung cấp như nhau
- **C.** Để biến cả hai lớp thành kiểu số nguyên khi lưu cơ sở dữ liệu
- **D.** Để vô hiệu hóa toàn bộ kiểm tra dữ liệu hợp lệ trong lớp con

### Câu 6
Trong `PharmCare Pro`, nếu muốn thêm thuộc tính `NgayTao` dùng chung cho mọi thực thể, nên đặt ở đâu?
- **A.** Sao chép lại vào từng lớp riêng như `HoaDon` và `KhachHang`
- **B.** Đặt tại lớp cha `ThucTheCoSo` để các lớp con dùng chung
- **C.** Đặt riêng bên trong hàm `TinhTongTien()` của lớp `PhieuNhap`
- **D.** Đặt trong một ghi chú XML mà không cần khai báo thuộc tính

### Câu 7
Trong `PharmCare Pro`, câu nào sau đây là ví dụ **sai** về quan hệ kế thừa `is-a`?
- **A.** `PhieuNhap` kế thừa `ChungTuCoSo` vì đều là chứng từ
- **B.** `NhaCungCap` kế thừa `DoiTuongNguoiCoSo` vì đều là đối tác
- **C.** `HoaDon` kế thừa `KhachHang` vì hóa đơn có mã khách hàng
- **D.** `ChungTuCoSo` kế thừa `ThucTheCoSo` vì đều có mã `Id`

### Câu 8
Từ khóa `protected` trong lớp cha `ThucTheCoSo` cho phép truy cập ở đâu?
- **A.** Chỉ cho phép đọc và ghi trực tiếp bên trong tệp `Program.cs`
- **B.** Cho phép mọi lớp bất kỳ bên ngoài dự án sửa trực tiếp giá trị
- **C.** Chỉ cho phép một hàm `Main()` duy nhất trên toàn hệ thống
- **D.** Cho phép truy cập trong lớp đó và các lớp con kế thừa nó

### Câu 9
Xem đoạn code sau trong `ThucTheCoSo`. Lớp con `HoaDon` có thể làm gì với `Id`?

```csharp
public abstract class ThucTheCoSo
{
    public int Id { get; protected set; }
}
```

- **A.** Không thể đọc `Id` từ bất kỳ lớp nào ở bên ngoài dự án
- **B.** Có thể ghi đè `Id` tùy ý từ các lớp không hề kế thừa nó
- **C.** Có thể đọc công khai và gán giá trị bên trong lớp con
- **D.** Phải khai báo lại biến `Id` mới thì mới biên dịch được code

### Câu 10
Trong `DoiTuongNguoiCoSo` của `PharmCare Pro`, thành viên `private` như `MauSoDienThoai` sẽ thế nào ở lớp con `KhachHang`?
- **A.** Lớp con `KhachHang` không truy cập trực tiếp được bằng tên đó
- **B.** Lớp con `KhachHang` tự động đổi thành viên đó sang `public`
- **C.** Chương trình xóa bỏ thành viên đó khỏi bộ nhớ khi chạy app
- **D.** Lớp con `KhachHang` bắt buộc viết lại y nguyên ở đầu tệp mã

---

## Phần 2: Cú pháp `:`, lớp cha – con & đơn kế thừa trong C# (Câu 11–20) — Tiêu chí `4.1`, `4.4`

### Câu 11
Trong mã nguồn C# của `PharmCare Pro`, ký hiệu nào khai báo `PhieuXuatHuy` kế thừa từ `ChungTuCoSo`?
- **A.** Ký hiệu mũi tên kép `=>` đặt giữa `PhieuXuatHuy` và `ChungTuCoSo`
- **B.** Dấu hai chấm `:` đặt ngay sau `PhieuXuatHuy` và trước `ChungTuCoSo`
- **C.** Từ khóa `extends` viết thường đặt giữa hai tên lớp giống Java
- **D.** Dấu chấm phẩy `;` dùng để ngăn cách hai tên lớp trên một dòng

### Câu 12
Dựa vào đoạn code sau, `PhieuNhap` kế thừa gián tiếp từ lớp nào?

```csharp
public abstract class ChungTuCoSo : ThucTheCoSo { }
public sealed class PhieuNhap : ChungTuCoSo { }
```

- **A.** Lớp `DoiTuongNguoiCoSo` nằm cùng thư mục nghiệp vụ chung
- **B.** Lớp `NhaCungCap` thuộc cùng phân hệ quản lý kho thuốc
- **C.** Lớp `HoaDon` do cùng kế thừa một lớp cha là chứng từ
- **D.** Lớp `ThucTheCoSo` là ông nội trong chuỗi kế thừa ba tầng

### Câu 13
Quy tắc "đơn kế thừa" (Single Inheritance) trong C# áp dụng cho `PhieuThanhToanCongNo` của `PharmCare Pro` nghĩa là gì?
- **A.** `PhieuThanhToanCongNo` chỉ kế thừa trực tiếp từ một lớp cha duy nhất
- **B.** Lớp cha `ChungTuCoSo` chỉ được có đúng một lớp con trong toàn dự án
- **C.** Tệp `PhieuThanhToanCongNo.cs` chỉ được phép chứa đúng một phương thức
- **D.** Hệ thống nhà thuốc chỉ được phép có đúng một lớp trừu tượng duy nhất

### Câu 14
Dựa vào hai lớp cha sau, khai báo nào dưới đây **không hợp lệ** trong C#?

```csharp
public abstract class ChungTuCoSo : ThucTheCoSo { }
public abstract class DoiTuongNguoiCoSo : ThucTheCoSo { }
```

- **A.** `public sealed class HoaDon : ChungTuCoSo { }`
- **B.** `public sealed class NhaCungCap : DoiTuongNguoiCoSo { }`
- **C.** `public class LopLai : ChungTuCoSo, DoiTuongNguoiCoSo { }`
- **D.** `public sealed class KhachHang : DoiTuongNguoiCoSo { }`

### Câu 15
Trong `PharmCare Pro`, lớp nào là gốc cao nhất của cả cây chứng từ và cây đối tượng người?
- **A.** `ChungTuCoSo` vì quản lý mọi chứng từ mua bán trong nhà thuốc
- **B.** `DoiTuongNguoiCoSo` vì quản lý cả khách hàng và đối tác
- **C.** `HoaDon` vì là chứng từ được gọi thường xuyên nhất ở quầy
- **D.** `ThucTheCoSo` vì chứa `Id`, `NgayTao`, `NgayCapNhat` chung

### Câu 16
Đoạn code dưới đây tạo ra lỗi gì khi biên dịch?

```csharp
public class DonHang : HoaDon
{
    public string GhiChuThem { get; set; } = "";
}
```

- **A.** Thiếu hàm `Main()` bắt buộc phải viết ở bên trong lớp `DonHang`
- **B.** Không thể kế thừa vì `HoaDon` được khai báo với từ khóa `sealed`
- **C.** Biến `GhiChuThem` không được phép gán giá trị là chuỗi rỗng
- **D.** Tên lớp `DonHang` bắt buộc phải trùng khớp với tên tệp `HoaDon.cs`

### Câu 17
Phát biểu nào mô tả đúng cây kế thừa của `NhaCungCap` trong `PharmCare Pro`?
- **A.** `NhaCungCap` → `DoiTuongNguoiCoSo` → `ThucTheCoSo`
- **B.** `NhaCungCap` → `ChungTuCoSo` → `ThucTheCoSo`
- **C.** `NhaCungCap` → `ThucTheCoSo` → `DoiTuongNguoiCoSo`
- **D.** `NhaCungCap` → `PhieuNhap` → `ChungTuCoSo`

### Câu 18
Nhờ kế thừa, đối tượng `kh` thuộc lớp `KhachHang` gọi được hàm `VoHieuHoa()` dù hàm đó nằm ở đâu?

```csharp
var kh = new KhachHang("KH01", "Nguyễn An");
kh.VoHieuHoa();
```

- **A.** Được viết ẩn bên trong trình biên dịch của nền tảng .NET
- **B.** Nằm trong lớp `HoaDon` thuộc phân hệ quản lý bán hàng
- **C.** Nằm trong lớp cha `DoiTuongNguoiCoSo` mà nó kế thừa
- **D.** Nằm trong lớp `NhaCungCap` do hai lớp dùng chung từ khóa

### Câu 19
Hàm `GanId(int id)` được viết một lần trong `ThucTheCoSo`. Những lớp nào gọi được hàm này?
- **A.** Chỉ duy nhất bản thân lớp trừu tượng `ThucTheCoSo` gọi được
- **B.** Mọi lớp con như `HoaDon`, `PhieuNhap`, `KhachHang`
- **C.** Chỉ có hai lớp con nằm trong dự án `NhaThuoc.DungChung` mà thôi
- **D.** Không lớp nào gọi được vì hàm không có từ khóa `static` đi kèm

### Câu 20
Xem đoạn code sau. Vì sao `MaHoaDon` có thể trả về `MaChungTu`?

```csharp
public sealed class HoaDon : ChungTuCoSo
{
    public string MaHoaDon => MaChungTu;
}
```

- **A.** Vì `MaChungTu` là một biến toàn cục có sẵn trong thư viện `System`
- **B.** Vì `HoaDon` đã sao chép tệp `ChungTuCoSo.cs` vào thư mục bán hàng
- **C.** Vì `MaHoaDon` là hàm tạo mặc định không nhận tham số đầu vào nào
- **D.** Vì `MaChungTu` là thuộc tính `public` kế thừa từ lớp cha `ChungTuCoSo`

---

## Phần 3: Hàm tạo `: base(...)` và từ khóa `base` (Câu 21–29) — Tiêu chí `4.4`, `4.1`

### Câu 21
Trong lớp con `NguoiDung` của `PharmCare Pro`, từ khóa `base` dùng để làm gì?
- **A.** Tạo một đối tượng `DoiTuongNguoiCoSo` mới tách biệt hẳn lớp con
- **B.** Xóa bỏ thuộc tính kế thừa để `NguoiDung` tự chạy độc lập hơn
- **C.** Tham chiếu hàm tạo hoặc thành viên lớp cha `DoiTuongNguoiCoSo`
- **D.** Chuyển đổi dữ liệu vai trò từ chuỗi ký tự sang kiểu số nguyên

### Câu 22
Xem đoạn hàm tạo sau. Cú pháp `: base(id, ngayTao, ngayCapNhat)` dùng để làm gì?

```csharp
protected ChungTuCoSo(string maChungTu, DateTime ngayLap, int idNguoiLap,
    int id = 0, DateTime? ngayTao = null, DateTime? ngayCapNhat = null)
    : base(id, ngayTao, ngayCapNhat) { }
```

- **A.** Gọi hàm tạo của lớp cha `ThucTheCoSo` để khởi tạo các trường chung
- **B.** Gọi lại chính hàm tạo của `ChungTuCoSo` thành vòng lặp vô hạn
- **C.** Tạo ra thêm ba bản sao độc lập của đối tượng chứng từ trong RAM
- **D.** Bỏ qua bước kiểm tra mã `id < 0` ở bên trong lớp cha `ThucTheCoSo`

### Câu 23
Khi khởi tạo một đối tượng `new HoaDon(...)`, thứ tự chạy hàm tạo diễn ra như thế nào?
- **A.** `HoaDon` → `ChungTuCoSo` → `ThucTheCoSo` chạy từ lớp con lên trên
- **B.** `ThucTheCoSo` → `ChungTuCoSo` → `HoaDon` chạy từ lớp cha xuống dưới
- **C.** Cả ba hàm tạo chạy ngẫu nhiên không tuân theo thứ tự cố định nào
- **D.** Chỉ có hàm tạo `HoaDon` chạy, hai lớp cha bị trình biên dịch bỏ qua

### Câu 24
Nếu trong `NhaCungCap`, ta dùng `base.LayTomTatLienHe()` như đoạn code sau thì điều gì xảy ra?

```csharp
public override string LayTomTatLienHe()
{
    return $"{base.LayTomTatLienHe()} | MST: {MaSoThue ?? "Chưa cập nhật"}";
}
```

- **A.** Chương trình bị treo mãi mãi vì hàm tự gọi lại chính bản thân nó
- **B.** Trình biên dịch báo lỗi vì `base` chỉ dùng được trong hàm tạo
- **C.** Kết quả của lớp cha bị hủy bỏ và chỉ còn lại mã số thuế MST
- **D.** Gọi bản cài đặt ở `DoiTuongNguoiCoSo` rồi nối thêm thông tin MST

### Câu 25
Vì sao hàm tạo của `ThucTheCoSo`, `ChungTuCoSo` và `DoiTuongNguoiCoSo` đều đặt là `protected`?
- **A.** Vì lớp trừu tượng bắt buộc không được phép có hàm tạo nào cả
- **B.** Vì từ khóa `protected` giúp chương trình tự bỏ qua việc cấp phát
- **C.** Vì `protected` là từ khóa duy nhất biên dịch được trên Windows
- **D.** Vì chúng chỉ nên được lớp con gọi qua `: base(...)` thôi

### Câu 26
Trong đoạn code sau, tham số nào được `KhachHang` truyền cố định vào `: base(...)`?

```csharp
public KhachHang(string maKhachHang, string hoTen, string? soDienThoai = null)
    : base(maKhachHang, hoTen, soDienThoai, email: null) { }
```

- **A.** Tham số `email` được truyền giá trị cố định là `null`
- **B.** Tham số `hoTen` được truyền giá trị cố định là chuỗi rỗng
- **C.** Tham số `maKhachHang` được truyền giá trị cố định là số `0`
- **D.** Tham số `soDienThoai` bị xóa khỏi danh sách khi gọi lớp cha

### Câu 27
Trong `PharmCare Pro`, `ChungTuCoSo` không có hàm tạo rỗng; nếu `PhieuXuatHuy` quên viết `: base(...)` thì sao?
- **A.** Chương trình vẫn chạy bình thường và tự gán toàn bộ biến bằng `0`
- **B.** `PhieuXuatHuy` tự động ngừng kế thừa `ChungTuCoSo` không báo lỗi
- **C.** Ứng dụng chỉ báo lỗi khi người dùng bấm lưu phiếu xuất hủy xuống SQL
- **D.** Trình biên dịch báo lỗi vì không biết gọi hàm tạo nào của lớp cha

### Câu 28
Đoạn code sau trong `PhieuNhap` gọi hàm `DamBaoTrangThai(...)` ở đâu?

```csharp
public void DoiNhaCungCap(int idNhaCungCap, DateTime? thoiDiemHienTai = null)
{
    DamBaoTrangThai(TrangThaiChungTu.Nhap, "đổi nhà cung cấp");
}
```

- **A.** Gọi hàm riêng nằm ở bên trong tệp `KhachHang.cs` của TV1
- **B.** Gọi hàm `protected` được kế thừa từ lớp cha `ChungTuCoSo`
- **C.** Gọi hàm tĩnh `static` có sẵn của kiểu liệt kê `TrangThaiChungTu`
- **D.** Gọi đệ quy chính hàm `DoiNhaCungCap` để kiểm tra trạng thái

### Câu 29
Trong `PharmCare Pro`, lớp con `NguoiDung` có thể dùng `base` để truy cập thẳng thành viên `private` của `DoiTuongNguoiCoSo` không?
- **A.** Có thể gọi thoải mái miễn là viết thêm từ khóa `override` ở đầu
- **B.** Có thể gọi nếu cả hai lớp cùng nằm chung thư mục `MienNghiepVu`
- **C.** Không thể, vì thành viên `private` bị che kín ngay cả với lớp con
- **D.** Chỉ gọi được khi giá trị của trường `private` đó khác `null` thôi

---

## Phần 4: Lớp trừu tượng `abstract class` & thành viên `abstract` (Câu 30–39) — Tiêu chí `4.4`, `4.1`

### Câu 30
Trong `PharmCare Pro`, khai báo `abstract class ChungTuCoSo` dùng để làm gì?
- **A.** Làm khuôn mẫu chung cho các chứng từ con kế thừa và hoàn thiện
- **B.** Chặn mọi lớp chứng từ khác trong dự án kế thừa hoặc dùng lại mã
- **C.** Thay thế toàn bộ các biến cục bộ bên trong tệp `Program.cs` của app
- **D.** Tăng tốc độ tính toán cho các phép cộng trừ nhân chia trên chứng từ

### Câu 31
Điều gì xảy ra khi biên dịch dòng code sau?

```csharp
var ct = new ChungTuCoSo("CT01", DateTime.Now, 1);
```

- **A.** Tạo ra một chứng từ rỗng có `MaLoaiChungTu` mặc định là `"HD"`
- **B.** Tự động chuyển đổi sang đối tượng `PhieuNhap` khi chạy ứng dụng
- **C.** Chạy bình thường nhưng bỏ qua thuộc tính `NgayLap` và `IdNguoiLap`
- **D.** Lỗi biên dịch vì không thể `new` trực tiếp `abstract class`

### Câu 32
Vì sao trong `PharmCare Pro` không thể khởi tạo trực tiếp `new DoiTuongNguoiCoSo(...)`?
- **A.** Vì lớp `DoiTuongNguoiCoSo` chiếm dung lượng RAM gấp mười lần lớp thường
- **B.** Vì lớp trừu tượng này chứa thành viên `abstract` chưa có phần thân hàm
- **C.** Vì C# chỉ cho phép dùng toán tử `new` với các kiểu dữ liệu số như `int`
- **D.** Vì lớp trừu tượng không được phép chứa thuộc tính hay phương thức nào

### Câu 33
Quan sát khai báo phương thức `abstract` trong `ChungTuCoSo`. Điểm đặc biệt là gì?

```csharp
public abstract decimal TinhTongTien();
public abstract void KiemTraBatBienNghiepVu();
```

- **A.** Cả hai hàm bắt buộc phải dùng từ khóa `private` để giấu kín
- **B.** Cả hai hàm đều phải viết đầy đủ câu lệnh `return` ở lớp cha
- **C.** Không có phần thân `{ ... }`, kết thúc bằng dấu chấm phẩy `;`
- **D.** Chỉ hoạt động khi được đặt bên trong một lớp khai báo `sealed`

### Câu 34
Khi lớp thường `PhieuDoiTra` kế thừa `ChungTuCoSo`, nó phải làm gì với hàm `TinhTongTien()`?
- **A.** Bắt buộc phải cài đặt lại bằng từ khóa `override` kèm thân hàm cụ thể
- **B.** Có thể bỏ qua hoàn toàn vì lớp cha đã có sẵn đoạn code tính tiền mẫu
- **C.** Phải xóa bỏ hàm đó đi nếu không muốn dùng đến khi lập phiếu đổi trả
- **D.** Phải đổi tên hàm sang `TinhTienMoi()` để tránh bị trùng với tên lớp cha

### Câu 35
Xem đoạn code sau. Lớp con `HoaDon` phải làm gì để biên dịch thành công thuộc tính `abstract` này?

```csharp
// Trong ChungTuCoSo:
public abstract string MaLoaiChungTu { get; }
// Trong HoaDon:
public override string MaLoaiChungTu => "HD";
```

- **A.** Khai báo lại bằng từ khóa `sealed` mà không cần `override`
- **B.** Dùng `override` để cung cấp giá trị cụ thể `"HD"` cho thuộc tính
- **C.** Xóa thuộc tính `MaLoaiChungTu` khỏi lớp con để đỡ bị trùng tên
- **D.** Đổi kiểu trả về từ `string` sang `int` cho ngắn gọn hơn

### Câu 36
Trong `PharmCare Pro`, lớp trừu tượng `ChungTuCoSo` có được chứa hàm bình thường có sẵn thân hàm không?
- **A.** Không, mọi hàm trong `ChungTuCoSo` đều bắt buộc để trống thân hàm
- **B.** Chỉ được chứa đúng một hàm bình thường nếu hàm đó trả về kiểu `void`
- **C.** Không, trừ khi hàm đó được đánh dấu bằng từ khóa `sealed` ở phía trước
- **D.** Có, ví dụ `ChungTuCoSo` có sẵn hàm `CapNhatGhiChu(...)`

### Câu 37
Đoạn code sau có hợp lệ trong C# không?

```csharp
public abstract class MauChungTu : ChungTuCoSo
{
    // Chưa override TinhTongTien() và các hàm abstract khác
}
```

- **A.** Không hợp lệ, vì mọi lớp con đều phải cài đặt đủ hàm dù là `abstract`
- **B.** Chỉ hợp lệ nếu lớp `MauChungTu` được đổi sang từ khóa `sealed`
- **C.** Hợp lệ, vì bản thân `MauChungTu` vẫn là một `abstract class`
- **D.** Không hợp lệ, vì một `abstract class` không được kế thừa lớp khác

### Câu 38
Trong `PharmCare Pro`, lớp nào sau đây **có thể** dùng `new` để tạo đối tượng trực tiếp?
- **A.** `HoaDon` và `PhieuNhap` vì là các lớp cụ thể có đủ cài đặt
- **B.** `ThucTheCoSo` vì là lớp cha đầu tiên chứa thuộc tính `Id`
- **C.** `ChungTuCoSo` vì chứa hàm `CapNhatGhiChu(...)` có sẵn thân hàm
- **D.** `DoiTuongNguoiCoSo` vì đã cài đặt sẵn `LayTomTatLienHe()`

### Câu 39
Phương thức `abstract` trong `DoiTuongNguoiCoSo` nào buộc `KhachHang` và `NhaCungCap` phải `override`?

```csharp
public abstract string LayHoSoHienThi();
public virtual string LayTomTatLienHe() { /* ... */ }
```

- **A.** Cả hai hàm đều bắt buộc lớp con phải `override` mới biên dịch được
- **B.** Chỉ hàm `LayHoSoHienThi()` bắt buộc lớp con cài đặt bằng `override`
- **C.** Chỉ hàm `LayTomTatLienHe()` bắt buộc lớp con cài đặt bằng `override`
- **D.** Không hàm nào bắt buộc lớp con cài đặt lại trong mọi trường hợp

---

## Phần 5: Từ khóa `sealed`, `virtual`/`override` & kiểm soát kế thừa (Câu 40–45) — Tiêu chí `4.4`, `3.2`

### Câu 40
Trong `PharmCare Pro`, từ khóa `sealed` đặt trước `class PhieuThanhToanCongNo` có tác dụng gì?
- **A.** Biến `PhieuThanhToanCongNo` thành lớp trừu tượng và cấm gọi lệnh `new`
- **B.** Ngăn chặn không cho bất kỳ lớp nào khác kế thừa `PhieuThanhToanCongNo`
- **C.** Tự động khóa toàn bộ các biến bên trong lớp thành hằng số `const`
- **D.** Cho phép lớp đó kế thừa cùng lúc từ ba lớp cha khác nhau trong C#

### Câu 41
Quan sát hai dòng khai báo sau, nhận xét nào đúng về `sealed` và `abstract`?

```csharp
public abstract class ChungTuCoSo : ThucTheCoSo { }
public sealed class HoaDon : ChungTuCoSo { }
```

- **A.** `abstract` dùng để kế thừa, còn `sealed` dùng để chặn kế thừa tiếp
- **B.** Cả hai từ khóa đều dùng để ngăn không cho gọi từ khóa `new`
- **C.** `sealed` buộc phải đi kèm phương thức `abstract` không có thân hàm
- **D.** `abstract` chỉ dùng cho bản ghi `record`, còn `sealed` dùng cho `class`

### Câu 42
Nếu ai đó sửa `PhieuXuatHuy` thành `public abstract sealed class PhieuXuatHuy : ChungTuCoSo`, vì sao lỗi?
- **A.** Vì C# cấm kế thừa từ `ChungTuCoSo` khi tên lớp con có tiền tố `Phieu`
- **B.** Vì từ khóa `public` không được phép đứng trước cả `abstract` và `sealed`
- **C.** Vì hai yêu cầu trái ngược nhau: vừa bắt kế thừa, vừa cấm kế thừa
- **D.** Vì mọi lớp có từ khóa `sealed` đều phải đặt tên kết thúc bằng `Base`

### Câu 43
Dòng code sau trong `ChungTuCoSo.cs` dùng `sealed record`. Điều đó có nghĩa là gì?

```csharp
public sealed record TomTatSoCaiChungTu(string MaLoaiChungTu, string MaChungTu, ...);
```

- **A.** Đây là bản ghi dữ liệu tóm tắt nhưng không thể tạo đối tượng bằng `new`
- **B.** Đây là lớp trừu tượng bắt buộc `HoaDon` phải kế thừa trực tiếp
- **C.** Đây là bản ghi dữ liệu chỉ cho phép kế thừa tối đa hai lần
- **D.** Đây là bản ghi dữ liệu đã khóa, không cho bản ghi khác kế thừa nó

### Câu 44
Trong `DoiTuongNguoiCoSo` của `PharmCare Pro`, `abstract` (`LayHoSoHienThi`) khác `virtual` (`LayTomTatLienHe`) ở điểm nào?
- **A.** `abstract` chỉ trả về `string`, còn `virtual` chỉ trả về kiểu `int`
- **B.** `abstract` chưa có thân hàm và ép ghi đè; `virtual` có sẵn và tùy chọn
- **C.** `virtual` cấm lớp con ghi đè lại; `abstract` chỉ cho ghi đè đúng một lần
- **D.** `abstract` dùng trong lớp thường; `virtual` chỉ dùng trong lớp `sealed`

### Câu 45
Xem đoạn code sau. Nếu lớp `HoaDon` được giữ `sealed`, phát biểu nào **sai**?

```csharp
public sealed class HoaDon : ChungTuCoSo
{
    public override string MaLoaiChungTu => "HD";
}
```

- **A.** Vẫn có thể tạo mới `new HoaDon(...)` để lưu một hóa đơn bán lẻ
- **B.** Vẫn có thể gán `ChungTuCoSo ct = hoaDon;` để xử lý đa hình
- **C.** Có thể tạo lớp `HoaDonVip : HoaDon` để mở rộng thêm thuộc tính mới
- **D.** `HoaDon` vẫn kế thừa đầy đủ `Id`, `MaChungTu` và `CapNhatGhiChu()`

---

## Phần 6: Ưu/nhược điểm kế thừa & áp dụng trong `PharmCare Pro` (Câu 46–50) — Tiêu chí `4.4`, `4.1`, `3.2`

### Câu 46
Ưu điểm lớn nhất khi `PharmCare Pro` gom 5 chứng từ vào `ChungTuCoSo` và 3 đối tượng vào `DoiTuongNguoiCoSo` là gì?
- **A.** Tái sử dụng code chung, tránh lặp lại và dễ mở rộng thống nhất
- **B.** Biến tất cả các lớp con thành kiểu tĩnh không cần cấp phát bộ nhớ
- **C.** Đảm bảo ứng dụng không bao giờ phát sinh ngoại lệ khi nhập sai dữ liệu
- **D.** Bỏ qua hoàn toàn nhu cầu viết hàm kiểm tra nghiệp vụ ở lớp con

### Câu 47
Vì sao `PharmCare Pro` giữ cây `ThucTheCoSo` → `ChungTuCoSo` → `HoaDon` chỉ 3 tầng thay vì lạm dụng 6–7 tầng?
- **A.** Code chạy nhanh hơn nhiều nhưng trình biên dịch không hỗ trợ sửa lỗi
- **B.** Tệp mã nguồn tự động thu gọn khiến chương trình không cần kiểm thử
- **C.** Tránh ràng buộc chặt giữa các lớp, dễ hiểu luồng và dễ bảo trì về sau
- **D.** Làm mất toàn bộ khả năng tạo đối tượng bằng từ khóa `new` trong C#

### Câu 48
Trong `PharmCare Pro`, khi nào nên tránh kế thừa (`is-a`) mà chọn chứa đối tượng (composition `has-a`)?
- **A.** Khi `PhieuDoiTra` đúng là một dạng cụ thể của lớp cha `ChungTuCoSo`
- **B.** Khi `HoaDon` chỉ chứa mã `KhachHang` hoặc `PhieuNhap` gắn `NhaCungCap`
- **C.** Khi `NguoiDung` chia sẻ thông tin liên hệ chung từ `DoiTuongNguoiCoSo`
- **D.** Khi muốn gom `Id` và `NgayTao` của mọi thực thể vào lớp `ThucTheCoSo`

### Câu 49
Đoạn code sau minh họa lợi ích gì của cây kế thừa `ChungTuCoSo` trong `PharmCare Pro` (như cách `BoKiemToanChungTu` dùng)?

```csharp
List<ChungTuCoSo> ds = new() { hoaDon, phieuNhap, phieuDoiTra };
foreach (var ct in ds)
    Console.WriteLine($"{ct.MaLoaiChungTu}: {ct.TinhTongTien()}");
```

- **A.** Không cần dùng vòng lặp `foreach` khi làm việc với kiểu danh sách
- **B.** Trình biên dịch tự chuyển cả `HoaDon` và `PhieuNhap` về một lớp duy nhất
- **C.** Làm cho `HoaDon` tự động sở hữu thêm `IdNhaCungCap` của `PhieuNhap`
- **D.** Gom chung nhiều loại chứng từ và gọi hàm đa hình thống nhất

### Câu 50
Nếu sau này nhà thuốc thêm loại chứng từ mới `PhieuKiemKe` (kế thừa `ChungTuCoSo`), cần làm gì?
- **A.** Kế thừa `ChungTuCoSo`, gọi `: base(...)` và `override` các hàm `abstract`
- **B.** Sửa lại toàn bộ mã nguồn của `HoaDon` và `PhieuNhap` để chúng gọi nhau
- **C.** Xóa từ khóa `abstract` khỏi `ThucTheCoSo` rồi sao chép hàm `GanId()`
- **D.** Cho `PhieuKiemKe` kế thừa cả `ChungTuCoSo` lẫn `DoiTuongNguoiCoSo`

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **A** | Kế thừa giúp `PhieuDoiTra` nhận lại thuộc tính, hàm chung của `ChungTuCoSo` mà không phải viết lại. |
| 2 | **C** | Kế thừa diễn tả quan hệ "là một" (`is-a`): một `NguoiDung` là một `DoiTuongNguoiCoSo`. |
| 3 | **B** | `HoaDon` là một loại chứng từ cụ thể nên kế thừa trực tiếp từ `ChungTuCoSo`. |
| 4 | **D** | Trong cú pháp `A : B`, `A` (`KhachHang`) là lớp con kế thừa từ `B` (`DoiTuongNguoiCoSo`). |
| 5 | **A** | Cả hai đều có `HoTen`, `SoDienThoai`, `Email`, `DiaChi`, `DangHoatDong` nên gom chung vào `DoiTuongNguoiCoSo`. |
| 6 | **B** | Đặt ở lớp gốc `ThucTheCoSo` giúp mọi thực thể con đều dùng chung mà không lặp code. |
| 7 | **C** | Hóa đơn *có* khách hàng (`has-a`), chứ hóa đơn không phải *là* một khách hàng (`is-a`). |
| 8 | **D** | `protected` ẩn với bên ngoài nhưng vẫn mở cho chính lớp đó và các lớp con kế thừa. |
| 9 | **C** | `public get; protected set;` cho phép đọc tự do bên ngoài nhưng chỉ lớp đó/lớp con mới được gán `Id`. |
| 10 | **A** | Thành viên `private` (như `MauSoDienThoai`) chỉ dùng trong `DoiTuongNguoiCoSo`, `KhachHang` không gọi thẳng được. |
| 11 | **B** | Trong C#, dấu `:` đặt giữa `PhieuXuatHuy` và `ChungTuCoSo` để khai báo kế thừa. |
| 12 | **D** | `PhieuNhap` kế thừa trực tiếp `ChungTuCoSo` và kế thừa gián tiếp `ThucTheCoSo`. |
| 13 | **A** | C# chỉ cho phép `PhieuThanhToanCongNo` kế thừa trực tiếp đúng 1 lớp cha (tránh xung đột đa kế thừa lớp). |
| 14 | **C** | C# cấm một lớp kế thừa đồng thời từ hai lớp cha (`ChungTuCoSo, DoiTuongNguoiCoSo`). |
| 15 | **D** | Cả `ChungTuCoSo` lẫn `DoiTuongNguoiCoSo` đều kế thừa từ lớp gốc `ThucTheCoSo`. |
| 16 | **B** | `HoaDon` có từ khóa `sealed` nên trình biên dịch chặn không cho lớp nào kế thừa nó. |
| 17 | **A** | `NhaCungCap` kế thừa `DoiTuongNguoiCoSo`, còn `DoiTuongNguoiCoSo` kế thừa `ThucTheCoSo`. |
| 18 | **C** | `VoHieuHoa()` được viết sẵn ở lớp cha `DoiTuongNguoiCoSo` nên `KhachHang` tự động dùng lại được. |
| 19 | **B** | `GanId()` là phương thức `public` ở `ThucTheCoSo` nên mọi lớp con đều thừa hưởng và gọi được. |
| 20 | **D** | `MaChungTu` được kế thừa từ `ChungTuCoSo` nên `HoaDon` chỉ cần tạo tên gọi thân thiện `MaHoaDon => MaChungTu`. |
| 21 | **C** | `base` dùng ở `NguoiDung` để gọi hàm tạo hoặc thành viên không `private` của `DoiTuongNguoiCoSo`. |
| 22 | **A** | `: base(id, ngayTao, ngayCapNhat)` chuyển các tham số chung lên hàm tạo của `ThucTheCoSo` xử lý. |
| 23 | **B** | Hàm tạo luôn chạy từ lớp cha gốc xuống lớp con để phần nền được khởi tạo trước. |
| 24 | **D** | `base.LayTomTatLienHe()` chạy logic định dạng sẵn ở lớp cha rồi `NhaCungCap` nối thêm MST. |
| 25 | **D** | Vì 3 lớp này là `abstract` không tạo trực tiếp, đặt hàm tạo `protected` thể hiện rõ chỉ để lớp con gọi. |
| 26 | **A** | Trong `KhachHang`, hàm tạo gọi `: base(..., email: null)` để truyền cố định `email` là `null`. |
| 27 | **D** | `ChungTuCoSo` không có hàm tạo rỗng nên `PhieuXuatHuy` bắt buộc phải gọi `: base(...)` hợp lệ. |
| 28 | **B** | `DamBaoTrangThai` là hàm `protected` ở `ChungTuCoSo` giúp mọi chứng từ con kiểm tra trạng thái chung. |
| 29 | **C** | Tính đóng gói giữ nguyên hiệu lực: thành viên `private` ở `DoiTuongNguoiCoSo` vẫn kín với `NguoiDung`. |
| 30 | **A** | `abstract class ChungTuCoSo` định nghĩa khung và hành vi chung để 5 chứng từ con cụ thể hoàn thiện. |
| 31 | **D** | Lớp có từ khóa `abstract` không thể dùng toán tử `new` để tạo thực thể trực tiếp. |
| 32 | **B** | Vì `DoiTuongNguoiCoSo` còn hàm `abstract` (`LayHoSoHienThi`) chưa có thân hàm, tạo trực tiếp sẽ thiếu cài đặt. |
| 33 | **C** | Phương thức `abstract` chỉ khai báo chữ ký hàm, không có `{ ... }` và kết thúc bằng `;`. |
| 34 | **A** | Lớp con cụ thể như `PhieuDoiTra` bắt buộc dùng `override` cài đặt đủ mọi hàm `abstract` của `ChungTuCoSo`. |
| 35 | **B** | Thuộc tính `abstract` cũng cần `override` ở lớp con để trả về giá trị cụ thể như `"HD"`. |
| 36 | **D** | Lớp trừu tượng hoàn toàn có thể kết hợp hàm trừu tượng lẫn hàm cụ thể như `CapNhatGhiChu(...)`. |
| 37 | **C** | Nếu lớp con cũng là `abstract`, nó có thể để lại các hàm chưa cài đặt cho lớp cháu phía sau. |
| 38 | **A** | `HoaDon` và `PhieuNhap` là lớp cụ thể (không `abstract`) nên khởi tạo bằng `new` bình thường. |
| 39 | **B** | `LayHoSoHienThi()` là `abstract` (bắt buộc ghi đè), còn `LayTomTatLienHe()` là `virtual` (tùy chọn). |
| 40 | **B** | Từ khóa `sealed` khóa lại không cho bất kỳ lớp nào khác kế thừa từ `PhieuThanhToanCongNo` nữa. |
| 41 | **A** | `abstract` bắt buộc phải được kế thừa để hoàn thiện; `sealed` ngược lại, chặn kế thừa thêm. |
| 42 | **C** | Vừa `abstract` (phải kế thừa) vừa `sealed` (cấm kế thừa) là mâu thuẫn nên C# báo lỗi. |
| 43 | **D** | `sealed record` vẫn tạo đối tượng bằng `new` bình thường, chỉ chặn không cho record khác kế thừa nó. |
| 44 | **B** | `LayHoSoHienThi` (`abstract`) bắt buộc `override`; `LayTomTatLienHe` (`virtual`) có sẵn thân hàm và ghi đè tùy chọn. |
| 45 | **C** | Vì `HoaDon` là `sealed`, câu C sai: trình biên dịch cấm tạo lớp `HoaDonVip : HoaDon`. |
| 46 | **A** | Kế thừa đúng cách gom logic chung vào `ChungTuCoSo` và `DoiTuongNguoiCoSo`, giảm lặp code và nhất quán. |
| 47 | **C** | Cây kế thừa quá sâu làm các lớp phụ thuộc chặt, sửa lớp cha dễ ảnh hưởng hàng loạt lớp con. |
| 48 | **B** | `HoaDon` chứa mã `KhachHang` (`has-a`) chứ không phải *là* `KhachHang`, nên dùng composition thay vì kế thừa. |
| 49 | **D** | Nhờ cùng kế thừa `ChungTuCoSo`, `BoKiemToanChungTu` duyệt cả chứng từ TV1 (`HoaDon`, `PhieuDoiTra`) lẫn TV2 (`PhieuNhap`...) với 0 cast. |
| 50 | **A** | Chỉ cần tạo lớp con mới kế thừa `ChungTuCoSo`, gọi `: base(...)` và `override` các thành viên `abstract` là xong. |

</details>
