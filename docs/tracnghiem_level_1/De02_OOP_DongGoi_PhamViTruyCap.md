# Đề 02: Tính đóng gói và phạm vi truy cập trong OOP (Nhập môn)

- **Học phần:** Lập trình hướng đối tượng (MI4090 – TS. Trần Ngọc Thăng)
- **Dự án tham chiếu:** PharmCare Pro (Nhóm 6)
- **Mức độ:** Nhập môn / Cơ bản nhất — ngắn gọn, dễ hiểu
- **Số lượng:** 50 câu (30 câu lý thuyết cơ bản, 20 câu có code C# ngắn 2–4 dòng)
- **Ánh xạ Checklist:** Tiêu chí `4.4`, `3.3`, `2.1` & Khóa 1 — Chống Anemic Model (`docs/Checklist_BTL_HTTTQL_v2026.md`)
- **Tệp nguồn tham chiếu:** `ThucTheCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `ChungTuCoSo.cs`, `Thuoc.cs`, `HoaDon.cs`, `KhachHang.cs`

---

## Phần 1: Tính đóng gói và che giấu dữ liệu — Tiêu chí `4.4` & Khóa 1 (Câu 1–9)

### Câu 1
Trong dự án `PharmCare Pro`, tính đóng gói (Encapsulation) ở các lớp như `Thuoc` và `HoaDon` được hiểu đơn giản nhất là gì?

- **A.** Cho phép mọi lớp bên ngoài đọc và ghi trực tiếp vào toàn bộ dữ liệu.
- **B.** Gom dữ liệu cùng hàm xử lý vào một lớp và hạn chế truy cập tự do.
- **C.** Tách toàn bộ dữ liệu sang tệp riêng còn các hàm thì đặt ở chương trình chính.
- **D.** Sao chép cùng một thuộc tính vào nhiều lớp khác nhau để dễ sửa đổi.

### Câu 2
Vì sao dự án `PharmCare Pro` cần che giấu dữ liệu bên trong các lớp như `Thuoc` hay `HoaDon`?

- **A.** Giúp tăng dung lượng bộ nhớ để chương trình lưu trữ được nhiều tệp.
- **B.** Giúp lập trình viên không cần đặt tên rõ ràng cho các biến trong lớp.
- **C.** Giúp mọi màn hình giao diện đều có thể xóa dữ liệu trong danh sách.
- **D.** Ngăn code bên ngoài gán sai giá trị và bảo vệ quy tắc nghiệp vụ.

### Câu 3
Trong `PharmCare Pro`, việc che giấu thông tin xử lý bên trong `KhachHang` hay `HoaDon` mang lại lợi ích trực tiếp nào khi sửa code?

- **A.** Đổi cách xử lý bên trong lớp mà ít làm ảnh hưởng nơi khác đang gọi.
- **B.** Tự động chuyển đổi chương trình từ ngôn ngữ C# sang ngôn ngữ khác.
- **C.** Cho phép bỏ qua toàn bộ bước kiểm tra lỗi khi chạy ứng dụng thực tế.
- **D.** Bắt buộc mọi hàm trong cùng một dự án phải dùng chung một tên gọi.

### Câu 4
Trong lớp `Thuoc` của `PharmCare Pro`, cách viết nào thể hiện **đúng** tinh thần đóng gói cho giá bán `GiaNiemYet`?

- **A.** Khai báo `GiaNiemYet` là `public decimal` để mọi nơi tự ý sửa giá.
- **B.** Lưu giá bán vào một biến toàn cục đặt ở ngoài mọi lớp nghiệp vụ.
- **C.** Đặt `GiaNiemYet` chỉ đọc, mọi thay đổi đi qua `DoiGiaNiemYet`.
- **D.** Lưu giá bán dưới dạng chuỗi văn bản để người dùng nhập tùy thích.

### Câu 5
Hãy xem đoạn code ngắn trong tệp `Thuoc.cs`:

```csharp
public decimal GiaNiemYet { get; private set; }
public void DoiGiaNiemYet(decimal giaMoi, DateTime? thoiDiemHienTai = null)
{
    GiaNiemYet = KiemTraGia(giaMoi);
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Lợi ích chính của cách viết trên là gì?

- **A.** Giúp bỏ qua hoàn toàn bước cập nhật ngày giờ khi đổi giá bán thuốc.
- **B.** Cho phép lớp bên ngoài gán trực tiếp `thuoc.GiaNiemYet = -5000;` dễ hơn.
- **C.** Đảm bảo mọi lần đổi giá đều được kiểm tra và cập nhật thời gian.
- **D.** Ngăn không cho bất kỳ đoạn code nào đọc được giá bán hiện tại của thuốc.

### Câu 6
Trong `HoaDon.cs`, vì sao thuộc tính `TongThanhToan` không cho bên ngoài tự gán giá trị mới?

- **A.** Vì ngôn ngữ C# cấm gán giá trị cho mọi thuộc tính có kiểu `decimal`.
- **B.** Vì tổng tiền phải luôn khớp công thức tạm tính trừ đi tiền giảm giá.
- **C.** Vì khách hàng chưa thanh toán thì chương trình chưa tạo được hóa đơn.
- **D.** Vì thuộc tính này chỉ dùng để lưu trữ ghi chú của dược sĩ bán hàng.

### Câu 7
Hãy xem đoạn code sau trong lớp `KhachHang`:

```csharp
public int DiemTichLuy { get; private set; }
public HangKhachHang HangKhachHang { get; private set; }
```

Điều gì có thể xảy ra nếu lập trình viên mở quyền `public set` cho cả hai thuộc tính trên?

- **A.** Điểm tích lũy và hạng thành viên có thể bị gán lệch nhau rất dễ dàng.
- **B.** Trình biên dịch C# sẽ báo lỗi cú pháp ngay khi tạo mới đối tượng.
- **C.** Lớp `KhachHang` sẽ không còn kế thừa được từ lớp `DoiTuongNguoiCoSo`.
- **D.** Hàm `LayHoSoHienThi` sẽ tự động bị xóa khỏi tệp mã nguồn hiện tại.

### Câu 8
Trong `KhachHang.cs`, khi gọi `khach.TichDiem(100000m)`, bên ngoài có cần biết công thức chia điểm bên trong không?

- **A.** Có, vì nơi gọi phải tự viết thêm lệnh cộng điểm vào biến riêng tư.
- **B.** Có, vì ngôn ngữ C# bắt buộc ghi lại công thức ở mọi nơi gọi hàm.
- **C.** Không, vì phương thức đã đóng gói sẵn cách tính điểm và nâng hạng.
- **D.** Có, vì nếu không biết thì ứng dụng sẽ không biên dịch thành công.

### Câu 9
Quan sát đoạn code trong `DoiTuongNguoiCoSo.cs`:

```csharp
public void VoHieuHoa(DateTime? thoiDiemHienTai = null)
{
    DangHoatDong = false;
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Tại sao nhóm dùng hàm `VoHieuHoa()` thay vì để bên ngoài tự gán `DangHoatDong = false`?

- **A.** Vì từ khóa `bool` trong C# không thể gán giá trị `false` trực tiếp.
- **B.** Vì hành động rõ nghĩa hơn và tự động cập nhật luôn dấu thời gian.
- **C.** Vì hàm này giúp xóa vĩnh viễn đối tượng khách hàng khỏi cơ sở dữ liệu.
- **D.** Vì viết bằng hàm luôn làm chương trình chạy ít bộ nhớ hơn thuộc tính.

---

## Phần 2: Phạm vi truy cập `public`, `private`, `protected`, `internal` — Tiêu chí `4.4` & `3.3` (Câu 10–19)

### Câu 10
Trong `PharmCare Pro`, từ khóa truy cập nào trên lớp `Thuoc` cho phép **mọi project** (`NhaThuoc.BanHang`, `NhaThuoc.KhoThuoc`) đều gọi được?

- **A.** `public` — công khai cho tất cả các lớp trong và ngoài project.
- **B.** `private` — riêng tư tuyệt đối ở bên trong duy nhất lớp khai báo.
- **C.** `protected` — chỉ mở cho chính lớp đó cùng các lớp con kế thừa.
- **D.** `internal` — chỉ mở trong phạm vi cùng một project hoặc assembly.

### Câu 11
Khi lớp `HoaDon` trong `HoaDon.cs` khai báo một thành phần với từ khóa `private`, phạm vi được phép truy cập đến đó là gì?

- **A.** Toàn bộ các lớp nằm chung trong cùng một thư mục mã nguồn dự án.
- **B.** Chính lớp đó cùng toàn bộ các lớp con kế thừa trực tiếp từ nó.
- **C.** Tất cả các lớp thuộc cùng một project như `NhaThuoc.BanHang`.
- **D.** Chỉ ở bên trong chính lớp đã khai báo ra thành phần đó mà thôi.

### Câu 12
Trong các lớp cha `ThucTheCoSo` và `DoiTuongNguoiCoSo`, thành phần khai báo là `protected` có thể được truy cập ở đâu?

- **A.** Từ mọi lớp bất kỳ miễn là có thêm dòng lệnh `using` ở đầu tệp.
- **B.** Từ mọi lớp nằm ở trong cùng một project dù không có quan hệ kế thừa.
- **C.** Từ chính lớp khai báo và các lớp con kế thừa từ lớp khai báo đó.
- **D.** Chỉ từ hàm `Main` khi chương trình bắt đầu khởi chạy lần đầu tiên.

### Câu 13
Từ khóa `internal` trong giải pháp nhiều project như `PharmCare Pro` có ý nghĩa gì?

- **A.** Mọi lớp ở project khác như `NhaThuoc.KhoThuoc` đều truy cập tự do.
- **B.** Chỉ các lớp nằm chung một project hoặc assembly mới truy cập được.
- **C.** Thành phần chỉ được sử dụng duy nhất trong thân hàm khởi tạo của lớp.
- **D.** Không một đoạn code nào trong toàn bộ dự án có thể gọi đến nó được.

### Câu 14
Nếu bạn khai báo một trường (field) hoặc phương thức bên trong lớp `HoaDon` của `PharmCare Pro` mà **không ghi** từ khóa truy cập, mặc định nó là gì?

- **A.** `private` — chỉ truy cập được bên trong chính lớp khai báo đó.
- **B.** `public` — mọi lớp trong chương trình đều truy cập được ngay.
- **C.** `protected` — các lớp con kế thừa đều sử dụng được bình thường.
- **D.** `internal` — mọi tệp trong cùng project đều gọi tới trực tiếp.

### Câu 15
Hãy xem đoạn code trong tệp `DoiTuongNguoiCoSo.cs`:

```csharp
private static string KiemTraHoTen(string hoTen)
{
    if (string.IsNullOrWhiteSpace(hoTen)) throw new NgoaiLeDuLieuKhongHopLe("...");
    return hoTen.Trim();
}
```

Lớp con `KhachHang` có gọi trực tiếp được hàm `KiemTraHoTen` này không?

- **A.** Có, vì `KhachHang` là lớp con kế thừa từ lớp `DoiTuongNguoiCoSo`.
- **B.** Có, vì mọi hàm có từ khóa `static` đều tự động trở thành `public`.
- **C.** Có, miễn là cả hai tệp đều cùng nằm chung trong một thư mục con.
- **D.** Không, vì `KiemTraHoTen` là `private` nên chỉ dùng trong lớp cha.

### Câu 16
Hãy xem đoạn code trong tệp `ThucTheCoSo.cs`:

```csharp
public abstract class ThucTheCoSo
{
    protected ThucTheCoSo(int id = 0, DateTime? ngayTao = null, DateTime? ngayCapNhat = null)
```

Tại sao hàm khởi tạo của `ThucTheCoSo` lại được đánh dấu là `protected`?

- **A.** Để bất kỳ lớp nào bên ngoài cũng tạo trực tiếp được `ThucTheCoSo`.
- **B.** Để cấm các lớp con như `Thuoc` và `KhachHang` gọi hàm `base(...)`.
- **C.** Để đảm bảo lớp này không thể có thuộc tính nào mang tên là `Id`.
- **D.** Để chỉ các lớp con mới gọi được khi khởi tạo đối tượng thực thể.

### Câu 17
Trong `HoaDon.cs`, ta thấy phương thức phụ sau:

```csharp
private void TinhLaiTaiChinh()
{
    decimal tamTinh = 0m;
    foreach (ChiTietHoaDon dong in _danhSachChiTiet) tamTinh += dong.ThanhTien;
}
```

Vì sao `TinhLaiTaiChinh()` nên để ở mức `private`?

- **A.** Vì C# cấm dùng vòng lặp `foreach` bên trong phương thức `public`.
- **B.** Vì từ khóa `private` giúp phép cộng số thực chạy nhanh gấp nhiều lần.
- **C.** Vì đây là việc tính toán nội bộ của `HoaDon`, không cần phơi ra ngoài.
- **D.** Vì các lớp con kế thừa từ `HoaDon` sẽ không thể tự tính tiền được.

### Câu 18
Xem đoạn code trong `KhachHang.cs`:

```csharp
private static byte? KiemTraGioiTinh(byte? gioiTinh)
{
    if (gioiTinh.HasValue && gioiTinh.Value is not (1 or 2 or 3))
        throw new NgoaiLeDuLieuKhongHopLe("Giới tính không hợp lệ ...");
```

Phạm vi nào được phép gọi hàm `KiemTraGioiTinh` trên?

- **A.** Chỉ các phương thức nằm ở bên trong chính lớp `KhachHang`.
- **B.** Mọi lớp nằm trong cùng project nghiệp vụ `NhaThuoc.BanHang`.
- **C.** Tất cả các lớp nằm trong cả hai project `BanHang` và `DungChung`.
- **D.** Chỉ các lớp kế thừa trực tiếp từ lớp trừu tượng `DoiTuongNguoiCoSo`.

### Câu 19
Khi thiết kế lớp mới trong `PharmCare Pro` (như `Thuoc` hay `KhachHang`), nguyên tắc "quyền truy cập tối thiểu" khuyên bạn làm gì?

- **A.** Đặt mọi thứ là `public` ngay từ đầu để sau này đỡ phải sửa lỗi.
- **B.** Chỉ mở `public` phần thực sự cần thiết, phần nội bộ giữ `private`.
- **C.** Không bao giờ viết từ khóa truy cập để mặc định C# tự chọn giúp.
- **D.** Luôn đổi toàn bộ hàm `private` thành `protected` dù không kế thừa.

---

## Phần 3: Từ khóa `readonly`, `private set`, `protected set` — Tiêu chí `4.4` (Câu 20–28)

### Câu 20
Trong `HoaDon.cs` hoặc `DoiTuongNguoiCoSo.cs`, một trường (field) khai báo với từ khóa `readonly` chỉ được gán giá trị ở đâu?

- **A.** Ở bất kỳ phương thức `public` nào sau khi đối tượng đã khởi tạo xong.
- **B.** Ở các lớp con kế thừa mỗi khi cần thay đổi dữ liệu trong bộ nhớ.
- **C.** Chỉ ngay lúc khai báo hoặc ở bên trong constructor của chính lớp đó.
- **D.** Chỉ duy nhất ở bên trong hàm `Main` trước khi tạo đối tượng mới.

### Câu 21
Trong `PharmCare Pro`, lớp `Thuoc` dùng `private set` còn `ThucTheCoSo` dùng `protected set`; sự khác nhau cơ bản là gì?

- **A.** `private set` chỉ lớp đó gán được; `protected set` thêm lớp con.
- **B.** `private set` cho phép mọi nơi gán; `protected set` cấm cả lớp con.
- **C.** `private set` dùng cho số nguyên; `protected set` chỉ dùng cho chuỗi.
- **D.** `private set` phải đi với `static`; `protected set` chỉ dùng cho `const`.

### Câu 22
Hãy xem đoạn code trong `DoiTuongNguoiCoSo.cs`:

```csharp
private static readonly Regex MauSoDienThoai =
    new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);
```

Từ khóa `readonly` ở đây giúp đảm bảo điều gì?

- **A.** Biểu thức kiểm tra số điện thoại có thể đổi mới sau mỗi lần gọi hàm.
- **B.** Biến `MauSoDienThoai` không bị gán sang đối tượng `Regex` khác nữa.
- **C.** Số điện thoại của mọi khách hàng trong hệ thống phải giống hệt nhau.
- **D.** Hàm kiểm tra số điện thoại sẽ tự động bỏ qua các chuỗi bị rỗng.

### Câu 23
Hãy xem đoạn code trong `ThucTheCoSo.cs`:

```csharp
public int Id { get; protected set; }
public DateTime NgayTao { get; protected set; }
public DateTime? NgayCapNhat { get; protected set; }
```

Câu nào mô tả **đúng** quyền thao tác của màn hình giao diện đối với `thuoc.Id`?

- **A.** Màn hình giao diện vừa đọc được `thuoc.Id` vừa gán mới trực tiếp.
- **B.** Màn hình giao diện không đọc được và cũng không gán được `thuoc.Id`.
- **C.** Màn hình giao diện chỉ gán được `thuoc.Id` mà không thể đọc giá trị.
- **D.** Màn hình giao diện đọc được `thuoc.Id` nhưng không thể tự ý gán mới.

### Câu 24
Tiếp tục với `ThucTheCoSo`, vì sao `NgayCapNhat` dùng `protected set` thay vì `private set`?

- **A.** Vì thuộc tính kiểu `DateTime?` không được phép đi kèm `private set`.
- **B.** Vì bên ngoài cần tự sửa ngày cập nhật mà không gọi hàm nghiệp vụ.
- **C.** Để các lớp con kế thừa có thể cập nhật giá trị này khi cần thiết.
- **D.** Để biến `NgayCapNhat` luôn giữ nguyên giá trị `null` suốt vòng đời.

### Câu 25
Trong `HoaDon.cs`, bạn thấy dòng khai báo hằng số sau:

```csharp
public const int SoGioHuyToiDa = 24;
```

So với `readonly`, điểm khác biệt cơ bản của `const` trong C# là gì?

- **A.** `const` phải biết giá trị ngay khi biên dịch và không đổi được nữa.
- **B.** `const` cho phép gán lại giá trị khác ở trong constructor của lớp.
- **C.** `const` chỉ dùng được cho kiểu `List<T>` và các đối tượng phức tạp.
- **D.** `const` luôn luôn bị ẩn thành `private` dù có ghi từ khóa `public`.

### Câu 26
Xem đoạn code trong `Thuoc.cs`:

```csharp
public string MaThuoc { get; private set; }
public bool DuocPhepDoiTra { get; private set; }
```

Đoạn lệnh nào viết ở **bên ngoài** lớp `Thuoc` sẽ gây ra lỗi biên dịch C#?

- **A.** `string ma = thuoc.MaThuoc;`
- **B.** `thuoc.DuocPhepDoiTra = false;`
- **C.** `bool coDoi = thuoc.DuocPhepDoiTra;`
- **D.** `Console.WriteLine(thuoc.MaThuoc);`

### Câu 27
Trong `HoaDon.cs`, thuộc tính `private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();` có `readonly`. Vậy câu lệnh nào vẫn hợp lệ ở **trong** lớp `HoaDon`?

- **A.** `_danhSachChiTiet = new List<ChiTietHoaDon>();` ở hàm thêm dòng.
- **B.** `_danhSachChiTiet = null;` ở bên trong phương thức xóa dòng thuốc.
- **C.** `_danhSachChiTiet = danhSachKhac;` ở trong hàm hủy hóa đơn bán.
- **D.** `_danhSachChiTiet.Add(dong);` để thêm một dòng thuốc vào danh sách.

### Câu 28
Từ ví dụ `_danhSachChiTiet` trong `HoaDon.cs`, ta rút ra lưu ý nhập môn nào về từ khóa `readonly` khi dùng với `List<T>`?

- **A.** `readonly` tự động biến mọi phần tử bên trong danh sách thành hằng số.
- **B.** `readonly` sẽ ném lỗi ngay nếu bạn gọi hàm `Add` hay `Remove` lên list.
- **C.** `readonly` chỉ bắt buộc trong các lớp `abstract` có kế thừa đa cấp.
- **D.** `readonly` khóa việc đổi tham chiếu list mới, chưa khóa phần tử bên trong.

---

## Phần 4: Kiểm tra dữ liệu đầu vào trong constructor và hàm — Tiêu chí `2.1`, `3.3` & `4.4` (Câu 29–37)

### Câu 29
Trong `PharmCare Pro`, mục đích chính của việc kiểm tra dữ liệu đầu vào ngay trong constructor của `Thuoc` hay `HoaDon` là gì?

- **A.** Giúp tăng tốc độ đọc và ghi dữ liệu trực tiếp xuống ổ đĩa cứng.
- **B.** Giúp lập trình viên không cần tạo thuộc tính cho đối tượng nữa.
- **C.** Ngăn chặn việc tạo ra đối tượng ở trạng thái sai ngay từ đầu.
- **D.** Giúp tự động sửa mọi số âm thành số 0 mà không báo lỗi gì cả.

### Câu 30
Hãy xem đoạn code kiểm tra trong constructor của `ThucTheCoSo`:

```csharp
if (id < 0)
{
    throw new NgoaiLeDuLieuKhongHopLe("Mã định danh thực thể không được âm.");
}
```

Khi ai đó truyền `id = -5` vào, điều gì sẽ xảy ra?

- **A.** Đối tượng vẫn được tạo ra bình thường với giá trị `Id` bằng `-5`.
- **B.** Chương trình ném ngoại lệ `NgoaiLeDuLieuKhongHopLe` và dừng khởi tạo.
- **C.** Chương trình tự động đổi `-5` thành `5` rồi lưu vào thuộc tính `Id`.
- **D.** Chương trình bỏ qua dòng lệnh đó và gán `Id` mặc định bằng `1`.

### Câu 31
Xem đoạn code trong hàm `GanId` của `ThucTheCoSo.cs`:

```csharp
public void GanId(int id)
{
    if (id <= 0)
        throw new NgoaiLeDuLieuKhongHopLe("Id gán cho thực thể phải lớn hơn 0.");
```

Vì sao `GanId(0)` bị báo lỗi trong khi constructor vẫn cho phép `id = 0`?

- **A.** Vì đối tượng mới chưa lưu có thể là 0, còn Id gán sau lưu phải > 0.
- **B.** Vì trình biên dịch C# cấm truyền số 0 vào bất kỳ hàm `public` nào.
- **C.** Vì `GanId` chỉ nhận số âm để phân biệt với constructor của lớp cha.
- **D.** Vì tác giả viết nhầm dấu `<=` thành dấu `<` trong đoạn code trên.

### Câu 32
Trong `Thuoc.cs`, vì sao hàm `YeuCauChuoi` gọi thêm `giaTri.Trim()` trước khi trả về?

- **A.** Để biến toàn bộ tên thuốc thành chữ in hoa trước khi lưu vào lớp.
- **B.** Để thay thế chuỗi rỗng bằng chữ `"Chưa rõ"` tránh bị lỗi chương trình.
- **C.** Để cắt bỏ khoảng trắng thừa ở hai đầu chuỗi cho dữ liệu gọn sạch.
- **D.** Để xóa bỏ hoàn toàn mọi dấu tiếng Việt có trong tên của loại thuốc.

### Câu 33
Trong `Thuoc.cs`, phương thức `KiemTraGia(decimal gia)` chặn điều kiện `gia <= 0`. Giá trị nào sau đây được chấp nhận?

- **A.** `0m` — vì không phải số âm nên hệ thống cho phép bán miễn phí.
- **B.** `15000m` — vì là số dương lớn hơn 0 theo đúng quy định giá bán.
- **C.** `-1000m` — vì đây là mức giá giảm trừ trực tiếp cho khách hàng.
- **D.** `-0.5m` — vì số thập phân nhỏ hơn 1 luôn vượt qua điều kiện này.

### Câu 34
Trong `KhachHang.cs`, đoạn code này kiểm tra quy tắc nào?

```csharp
if (diemTichLuy < 0)
{
    throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy của khách hàng không được âm.");
}
```

Đoạn kiểm tra trên đang bảo vệ quy tắc cơ bản nào của khách hàng?

- **A.** Mọi khách hàng mới đăng ký đều phải có ít nhất 100 điểm tích lũy.
- **B.** Điểm tích lũy chỉ được phép là số chẵn để dễ chia cho mức tiền.
- **C.** Hạng thành viên không được vượt quá hạng `VIP` khi lưu vào hệ thống.
- **D.** Điểm tích lũy của khách hàng không bao giờ được nhận giá trị âm.

### Câu 35
Xem đoạn code trong hàm `ApDungSoTienGiam` của `HoaDon.cs`:

```csharp
if (soTienGiam < 0m)
    throw new NgoaiLeDuLieuKhongHopLe("Tiền giảm giá không được âm (BR08).");
if (soTienGiam > TamTinh)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Nếu hóa đơn có `TamTinh = 50000m`, mức `soTienGiam` nào sau đây là hợp lệ?

- **A.** `10000m` — vì nằm trong đoạn từ 0 đến 50.000 đúng như điều kiện.
- **B.** `60000m` — vì tiền giảm càng nhiều thì càng có lợi cho người mua.
- **C.** `-5000m` — vì hệ thống sẽ tự chuyển thành cộng thêm vào tạm tính.
- **D.** `50001m` — vì chỉ lệch tạm tính đúng 1 đồng nên vẫn được chấp nhận.

### Câu 36
Trong `PharmCare Pro`, vì sao `Thuoc` và `KhachHang` ném ngoại lệ (`throw new NgoaiLeDuLieuKhongHopLe`) khi dữ liệu sai thay vì im lặng bỏ qua?

- **A.** Để báo lỗi rõ ràng ngay nơi sai, tránh làm dữ liệu hỏng lan rộng.
- **B.** Để chương trình chạy tiếp nhanh hơn dù giá trị tiền bị âm hay sai.
- **C.** Để giấu thông báo lỗi đi không cho lập trình viên nhìn thấy được.
- **D.** Để biến mọi kiểu dữ liệu đầu vào thành kiểu chuỗi cho dễ lưu trữ.

### Câu 37
Khi gọi `string.IsNullOrWhiteSpace(maDoiTuong)` trong `DoiTuongNguoiCoSo`, trường hợp nào trả về `true`?

- **A.** Chuỗi `"KH001"` vì có chứa cả chữ cái lẫn chữ số hợp lệ.
- **B.** Chuỗi `"  A  "` vì có chứa khoảng trắng thừa ở hai đầu chuỗi.
- **C.** Chuỗi `"   "` vì chỉ toàn khoảng trắng, không có ký tự nào khác.
- **D.** Chuỗi `"0"` vì chữ số không được xem giống như là chuỗi rỗng.

---

## Phần 5: Bảo vệ danh sách bằng `IReadOnlyList` và `AsReadOnly()` — Tiêu chí `4.4` (Câu 38–44)

### Câu 38
Nếu lớp `HoaDon` trong `PharmCare Pro` viết sai cách đóng gói như đoạn code dưới đây, rủi ro lớn nhất là gì?

```csharp
public List<ChiTietHoaDon> ChiTiet { get; set; } = new();
```

- **A.** Lớp bên ngoài không thể dùng vòng lặp `foreach` để duyệt danh sách.
- **B.** Lớp bên ngoài có thể gọi `hoaDon.ChiTiet.Clear()` làm mất dữ liệu.
- **C.** Trình biên dịch C# không hỗ trợ thuộc tính có kiểu `List<T>` công khai.
- **D.** Danh sách sẽ tự động bị xóa sạch mỗi khi hàm khởi tạo chạy xong.

### Câu 39
Trong `HoaDon.cs`, nhóm khai báo danh sách chi tiết như sau:

```csharp
private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();
public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();
```

Người gọi từ **bên ngoài** lớp `HoaDon` có thể làm gì với `hoaDon.ChiTiet`?

- **A.** Gọi `hoaDon.ChiTiet.Add(...)` để tự chèn dòng thuốc mới vào hóa đơn.
- **B.** Gọi `hoaDon.ChiTiet.RemoveAt(0)` để xóa dòng thuốc đầu tiên đi.
- **C.** Gán `hoaDon.ChiTiet = new List<ChiTietHoaDon>()` để thay danh sách.
- **D.** Đọc số lượng dòng `Count`, xem phần tử và duyệt bằng `foreach`.

### Câu 40
Trong `HoaDon.cs`, hiểu một cách đơn giản nhất thì kiểu trả về `IReadOnlyList<ChiTietHoaDon>` có tác dụng gì?

- **A.** Tự động mã hóa toàn bộ phần tử bên trong danh sách cho an toàn.
- **B.** Chỉ cung cấp góc nhìn đọc danh sách, không có hàm `Add` hay `Remove`.
- **C.** Tạo ra một bản sao mới của cả cơ sở dữ liệu mỗi lần đọc thuộc tính.
- **D.** Chỉ cho phép lưu trữ tối đa đúng một phần tử duy nhất trong mảng.

### Câu 41
Trong `HoaDon.cs`, hàm `AsReadOnly()` giúp ích thêm điều gì so với chỉ trả thẳng biến `_danhSachChiTiet` dưới kiểu `IReadOnlyList`?

- **A.** Tăng gấp đôi số lượng phần tử mà danh sách có thể chứa trong RAM.
- **B.** Cho phép lớp bên ngoài ép kiểu ngược về `List` rồi tự do sửa đổi.
- **C.** Chuyển danh sách thành chuỗi văn bản JSON để gửi thẳng lên màn hình.
- **D.** Bọc danh sách lại nên bên ngoài ép kiểu ngược về `List` cũng không được.

### Câu 42
Khi bên ngoài muốn thêm một dòng thuốc mới vào `HoaDon`, họ phải đi qua cách nào?

- **A.** Gọi thẳng `hoaDon.ChiTiet.Add(dong)` để bỏ qua bước kiểm tra.
- **B.** Gọi phương thức `hoaDon.ThemDongChiTiet(...)` do `HoaDon` cung cấp.
- **C.** Tự truy cập trực tiếp vào trường `_danhSachChiTiet` từ giao diện.
- **D.** Tạo một biến `List` rời bên ngoài rồi tự gán đè vào `hoaDon.ChiTiet`.

### Câu 43
Đoạn code ngắn dưới đây cố tình thêm dòng thuốc qua `hoaDon.ChiTiet`:

```csharp
var hoaDon = new HoaDon("HD01", DateTime.Now, 1);
hoaDon.ChiTiet.Add(dongThuoc);
```

Kết quả khi biên dịch đoạn code trên là gì?

- **A.** Biên dịch lỗi vì `IReadOnlyList<ChiTietHoaDon>` không có hàm `Add`.
- **B.** Biên dịch thành công và dòng thuốc được thêm vào cuối danh sách.
- **C.** Biên dịch thành công nhưng dòng thuốc mới tự động bị bỏ qua ngay.
- **D.** Chỉ lỗi khi chạy trên máy khác chứ máy lập trình vẫn chạy tốt.

### Câu 44
Tại sao `HoaDon` cần bảo vệ `_danhSachChiTiet` thay vì để nơi khác tự thêm/xóa dòng thuốc?

- **A.** Vì kiểu `ChiTietHoaDon` không hỗ trợ lưu trữ trong danh sách động.
- **B.** Vì nếu để nơi khác tự thêm, biến `TamTinh` sẽ không được tính lại.
- **C.** Vì `AsReadOnly()` giúp tự động đổi toàn bộ tên thuốc sang chữ hoa.
- **D.** Vì thêm dòng trực tiếp sẽ khiến chương trình không đọc được file cấu hình.

---

## Phần 6: Lớp có hành vi (Rich Domain) vs Lớp rỗng `get/set` (Anemic Model) — Khóa 1, Tiêu chí `3.3` & `4.4` (Câu 45–50)

### Câu 45
Theo Khóa 1 chống **Anemic Model** trong `PharmCare Pro`, một lớp rỗng (Anemic Model) là kiểu lớp như thế nào?

- **A.** Lớp chứa đầy đủ thuộc tính bảo vệ và phương thức xử lý nghiệp vụ.
- **B.** Lớp chỉ có `private` field và không có bất kỳ thuộc tính công khai nào.
- **C.** Lớp trừu tượng dùng để định nghĩa hành vi chung cho nhiều lớp con.
- **D.** Lớp gần như chỉ toàn `public { get; set; }` và thiếu hàm nghiệp vụ.

### Câu 46
Trong `PharmCare Pro`, **Rich Domain Model** như `HoaDon` hay `KhachHang` khác với Anemic Model ở điểm chính nào?

- **A.** Bỏ hết mọi thuộc tính và chỉ giữ lại các phương thức in văn bản.
- **B.** Tự giữ dữ liệu an toàn và gom luôn quy tắc, hành vi xử lý vào lớp.
- **C.** Luôn để tất cả trường ở mức `public` để các dịch vụ khác tính hộ.
- **D.** Không bao giờ kiểm tra dữ liệu đầu vào trong hàm khởi tạo của lớp.

### Câu 47
Hãy nhìn hai cách viết lớp `KhachHang` dưới đây:

```csharp
// Cách 1: public int DiemTichLuy { get; set; }
// Cách 2: public int DiemTichLuy { get; private set; } + hàm TichDiem(...)
```

Lớp `KhachHang` thật trong `PharmCare Pro` thuộc kiểu nào?

- **A.** Cách 2 — Rich Domain Model vì gói cả dữ liệu lẫn hành vi tích điểm.
- **B.** Cách 1 — Anemic Model vì toàn bộ dữ liệu đều mở quyền `public set`.
- **C.** Không thuộc cách nào vì lớp này không lưu trữ thuộc tính `DiemTichLuy`.
- **D.** Cách 1 — vì điểm tích lũy nên để màn hình tự cộng trừ bên ngoài lớp.

### Câu 48
Vì sao Checklist `PharmCare Pro` (Khóa 1) yêu cầu **0** lớp rỗng `public { get; set; }` (Anemic Model) trong tầng miền nghiệp vụ?

- **A.** Trình biên dịch C# sẽ không cho phép tạo quá 5 lớp loại này cùng lúc.
- **B.** Không thể lưu dữ liệu của lớp rỗng vào cơ sở dữ liệu quan hệ SQL.
- **C.** Quy tắc kiểm tra bị rải rác khắp nơi, rất dễ gán sai hoặc bỏ sót.
- **D.** Tên thuộc tính bắt buộc phải đặt bằng tiếng Anh mới biên dịch được.

### Câu 49
Trong `PharmCare Pro`, đoạn code gọi nào thể hiện đúng phong cách Rich Domain của `Thuoc`?

```csharp
var thuoc = new Thuoc("T01", "Paracetamol", "Acetaminophen", "Viên", 2000m, 10);
thuoc.DoiGiaNiemYet(2500m);
```

Vì sao cách viết trên dễ bảo trì hơn `thuoc.GiaNiemYet = 2500m;`?

- **A.** Vì nó ngắn ký tự hơn hẳn khi gõ trực tiếp trên bàn phím máy tính.
- **B.** Vì nó tránh được hoàn toàn việc phải khai báo kiểu dữ liệu `decimal`.
- **C.** Vì nó buộc đi qua kiểm tra giá dương và tự cập nhật ngày sửa đổi.
- **D.** Vì nó cho phép bỏ qua luôn bước truyền giá bán khi tạo mới thuốc.

### Câu 50
Với người mới học OOP, khi viết một lớp nghiệp vụ như `HoaDon` hay `KhachHang`, thói quen nào tốt nhất?

- **A.** Đóng gói dữ liệu với `private set` và viết hàm rõ nghĩa để thay đổi.
- **B.** Tạo thật nhiều `public { get; set; }` rồi viết toàn bộ logic ở giao diện.
- **C.** Sao chép mọi hàm kiểm tra dữ liệu vào từng màn hình để dễ đọc riêng lẻ.
- **D.** Để toàn bộ danh sách con là `public List<T>` cho tiện gọi `Add` mọi nơi.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Tính đóng gói là gom dữ liệu và hàm liên quan vào cùng một lớp, đồng thời hạn chế bên ngoài sửa trực tiếp dữ liệu. |
| 2 | **D** | Che giấu dữ liệu giúp ngăn gán sai (như giá âm, điểm âm) và bảo vệ các quy tắc nghiệp vụ của nhà thuốc. |
| 3 | **A** | Khi chi tiết được giấu bên trong, ta có thể sửa cách cài đặt nội bộ mà ít làm hỏng code bên ngoài đang gọi. |
| 4 | **C** | Để `GiaNiemYet` chỉ đọc từ ngoài và đổi qua `DoiGiaNiemYet` giúp mọi lần sửa giá đều được kiểm soát. |
| 5 | **C** | Hàm `DoiGiaNiemYet` luôn chạy `KiemTraGia(giaMoi)` và gọi `DanhDauCapNhat`, không bao giờ bỏ sót quy tắc. |
| 6 | **B** | `TongThanhToan` phải luôn bằng `TamTinh - SoTienGiam`; nếu mở ghi tự do thì con số tài chính dễ bị sai lệch. |
| 7 | **A** | Điểm và hạng thành viên luôn đi cặp với nhau; mở `public set` sẽ cho phép gán 10 điểm nhưng lại hạng VIP. |
| 8 | **C** | Nơi gọi chỉ cần dùng hàm `TichDiem`, không cần quan tâm công thức quy đổi điểm nằm bên trong `KhachHang`. |
| 9 | **B** | Tên hàm `VoHieuHoa()` nói rõ ý định nghiệp vụ và đảm bảo `NgayCapNhat` luôn được cập nhật kèm theo. |
| 10 | **A** | `public` là mức truy cập rộng nhất, cho phép mọi lớp trong và ngoài project đều sử dụng được. |
| 11 | **D** | `private` là mức chặt nhất, chỉ các đoạn code nằm bên trong chính lớp khai báo mới truy cập được. |
| 12 | **C** | `protected` cho phép chính lớp khai báo và các lớp con kế thừa từ nó sử dụng thành phần đó. |
| 13 | **B** | `internal` chỉ mở quyền truy cập cho các lớp nằm chung một project/assembly, các project khác không thấy. |
| 14 | **A** | Trong C#, thành viên khai báo trực tiếp trong `class` nếu không ghi từ khóa truy cập sẽ mặc định là `private`. |
| 15 | **D** | Vì `KiemTraHoTen` có từ khóa `private`, kể cả lớp con `KhachHang` cũng không gọi trực tiếp được. |
| 16 | **D** | `ThucTheCoSo` là lớp trừu tượng nên hàm khởi tạo `protected` chỉ cho phép lớp con gọi qua `base(...)`. |
| 17 | **C** | `TinhLaiTaiChinh()` là bước hỗ trợ nội bộ của `HoaDon`, giấu bằng `private` giúp giao diện lớp gọn và an toàn. |
| 18 | **A** | Vì có từ khóa `private`, hàm `KiemTraGioiTinh` chỉ được gọi bên trong chính lớp `KhachHang`. |
| 19 | **B** | Nguyên tắc quyền truy cập tối thiểu khuyên chỉ mở `public` cái thật sự cần, còn lại giữ kín trong lớp. |
| 20 | **C** | Trường `readonly` chỉ được gán một lần lúc khai báo hoặc bên trong constructor của chính lớp đó. |
| 21 | **A** | `private set` chỉ cho chính lớp đó gán; `protected set` cho phép cả lớp đó và các lớp con kế thừa gán. |
| 22 | **B** | Từ khóa `readonly` khóa không cho gán `MauSoDienThoai` sang một đối tượng `Regex` khác sau khi khởi tạo. |
| 23 | **D** | Thuộc tính `public ... { get; protected set; }` cho phép bên ngoài đọc nhưng không thể tự ý gán mới. |
| 24 | **C** | `protected set` để các lớp con kế thừa từ `ThucTheCoSo` có thể cập nhật `NgayCapNhat` khi có thay đổi. |
| 25 | **A** | `const` là hằng biên dịch (phải biết giá trị ngay khi viết code), còn `readonly` có thể gán lúc chạy trong constructor. |
| 26 | **B** | `DuocPhepDoiTra` có `private set` nên bên ngoài lớp `Thuoc` chỉ đọc được, không gán trực tiếp được. |
| 27 | **D** | `readonly` không khóa nội dung bên trong `List`, nên trong `HoaDon` vẫn gọi `.Add(dong)` bình thường. |
| 28 | **D** | `readonly` chỉ ngăn gán `_danhSachChiTiet` sang danh sách khác, không ngăn thêm hoặc xóa phần tử bên trong. |
| 29 | **C** | Kiểm tra ngay trong constructor đảm bảo đối tượng sinh ra luôn hợp lệ, không rơi vào trạng thái rác. |
| 30 | **B** | Khi `id < 0`, lệnh `throw` lập tức ném `NgoaiLeDuLieuKhongHopLe` và ngăn không cho tạo thực thể sai. |
| 31 | **A** | Đối tượng chưa lưu CSDL có thể giữ tạm `Id = 0`, còn khi gọi `GanId` sau lúc lưu thì `Id` phải lớn hơn 0. |
| 32 | **C** | Phương thức `.Trim()` loại bỏ khoảng trắng thừa ở đầu và cuối chuỗi để dữ liệu lưu vào được chuẩn hóa. |
| 33 | **B** | Vì điều kiện chặn là `gia <= 0`, chỉ các mức giá dương như `15000m` mới được chấp nhận. |
| 34 | **D** | Đoạn kiểm tra chặn mọi số âm để bảo đảm `DiemTichLuy` luôn lớn hơn hoặc bằng 0. |
| 35 | **A** | Tiền giảm phải thỏa `0 <= soTienGiam <= TamTinh`; với tạm tính 50.000 thì `10000m` là hợp lệ. |
| 36 | **A** | Ném ngoại lệ giúp phát hiện lỗi sớm ngay đúng nơi dữ liệu sai thay vì âm thầm tạo dữ liệu hỏng. |
| 37 | **C** | `string.IsNullOrWhiteSpace` trả về `true` khi chuỗi là `null`, rỗng `""` hoặc chỉ toàn khoảng trắng `"   "`. |
| 38 | **B** | Nếu để `public List<T>`, bất kỳ nơi nào cũng gọi được `Add`, `Remove`, `Clear` mà `HoaDon` không hay biết. |
| 39 | **D** | Kiểu `IReadOnlyList<ChiTietHoaDon>` cho phép bên ngoài đọc `Count`, xem phần tử và duyệt `foreach`. |
| 40 | **B** | `IReadOnlyList<T>` chỉ cung cấp các thao tác đọc, không có `Add`, `Remove` hay `Clear` để sửa trực tiếp. |
| 41 | **D** | `AsReadOnly()` tạo lớp bọc chỉ đọc, ngăn cả việc bên ngoài cố tình ép kiểu ngược về `List<ChiTietHoaDon>`. |
| 42 | **B** | Mọi thay đổi chi tiết phải đi qua hàm `ThemDongChiTiet(...)` để `HoaDon` kiểm tra trùng lô và tính lại tiền. |
| 43 | **A** | `ChiTiet` có kiểu `IReadOnlyList<ChiTietHoaDon>` không định nghĩa hàm `Add`, nên báo lỗi ngay khi biên dịch. |
| 44 | **B** | Khi thêm hoặc xóa dòng qua hàm của `HoaDon`, hóa đơn mới tự động gọi `TinhLaiTaiChinh()` để khớp `TamTinh`. |
| 45 | **D** | Anemic Model là lớp gần như chỉ chứa các thuộc tính `public { get; set; }`, thiếu hành vi và kiểm tra nghiệp vụ. |
| 46 | **B** | Rich Domain Model đặt cả dữ liệu được bảo vệ lẫn các phương thức xử lý quy tắc nghiệp vụ ngay trong lớp. |
| 47 | **A** | `KhachHang` khóa `DiemTichLuy` bằng `private set` và chỉ đổi điểm qua `TichDiem`, `TruDiem`, `HoanDiem`. |
| 48 | **C** | Lớp rỗng `get/set` khiến logic kiểm tra bị chép rải rác ở nhiều nơi, nên Khóa 1 của Checklist `PharmCare Pro` cấm để tránh gán sai hoặc bỏ sót. |
| 49 | **C** | Gọi `DoiGiaNiemYet(2500m)` đảm bảo giá mới được kiểm tra `> 0` và `NgayCapNhat` luôn được cập nhật kèm theo. |
| 50 | **A** | Giữ dữ liệu bằng `private set` và cung cấp phương thức rõ nghĩa là nền tảng quan trọng nhất của đóng gói OOP. |

</details>
