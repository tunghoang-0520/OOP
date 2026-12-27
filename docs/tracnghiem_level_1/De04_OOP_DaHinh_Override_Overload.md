# Đề 04 – OOP Nhập Môn: Đa hình, Override & Overload (PharmCare Pro)

> **Mức độ:** Nhập môn / Cơ bản nhất (dành cho sinh viên mới bắt đầu)  
> **Số câu:** 50 câu (60% lý thuyết cơ bản, 40% đọc đoạn code C# ngắn 2–4 dòng)  
> **Chủ đề:** Tính đa hình (Polymorphism), Overriding vs Overloading, biến lớp cha trỏ đối tượng lớp con, liên kết động (dynamic dispatch), và giảm `if/else` / `switch` theo loại đối tượng.  
> **Ánh xạ Checklist:** `Tiêu chí 4.4` Cross-Module LSP & `Tiêu chí 4.6` — Đa hình không `is`/`as`/cast (bám sát `docs/Checklist_BTL_HTTTQL_v2026.md`)  
> **Tệp tham chiếu:** `ChungTuCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `BoKiemToanChungTu.cs`, `HoaDon.cs`, `PhieuNhap.cs`, `KhachHang.cs`, `NhaCungCap.cs`, `NguoiDung.cs`, `NhaMayXuatBaoCaoFactory.cs`

---

## Phần 1 — Khái niệm Đa hình, Override & Overload gắn với PharmCare Pro (Câu 1–10) `[Tiêu chí 4.4 & 4.6]`

### Câu 1

Trong `PharmCare Pro`, **tính đa hình (Polymorphism)** qua `ChungTuCoSo.TinhTongTien()` hiểu đơn giản nhất là gì?

- **A.** Một lớp con chỉ được phép viết lại đúng một phương thức của lớp cha.
- **B.** Cùng một lời gọi hàm nhưng hành vi khác nhau tùy đối tượng.
- **C.** Nhiều lớp khác nhau buộc phải dùng chung một tệp mã nguồn duy nhất.
- **D.** Mọi thuộc tính trong chương trình đều phải để ở mức `public`.

### Câu 2

Khi `KhachHang` **ghi đè (Overriding)** hàm `LayTomTatLienHe()` của `DoiTuongNguoiCoSo`, C# dùng cặp từ khóa nào?

- **A.** Lớp cha dùng `static`, còn lớp con dùng `readonly`.
- **B.** Lớp cha dùng `private`, còn lớp con dùng `internal`.
- **C.** Lớp cha dùng `sealed`, còn lớp con dùng `const`.
- **D.** Lớp cha dùng `virtual`, còn lớp con dùng `override`.

### Câu 3

Trong `NhaMayXuatBaoCaoFactory`, **nạp chồng phương thức (Overloading)** với hàm `DangKy(...)` có đặc điểm gì?

- **A.** Cùng tên phương thức nhưng khác danh sách tham số đầu vào.
- **B.** Khác tên phương thức nhưng giống hệt danh sách tham số vào.
- **C.** Cùng tên phương thức và phải nằm ở hai dự án khác nhau.
- **D.** Chỉ được phép áp dụng cho hàm có kiểu trả về là `void`.

### Câu 4

Khi `BoKiemToanChungTu` gọi hàm **ghi đè (`override`)** `chungTu.TinhTongTien()`, phiên bản hàm chạy được chọn lúc nào?

- **A.** Thời điểm lập trình viên bấm lưu thay đổi trên tệp mã nguồn `.cs`.
- **B.** Thời điểm trình biên dịch kiểm tra cú pháp và tạo tệp thực thi.
- **C.** Thời điểm chạy chương trình (runtime) dựa vào đối tượng thật.
- **D.** Thời điểm hệ điều hành dọn dẹp bộ nhớ không còn sử dụng.

### Câu 5

Trong `NhaMayXuatBaoCaoFactory`, trình biên dịch phân biệt 3 hàm **nạp chồng** `DangKy(...)` dựa vào yếu tố nào?

- **A.** Chỉ dựa vào kiểu dữ liệu trả về ở đầu phương thức.
- **B.** Dựa vào số lượng, thứ tự hoặc kiểu của các tham số.
- **C.** Chỉ dựa vào tên biến cục bộ bên trong thân phương thức.
- **D.** Dựa vào giá trị thật của đối tượng ở thời điểm chạy.

### Câu 6

Xét đoạn code sau trong `PharmCare Pro`. Đoạn này có hợp lệ không?

```csharp
ChungTuCoSo ct = new HoaDon("HD01", DateTime.Now, 1);
```

- **A.** Hợp lệ vì `HoaDon` kế thừa từ lớp cha `ChungTuCoSo`.
- **B.** Lỗi biên dịch vì tên biến bên trái khác tên lớp bên phải.
- **C.** Lỗi chạy chương trình vì hóa đơn không phải là chứng từ.
- **D.** Chỉ hợp lệ khi lớp `HoaDon` đổi từ `sealed` sang `static`.

### Câu 7

Trong `ChungTuCoSo`, vì sao các hàm như `TinhTongTien()` được khai báo là `abstract`?

- **A.** Để mọi chứng từ dùng chung một công thức tính tiền giống nhau.
- **B.** Để cấm các lớp con thay đổi cách tính tiền khi kế thừa.
- **C.** Để có thể gọi trực tiếp `new ChungTuCoSo(...)` nhanh hơn.
- **D.** Để ép mỗi lớp con tự viết công thức tính tiền riêng của nó.

### Câu 8

Trong `PharmCare Pro`, khác biệt dễ nhớ giữa `override TinhTongTien()` (`HoaDon`) và nạp chồng `DangKy(...)` (`NhaMayXuatBaoCaoFactory`) là gì?

- **A.** Ghi đè chọn lúc biên dịch, nạp chồng chọn lúc chạy.
- **B.** Ghi đè dùng khác tên hàm, nạp chồng dùng cùng tên hàm.
- **C.** Ghi đè giữ nguyên tham số, nạp chồng khác tham số.
- **D.** Ghi đè chỉ ở `interface`, nạp chồng chỉ ở `struct`.

### Câu 9

Trong `DoiTuongNguoiCoSo`, phương thức `LayTomTatLienHe()` khai báo như sau:

```csharp
public virtual string LayTomTatLienHe()
{
    return $"{HoTen} ({MaDoiTuong})";
}
```

Từ khóa `virtual` ở đây có nghĩa gì?

- **A.** Có sẵn cách làm mặc định nhưng lớp con được phép ghi đè lại.
- **B.** Không có phần thân hàm nên mọi lớp con bắt buộc phải tự viết.
- **C.** Cấm hoàn toàn mọi lớp con viết lại hoặc gọi tới hàm này.
- **D.** Chỉ chạy được khi không cần tạo đối tượng từ lớp con nào.

### Câu 10

Quan sát lớp `HoaDon` kế thừa `ChungTuCoSo`:

```csharp
ChungTuCoSo ct = new HoaDon("HD02", DateTime.Now, 1);
string maLoai = ct.MaLoaiChungTu;
```

Giá trị của biến `maLoai` khi chạy là gì?

- **A.** Chuỗi rỗng vì `ChungTuCoSo` không gán sẵn mã loại.
- **B.** `"HD"` vì đối tượng thật lúc chạy là `HoaDon`.
- **C.** `"ChungTuCoSo"` vì kiểu khai báo biến là lớp cha.
- **D.** Phát sinh lỗi biên dịch do gọi thuộc tính trừu tượng.

## Phần 2 — Liên kết động, Liên kết tĩnh & Nạp chồng trong Factory (Câu 11–20) `[Tiêu chí 4.4 & 4.6]`

### Câu 11

Khi `BoKiemToanChungTu` duyệt `HoaDon` (TV1) và `PhieuNhap` (TV2) qua `ChungTuCoSo`, **liên kết động (dynamic dispatch)** làm gì?

- **A.** Tự động đổi tên lớp con thành tên lớp cha khi lưu vào bộ nhớ.
- **B.** Chọn hàm sẽ chạy ngay lúc biên dịch dựa theo kiểu của biến khai báo.
- **C.** Tự động tạo thêm một hàm mới nếu lớp con quên viết lại hàm của lớp cha.
- **D.** Chọn đúng hàm `override` để chạy theo kiểu đối tượng thật lúc runtime.

### Câu 12

Trong `PharmCare Pro`, **liên kết tĩnh (static binding)** thường gắn với tình huống nào sau đây?

- **A.** Gọi `TinhTongTien()` `abstract` thông qua biến lớp `ChungTuCoSo`.
- **B.** Gọi `LayTomTatLienHe()` đã `override` ở nhiều lớp con đối tác.
- **C.** Gọi hàm nạp chồng `DangKy(...)` của `NhaMayXuatBaoCaoFactory`.
- **D.** Gọi `TinhGiamGia()` qua `IChienLuocGiamGiaStrategy` lúc chạy.

### Câu 13

Xem hai hàm cùng tên trong `NhaMayXuatBaoCaoFactory`:

```csharp
public void DangKy(IBoXuatBaoCao boXuat) { /* ... */ }
public void DangKy(Func<IBoXuatBaoCao> boTao) { /* ... */ }
```

Kỹ thuật OOP nào đang được sử dụng ở đây?

- **A.** Nạp chồng (Overloading) cùng tên nhưng khác tham số.
- **B.** Ghi đè phương thức (Overriding) từ một lớp cha trừu tượng.
- **C.** Kế thừa đa cấp giữa nhiều lớp con nối tiếp nhau trong dự án.
- **D.** Đóng gói dữ liệu bằng thuộc tính chỉ đọc của lớp.

### Câu 14

Trong `NhaMayXuatBaoCaoFactory`, có tới 3 phiên bản hàm `DangKy(...)`. Lý do chính của việc này là gì?

- **A.** Để tăng tốc độ thực thi CPU khi khởi chạy ứng dụng.
- **B.** Để buộc người dùng phải gọi đủ cả ba hàm theo đúng một thứ tự nhất định.
- **C.** Để thay thế hoàn toàn nhu cầu dùng `interface` trong toàn bộ dự án.
- **D.** Để người dùng truyền đầu vào linh hoạt mà chỉ nhớ một tên hàm.

### Câu 15

Giả sử viết thêm hai hàm sau trong `HoaDon` để thử **nạp chồng (Overloading)**. Đoạn này có hợp lệ không?

```csharp
public decimal TinhTong(int a) => a;
public string TinhTong(int a) => a.ToString();
```

- **A.** Hợp lệ vì kiểu dữ liệu trả về của hai hàm khác nhau.
- **B.** Không hợp lệ vì danh sách tham số đầu vào giống hệt nhau.
- **C.** Hợp lệ nếu thêm từ khóa `override` vào trước hàm thứ hai.
- **D.** Chỉ hợp lệ khi đặt hai hàm vào hai khối `try/catch` riêng.

### Câu 16

Có thể dùng câu lệnh `new ChungTuCoSo(...)` để tạo trực tiếp một đối tượng được không?

- **A.** Có thể tạo bình thường như mọi lớp `class` thông thường khác.
- **B.** Có thể tạo nếu truyền thêm tham số mã loại `"HD"` vào hàm tạo.
- **C.** Không thể tạo vì `ChungTuCoSo` là lớp trừu tượng (`abstract`).
- **D.** Không thể tạo vì lớp này không nằm trong dự án `NhaThuoc.BanHang`.

### Câu 17

Xem đoạn code sau trong `KhachHang` (kế thừa `DoiTuongNguoiCoSo`):

```csharp
public override string LayTomTatLienHe()
{
    return $"{base.LayTomTatLienHe()} | Hạng: {HangKhachHang} ({DiemTichLuy} điểm)";
}
```

Từ khóa `base` ở đây dùng để làm gì?

- **A.** Gọi lại phiên bản mặc định của `LayTomTatLienHe()` ở lớp cha.
- **B.** Gọi lại chính hàm `LayTomTatLienHe()` của lớp `KhachHang`.
- **C.** Tạo mới một đối tượng `DoiTuongNguoiCoSo` rỗng trong bộ nhớ.
- **D.** Ép kiểu đối tượng `KhachHang` sang lớp `NhaCungCap` gần nhất.

### Câu 18

Khi `KhachHang`, `NhaCungCap` và `NguoiDung` đều ghi đè `LayTomTatLienHe()`, ta gọi chung qua danh sách `List<DoiTuongNguoiCoSo>` thì điều gì xảy ra?

- **A.** Cả ba đều in ra chuỗi giống hệt nhau của lớp cha.
- **B.** Mỗi đối tượng tự in ra thông tin đúng theo loại của nó.
- **C.** Chương trình báo lỗi vì một danh sách không chứa được ba lớp.
- **D.** Chỉ phần tử đầu tiên trong danh sách mới gọi được phương thức.

### Câu 19

Trong `PharmCare Pro`, xét đoạn code sau:

```csharp
ChungTuCoSo ct = new HoaDon("HD03", DateTime.Now, 1);
decimal tien = ct.TinhTongTien();
```

Vì sao câu lệnh `ct.TinhTongTien()` biên dịch được?

- **A.** Vì trình biên dịch tự đổi kiểu biến `ct` thành `HoaDon` ngầm.
- **B.** Vì `TinhTongTien()` là hàm `static` dùng chung toàn hệ thống.
- **C.** Vì mọi lớp trong C# đều mặc định có sẵn hàm `TinhTongTien()`.
- **D.** Vì lớp cha `ChungTuCoSo` đã khai báo hàm `TinhTongTien()`.

### Câu 20

Tiếp nối câu trước, nếu viết như sau thì chuyện gì xảy ra?

```csharp
ChungTuCoSo ct = new HoaDon("HD03", DateTime.Now, 1);
decimal loiNhuan = ct.TinhLoiNhuanGop();
```

Biết `TinhLoiNhuanGop()` chỉ có ở `HoaDon`, không có ở `ChungTuCoSo`.

- **A.** Chạy bình thường và trả về lợi nhuận gộp của hóa đơn.
- **B.** Tự động trả về `0m` khi không tìm thấy hàm tương ứng ở lớp cha.
- **C.** Lỗi biên dịch vì kiểu `ChungTuCoSo` không có hàm này.
- **D.** Chỉ phát sinh lỗi khi biến `ct` đang mang giá trị `null` lúc chạy.

## Phần 3 — Cross-Module LSP & Kiểm toán đa hình không is/as/cast (TV1 ↔ TV2) (Câu 21–30) `[Tiêu chí 4.4]`

### Câu 21

Trong `PharmCare Pro`, việc viết `ChungTuCoSo ct = new PhieuNhap(...)` thường được gọi là gì?

- **A.** Ghi đè phương thức (Method Overriding) ở lớp trừu tượng.
- **B.** Ép kiểu lên (Upcasting) từ lớp con về biến kiểu lớp cha.
- **C.** Nạp chồng toán tử (Operator Overloading) giữa hai lớp.
- **D.** Tách lớp (Refactoring) để giảm dung lượng tệp mã nguồn.

### Câu 22

Hàm `CapNhatGhiChu(...)` trong `ChungTuCoSo` không có `virtual` hay `abstract`; lớp `HoaDon` có thể dùng `override` cho hàm đó không?

- **A.** Không được, trình biên dịch C# sẽ báo lỗi ngay lập tức.
- **B.** Được phép nếu lớp con gắn thêm từ khóa `public` phía trước.
- **C.** Được phép nếu hàm đó trả về kiểu `string` hoặc `decimal`.
- **D.** Chỉ được phép khi lớp con nằm chung thư mục với lớp cha.

### Câu 23

Hàm kiểm toán trong `BoKiemToanChungTu` khai báo như sau:

```csharp
public BaoCaoKiemToanChungTu TaoTomTatKiemToan(IEnumerable<ChungTuCoSo> cacChungTu)
```

Nhận tham số `IEnumerable<ChungTuCoSo>` mang lại lợi ích gì?

- **A.** Buộc phân hệ bán hàng phải chuyển toàn bộ dữ liệu sang kho thuốc.
- **B.** Chỉ chấp nhận duy nhất danh sách gồm các đối tượng kiểu `HoaDon`.
- **C.** Xóa bỏ hoàn toàn sự khác biệt nghiệp vụ giữa hóa đơn và phiếu nhập.
- **D.** Nhận chung nhiều loại chứng từ con mà không cần viết hàm riêng.

### Câu 24

Xem vòng lặp trong `BoKiemToanChungTu.cs`:

```csharp
foreach (ChungTuCoSo chungTu in cacChungTu)
{
    decimal soTien = chungTu.TinhTongTien();
}
```

Khi `cacChungTu` chứa 1 `HoaDon` (TV1) và 1 `PhieuNhap` (TV2), `chungTu.TinhTongTien()` làm việc thế nào?

- **A.** Luôn gọi công thức của `HoaDon` cho mọi phần tử tiếp theo.
- **B.** Gọi đúng `TinhTongTien()` của từng loại đối tượng khi chạy.
- **C.** Gọi phương thức rỗng trong `ChungTuCoSo` nên luôn ra `0m`.
- **D.** Bắt buộc lập trình viên dùng `if` kiểm tra rồi ép kiểu trước.

### Câu 25

Theo Tiêu chí `4.4`, vì sao đa hình qua `ChungTuCoSo` giúp `BoKiemToanChungTu` giảm bớt chuỗi `if/else` hay `switch`?

- **A.** Vì đa hình cấm hoàn toàn việc sử dụng lệnh `if` trong mã nguồn C#.
- **B.** Vì trình biên dịch tự gộp mọi nhánh `else` thành một dòng duy nhất.
- **C.** Vì mỗi đối tượng tự mang hành vi riêng thay vì bên ngoài rẽ nhánh.
- **D.** Vì đa hình chỉ hoạt động khi chương trình có đúng một lớp con.

### Câu 26

Giả sử nhà thuốc thêm chứng từ mới `PhieuDieuChinhKho` kế thừa `ChungTuCoSo`. `BoKiemToanChungTu` cần sửa gì để tính tổng tiền cho loại mới này?

- **A.** Không cần sửa vòng lặp gọi `TinhTongTien()` của kiểm toán.
- **B.** Phải thêm một nhánh `else if` mới kiểm tra tên lớp vừa tạo.
- **C.** Phải copy toàn bộ lớp `BoKiemToanChungTu` thành một lớp khác.
- **D.** Phải sửa đổi mã nguồn của lớp `HoaDon` và `PhieuNhap` cũ.

### Câu 27

Nếu **không** dùng đa hình trong `BoKiemToanChungTu`, ta thường phải viết kiểu code nào?

- **A.** Viết một vòng lặp gọi thẳng hàm `chungTu.TinhTongTien()` thật ngắn gọn.
- **B.** Xóa bỏ hoàn toàn lớp cha `ChungTuCoSo` khỏi dự án dùng chung.
- **C.** Dùng hàm nạp chồng cho tất cả các kiểu số nguyên có trong C#.
- **D.** Kiểm tra `if (ct is HoaDon) ... else if (ct is PhieuNhap)`.

### Câu 28

Xét đoạn code dùng từ khóa `is` trong C#:

```csharp
ChungTuCoSo ct = new HoaDon("HD04", DateTime.Now, 1);
bool laHoaDon = ct is HoaDon;
```

Giá trị của `laHoaDon` là gì?

- **A.** `false` vì kiểu khai báo biến `ct` là `ChungTuCoSo`.
- **B.** Lỗi biên dịch vì toán tử `is` không dùng với lớp trừu tượng.
- **C.** `true` vì đối tượng thật bên trong biến `ct` là `HoaDon`.
- **D.** `null` vì phép kiểm tra chưa ép kiểu tường minh sang lớp con.

### Câu 29

So sánh cách gọi `hoaDon.TinhTongTien()` và `phieuNhap.TinhTongTien()`: cả hai đều có cùng chữ ký nhưng **khác nhau** ở đâu?

- **A.** Khác nhau ở tên hàm được gọi từ lớp `BoKiemToanChungTu`.
- **B.** Khác nhau ở phần thân công thức tính bên trong từng lớp.
- **C.** Khác nhau ở số lượng tham số mà người gọi bắt buộc phải truyền vào.
- **D.** Khác nhau ở kiểu dữ liệu trả về của mỗi phương thức đã ghi đè.

### Câu 30

Trong `HoaDon`, thuộc tính `MaLoaiChungTu` được viết như sau:

```csharp
public override string MaLoaiChungTu => "HD";
```

Khai báo này cho thấy điều gì trong C#?

- **A.** Thuộc tính cũng có thể được `override` như phương thức.
- **B.** Mọi biến cục bộ trong lớp `HoaDon` đều phải bắt đầu bằng chuỗi `"HD"`.
- **C.** Lớp con không được phép trả về hằng chuỗi trực tiếp khi ghi đè.
- **D.** Chỉ có phân hệ kho thuốc mới đọc được thuộc tính này.

## Phần 4 — Đa hình runtime, compile-time & Ghi đè lớp con (Câu 31–40) `[Tiêu chí 4.4 & 4.6]`

### Câu 31

Giả sử viết thêm hai hàm sau trong `NhaMayXuatBaoCaoFactory`:

```csharp
public IBoXuatBaoCao TaoBoXuat(string ma) { /* ... */ }
public IBoXuatBaoCao TaoBoXuat(string ma, bool nenTep) { /* ... */ }
```

Hai hàm này là ví dụ của kỹ thuật nào?

- **A.** Ghi đè phương thức (Overriding) thông qua từ khóa `virtual`.
- **B.** Đa hình lúc chạy (Runtime Polymorphism) qua lớp trừu tượng.
- **C.** Đóng gói thuộc tính (Encapsulation) trong lớp dịch vụ.
- **D.** Nạp chồng phương thức (Overloading) theo số lượng tham số.

### Câu 32

Khi thấy từ khóa `override` trong lớp `PhieuNhap`, điều gì chắc chắn đúng ở lớp cha `ChungTuCoSo`?

- **A.** Lớp cha đã khai báo thành viên đó kèm theo từ khóa `private`.
- **B.** Lớp cha khai báo thành viên đó là `virtual` hoặc `abstract`.
- **C.** Lớp cha đã khai báo thành viên đó bằng từ khóa `sealed` ở đầu.
- **D.** Lớp cha hoàn toàn chưa từng khai báo tên thành viên đó trước đây.

### Câu 33

Trong `PharmCare Pro`, **đa hình lúc biên dịch** (compile-time polymorphism) tương ứng với kỹ thuật nào?

- **A.** Ghi đè `LayTomTatLienHe()` bằng cặp `virtual` / `override`.
- **B.** Gọi `TinhTongTien()` qua danh sách `List<ChungTuCoSo>`.
- **C.** Nạp chồng `DangKy(...)` trong `NhaMayXuatBaoCaoFactory`.
- **D.** Gọi `TinhGiamGia()` qua `IChienLuocGiamGiaStrategy` lúc chạy.

### Câu 34

Trong `PharmCare Pro`, **đa hình lúc chạy** (runtime polymorphism) thể hiện rõ nhất ở trường hợp nào?

- **A.** Khai báo thêm nhiều hàm tạo khác nhau cho lớp `HoaDon`.
- **B.** Gọi thẳng `static` `BoTaoChuoiVietQrBuilder.TaoChuoi(...)`.
- **C.** Đặt trùng tên biến cục bộ `tong` ở hai dịch vụ độc lập.
- **D.** Gọi `override` trên biến lớp cha `ChungTuCoSo` khi chạy.

### Câu 35

Xem đoạn code sau:

```csharp
DoiTuongNguoiCoSo n = new NhaCungCap("NCC01", "Dược A");
```

Phát biểu nào sau đây là **đúng**?

- **A.** `n` có kiểu khai báo là `DoiTuongNguoiCoSo`, kiểu thật là `NhaCungCap`.
- **B.** `n` có kiểu khai báo là `NhaCungCap`, kiểu thật là `DoiTuongNguoiCoSo`.
- **C.** Cả kiểu khai báo lẫn kiểu thật của `n` đều là `DoiTuongNguoiCoSo`.
- **D.** Không thể tạo biến `n` vì lớp `NhaCungCap` không thuộc phân hệ kho.

### Câu 36

Xem khai báo lớp con sau (chưa viết lại `TinhTongTien()`):

```csharp
public class PhieuTam : ChungTuCoSo
{
    public override string MaLoaiChungTu => "PT";
    // Chưa override TinhTongTien(), KiemTraBatBienNghiepVu()...
}
```

Nếu `PhieuTam` không phải `abstract`, điều gì xảy ra khi biên dịch?

- **A.** Chương trình tự động gán mặc định `TinhTongTien()` trả về `0m`.
- **B.** Chương trình vẫn chạy bình thường nhưng bỏ qua chứng từ đó.
- **C.** Lỗi biên dịch vì lớp con chưa cài đặt hàm `abstract` của cha.
- **D.** Hệ thống tự động lấy công thức `TinhTongTien()` của `HoaDon`.

### Câu 37

Xem hàm `ApDungGiamGia` trong `HoaDon`:

```csharp
public decimal ApDungGiamGia(IChienLuocGiamGiaStrategy chienLuoc, KhachHang? kh)
{
    decimal tienGiam = chienLuoc.TinhGiamGia(this, kh);
    return tienGiam;
}
```

Đây có phải là một ví dụ của đa hình không?

- **A.** Không, vì `IChienLuocGiamGiaStrategy` là `interface` chứ không phải `class`.
- **B.** Có, vì `chienLuoc` có thể trỏ tới nhiều cách giảm giá khác nhau.
- **C.** Không, vì hàm này chỉ nhận vào một đối tượng khách hàng duy nhất.
- **D.** Có, vì từ khóa `decimal` cho phép tự đổi sang nhiều kiểu chuỗi.

### Câu 38

Trong `PharmCare Pro`, lớp con như `KhachHang` hay `NhaCungCap` có **bắt buộc** ghi đè `virtual LayTomTatLienHe()` của `DoiTuongNguoiCoSo` không?

- **A.** Bắt buộc, nếu thiếu thì trình biên dịch sẽ dừng báo lỗi ngay.
- **B.** Bắt buộc nếu lớp con có từ hai thuộc tính trở lên.
- **C.** Không được phép ghi đè nếu lớp cha đã có sẵn phần thân hàm.
- **D.** Không bắt buộc, lớp con có thể giữ nguyên cách làm mặc định.

### Câu 39

Đoạn code sau minh họa khái niệm nào?

```csharp
ChungTuCoSo[] ds = { hoaDon, phieuNhap, phieuDoiTra };
foreach (ChungTuCoSo ct in ds)
{
    Console.WriteLine(ct.LayTomTatSoCai().MaLoaiChungTu);
}
```

- **A.** Đa hình: một vòng lặp xử lý nhiều loại chứng từ khác nhau.
- **B.** Nạp chồng: mảng `ds` tự động đổi kiểu dữ liệu sau mỗi lần lặp qua.
- **C.** Đa kế thừa: `ChungTuCoSo` cùng lúc kế thừa cả ba lớp con ở trên.
- **D.** Che giấu dữ liệu: không cho phép đọc mã loại của chứng từ.

### Câu 40

Hàm `TaoBoXuat(string maDinhDang)` trong `NhaMayXuatBaoCaoFactory` có từ khóa `virtual`:

```csharp
public virtual IBoXuatBaoCao TaoBoXuat(string maDinhDang)
```

Ý nghĩa của từ khóa `virtual` ở đây là gì?

- **A.** Đảm bảo không lớp nào được phép kế thừa `NhaMayXuatBaoCaoFactory`.
- **B.** Tự động chuyển hàm này thành hàm không cần tạo đối tượng.
- **C.** Cho phép lớp con của nhà máy ghi đè lại cách tạo bộ xuất báo cáo.
- **D.** Ngăn chặn mọi lời gọi hàm truyền chuỗi rỗng làm tham số.

## Phần 5 — Vận dụng Đa hình, Overload & Chống sửa code cũ (Câu 41–50) `[Tiêu chí 4.4 & 4.6]`

### Câu 41

Nếu nạp chồng thêm hàm `TaoBoXuat(...)` trong `NhaMayXuatBaoCaoFactory`, ta có được đổi **kiểu trả về** của hàm không?

- **A.** Tuyệt đối không, mọi hàm nạp chồng phải cùng kiểu trả về.
- **B.** Có thể khác kiểu trả về, miễn danh sách tham số phải khác nhau.
- **C.** Chỉ được đổi kiểu trả về nếu hàm trước đó trả về kiểu `void`.
- **D.** Chỉ cần khác kiểu trả về là đủ, tham số giống nhau vẫn được.

### Câu 42

Nếu cố tình ép kiểu một đối tượng `HoaDon` đang nằm trong biến `ChungTuCoSo` sang `PhieuNhap` như sau:

```csharp
ChungTuCoSo ct = new HoaDon("HD05", DateTime.Now, 1);
PhieuNhap pn = (PhieuNhap)ct;
```

Chuyện gì xảy ra khi chạy chương trình?

- **A.** Tự động biến đổi hóa đơn thành phiếu nhập cùng mã chứng từ đó.
- **B.** Biến `pn` nhận giá trị mặc định `null` và không có ngoại lệ nào.
- **C.** Lỗi ngay lúc biên dịch vì trình biên dịch chặn mọi phép ép kiểu.
- **D.** Ném ngoại lệ `InvalidCastException` lúc chạy do sai kiểu thật.

### Câu 43

Trong `ChungTuCoSo`, vì sao `CapNhatGhiChu(...)` **không** được đánh dấu `virtual` hay `abstract`?

- **A.** Vì mọi chứng từ đều cập nhật ghi chú theo cùng một cách.
- **B.** Vì ngôn ngữ C# nghiêm cấm hàm `void` sử dụng từ khóa `virtual`.
- **C.** Vì thuộc tính ghi chú chỉ tồn tại riêng ở lớp `HoaDon` bên bán hàng.
- **D.** Vì hàm này không được phép truy cập từ bên trong lớp con.

### Câu 44

Nếu nhóm muốn **nạp chồng hàm tạo (constructor)** cho lớp `HoaDon` trong `PharmCare Pro` thì quy tắc nào đúng?

- **A.** Không, mỗi lớp chỉ được phép có duy nhất một hàm tạo.
- **B.** Có, nhưng tất cả hàm tạo phải có số tham số giống hệt nhau.
- **C.** Có, miễn các hàm tạo khác nhau về danh sách tham số truyền vào.
- **D.** Không, vì hàm tạo không có kiểu trả về để phân biệt với nhau.

### Câu 45

Trong `BoKiemToanChungTu`, khi biến `ChungTuCoSo ct = new PhieuNhap(...)` gọi hàm `override`, C# chọn hàm chạy dựa trên điều gì?

- **A.** Tên biến mà lập trình viên đặt ở phía bên trái dấu bằng.
- **B.** Kiểu thật của đối tượng được tạo bằng từ khóa `new` lúc chạy.
- **C.** Tên tệp mã nguồn `.cs` chứa dòng lệnh gọi phương thức đó.
- **D.** Thứ tự sắp xếp các tệp `class` theo bảng chữ cái trong dự án.

### Câu 46

Trong `NhaThuoc.BanHang` (TV1) và `NhaThuoc.KhoThuoc` (TV2), điều nào giúp cả hai bên dùng chung được hàm `TaoTomTatKiemToan`?

- **A.** Các chứng từ của hai bên đều kế thừa `ChungTuCoSo` và `override` hàm.
- **B.** Hai bên cùng viết lại hàm `TinhTongTien()` với tham số khác nhau.
- **C.** Mỗi bên tạo riêng một bản sao khác tên của lớp `ChungTuCoSo`.
- **D.** Mọi hàm kiểm toán đều được chuyển sang từ khóa `private static`.

### Câu 47

Nếu xóa từ khóa `override` trước `LayTomTatLienHe()` trong `KhachHang` (con của `DoiTuongNguoiCoSo`), C# thường cảnh báo gì?

- **A.** Cảnh báo lớp con thiếu hàm tạo không có tham số đầu vào.
- **B.** Cảnh báo phương thức không thể nhận tham số kiểu chuỗi.
- **C.** Cảnh báo chương trình đang dùng sai cú pháp `namespace`.
- **D.** Cảnh báo hàm lớp con đang che khuất (hide) hàm cùng tên của cha.

### Câu 48

Xét đoạn code dùng **liên kết động** với `DoiTuongNguoiCoSo`:

```csharp
DoiTuongNguoiCoSo nguoi = new NguoiDung("ND01", "an", "hash", "An", VaiTroNguoiDung.DuocSi);
string hoSo = nguoi.LayHoSoHienThi();
```

Biến `hoSo` sẽ chứa chuỗi bắt đầu bằng cụm từ nào?

- **A.** `[DoiTuongNguoiCoSo]` vì biến `nguoi` có kiểu lớp cha.
- **B.** `[KhachHang]` vì đây là lớp con đầu tiên trong hệ thống.
- **C.** `[Người dùng]` vì hàm `override` của `NguoiDung` được gọi.
- **D.** Chuỗi rỗng vì `LayHoSoHienThi()` ở lớp cha không có thân.

### Câu 49

Trong `BoKiemToanChungTu`, đâu là điểm thuận lợi rõ rệt của việc gọi `ct.LayTomTatSoCai()` đa hình so với viết `switch (loaiChungTu)`?

- **A.** Tự động loại bỏ hết lỗi mất kết nối với cơ sở dữ liệu SQL.
- **B.** Dễ thêm loại chứng từ mới mà không sửa code xử lý cũ.
- **C.** Giảm số lượng tệp mã nguồn trong toàn bộ solution xuống một.
- **D.** Giúp chương trình không cần khai báo bất kỳ biến nào nữa.

### Câu 50

Câu nào tóm tắt **chính xác và dễ hiểu nhất** về bài học Đa hình trong `PharmCare Pro`?

- **A.** Gọi qua lớp cha/interface, mỗi lớp con tự xử lý theo cách riêng.
- **B.** Gộp tất cả các lớp chứng từ thành một lớp duy nhất có rất nhiều hàm.
- **C.** Luôn dùng thật nhiều lệnh `if/else` để kiểm tra từng tên lớp con cụ thể.
- **D.** Chỉ dùng nạp chồng tham số để thay thế hoàn toàn cho mọi lớp kế thừa.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Đa hình nghĩa là "nhiều hình thái": cùng một lời gọi hàm nhưng tùy đối tượng thật mà chạy khác nhau. |
| 2 | **D** | Trong C#, lớp cha đánh dấu `virtual` để cho phép ghi đè, lớp con dùng `override` để viết lại. |
| 3 | **A** | Overloading là tạo nhiều hàm cùng tên trong cùng lớp nhưng khác số lượng, kiểu hoặc thứ tự tham số. |
| 4 | **C** | Overriding được quyết định lúc chạy (runtime) dựa vào loại đối tượng thật đang nằm trong biến. |
| 5 | **B** | Trình biên dịch chọn đúng hàm overload nhờ danh sách tham số (số lượng, kiểu hoặc thứ tự). |
| 6 | **A** | `HoaDon` kế thừa `ChungTuCoSo` nên biến kiểu lớp cha hoàn toàn có thể trỏ tới đối tượng lớp con. |
| 7 | **D** | Hàm `abstract` chưa có thân hàm, bắt buộc mỗi lớp con phải tự `override` theo đúng nghiệp vụ riêng. |
| 8 | **C** | `override TinhTongTien()` giữ nguyên chữ ký ở `HoaDon`, còn nạp chồng `DangKy(...)` phải khác tham số. |
| 9 | **A** | `virtual` cung cấp sẵn cách xử lý mặc định và mở quyền cho lớp con ghi đè nếu muốn tùy chỉnh. |
| 10 | **B** | Vì đối tượng thật là `HoaDon`, thuộc tính `override MaLoaiChungTu` trả về `"HD"`. |
| 11 | **D** | Liên kết động là cơ chế tìm đúng hàm `override` để gọi ngay lúc chạy dựa theo kiểu thật của đối tượng. |
| 12 | **C** | Ba hàm nạp chồng `DangKy(...)` được trình biên dịch chọn sẵn lúc biên dịch (liên kết tĩnh). |
| 13 | **A** | Hai hàm `DangKy` nằm chung một lớp, trùng tên nhưng khác kiểu tham số nên là Overloading. |
| 14 | **D** | Overloading giúp nơi gọi truyền đối tượng, hàm tạo `Func` hay từng thông số lẻ đều dùng chung tên `DangKy`. |
| 15 | **B** | C# không cho phép overload chỉ bằng cách đổi kiểu trả về khi danh sách tham số giống hệt nhau. |
| 16 | **C** | `ChungTuCoSo` là `abstract class` nên không thể `new` trực tiếp; chỉ `new` được các lớp con cụ thể. |
| 17 | **A** | `base.LayTomTatLienHe()` tái sử dụng phần chuỗi liên hệ chung ở lớp cha rồi nối thêm hạng và điểm. |
| 18 | **B** | Nhờ đa hình, từng đối tượng trong danh sách `DoiTuongNguoiCoSo` tự chạy đúng hàm `override` của nó. |
| 19 | **D** | Trình biên dịch kiểm tra hàm dựa theo kiểu khai báo biến (`ChungTuCoSo`), mà lớp này có `TinhTongTien()`. |
| 20 | **C** | `TinhLoiNhuanGop()` chỉ có riêng ở `HoaDon`, biến kiểu lớp cha `ChungTuCoSo` không nhìn thấy nên báo lỗi. |
| 21 | **B** | Gán đối tượng lớp con vào biến kiểu lớp cha gọi là ép kiểu lên (upcasting) và luôn an toàn. |
| 22 | **A** | C# chỉ cho phép `override` các thành viên được cha khai báo `virtual`, `abstract` hoặc đã `override`. |
| 23 | **D** | Dùng `IEnumerable<ChungTuCoSo>` giúp một hàm kiểm toán xử lý chung `HoaDon`, `PhieuNhap`, `PhieuDoiTra`... |
| 24 | **B** | Mỗi vòng lặp gọi đúng `TinhTongTien()` của đối tượng thật (`HoaDon` hoặc `PhieuNhap`) nhờ đa hình. |
| 25 | **C** | Thay vì bên ngoài tự `if/else` hỏi loại đối tượng, mỗi lớp con tự cài đặt hành vi bên trong mình. |
| 26 | **A** | Chỉ cần lớp mới kế thừa `ChungTuCoSo` và `override` đủ hàm là `BoKiemToanChungTu` dùng được ngay. |
| 27 | **D** | Không có đa hình, hàm kiểm toán buộc phải tự kiểm tra kiểu bằng `if/else` hoặc `switch` cho từng lớp. |
| 28 | **C** | Toán tử `is` kiểm tra kiểu thật lúc chạy nên ra `true`, nhưng theo Tiêu chí 4.4 không dùng `is` để rẽ nhánh thay đa hình. |
| 29 | **B** | Cùng chữ ký `TinhTongTien()` nhưng `HoaDon` tính theo giá bán và giảm giá, còn `PhieuNhap` tính giá nhập, chiết khấu và VAT. |
| 30 | **A** | Trong C#, cả phương thức lẫn thuộc tính (`property`) đều hỗ trợ `abstract` / `virtual` / `override`. |
| 31 | **D** | Hai hàm cùng tên `TaoBoXuat` khác nhau số lượng tham số (1 và 2 tham số) nên là Overloading. |
| 32 | **B** | Muốn lớp con dùng `override`, thành viên tương ứng ở lớp cha phải là `virtual`, `abstract` hoặc `override`. |
| 33 | **C** | Nạp chồng `DangKy(...)` trong `NhaMayXuatBaoCaoFactory` được chọn lúc biên dịch (đa hình tĩnh). |
| 34 | **D** | Gọi `override` qua biến lớp cha `ChungTuCoSo` được chọn lúc chạy theo đối tượng thật (đa hình động). |
| 35 | **A** | Kiểu bên trái là kiểu khai báo (`DoiTuongNguoiCoSo`), kiểu sau `new` là kiểu thật (`NhaCungCap`). |
| 36 | **C** | Mọi lớp con không phải `abstract` bắt buộc phải cài đặt hết các hàm `abstract` của lớp cha. |
| 37 | **B** | `IChienLuocGiamGiaStrategy` là một giao diện đa hình: có thể truyền nhiều chiến lược giảm giá khác nhau. |
| 38 | **D** | Với `virtual`, lớp cha đã có code mặc định nên lớp con chỉ cần `override` khi muốn hành vi khác. |
| 39 | **A** | Một mảng kiểu lớp cha `ChungTuCoSo[]` chứa nhiều chứng từ khác nhau và gọi cùng một dòng lệnh. |
| 40 | **C** | Đánh dấu `virtual` giúp lớp con của `NhaMayXuatBaoCaoFactory` có thể `override` cách tạo bộ xuất. |
| 41 | **B** | Hàm overload có thể khác kiểu trả về, miễn là danh sách tham số đầu vào phải khác nhau. |
| 42 | **D** | Đối tượng thật là `HoaDon` không phải `PhieuNhap`, nên ép kiểu tường minh sai sẽ gây `InvalidCastException`. |
| 43 | **A** | Logic cắt khoảng trắng và lưu ghi chú giống nhau cho mọi chứng từ nên không cần cho lớp con ghi đè. |
| 44 | **C** | Constructor nạp chồng rất phổ biến trong C#, chỉ cần khác nhau về danh sách tham số truyền vào. |
| 45 | **B** | Liên kết động luôn căn cứ vào kiểu thật của đối tượng được khởi tạo (`new`) khi chương trình chạy. |
| 46 | **A** | Chứng từ của cả TV1 (`NhaThuoc.BanHang`) và TV2 (`NhaThuoc.KhoThuoc`) đều kế thừa `ChungTuCoSo`. |
| 47 | **D** | Bỏ `override` trước `LayTomTatLienHe()` khiến C# cảnh báo hàm của `KhachHang` đang che khuất hàm lớp cha. |
| 48 | **C** | Lúc chạy, C# gọi `LayHoSoHienThi()` đã ghi đè ở `NguoiDung`, chuỗi bắt đầu bằng `[Người dùng]`. |
| 49 | **B** | Khi thêm chứng từ mới, ta chỉ tạo thêm lớp con kế thừa `ChungTuCoSo` mà không phải sửa `switch` cũ. |
| 50 | **A** | Tinh thần đa hình: code gọi làm việc với kiểu chung (`ChungTuCoSo`), còn từng lớp con tự lo phần riêng. |

</details>
