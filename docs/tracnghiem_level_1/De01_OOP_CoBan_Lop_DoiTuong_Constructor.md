# Đề 01 — OOP Nhập môn: Lớp, Đối tượng, Thuộc tính, Phương thức, Constructor & Namespace

- **Học phần:** Lập trình hướng đối tượng (MI4090 – TS. Trần Ngọc Thăng)
- **Dự án minh họa:** PharmCare Pro (Nhóm 6)
- **Ánh xạ Checklist:** `Tiêu chí 3.2, 4.1, 4.4 & Khóa 1` — Chống Class Bloat/Anemic Model (`19` lớp Rich Domain, `0` Anemic, đồng bộ UML–Code, đóng gói bất biến) — [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md)
- **Mức độ:** Nhập môn / Cơ bản nhất (dành cho người mới bắt đầu)
- **Số câu:** 50 câu trắc nghiệm (tự kiểm tra nhanh, đáp án & giải thích ở cuối đề)
- **Tệp tham chiếu:** `ThucTheCoSo.cs`, `Thuoc.cs`, `KhachHang.cs`, `LoThuoc.cs`, `NguoiDung.cs`

---

## Phần 1 — Lớp (Class) và Đối tượng (Object) [Tiêu chí 3.2, 4.1 & Khóa 1]

### Câu 1
Trong mô hình miền của PharmCare Pro (`19` lớp Rich Domain), mối quan hệ giữa `class Thuoc` và một đối tượng thuốc cụ thể được hiểu đơn giản nhất như thế nào?
- **A.** Lớp `Thuoc` là biến số nguyên, còn đối tượng là hàm tính giá niêm yết.
- **B.** Lớp `Thuoc` là bản thiết kế chung, đối tượng là từng mặt hàng cụ thể.
- **C.** Lớp `Thuoc` chỉ tồn tại lúc chạy, còn đối tượng chỉ là tên tệp `.cs`.
- **D.** Lớp `Thuoc` và đối tượng là hai từ khóa khác nhau nhưng chung một ô nhớ.

### Câu 2
Trong hệ thống PharmCare Pro, `Thuoc` là một `class`, còn viên thuốc `Paracetamol 500mg` được tạo ra trong bộ nhớ khi chạy chương trình được gọi là gì?
- **A.** Một không gian tên (`namespace`) dùng để gom các tệp mã nguồn liên quan.
- **B.** Một chỉ thị `using` giúp chương trình đọc nhanh dữ liệu từ tệp cấu hình.
- **C.** Một kiểu dữ liệu nguyên thủy giống như `int` hoặc `bool` trong ngôn ngữ C#.
- **D.** Một đối tượng (instance) cụ thể được khởi tạo từ bản thiết kế lớp `Thuoc`.

### Câu 3
Trong PharmCare Pro, từ khóa nào của C# được dùng để tạo một đối tượng mới từ lớp `KhachHang` ở phân hệ bán hàng (TV1)?
- **A.** Từ khóa `new`
- **B.** Từ khóa `var`
- **C.** Từ khóa `using`
- **D.** Từ khóa `return`

### Câu 4
Quan sát đoạn code tạo đối tượng khách hàng sau đây:
```csharp
KhachHang kh1 = new KhachHang("KH01", "Nguyễn Văn A");
KhachHang kh2 = new KhachHang("KH02", "Trần Thị B");
```
Nhận xét nào đúng về `kh1` và `kh2`?
- **A.** Chúng dùng chung một vùng nhớ nên đổi tên `kh1` sẽ làm đổi tên `kh2`.
- **B.** Chỉ có `kh1` được tạo hợp lệ vì một lớp không thể tạo hai đối tượng.
- **C.** Chúng là hai đối tượng riêng biệt cùng được tạo từ lớp `KhachHang`.
- **D.** Biến `kh1` là một lớp mới còn `kh2` là phương thức sao chép từ `kh1`.

### Câu 5
Nếu bạn tạo 5 đối tượng `LoThuoc` khác nhau để quản lý 5 lô thuốc trong kho, phát biểu nào đúng về thuộc tính `SoLuongTon` của từng lô?
- **A.** Mỗi đối tượng `LoThuoc` giữ một giá trị `SoLuongTon` riêng của chính nó.
- **B.** Cả 5 đối tượng bắt buộc phải chia sẻ chung đúng một giá trị `SoLuongTon`.
- **C.** Khi bán ở lô thứ nhất thì `SoLuongTon` ở bốn lô còn lại tự động giảm theo.
- **D.** Chỉ lô thuốc tạo cuối cùng mới có thể lưu được giá trị `SoLuongTon` hợp lệ.

### Câu 6
Trong `ThucTheCoSo.cs` có khai báo `public abstract class ThucTheCoSo`. Điều gì xảy ra nếu ta viết `var x = new ThucTheCoSo();`?
- **A.** Chương trình tự tạo đối tượng rỗng có mọi thuộc tính bằng chuỗi `"mac dinh"`.
- **B.** Trình biên dịch báo lỗi vì không thể dùng `new` trực tiếp với lớp trừu tượng.
- **C.** Chương trình chạy bình thường nhưng tự động chuyển `x` thành kiểu `Thuoc`.
- **D.** Hệ thống chỉ cảnh báo nhẹ rồi vẫn cho phép truy cập đầy đủ hàm `GanId`.

### Câu 7
Ý nghĩa cơ bản nhất của từ khóa `sealed` trong khai báo `public sealed class LoThuoc : ThucTheCoSo` là gì?
- **A.** Ngăn không cho tạo bất kỳ đối tượng `LoThuoc` nào bằng toán tử `new`.
- **B.** Bắt buộc mọi phương thức trong lớp `LoThuoc` đều phải khai báo `static`.
- **C.** Biến lớp `LoThuoc` thành biến chỉ đọc không bao giờ đổi được số lượng tồn.
- **D.** Khóa không cho bất kỳ lớp khác nào kế thừa lại từ lớp `LoThuoc` này.

### Câu 8
Xem đoạn code sau:
```csharp
Thuoc t = new Thuoc("T01", "Hapacol", "Paracetamol", "Hộp", 25000m, 10);
Console.WriteLine(t.TenThuoc);
```
Dấu chấm `.` trong biểu thức `t.TenThuoc` dùng để làm gì?
- **A.** Chuyển đổi kiểu dữ liệu của biến `t` sang kiểu chuỗi `string`.
- **B.** Xóa đối tượng `t` khỏi bộ nhớ ngay sau khi in xong tên thuốc.
- **C.** Truy cập vào thành viên (thuộc tính/phương thức) của đối tượng `t`.
- **D.** Khai báo thêm một biến cục bộ mới có tên là `TenThuoc` bên ngoài lớp.

---

## Phần 2 — Biến thành viên (Field) và Thuộc tính (Property) [Tiêu chí 3.2, 4.4 & Khóa 1]

### Câu 9
Trong thực thể `NguoiDung` của PharmCare Pro, khác nhau cơ bản nhất giữa `field` (như `MauTenDangNhap`) và `property` (như `TenDangNhap`) là gì?
- **A.** Field lưu dữ liệu trực tiếp, property dùng `get`/`set` kiểm soát.
- **B.** Field chỉ lưu kiểu số nguyên, còn property chỉ lưu chuỗi ký tự.
- **C.** Field luôn bắt buộc `public`, còn property bắt buộc luôn là `private`.
- **D.** Field chỉ tồn tại ở `Main`, còn property chỉ tồn tại ở hàm tạo.

### Câu 10
Quan sát khai báo thuộc tính trong lớp `Thuoc`:
```csharp
public string TenThuoc { get; private set; }
```
Hai từ khóa `get` và `set` lần lượt có vai trò gì?
- **A.** `get` dùng để xóa giá trị thuốc, còn `set` dùng để in giá trị ra màn hình.
- **B.** `get` dùng để đọc giá trị thuộc tính, còn `set` dùng để gán giá trị mới.
- **C.** `get` dùng để khởi tạo lớp mới, còn `set` dùng để kiểm tra điều kiện lỗi.
- **D.** `get` dùng để khai báo biến tĩnh, còn `set` dùng để gọi phương thức kế thừa.

### Câu 11
Vì sao nhiều thuộc tính trong `Thuoc` và `LoThuoc` viết `{ get; private set; }` thay vì `{ get; set; }`?
- **A.** Để cấm hoàn toàn mọi đoạn code bên ngoài không được đọc giá trị thuộc tính.
- **B.** Để bên ngoài chỉ đọc được, còn việc sửa phải đi qua phương thức trong lớp.
- **C.** Để trình biên dịch bỏ qua bước kiểm tra kiểu dữ liệu khi gán giá trị mới.
- **D.** Để tiết kiệm bộ nhớ RAM vì `private set` không bao giờ lưu trữ dữ liệu thật.

### Câu 12
Giả sử ở bên ngoài lớp `LoThuoc`, ta viết đoạn code sau:
```csharp
var lo = new LoThuoc(1, 1, "LO01", DateTime.Today, DateTime.Today.AddMonths(6), 100, 100, 5000m);
lo.SoLuongTon = -50;
```
Biết `public int SoLuongTon { get; private set; }`. Kết quả là gì?
- **A.** Thuộc tính `SoLuongTon` được gán giá trị `-50` và chương trình chạy bình thường.
- **B.** Giá trị `SoLuongTon` tự động chuyển về `0` mà không phát sinh lỗi nào.
- **C.** Chương trình chạy được nhưng tự động ghi nhật ký cảnh báo rồi bỏ qua dòng gán.
- **D.** Báo lỗi biên dịch vì `SoLuongTon` chỉ có `private set` trong lớp.

### Câu 13
Xem khai báo thuộc tính trong `KhachHang.cs`:
```csharp
public string MaKhachHang => MaDoiTuong;
```
Cú pháp mũi tên `=>` ở đây thể hiện điều gì?
- **A.** Một thuộc tính chỉ đọc (chỉ có `get`) trả về giá trị của `MaDoiTuong`.
- **B.** Một phép so sánh lớn hơn hoặc bằng giữa `MaKhachHang` và `MaDoiTuong`.
- **C.** Một lệnh gán một lần giúp ghi đè vĩnh viễn giá trị cho `MaDoiTuong`.
- **D.** Một thuộc tính vừa đọc vừa ghi tự động lưu xuống cơ sở dữ liệu SQL.

### Câu 14
Thuộc tính `public int Id { get; protected set; }` trong `ThucTheCoSo` cho phép gán giá trị cho `Id` ở đâu?
- **A.** Ở mọi nơi trong chương trình miễn là có khai báo câu lệnh `using` phù hợp.
- **B.** Chỉ ở trong hàm `Main` của dự án giao diện người dùng khi mới khởi động.
- **C.** Ở bên trong chính lớp `ThucTheCoSo` và các lớp con kế thừa từ nó.
- **D.** Chỉ ở bên trong các phương thức có từ khóa `static` thuộc lớp khác.

### Câu 15
Xem dòng khai báo sau trong `NguoiDung.cs`:
```csharp
private const int DoDaiTenDangNhapToiThieu = 3;
```
Đặc điểm cơ bản của từ khóa `const` là gì?
- **A.** Giá trị có thể thay đổi linh hoạt mỗi khi người dùng nhập tên đăng nhập mới.
- **B.** Mỗi đối tượng `NguoiDung` có thể chọn một giá trị khác nhau trong hàm tạo.
- **C.** Chỉ dùng được với kiểu dữ liệu `DateTime` hoặc các lớp kế thừa `ThucTheCoSo`.
- **D.** Là hằng số gắn giá trị cố định ngay lúc viết code và không thể sửa đổi.

### Câu 16
Trong lớp `NguoiDung` của PharmCare Pro, muốn lưu hằng nội bộ `DoDaiMatKhauToiThieu = 6` không lộ ra ngoài lớp thì ta nên khai báo ra sao?
- **A.** Dùng `field` hoặc hằng số với phạm vi truy cập `private`.
- **B.** Dùng `property` công khai với phạm vi `public get; public set;`.
- **C.** Đặt biến đó ở đầu tệp `NguoiDung.cs` bên ngoài mọi khai báo lớp.
- **D.** Dùng từ khóa `public` kèm kiểu trả về `void` ở ngay trước tên biến.

---

## Phần 3 — Phương thức (Method), Tham số và Giá trị trả về [Tiêu chí 3.2, 4.4 & Khóa 1]

### Câu 17
Theo Khóa 1 (chống Anemic Model rỗng), `19` lớp Rich Domain của PharmCare Pro đều có phương thức như `LoThuoc.TruTonKho`. Phương thức dùng để mô tả điều gì?
- **A.** Tên thư mục chứa các tệp mã nguồn của dự án trên ổ đĩa cứng.
- **B.** Kiểu dữ liệu cơ bản giống như số nguyên `int` hay số tiền `decimal`.
- **C.** Hành vi nghiệp vụ mà đối tượng đó thực hiện và kiểm tra hợp lệ.
- **D.** Dung lượng bộ nhớ tối đa mà máy tính cấp cho ứng dụng nhà thuốc.

### Câu 18
Xem chữ ký phương thức sau trong `Thuoc.cs`:
```csharp
public void VoHieuHoa(DateTime? thoiDiemHienTai = null)
```
Từ khóa `void` cho biết điều gì?
- **A.** Phương thức này bắt buộc không được phép nhận bất kỳ tham số nào.
- **B.** Phương thức này thực hiện công việc và không trả về giá trị kết quả.
- **C.** Phương thức này luôn trả về giá trị đúng (`true`) hoặc sai (`false`).
- **D.** Phương thức này chỉ chạy được một lần duy nhất trong suốt vòng đời app.

### Câu 19
Trong `LoThuoc.cs` có phương thức sau:
```csharp
public decimal TinhGiaTriTonConLai() => SoLuongTon * GiaVonLichSu;
```
Nếu `SoLuongTon = 10` và `GiaVonLichSu = 5000m`, lời gọi `lo.TinhGiaTriTonConLai()` trả về kiểu gì và giá trị bao nhiêu?
- **A.** Kiểu `int` với giá trị trả về là `5000`.
- **B.** Kiểu `bool` với giá trị trả về là `true`.
- **C.** Kiểu `string` với giá trị trả về là `"50000"`.
- **D.** Kiểu `decimal` với giá trị trả về là `50000m`.

### Câu 20
Trong lớp `LoThuoc` (TV2 — `NhaThuoc.KhoThuoc`), tham số `soNgayCanhBao = 30` ở `CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao = 30)` có ý nghĩa gì?
- **A.** Là tham số có giá trị mặc định: nếu không truyền vào thì tự lấy `30`.
- **B.** Là ràng buộc cấm người gọi không được truyền số ngày nào khác `30`.
- **C.** Là biến trả về chứa số ngày còn lại tính đến hạn sử dụng của lô.
- **D.** Là phép so sánh kiểm tra xem `soNgayCanhBao` có bằng đúng `30` không.

### Câu 21
Trong phương thức `bool LoThuoc.DaHetHanTai(DateTime ngayThamChieu)` của PharmCare Pro, câu lệnh `return HanSuDung.Date <= ngayThamChieu.Date;` dùng để làm gì?
- **A.** Khởi động lại hàm từ dòng đầu tiên khi lô thuốc còn hạn sử dụng.
- **B.** Bỏ qua dòng code tiếp theo rồi tự động in cảnh báo ra màn hình.
- **C.** Kết thúc hàm ngay và trả kết quả `bool` về cho nơi đã gọi hàm.
- **D.** Tự động lưu ngày hết hạn của lô thuốc vào tệp văn bản trên ổ đĩa.

### Câu 22
Xem đoạn code kiểm tra hạn dùng đối tượng `LoThuoc` (quy tắc `BR03`) sau đây:
```csharp
if (lo.DaHetHanTai(DateTime.Today))
{
    Console.WriteLine("Không được bán!");
}
```
Vì sao ta đặt `lo.DaHetHanTai(...)` được trực tiếp vào trong dấu ngoặc của `if (...)`?
- **A.** Vì mọi phương thức trong C# đều luôn tự động trả về kiểu `string`.
- **B.** Vì phương thức `DaHetHanTai` trả về kiểu `bool` (`true` hoặc `false`).
- **C.** Vì từ khóa `if` chấp nhận cả các phương thức có kiểu trả về là `void`.
- **D.** Vì `DateTime.Today` là tham số đặc biệt tự biến kết quả hàm thành số.

### Câu 23
Trong phương thức `KhachHang.TichDiem(decimal soTienThanhToan, ...)`, phần nằm trong ngoặc đơn `(...)` khi khai báo hàm gọi là gì?
- **A.** Danh sách tham số (parameters) mà phương thức cần nhận để xử lý.
- **B.** Danh sách các lớp cha mà `KhachHang` phải kế thừa trước khi chạy.
- **C.** Các giá trị trả về đồng thời mà hàm bắt buộc phải xuất ra ngoài.
- **D.** Các biến hằng số toàn cục dùng chung cho toàn bộ dự án PharmCare.

### Câu 24
Xem khai báo phương thức trong `NguoiDung.cs`:
```csharp
public bool CoBatKyVaiTroNao(params VaiTroNguoiDung[] cacVaiTro)
```
Từ khóa `params` giúp người lập trình gọi hàm thuận tiện hơn như thế nào?
- **A.** Cho phép bỏ qua tên lớp khi gọi phương thức từ một namespace khác.
- **B.** Bắt buộc hàm phải trả về một mảng chứa tất cả vai trò có trong hệ thống.
- **C.** Cho phép hàm tự sửa đổi trực tiếp mã nguồn của kiểu `VaiTroNguoiDung`.
- **D.** Cho phép truyền thẳng các vai trò cách nhau bằng dấu phẩy.

---

## Phần 4 — Constructor (Hàm tạo), `this` và `: base(...)` [Tiêu chí 4.1, 4.4 & Khóa 1]

### Câu 25
Trong các thực thể của PharmCare Pro (như `public Thuoc(...)` hay `public KhachHang(...)`), đặc điểm nhận dạng đúng nhất của một `constructor` là gì?
- **A.** Có tên bất kỳ và bắt buộc phải khai báo kiểu trả về là `void` phía trước.
- **B.** Luôn có từ khóa `static` và trả về một chuỗi văn bản mô tả đối tượng.
- **C.** Có tên trùng hệt với tên lớp và không khai báo kiểu trả về nào.
- **D.** Phải được gọi bằng câu lệnh riêng sau khi đã hoàn tất lệnh `new` bên ngoài.

### Câu 26
Constructor của một lớp (như `public Thuoc(...)` hoặc `public LoThuoc(...)`) được tự động gọi khi nào?
- **A.** Ngay tại thời điểm ta dùng từ khóa `new` để khởi tạo một đối tượng mới.
- **B.** Mỗi khi ta đọc một thuộc tính `get` bất kỳ từ đối tượng đang tồn tại.
- **C.** Ngay trước khi chương trình xóa hoàn toàn đối tượng ra khỏi bộ nhớ RAM.
- **D.** Chỉ khi ta gõ lệnh `dotnet build` để biên dịch dự án thành tệp chạy.

### Câu 27
Trong PharmCare Pro, vì sao hàm tạo `public LoThuoc(...)` lại kiểm tra `hanSuDung.Date <= ngaySanXuat.Date` và ném ngoại lệ nếu sai?
- **A.** Để làm chương trình chạy chậm hơn khi kiểm thử đơn vị ở lớp kho thuốc.
- **B.** Đảm bảo không tạo ra đối tượng `LoThuoc` sai logic ngay từ đầu.
- **C.** Để trình biên dịch tự động đổi hạn sử dụng về ngày hiện tại của máy tính.
- **D.** Vì ngôn ngữ C# cấm gán hai biến có kiểu `DateTime` ở trong cùng một lớp.

### Câu 28
Khác với `Thuoc` và `LoThuoc` luôn tự viết hàm tạo để kiểm tra bất biến, nếu một lớp phụ trong PharmCare Pro KHÔNG viết constructor nào thì C# sẽ làm gì?
- **A.** Báo lỗi biên dịch ngay và bắt buộc phải viết đủ ba hàm tạo khác nhau.
- **B.** Không cho phép bất kỳ tệp nào khác dùng từ khóa `using` để gọi lớp đó.
- **C.** Tự động xóa lớp đó khỏi kết quả biên dịch cuối cùng của giải pháp.
- **D.** Tự sinh constructor rỗng không tham số để vẫn dùng `new` được.

### Câu 29
Bên trong một phương thức instance của `ThucTheCoSo` hoặc `Thuoc` ở PharmCare Pro (không phải `static`), từ khóa `this` đại diện cho điều gì?
- **A.** Lớp cha cao nhất của mọi lớp trong hệ thống là `System.Object`.
- **B.** Tệp mã nguồn `.cs` đang chứa đoạn code mà trình biên dịch đang đọc.
- **C.** Chính đối tượng hiện tại đang được gọi thực thi phương thức đó.
- **D.** Biến toàn cục đầu tiên được khai báo trong hàm `Main` của ứng dụng.

### Câu 30
Xem đoạn code sau trong `ThucTheCoSo.cs`:
```csharp
if (ReferenceEquals(this, thucTheKhac))
{
    return true;
}
```
Dòng lệnh này đang kiểm tra điều gì?
- **A.** Hai đối tượng có cùng số lượng thuộc tính kiểu số nguyên hay không.
- **B.** Biến `this` và `thucTheKhac` có cùng trỏ tới một đối tượng duy nhất không.
- **C.** Tên lớp của `thucTheKhac` có chứa chuỗi ký tự `"ThucTheCoSo"` hay không.
- **D.** Giá trị `Id` của hai thực thể có đều lớn hơn số `0` tại lúc so sánh không.

### Câu 31
Xem phần đầu constructor của lớp `Thuoc`:
```csharp
public Thuoc(string maThuoc, /* ... */, int id = 0, DateTime? ngayTao = null)
    : base(id, ngayTao, ngayCapNhat)
```
Đoạn `: base(id, ngayTao, ngayCapNhat)` dùng để làm gì?
- **A.** Khai báo thêm ba thuộc tính mới chỉ dùng riêng bên trong lớp `Thuoc`.
- **B.** Tự động xóa bỏ toàn bộ dữ liệu cũ của lớp cha `ThucTheCoSo` trước khi chạy.
- **C.** Tạo ra một đối tượng `Thuoc` thứ hai sao chép toàn bộ giá trị hiện có.
- **D.** Gọi hàm tạo của `ThucTheCoSo` để gán `Id`, `NgayTao`, `NgayCapNhat`.

---

## Phần 5 — `static` và Thành viên đối tượng (Instance) [Tiêu chí 3.2, 4.1]

### Câu 32
Trong lớp `KhachHang` của PharmCare Pro (`TinhHang` là `static`, còn `TichDiem` là instance), khác nhau cơ bản nhất giữa `static` và instance là gì?
- **A.** `static` thuộc về cả lớp, còn instance thuộc về từng đối tượng cụ thể.
- **B.** `static` chỉ chạy trên máy chủ Linux, còn instance chỉ chạy trên Windows.
- **C.** `static` luôn có thể thay đổi lúc chạy, còn instance luôn là hằng số cứng.
- **D.** `static` chỉ dùng cho kiểu `string`, còn instance chỉ dùng cho kiểu `int`.

### Câu 33
Trong `KhachHang.cs` có phương thức `public static HangKhachHang TinhHang(int diem)`. Cách gọi đúng phương thức này là gì?
- **A.** `khach.TinhHang(120)` với `khach` là biến đối tượng mới tạo ra.
- **B.** `new TinhHang(120)` để hệ thống tự sinh ra đối tượng hạng khách.
- **C.** `KhachHang.TinhHang(120)` thông qua trực tiếp tên lớp `KhachHang`.
- **D.** `this.TinhHang(120)` khi đang đứng trong bất kỳ hàm tạo của lớp khác.

### Câu 34
Xem đoạn code sau:
```csharp
int diem = KhachHang.TinhDiemTuSoTien(50_000m);
Console.WriteLine(diem);
```
Biết mặc định `SoTienTrenMotDiem = 10_000m` và hàm chia lấy phần nguyên. Kết quả in ra là gì?
- **A.** `50000`
- **B.** `5`
- **C.** `10`
- **D.** `0`

### Câu 35
Vì sao bên trong một phương thức `static` như `Thuoc.KiemTraGia(decimal gia)`, ta không thể dùng trực tiếp từ khóa `this` hoặc đọc thuộc tính instance `TenThuoc`?
- **A.** Vì thuộc tính `TenThuoc` có kiểu chuỗi không được phép xuất hiện trong hàm.
- **B.** Vì từ khóa `this` chỉ hoạt động với các biến kiểu số nguyên dương `int`.
- **C.** Vì phương thức `static` không được phép chứa câu lệnh điều kiện `if`.
- **D.** Vì hàm `static` gắn với lớp nên không gắn với đối tượng cụ thể nào cả.

### Câu 36
Trong `NguoiDung.cs`, phương thức `TaoVoiMatKhauThuan(...)` được khai báo là `public static NguoiDung TaoVoiMatKhauThuan(...)`. Mục đích dễ thấy nhất là gì?
- **A.** Cho phép gọi qua tên lớp để băm mật khẩu và trả về `NguoiDung` mới.
- **B.** Bắt buộc người dùng phải tạo sẵn một `NguoiDung` rỗng trước rồi mới gọi được.
- **C.** Đảm bảo toàn bộ hệ thống PharmCare Pro chỉ có duy nhất một tài khoản admin.
- **D.** Ngăn không cho lớp `NguoiDung` gọi hàm tạo của lớp cha `DoiTuongNguoiCoSo`.

### Câu 37
Trong hai phương thức của `KhachHang` dưới đây, câu nào đúng khi muốn cộng điểm cho khách hàng cụ thể `kh`?
```csharp
kh.TichDiem(100_000m);
```
- **A.** `TichDiem` là hàm `static` nên chỉ đổi biến chung của toàn bộ lớp `KhachHang`.
- **B.** `TichDiem` là hàm instance nên chỉ cập nhật điểm của riêng `kh`.
- **C.** Lời gọi trên gây lỗi biên dịch vì `100_000m` không phải là kiểu số nguyên.
- **D.** Lời gọi trên tự động tạo thêm một đối tượng `KhachHang` thứ hai trong bộ nhớ.

### Câu 38
Trong `NguoiDung.cs` có dòng:
```csharp
private static readonly Regex MauTenDangNhap = new(@"^[A-Za-z0-9._\-]{3,50}$", RegexOptions.Compiled);
```
Tại sao `MauTenDangNhap` được đánh dấu là `static`?
- **A.** Để mỗi khi tạo một nhân viên mới thì biểu thức mẫu này đổi ngẫu nhiên.
- **B.** Để cho phép các lớp bên ngoài sửa lại quy tắc tên đăng nhập lúc chạy.
- **C.** Để dùng chung một đối tượng `Regex` cho mọi người dùng, tránh tạo lặp lại.
- **D.** Để biến `MauTenDangNhap` tự động biến thành thuộc tính công khai của lớp.

---

## Phần 6 — Kiểu giá trị (Value Type) và Kiểu tham chiếu (Reference Type) [Tiêu chí 3.2, 4.4]

### Câu 39
Nhóm kiểu dữ liệu nào sau đây trong C# toàn bộ là **kiểu giá trị** (value type)?
- **A.** `string`, `Thuoc`, `KhachHang` và `LoThuoc`
- **B.** `class`, `string`, `object` và `NguoiDung`
- **C.** `int`, `string`, `DateTime` và `ThucTheCoSo`
- **D.** `int`, `decimal`, `bool` và `DateTime`

### Câu 40
Nhóm kiểu dữ liệu nào sau đây trong C# toàn bộ là **kiểu tham chiếu** (reference type)?
- **A.** `string`, `Thuoc`, `KhachHang` và `NguoiDung`
- **B.** `int`, `decimal`, `bool` và `byte`
- **C.** `DateTime`, `bool`, `int` và `LoThuoc`
- **D.** `decimal`, `string`, `byte` và `DateTime`

### Câu 41
Xem đoạn code sao chép số lượng tồn kho (kiểu giá trị `int`) từ đối tượng `LoThuoc` trong PharmCare Pro:
```csharp
int tonA = lo.SoLuongTon; // ví dụ bằng 10
int tonB = tonA;
tonB = 3;
```
Sau khi chạy xong 3 dòng lệnh, giá trị của `tonA` và `tonB` là bao nhiêu?
- **A.** `tonA = 3` và `tonB = 3`
- **B.** `tonA = 10` và `tonB = 3`
- **C.** `tonA = 10` và `tonB = 10`
- **D.** `tonA = 7` và `tonB = 3`

### Câu 42
Xem đoạn code minh họa phép gán hai biến kiểu tham chiếu `Thuoc`:
```csharp
Thuoc a = new Thuoc("T01", "A", "HC", "Hộp", 10000m, 5);
Thuoc b = a;
b.DoiGiaNiemYet(15000m);
```
Giá trị của `a.GiaNiemYet` sau khi chạy xong đoạn code là bao nhiêu?
- **A.** Vẫn giữ nguyên là `10000m` vì `b` là bản sao dữ liệu độc lập hoàn toàn.
- **B.** Bị đặt về `0m` vì việc gán `b = a` tự động xóa giá trị của biến `a`.
- **C.** Thay đổi thành `15000m` vì `a` và `b` cùng trỏ tới một đối tượng `Thuoc`.
- **D.** Trình biên dịch báo lỗi vì không được gán biến `a` sang biến `b` cùng kiểu.

### Câu 43
Trong thực thể `Thuoc`, vì sao thuộc tính `GiaNiemYet` dùng kiểu `decimal` (ví dụ `25000m`) thay vì `int` hay `double`?
- **A.** Vì `decimal` biểu diễn chính xác số tiền thập phân, tránh sai số tính toán.
- **B.** Vì `decimal` là kiểu tham chiếu giúp nhiều hóa đơn tự động đổi giá theo nhau.
- **C.** Vì `int` không thể lưu được các con số lớn hơn một nghìn trong ngôn ngữ C#.
- **D.** Vì `decimal` tự động thêm đơn vị tiền tệ `"VNĐ"` vào cuối mỗi con số.

### Câu 44
Quan sát khai báo `public DateTime? NgayCapNhat { get; protected set; }` trong `ThucTheCoSo.cs`. Dấu hỏi chấm `?` sau `DateTime` có ý nghĩa gì?
- **A.** Cho biết thuộc tính này chỉ được phép đọc vào ban ngày theo giờ hệ thống.
- **B.** Đánh dấu thuộc tính này bị trình biên dịch bỏ qua khi tạo đối tượng mới.
- **C.** Biến kiểu `DateTime` thành một chuỗi ký tự có thể chứa chữ cái bất kỳ.
- **D.** Cho phép `NgayCapNhat` nhận thêm giá trị `null` khi thực thể chưa từng sửa.

### Câu 45
Trong `Thuoc.cs`, thuộc tính `DuocPhepDoiTra` có kiểu `bool`. Những giá trị nào mà thuộc tính này có thể lưu trữ?
- **A.** Lưu các con số nguyên từ `0` đến `100` để tính phần trăm hoàn tiền.
- **B.** Chỉ lưu một trong hai giá trị logic là `true` (đúng) hoặc `false` (sai).
- **C.** Lưu chuỗi `"Co"` hoặc `"Khong"` cùng ngày hết hạn đổi trả của sản phẩm.
- **D.** Lưu danh sách toàn bộ hóa đơn cũ đã từng mua loại thuốc này trước đây.

---

## Phần 7 — `namespace` và `using` [Tiêu chí 4.1, 4.3]

### Câu 46
Mục đích chính của từ khóa `namespace` trong dự án PharmCare Pro (ví dụ `NhaThuoc.KhoThuoc.MienNghiepVu`) là gì?
- **A.** Tự động mã hóa toàn bộ mật khẩu người dùng trước khi lưu xuống ổ cứng.
- **B.** Tăng tốc độ thực thi của các vòng lặp tính tiền ở tầng bán hàng nhanh hơn.
- **C.** Gom nhóm các lớp liên quan thành từng ngăn gọn gàng và tránh trùng tên lớp.
- **D.** Thay thế hoàn toàn cho việc khai báo `class` trong các tệp mã nguồn C#.

### Câu 47
Trong `LoThuoc.cs` có dòng `namespace NhaThuoc.KhoThuoc.MienNghiepVu;` (có dấu chấm phẩy ở cuối, không có ngoặc nhọn `{}`). Cách viết này nghĩa là gì?
- **A.** Tệp mã nguồn này bị tắt không cho trình biên dịch đọc bất kỳ lớp nào.
- **B.** Chỉ có đúng một dòng code phía dưới thuộc về namespace đó rồi kết thúc.
- **C.** Tên miền của máy chủ cơ sở dữ liệu được đặt là `NhaThuoc.KhoThuoc`.
- **D.** Toàn bộ các lớp khai báo trong tệp đó đều thuộc về namespace đã nêu.

### Câu 48
Vì sao ở đầu tệp `KhachHang.cs` (thuộc `NhaThuoc.BanHang.MienNghiepVu`) lại có dòng `using NhaThuoc.DungChung.MienNghiepVu;`?
- **A.** Để gọi trực tiếp lớp dùng chung như `DoiTuongNguoiCoSo` cho ngắn.
- **B.** Để sao chép toàn bộ tệp mã nguồn dùng chung dán vào cuối tệp `KhachHang.cs`.
- **C.** Để xóa bỏ các quy tắc bảo mật của phân hệ bán hàng khi tạo khách hàng mới.
- **D.** Để ép chương trình chỉ biên dịch duy nhất thư mục `NhaThuoc.DungChung`.

### Câu 49
Trong `Thuoc.cs`, ta thấy dòng `using NhaThuoc.DungChung.NgoaiLe;`. Nếu xóa dòng đó mà không sửa code bên dưới, điều gì thường xảy ra?
- **A.** Chương trình vẫn chạy mượt mà và tự động ẩn đi tất cả lỗi nghiệp vụ.
- **B.** Báo lỗi không tìm thấy kiểu `NgoaiLeDuLieuKhongHopLe` khi build.
- **C.** Thuộc tính `GiaNiemYet` tự động đổi kiểu dữ liệu từ `decimal` sang `int`.
- **D.** Tệp `Thuoc.cs` tự động bị chuyển sang thư mục phân hệ bán hàng TV1.

### Câu 50
Giả sử cả `NhaThuoc.BanHang.MienNghiepVu` (TV1) và `NhaThuoc.KhoThuoc.MienNghiepVu` (TV2) đều có lớp `BaoCao`. Muốn gọi rõ lớp của TV1 trong PharmCare Pro, ta viết thế nào?
- **A.** Viết `new BaoCao()` hai lần liên tiếp để trình biên dịch tự đoán đúng lớp.
- **B.** Đổi từ khóa `class` thành `static` ngay tại nơi cần tạo đối tượng mới.
- **C.** Ghi tên đầy đủ kèm namespace `NhaThuoc.BanHang.MienNghiepVu.BaoCao`.
- **D.** Xóa bỏ hoàn toàn lệnh `namespace` ở cả hai tệp mã nguồn đang bị trùng.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Lớp `Thuoc` giống bản vẽ thiết kế, còn đối tượng là từng mặt hàng thuốc cụ thể tạo từ lớp đó. |
| 2 | **D** | `Paracetamol 500mg` là một thể hiện (instance/đối tượng) cụ thể mang dữ liệu riêng tạo từ lớp `Thuoc`. |
| 3 | **A** | Trong C#, từ khóa `new` dùng để cấp phát và khởi tạo một đối tượng `KhachHang` mới. |
| 4 | **C** | Mỗi lần gọi `new` sẽ tạo một vùng nhớ mới, nên `kh1` và `kh2` là hai đối tượng hoàn toàn tách biệt. |
| 5 | **A** | Thuộc tính không có `static` thuộc về từng đối tượng, nên mỗi lô thuốc tự giữ `SoLuongTon` riêng. |
| 6 | **B** | Lớp `abstract` chỉ làm khuôn mẫu cho lớp con kế thừa, không thể khởi tạo trực tiếp bằng `new`. |
| 7 | **D** | Từ khóa `sealed` chặn các lớp khác kế thừa lại `LoThuoc` (giúp bảo toàn thiết kế lớp). |
| 8 | **C** | Dấu chấm `.` (toán tử truy cập thành viên) giúp gọi thuộc tính hoặc phương thức của đối tượng `t`. |
| 9 | **A** | Field là biến lưu trực tiếp dữ liệu, còn property bọc ngoài bằng `get`/`set` để kiểm soát đọc/ghi an toàn. |
| 10 | **B** | `get` trả về giá trị hiện tại khi đọc, còn `set` nhận giá trị mới khi gán. |
| 11 | **B** | `private set` giúp bên ngoài chỉ đọc được, muốn thay đổi phải gọi hàm có kiểm tra hợp lệ của lớp. |
| 12 | **D** | Vì `set` là `private`, chỉ code bên trong lớp `LoThuoc` mới được gán `SoLuongTon`; gán ngoài lớp sẽ lỗi biên dịch. |
| 13 | **A** | Dấu `=>` ở property là cách viết gọn của thuộc tính chỉ đọc (expression-bodied getter). |
| 14 | **C** | `protected set` cho phép gán giá trị ở chính lớp `ThucTheCoSo` và các lớp con kế thừa từ nó. |
| 15 | **D** | `const` là hằng số cố định giá trị ngay lúc biên dịch, không thể thay đổi trong lúc chạy chương trình. |
| 16 | **A** | Biến nội bộ cần ẩn khỏi bên ngoài thường đặt phạm vi `private` để giữ tính đóng gói. |
| 17 | **C** | Phương thức mô tả hành động/kiểm tra hợp lệ của đối tượng (như `LoThuoc.TruTonKho`), giúp lớp không bị rỗng (Anemic). |
| 18 | **B** | `void` nghĩa là phương thức thực hiện thao tác xong và không trả về giá trị nào cho nơi gọi. |
| 19 | **D** | Hàm khai báo kiểu trả về `decimal`, và `10 * 5000m = 50000m` (hậu tố `m` là kiểu `decimal`). |
| 20 | **A** | Gán `= 30` tạo tham số mặc định; gọi 1 tham số thì `soNgayCanhBao` tự nhận `30`. |
| 21 | **C** | `return` thoát khỏi phương thức ngay và trả giá trị tính được về nơi đã gọi phương thức. |
| 22 | **B** | Câu lệnh `if` yêu cầu biểu thức kiểu `bool`, khớp đúng kiểu trả về của `DaHetHanTai(...)`. |
| 23 | **A** | Các biến khai báo trong ngoặc đơn của hàm gọi là tham số (parameters) nhận dữ liệu đầu vào. |
| 24 | **D** | `params` cho phép truyền danh sách đối số rời rạc cách nhau bằng dấu phẩy thay vì phải viết `new[] { ... }`. |
| 25 | **C** | Constructor luôn trùng tên với tên lớp và không có kiểu trả về (kể cả `void`). |
| 26 | **A** | Mỗi khi dùng `new TenLop(...)`, C# tự động chạy constructor tương ứng để khởi tạo dữ liệu ban đầu. |
| 27 | **B** | Kiểm tra ngay trong constructor giúp chặn việc tạo ra một đối tượng `LoThuoc` có hạn dùng vô lý. |
| 28 | **D** | Nếu không tự viết constructor nào, C# tự sinh constructor rỗng; nhưng `Thuoc`/`LoThuoc` luôn tự viết để khóa bất biến. |
| 29 | **C** | Trong hàm instance, `this` luôn trỏ tới chính đối tượng hiện tại đang gọi hàm đó. |
| 30 | **B** | `ReferenceEquals(this, thucTheKhac)` kiểm tra hai biến có cùng trỏ tới đúng một đối tượng trong bộ nhớ không. |
| 31 | **D** | `: base(...)` gọi constructor của lớp cha `ThucTheCoSo` để khởi tạo các thuộc tính kế thừa. |
| 32 | **A** | `static` gắn với bản thân lớp (dùng chung), còn instance gắn với từng đối tượng riêng biệt. |
| 33 | **C** | Phương thức `static` được gọi trực tiếp qua tên lớp: `KhachHang.TinhHang(120)`. |
| 34 | **B** | `50_000m / 10_000m = 5`, hàm `TinhDiemTuSoTien` lấy phần nguyên nên trả về `5`. |
| 35 | **D** | Hàm `static` không chạy trên một đối tượng cụ thể nào nên không có `this` để truy cập thành viên instance. |
| 36 | **A** | `TaoVoiMatKhauThuan` là hàm tĩnh tiện ích giúp băm mật khẩu rồi trả về đối tượng `NguoiDung` hoàn chỉnh. |
| 37 | **B** | `TichDiem` là phương thức instance, nên chỉ thay đổi điểm và hạng của riêng đối tượng `kh`. |
| 38 | **C** | Quy tắc kiểm tra tên đăng nhập giống nhau cho mọi người dùng, nên dùng `static` để chia sẻ một `Regex`. |
| 39 | **D** | `int`, `decimal`, `bool`, `DateTime` đều là kiểu giá trị (`struct`), lưu trực tiếp dữ liệu. |
| 40 | **A** | Mọi `class` (`Thuoc`, `KhachHang`, `NguoiDung`) và `string` trong C# đều là kiểu tham chiếu. |
| 41 | **B** | `int` là kiểu giá trị nên `tonB = tonA` sao chép giá trị độc lập; đổi `tonB` không làm đổi `tonA` hay `lo.SoLuongTon`. |
| 42 | **C** | `Thuoc` là kiểu tham chiếu nên `b = a` sao chép địa chỉ; cả hai cùng sửa một đối tượng duy nhất. |
| 43 | **A** | `decimal` cho độ chính xác thập phân cao, rất phù hợp để lưu trữ và tính toán tiền tệ. |
| 44 | **D** | Dấu `?` sau kiểu giá trị tạo kiểu `Nullable` (`Nullable<DateTime>`), cho phép nhận giá trị `null`. |
| 45 | **B** | Kiểu `bool` chỉ biểu diễn hai trạng thái đúng/sai là `true` hoặc `false`. |
| 46 | **C** | `namespace` giúp phân chia các lớp thành nhóm logic rõ ràng và tránh xung đột khi trùng tên lớp. |
| 47 | **D** | Đây là file-scoped namespace trong C# hiện đại: áp dụng cho toàn bộ kiểu khai báo trong tệp đó. |
| 48 | **A** | `using` giúp gọi ngắn tên các lớp nằm trong namespace khác mà không phải viết tiền tố dài mỗi lần. |
| 49 | **B** | Mất `using` tương ứng thì trình biên dịch không biết `NgoaiLeDuLieuKhongHopLe` nằm ở đâu. |
| 50 | **C** | Ghi tên đầy đủ `NhaThuoc.BanHang.MienNghiepVu.BaoCao` giúp chỉ rõ đúng lớp khi hai namespace bị trùng tên. |

</details>
