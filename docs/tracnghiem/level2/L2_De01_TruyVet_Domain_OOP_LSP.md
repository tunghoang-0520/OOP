# Level 2 — Đề 01: Truy vết Code `A ↔ B` về Domain, OOP, Encapsulation, LSP & Quan hệ UML

> **Ánh xạ Checklist:** `Tiêu chí 3.2, 4.1, 4.4 & Khóa 1`  
> **Phạm vi kiểm tra:** `NhaThuoc.DungChung` (`ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo`, `Thuoc`), `NhaThuoc.BanHang` (**TV1** — `HoaDon`, `PhieuDoiTra`, `KhachHang`, `BoChonChienLuocGiamGia`, `TrucSuKienNhaThuoc`), `NhaThuoc.KhoThuoc` (**TV2** — `PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `BoKiemToanChungTu`, `NhaMayXuatBaoCaoFactory`), và `docs/Diagrams/04_UML_Class_Diagram.md`.  
> **Độ khó:** Level 2 — Vận dụng & truy vết mã nguồn thật (40 câu, mỗi câu 1 đáp án đúng duy nhất).

---

## Phần 1: Truy vết Đóng gói & Bất biến trên `ThucTheCoSo`, `DoiTuongNguoiCoSo`, `Thuoc` & `KhachHang` (Câu 1–10)

### Câu 1
Xét phương thức `GanId` và `Equals` trong `ThucTheCoSo.cs`:

```csharp
public void GanId(int id)
{
    if (id <= 0)
        throw new NgoaiLeDuLieuKhongHopLe("Id gán cho thực thể phải lớn hơn 0.");
    if (Id > 0 && Id != id)
        throw new NgoaiLeQuyTacNghiepVu($"Không thể ghi đè Id hiện tại ({Id}) bằng Id mới ({id}).");
    Id = id;
}
```

Giả sử đối tượng `thuoc` đã có `thuoc.Id == 12`. Lần lượt gọi `thuoc.GanId(12)` rồi sau đó `thuoc.GanId(15)`. Kết quả thực thi nào là đúng?

- **A.** Lời gọi đầu ném `NgoaiLeQuyTacNghiepVu` do `Id > 0`; lời gọi thứ hai không được chạy tới.
- **B.** Lời gọi đầu giữ nguyên `Id = 12` không ném lỗi; lời gọi sau ném `NgoaiLeQuyTacNghiepVu`.
- **C.** Lời gọi đầu giữ nguyên `Id = 12` không ném lỗi; lời gọi sau ném `NgoaiLeDuLieuKhongHopLe`.
- **D.** Lời gọi đầu ném `NgoaiLeDuLieuKhongHopLe` do trùng `Id`; lời gọi thứ hai không được chạy tới.

### Câu 2
Cho đoạn mã so sánh định danh trong `ThucTheCoSo.cs`:

```csharp
public override bool Equals(object? obj)
{
    if (obj is not ThucTheCoSo thucTheKhac || GetType() != thucTheKhac.GetType())
        return false;
    if (ReferenceEquals(this, thucTheKhac))
        return true;
    return Id > 0 && thucTheKhac.Id > 0 && Id == thucTheKhac.Id;
}
```

Tạo hai thực thể mới chưa lưu CSDL: `var a = new Thuoc(..., id: 0)` và `var b = new Thuoc(..., id: 0)` cùng `MaThuoc`, cùng `TenThuoc`. Kết quả của `a.Equals(b)` và `a.Equals(a)` lần lượt là gì?

- **A.** `true` và `true`, vì hai đối tượng có cùng `GetType()` và cùng giá trị `Id == 0`.
- **B.** `false` và `false`, vì `Id == 0` bị nhánh `return Id > 0` chặn trước khi so sánh tham chiếu.
- **C.** `true` và `false`, vì `GetHashCode()` trả về mã băm dựa trên `GetType()` khi `Id == 0`.
- **D.** `false` và `true`, vì khi `Id == 0` chỉ cùng tham chiếu `ReferenceEquals` mới trả về `true`.

### Câu 3
Trong `DoiTuongNguoiCoSo.cs`, quy tắc kiểm tra số điện thoại được cài đặt như sau:

```csharp
private static readonly Regex MauSoDienThoai = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

private static string? KiemTraSoDienThoai(string? soDienThoai)
{
    if (string.IsNullOrWhiteSpace(soDienThoai)) return null;
    var chuoiDaCat = soDienThoai.Trim();
    var soChuSo = chuoiDaCat.Count(char.IsDigit);
    if (!MauSoDienThoai.IsMatch(chuoiDaCat) || soChuSo is < 8 or > 15)
        throw new NgoaiLeDuLieuKhongHopLe($"Số điện thoại '{chuoiDaCat}' không hợp lệ (cần 8–15 chữ số).");
    return chuoiDaCat;
}
```

Cặp đầu vào nào sau đây khiến **cả hai** chuỗi đều vượt qua `KiemTraSoDienThoai` (sau khi `Trim()`)?

- **A.** `"  090-123-4567  "` và `"+84 912 345 678"`.
- **B.** `"1234-567"` và `"+84 912 345 678"`.
- **C.** `"  090-123-4567  "` và `"+84 912 345 6789"`.
- **D.** `"(024) 3869 1234"` và `"0912345678"`.

### Câu 4
Xét phương thức `KiemTraEmail` trong `DoiTuongNguoiCoSo.cs`:

```csharp
private static string? KiemTraEmail(string? email)
{
    if (string.IsNullOrWhiteSpace(email)) return null;
    var chuoiDaCat = email.Trim();
    try
    {
        var diaChiMail = new MailAddress(chuoiDaCat);
        if (!string.Equals(diaChiMail.Address, chuoiDaCat, StringComparison.OrdinalIgnoreCase) || !chuoiDaCat.Contains('.'))
            throw new NgoaiLeDuLieuKhongHopLe($"Địa chỉ email '{chuoiDaCat}' không hợp lệ.");
        return chuoiDaCat;
    }
    catch (FormatException)
    {
        throw new NgoaiLeDuLieuKhongHopLe($"Địa chỉ email '{chuoiDaCat}' không hợp lệ.");
    }
}
```

Phát biểu nào sau đây là **SAI** khi truy vết hành vi của `KiemTraEmail`?

- **A.** Chuỗi `"   "` trả về `null` thay vì ném ngoại lệ kiểm tra định dạng.
- **B.** Chuỗi `"admin@localhost"` bị từ chối với `NgoaiLeDuLieuKhongHopLe` do thiếu ký tự `.`.
- **C.** Chuỗi `"Ten <a@b.vn>"` được chấp nhận vì `new MailAddress(...)` không ném `FormatException`.
- **D.** Chuỗi `"khong-phai-email"` gây `FormatException` nội bộ rồi được bọc thành `NgoaiLeDuLieuKhongHopLe`.

### Câu 5
Xét `Thuoc.cs`, hai phương thức cập nhật định mức tồn kho được cài đặt như sau:

```csharp
public void CapNhatDinhMucTonToiThieu(int dinhMucMoi, DateTime? thoiDiemHienTai = null)
{
    int dinhMucHopLe = KiemTraDinhMuc(dinhMucMoi);
    if (DinhMucTonToiDa.HasValue && DinhMucTonToiDa.Value <= dinhMucHopLe)
        throw new NgoaiLeDuLieuKhongHopLe("Định mức tồn kho tối đa phải lớn hơn định mức tối thiểu.");
    DinhMucTonToiThieu = dinhMucHopLe;
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Một đối tượng `Thuoc` đang có `DinhMucTonToiThieu = 10`, `DinhMucTonToiDa = 50`. Hành động nào sau đây **KHÔNG** ném ngoại lệ?

- **A.** Gọi `CapNhatDinhMucTonToiThieu(0)` rồi `CapNhatDinhMucTonToiDa(null)`.
- **B.** Gọi `CapNhatDinhMucTonToiThieu(50)` để đặt bằng đúng mức tối đa hiện tại.
- **C.** Gọi `CapNhatDinhMucTonToiDa(10)` để siết tồn tối đa bằng đúng mức tối thiểu.
- **D.** Gọi `CapNhatDinhMucTonToiDa(0)` để tạm tắt giới hạn tồn tối đa của thuốc.

### Câu 6
Trong `Thuoc.CapNhatThongTin(...)`:

```csharp
if (maVach is not null)
    MaVach = ChuanHoaMaVach(maVach);
if (dieuKienBaoQuan is not null)
    DieuKienBaoQuan = string.IsNullOrWhiteSpace(dieuKienBaoQuan) ? "Thường" : dieuKienBaoQuan.Trim();
if (duocPhepDoiTra.HasValue)
    DuocPhepDoiTra = duocPhepDoiTra.Value;
```

Một `Thuoc` đang có `MaVach = "893456"`, `DieuKienBaoQuan = "Lạnh 2-8°C"`, `DuocPhepDoiTra = false`. Sau khi gọi `CapNhatThongTin("Paracetamol", "Paracetamol", "Viên", maVach: "   ", dieuKienBaoQuan: "   ", duocPhepDoiTra: null)`, bộ ba giá trị mới lần lượt là gì?

- **A.** `MaVach = "893456"`, `DieuKienBaoQuan = "Lạnh 2-8°C"`, `DuocPhepDoiTra = false`.
- **B.** `MaVach = null`, `DieuKienBaoQuan = "Thường"`, `DuocPhepDoiTra = false`.
- **C.** `MaVach = null`, `DieuKienBaoQuan = null`, `DuocPhepDoiTra = true`.
- **D.** `MaVach = "893456"`, `DieuKienBaoQuan = "Thường"`, `DuocPhepDoiTra = true`.

### Câu 7
Tại sao `ChungTuCoSo`, `DoiTuongNguoiCoSo` dùng `protected set` trong khi các lớp con `sealed` (`HoaDon`, `PhieuNhap`, `Thuoc`, `KhachHang`) lại dùng `private set`?

- **A.** Vì C# buộc các lớp `sealed` phải khai báo `private set` cho mọi thuộc tính kế thừa từ lớp cha.
- **B.** Vì `protected set` cho phép Controller WebApi sửa trực tiếp `TrangThai` mà không cần gọi hàm miền.
- **C.** Vì `private set` cho phép Repository ở `NhaThuoc.HaTang` gán thẳng property qua cú pháp gán thường.
- **D.** Vì `protected set` để lớp con chuyển trạng thái, còn `private set` khóa ghi ngoài lớp `sealed`.

### Câu 8
Xét constructor và phương thức quy đổi điểm của `KhachHang.cs` (**TV1**):

```csharp
public static int TinhDiemTuSoTien(decimal soTienThanhToan, decimal? soTienTrenMotDiem = null)
{
    if (soTienThanhToan < 0m)
        throw new NgoaiLeDuLieuKhongHopLe("Số tiền thanh toán để tích điểm không được âm.");
    decimal mucHieuLuc = soTienTrenMotDiem is > 0m ? soTienTrenMotDiem.Value : SoTienTrenMotDiem;
    return (int)decimal.Floor(soTienThanhToan / mucHieuLuc);
}
```

Khách hàng khởi tạo với `diemTichLuy: 99` (mặc định `hangKhachHang: null`). Lần lượt gọi `kh.TichDiem(19_999m)` rồi `kh.TruDiem(150)`. Giá trị `(DiemTichLuy, HangKhachHang)` sau mỗi bước là gì?

- **A.** Sau `TichDiem`: `(101, Bac)`; sau `TruDiem`: `(0, CoBan)`.
- **B.** Sau `TichDiem`: `(100, Bac)`; sau `TruDiem`: ném `NgoaiLeQuyTacNghiepVu` vì trừ âm.
- **C.** Sau `TichDiem`: `(100, Bac)`; sau `TruDiem`: `(0, CoBan)`.
- **D.** Sau `TichDiem`: `(99, CoBan)`; sau `TruDiem`: `(0, CoBan)`.

### Câu 9
Quan sát cách `KhachHang` thiết lập bất biến giữa `DiemTichLuy` và `HangKhachHang` khi khởi tạo:

```csharp
HangKhachHang hangMongDoi = TinhHang(diemTichLuy);
if (hangKhachHang.HasValue)
{
    if (!Enum.IsDefined(typeof(HangKhachHang), hangKhachHang.Value))
        throw new NgoaiLeDuLieuKhongHopLe($"Hạng thành viên '{hangKhachHang.Value}' không hợp lệ.");
    if (hangKhachHang.Value != hangMongDoi)
        throw new NgoaiLeDuLieuKhongHopLe(
            $"Hạng thành viên ({hangKhachHang.Value}) không khớp điểm tích lũy ({diemTichLuy} điểm -> {hangMongDoi}) (BR10).");
}
HangKhachHang = hangMongDoi;
```

Kết quả nào xảy ra khi gọi `new KhachHang("KH01", "An", diemTichLuy: 500, hangKhachHang: HangKhachHang.Bac)`?

- **A.** Tự động nâng `HangKhachHang` lên `HangKhachHang.Vang` để đồng bộ với mốc `500` điểm tích lũy.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` vì `500` điểm ứng với hạng `Vang` chứ không phải `Bac`.
- **C.** Ném `NgoaiLeQuyTacNghiepVu` do vi phạm quy tắc thăng hạng tự động BR10 khi khởi tạo đối tượng.
- **D.** Giữ nguyên `HangKhachHang = Bac` và chỉ tính lại hạng ở lần gọi `TichDiem` tiếp theo sau đó.

### Câu 10
So sánh cách xử lý dấu thời gian và email khi gọi `KhachHang.CapNhatHoSo(...)` và `KhachHang.TruDiem(0)`:

```csharp
public void CapNhatHoSo(string hoTen, string? soDienThoai, string? diaChi, ..., DateTime? thoiDiemHienTai = null)
{
    CapNhatThongTinLienHe(hoTen, soDienThoai, Email, diaChi, thoiDiemHienTai);
    ...
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Phát biểu nào sau đây đúng nhất khi đối chiếu `KhachHang.cs` với `DoiTuongNguoiCoSo.cs`?

- **A.** `CapNhatHoSo` giữ lại `Email` hiện có qua lớp cha, còn `TruDiem(0)` thoát sớm không gọi `DanhDauCapNhat`.
- **B.** `CapNhatHoSo` luôn ghi đè `Email` thành `null`, còn `TruDiem(0)` vẫn gọi `DanhDauCapNhat` để ghi nhật ký kiểm toán.
- **C.** `CapNhatHoSo` giữ lại `Email` hiện có, còn `TruDiem(0)` ném `NgoaiLeDuLieuKhongHopLe` vì số điểm trừ phải lớn hơn 0.
- **D.** `CapNhatHoSo` bỏ qua `KiemTraSoDienThoai` ở lớp cha, còn `TruDiem(0)` luôn tính lại `HangKhachHang` và ngày cập nhật.

---

## Phần 2: Truy vết Nghiệp vụ, Composition & State Guard trên 5 Chứng từ `ChungTuCoSo` (Câu 11–22)

### Câu 11
Trong `HoaDon.cs` (**TV1**), xét `TinhLaiTaiChinh()` được gọi sau `ThemDongChiTiet` và `XoaDongChiTiet`:

```csharp
private void TinhLaiTaiChinh()
{
    decimal tamTinh = 0m;
    foreach (ChiTietHoaDon dong in _danhSachChiTiet)
        tamTinh += dong.ThanhTien;
    TamTinh = tamTinh;
    if (SoTienGiam > TamTinh)
    {
        SoTienGiam = 0m;
        MaChienLuocGiamGia = MaChienLuocGiamGiaMacDinh;
    }
    TongThanhToan = TamTinh - SoTienGiam;
}
```

Hóa đơn nháp có 2 dòng: Lô 1 (`100_000đ`) và Lô 2 (`40_000đ`). Dược sĩ gọi `ApDungSoTienGiam(60_000m, "PROMO_TET")`, sau đó gọi `XoaDongChiTiet(idLo1)`. Trạng thái `(TamTinh, SoTienGiam, MaChienLuocGiamGia, TongThanhToan)` sau khi xóa Lô 1 là gì?

- **A.** `(40_000m, 40_000m, "PROMO_TET", 0m)`.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` vì `SoTienGiam` vượt `TamTinh` sau khi xóa dòng.
- **C.** `(40_000m, 60_000m, "PROMO_TET", -20_000m)`.
- **D.** `(40_000m, 0m, "NONE", 40_000m)`.

### Câu 12
So sánh `HoaDon.NapDongChiTietDaCo(dong)` với `PhieuDoiTra.NapDongChiTietDaCo(dong)` khi Repository tái dựng đối tượng từ CSDL:

```csharp
// Trong HoaDon.cs:
public void NapDongChiTietDaCo(ChiTietHoaDon dong)
{
    ArgumentNullException.ThrowIfNull(dong);
    if (_danhSachChiTiet.Any(d => d.IdLoThuoc == dong.IdLoThuoc))
        throw new NgoaiLeQuyTacNghiepVu(...);
    _danhSachChiTiet.Add(dong);
}
```

```csharp
// Trong PhieuDoiTra.cs:
_danhSachChiTiet.Add(dong);
if (!_coTongTienHoanBanDau)
{
    TinhLaiTong();
}
```

Nhận định nào sau đây mô tả đúng sự khác biệt hành vi giữa hai phương thức khi chứng từ đang ở trạng thái `HoanTat`?

- **A.** Cả hai đều chặn thêm dòng mới bằng `DamBaoTrangThai(TrangThaiChungTu.Nhap)` nên không thể nạp chứng từ `HoanTat`.
- **B.** `HoaDon` tự động ghi đè `TamTinh` theo tổng các dòng nạp vào, còn `PhieuDoiTra` giữ nguyên `TongTienHoan` ban đầu.
- **C.** `HoaDon` không gọi `TinhLaiTaiChinh()`, còn `PhieuDoiTra` gọi `TinhLaiTong()` khi `tongTienHoan == 0m`.
- **D.** `HoaDon` cho phép trùng `IdLoThuoc` khi hydrate từ CSDL, còn `PhieuDoiTra` ném `NgoaiLeDuLieuKhongHopLe` nếu bị trùng.

### Câu 13
Xét đoạn kiểm tra trong `HoaDon.Huy(...)` (BR09):

```csharp
if (TrangThai == TrangThaiChungTu.DaHuy)
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(...);
if (thoiDiemHuy < NgayLap)
    throw new NgoaiLeDuLieuKhongHopLe(...);
if (TrangThai == TrangThaiChungTu.HoanTat)
{
    if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
        throw new NgoaiLeKhongCoQuyenTruyCap(...);
    if (khoangThoiGian > TimeSpan.FromHours(gioiHanGio))
        throw new NgoaiLeQuyTacNghiepVu(...);
}
else if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien && vaiTroThucHien != VaiTroNguoiDung.DuocSi)
    throw new NgoaiLeKhongCoQuyenTruyCap(...);
```

Một `HoaDon` đang ở trạng thái `DaHuy`. Một người dùng vai trò `ThuKho` gọi `hoaDon.Huy(ThuKho, 3, ngaySau, "Nhập nhầm")`. Ngoại lệ nào được ném ra?

- **A.** `NgoaiLeChuyenTrangThaiKhongHopLe`, do nhánh `DaHuy` chạy trước phần phân quyền vai trò.
- **B.** `NgoaiLeKhongCoQuyenTruyCap`, vì `ThuKho` không được phép hủy bất kỳ hóa đơn nào trong toàn hệ thống.
- **C.** `NgoaiLeQuyTacNghiepVu`, vì mọi hóa đơn đã thanh toán hoặc đã hủy đều chặn hủy lần hai theo BR09.
- **D.** `NgoaiLeDuLieuKhongHopLe`, vì `ThuKho` không phải là người lập hóa đơn bán thuốc gốc tại quầy POS.

### Câu 14
Đối chiếu `HoaDon.Huy(...)` với `PhieuDoiTra.Huy(...)` (**TV1**) ở hai kịch bản:
- Kịch bản 1: Chứng từ ở trạng thái `Nhap`, người gọi có vai trò `DuocSi`.
- Kịch bản 2: Chứng từ đã ở trạng thái `DaHuy`, người gọi có vai trò `DuocSi`.

Cặp kết quả nào đúng cho **`PhieuDoiTra.Huy(...)`**?

- **A.** Kịch bản 1: chuyển sang `DaHuy`; Kịch bản 2: ném `NgoaiLeChuyenTrangThaiKhongHopLe`.
- **B.** Kịch bản 1: chuyển sang `DaHuy`; Kịch bản 2: ném `NgoaiLeKhongCoQuyenTruyCap`.
- **C.** Kịch bản 1: ném `NgoaiLeKhongCoQuyenTruyCap`; Kịch bản 2: ném `NgoaiLeChuyenTrangThaiKhongHopLe`.
- **D.** Kịch bản 1: ném `NgoaiLeKhongCoQuyenTruyCap`; Kịch bản 2: ném `NgoaiLeKhongCoQuyenTruyCap`.

### Câu 15
Xét phương thức kiểm tra hạn trả hàng (BR15) trong `PhieuDoiTra.cs`:

```csharp
public void DamBaoTrongThoiHanDoiTra(DateTime ngayLapHoaDonGoc, int? soNgayDoiTraToiDa = null)
{
    if (NgayLap.Date < ngayLapHoaDonGoc.Date)
        throw new NgoaiLeQuyTacNghiepVu(...);
    int gioiHanNgay = soNgayDoiTraToiDa is > 0 ? soNgayDoiTraToiDa.Value : SoNgayDoiTraToiDa;
    int soNgayDaQua = (NgayLap.Date - ngayLapHoaDonGoc.Date).Days;
    if (soNgayDaQua > gioiHanNgay)
        throw new NgoaiLeQuyTacNghiepVu(...);
}
```

Hóa đơn gốc lập lúc `01/05/2026 08:00`. Phiếu đổi trả lập lúc `08/05/2026 23:30` (với `soNgayDoiTraToiDa = null`). Kết quả của `DamBaoTrongThoiHanDoiTra` là gì?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` vì tổng thời gian thực tế là 7 ngày 15 giờ 30 phút (vượt quá 168 giờ cho phép).
- **B.** Không ném lỗi vì `(NgayLap.Date - ngayLapHoaDonGoc.Date).Days == 7`, chưa vượt quá `SoNgayDoiTraToiDa`.
- **C.** Ném `NgoaiLeDuLieuKhongHopLe` vì chỉ cho phép đổi trả trong phạm vi 7 ngày không tính ngày lập cuối.
- **D.** Không ném lỗi vì khi `soNgayDoiTraToiDa == null`, hàm bỏ qua hoàn toàn bước kiểm tra giới hạn ngày trả.

### Câu 16
Xét đoạn tính tiền và bảo vệ bất biến trên `HoaDon.HoanTat(...)`:

```csharp
public void HoanTat(int diemThuong = 0, DateTime? thoiDiemHienTai = null)
{
    DamBaoTrangThai(TrangThaiChungTu.Nhap, "hoàn tất thanh toán hóa đơn");
    KiemTraBatBienNghiepVu();
    if (diemThuong < 0)
        throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy cộng cho hóa đơn không được âm.");
    if (!IdKhachHang.HasValue && diemThuong > 0)
        throw new NgoaiLeQuyTacNghiepVu("Không thể ghi nhận điểm tích lũy cho hóa đơn khách vãng lai chưa gắn khách hàng.");
    DiemTichLuyNhanDuoc = diemThuong;
    TrangThai = TrangThaiChungTu.HoanTat;
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Một `HoaDon` hợp lệ cho khách vãng lai (`IdKhachHang == null`) đã có 1 dòng chi tiết `50_000đ`. Nếu gọi `hoaDon.HoanTat(diemThuong: 5)`, điều gì xảy ra?

- **A.** Tự động đặt `DiemTichLuyNhanDuoc = 0` và chuyển `TrangThai = TrangThaiChungTu.HoanTat`.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` vì hóa đơn khách vãng lai không được phép nhận điểm thưởng.
- **C.** Ném `NgoaiLeQuyTacNghiepVu` và giữ nguyên `TrangThai = TrangThaiChungTu.Nhap`.
- **D.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` vì thiếu tham chiếu khách hàng khi hoàn tất chứng từ.

### Câu 17
Xét điều kiện kiểm tra trùng dòng chi tiết trong `PhieuNhap.ThemDongChiTiet(...)` (**TV2**) so với `HoaDon.ThemDongChiTiet(...)` (**TV1**):

```csharp
// Trong PhieuNhap.cs:
if (_danhSachChiTiet.Any(dong => dong.IdThuoc == chiTiet.IdThuoc
    && string.Equals(dong.SoLo, chiTiet.SoLo, StringComparison.OrdinalIgnoreCase)))
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Khẳng định nào sau đây là đúng?

- **A.** `PhieuNhap` chặn trùng theo `(IdThuoc, SoLo)` không phân biệt hoa thường; `HoaDon` chặn theo `IdLoThuoc`.
- **B.** `PhieuNhap` chặn trùng theo `SoLo` duy nhất trên toàn phiếu; `HoaDon` chặn trùng theo cặp `(IdThuoc, IdLoThuoc)`.
- **C.** `PhieuNhap` chặn trùng phân biệt hoa thường `Ordinal`; `HoaDon` tự động gộp số lượng khi trùng mã `IdLoThuoc`.
- **D.** `PhieuNhap` cho phép cùng `(IdThuoc, SoLo)` khác đơn giá nhập; `HoaDon` cấm bán hai lô khác nhau cùng `IdThuoc`.

### Câu 18
Trong `PhieuNhap.cs`, xét hai thời điểm kiểm tra hạn dùng tối thiểu 30 ngày (`ChiTietPhieuNhap.SoNgayHanDungToiThieuKhiNhap = 30`):

```csharp
// Khi ThemDongChiTiet:
chiTiet.KiemTraHanDungKhiNhap(NgayLap);

// Khi DuyetPhieu:
DateTime ngayDuyet = thoiDiemHienTai ?? DateTime.Now;
foreach (var dong in _danhSachChiTiet)
    dong.KiemTraHanDungKhiNhap(ngayDuyet);
```

Lô thuốc có `HanSuDung = 15/06/2026`. Phiếu nhập có `NgayLap = 10/05/2026` (cách 36 ngày), được lưu nháp thành công. Đến `20/05/2026` (cách 26 ngày), quản lý gọi `DuyetPhieu(new DateTime(2026, 5, 20))`. Điều gì xảy ra?

- **A.** Duyệt thành công vì `KiemTraBatBienNghiepVu()` đã kiểm tra hạn dùng theo `NgayLap` và đạt 36 ngày.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` giữ nguyên `TrangThai = Nhap`, do tại ngày duyệt chỉ còn 26 ngày.
- **C.** Duyệt thành công nhưng tự động gán `TrangThai = TrangThaiLoThuoc.CanHan` cho các `LoThuoc` mới sinh.
- **D.** Ném `NgoaiLeDuLieuKhongHopLe` vì ngày duyệt phiếu lớn hơn ngày lập phiếu nhập kho ban đầu.

### Câu 19
Truy vết cách `PhieuNhap.TinhTongTien()` tính VAT và chiết khấu:

```csharp
public override decimal TinhTongTien()
{
    decimal tamTinh = TinhTamTinh();
    decimal sauChietKhau = Math.Max(0m, tamTinh - SoTienChietKhau);
    decimal tienVatHieuLuc = PhanTramVat > 0m
        ? Math.Round(sauChietKhau * (PhanTramVat / 100m), 0, MidpointRounding.AwayFromZero)
        : SoTienVat;
    return Math.Round(sauChietKhau + tienVatHieuLuc, 0, MidpointRounding.AwayFromZero);
}
```

Phiếu nhập có `TamTinh = 1_000_000m`, `SoTienChietKhau = 100_000m`, `PhanTramVat = 10m`, `SoTienVat = 50_000m` (truyền cũ từ constructor), `SoTienDaThanhToan = 200_000m`. Cặp `(TinhTongTien(), SoTienTangCongNo)` là bao nhiêu?

- **A.** `(950_000m, 750_000m)`.
- **B.** `(1_000_000m, 800_000m)`.
- **C.** `(1_050_000m, 850_000m)`.
- **D.** `(990_000m, 790_000m)`.

### Câu 20
Xét quy tắc duyệt phiếu trong `PhieuXuatHuy.cs` (**TV2** — BR04):

```csharp
public void DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai = null)
{
    DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt xuất hủy");
    if (idNguoiDuyet <= 0)
        throw new NgoaiLeDuLieuKhongHopLe("Mã người duyệt xuất hủy phải lớn hơn 0.");
    if (idNguoiDuyet == IdNguoiLap)
        throw new NgoaiLeQuyTacNghiepVu("Người lập phiếu xuất hủy không được tự duyệt phiếu của chính mình (BR04).");
    KiemTraBatBienNghiepVu();
    IdNguoiDuyet = idNguoiDuyet;
    ThoiDiemDuyet = thoiDiemHienTai ?? DateTime.Now;
    TrangThai = TrangThaiChungTu.HoanTat;
    DanhDauCapNhat(thoiDiemHienTai);
}
```

Kết quả nào xảy ra nếu Quản trị viên có `Id = 5` tự lập một phiếu xuất hủy (`IdNguoiLap = 5`) chưa thêm dòng chi tiết nào, rồi gọi `DuyetPhieu(5)`?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` về việc phiếu xuất hủy phải có ít nhất một lô thuốc chi tiết.
- **B.** Duyệt thành công vì vai trò Quản trị viên được phép tự duyệt phiếu xuất hủy do chính mình lập.
- **C.** Ném `NgoaiLeQuyTacNghiepVu` về tách bạch nhiệm vụ (BR04) trước khi kiểm tra danh sách lô rỗng.
- **D.** Ném `NgoaiLeKhongCoQuyenTruyCap` vì người duyệt không được trùng với người lập phiếu xuất hủy.

### Câu 21
So sánh quy tắc hủy chứng từ ở trạng thái `HoanTat` giữa `PhieuNhap.HuyPhieu(...)` và `PhieuXuatHuy.HuyPhieu(...)`:

- **A.** Cả `PhieuNhap` và `PhieuXuatHuy` đều cấm hủy hoàn toàn ngay khi đã chuyển sang `TrangThaiChungTu.HoanTat`.
- **B.** `PhieuNhap` cho hủy `HoanTat` nếu `coLoDaSuDung == false`; `PhieuXuatHuy` chỉ cho hủy khi `TrangThai == Nhap`.
- **C.** `PhieuXuatHuy` cho hủy `HoanTat` trong vòng 24 giờ bởi Admin; `PhieuNhap` chỉ cho hủy khi `TrangThai == Nhap`.
- **D.** Cả `PhieuNhap` và `PhieuXuatHuy` đều cho phép hủy `HoanTat` nếu mã chứng từ không bắt đầu bằng `"PXH-RT-"`.

### Câu 22
Xét `PhieuThanhToanCongNo.cs` (**TV2** — BR13), đặc biệt là hai phương thức `HoanTat(...)` và `HuyPhieu(...)`:

```csharp
// Trong HuyPhieu:
if (TrangThai == TrangThaiChungTu.HoanTat)
{
    if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
        throw new NgoaiLeKhongCoQuyenTruyCap(...);
    if (thoiDiemHuy < NgayThanhToan)
        throw new NgoaiLeQuyTacNghiepVu("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
    ...
}
```

So với `HoaDon.Huy(...)` và `PhieuDoiTra.Huy(...)`, điểm khác biệt **tinh vi** nào sau đây là đúng?

- **A.** `HuyPhieu` ném `NgoaiLeQuyTacNghiepVu` nếu `thoiDiemHuy < NgayThanhToan` khi `HoanTat`, không chặn vai trò ở `Nhap`.
- **B.** `HuyPhieu` cho phép hủy hai lần liên tiếp nếu tham số `lyDo` mới khác với chuỗi `LyDoHuy` cũ đã lưu trên phiếu.
- **C.** Lớp chứa `List<ChiTietPhieuThanhToan>` nên `LayTomTatSoCai()` trả về số dòng động theo số phiếu nhập được gán.
- **D.** `HoanTat` cho phép chi vượt công nợ hiện tại của nhà cung cấp khi `PhuongThucThanhToan == ChuyenKhoan`.

---

## Phần 3: Đa hình Cross-Module LSP & `BoKiemToanChungTu` (Câu 23–30)

### Câu 23
Xét vòng lặp cốt lõi trong `BoKiemToanChungTu.cs` (**TV2**):

```csharp
foreach (ChungTuCoSo chungTu in cacChungTu)
{
    ArgumentNullException.ThrowIfNull(chungTu);

    if (chungTu.TrangThai == TrangThaiChungTu.HoanTat)
    {
        chungTu.KiemTraBatBienNghiepVu();
    }

    TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
    decimal soTien = chungTu.TinhTongTien();
    ...
}
```

Giả sử truyền vào một `PhieuNhap` ở trạng thái `TrangThaiChungTu.Nhap` chưa có dòng chi tiết nào (`DanhSachChiTiet.Count == 0`) và một `HoaDon` ở trạng thái `TrangThaiChungTu.HoanTat` có 1 dòng chi tiết hợp lệ. Kết quả của `TaoTomTatKiemToan(...)` là gì?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` vì `PhieuNhap` rỗng dòng chi tiết làm vi phạm phương thức `KiemTraBatBienNghiepVu()`.
- **B.** Bỏ qua hoàn toàn `PhieuNhap` nháp khỏi `DanhSachTomTat` và trả về tổng số `TongSoChungTu == 1`.
- **C.** Trả về `TongSoChungTu == 2`, `SoNhap == 1`, `SoHoanTat == 1`, và chỉ kiểm tra bất biến trên `HoaDon`.
- **D.** Trả về `TongSoChungTu == 2`, nhưng từ điển `PhanBoTheoLoai` không chứa khóa `"PN"` do chưa hoàn tất.

### Câu 24
Trong `BoKiemToanChungTu.TaoTomTatKiemToan(...)`, xét cách tổng hợp tiền theo loại chứng từ:

```csharp
decimal phanHoanTat = 0m;
switch (tomTat.TrangThai)
{
    case TrangThaiChungTu.HoanTat:
        soHoanTat++;
        tongTienHoanTat += soTien;
        phanHoanTat = soTien;
        break;
    case TrangThaiChungTu.Nhap: soNhap++; break;
    case TrangThaiChungTu.DaHuy: soDaHuy++; break;
}
if (nhomTheoLoai.TryGetValue(tomTat.MaLoaiChungTu, out var hienTai))
    nhomTheoLoai[tomTat.MaLoaiChungTu] = (hienTai.SoLuong + 1, hienTai.TongTien + soTien, hienTai.HoanTat + phanHoanTat);
```

Danh sách đầu vào gồm 3 `HoaDon`: `HD01` (`HoanTat`, `100_000m`), `HD02` (`Nhap`, `200_000m`), `HD03` (`DaHuy`, `50_000m`). Bộ giá trị `(BaoCao.TongTienHoanTat, PhanBo["HD"].SoLuong, PhanBo["HD"].TongTien, PhanBo["HD"].TongTienHoanTat)` là gì?

- **A.** `(100_000m, 1, 100_000m, 100_000m)`.
- **B.** `(300_000m, 3, 350_000m, 300_000m)`.
- **C.** `(100_000m, 2, 300_000m, 100_000m)`.
- **D.** `(100_000m, 3, 350_000m, 100_000m)`.

### Câu 25
Xét chuỗi mã loại chứng từ `MaLoaiChungTu` của cả 5 lớp con `ChungTuCoSo` khi `BoKiemToanChungTu` sắp xếp `PhanBoTheoLoai` theo `OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)`. Thứ tự đúng là gì?

- **A.** `"HD"`, `"PCN"`, `"PN"`, `"PXH"`, `"RETURN"`.
- **B.** `"HD"`, `"PCN"`, `"PDT"`, `"PN"`, `"PXH"`.
- **C.** `"HD"`, `"PCHI"`, `"PN"`, `"PXH"`, `"RETURN"`.
- **D.** `"HD"`, `"PN"`, `"PCN"`, `"PXH"`, `"TRA"`.

### Câu 26
Vì sao `BoKiemToanChungTu` (nằm trong **`NhaThuoc.KhoThuoc` — TV2**) được xem là bằng chứng chuẩn mực cho **Cross-Module LSP**?

- **A.** Vì `BoKiemToanChungTu` kiểm tra `if (chungTu is HoaDon hd)` và `else if (chungTu is PhieuNhap pn)` đầy đủ cho mọi phân hệ.
- **B.** Vì nó chỉ nhận `IEnumerable<ChungTuCoSo>` từ `NhaThuoc.DungChung` và gọi đa hình mà không dùng `is`, `as` hay ép kiểu.
- **C.** Vì nó tiêm trực tiếp `ThanhToanFacade` và `DichVuDoiTra` của TV1 vào constructor để đọc dữ liệu hóa đơn.
- **D.** Vì mọi lớp con của `ChungTuCoSo` đều ném `NotImplementedException` nếu gọi trực tiếp `TinhTongTien()` qua biến lớp cha.

### Câu 27
Giả sử một thành viên viết thêm lớp `PhieuDieuChinhGia : ChungTuCoSo` nhưng trong `KiemTraBatBienNghiepVu()` lại ném ngoại lệ khi `MaLoaiChungTu == "DCG"`, và trong `TinhTongTien()` luôn trả về `0m` thay vì giá trị chênh lệch. Khi truyền vào `BoKiemToanChungTu`, nguyên lý SOLID nào bị phá vỡ trực tiếp và hậu quả cụ thể là gì?

- **A.** Vi phạm ISP; `BoKiemToanChungTu` không thể biên dịch do lớp cha thiếu phương thức `KiemTraDieuChinh()`.
- **B.** Vi phạm OCP; `BoKiemToanChungTu` buộc phải sửa lại nhánh `switch (tomTat.TrangThai)` để hỗ trợ mã `"DCG"`.
- **C.** Vi phạm LSP; chứng từ `HoanTat` hợp lệ không thay thế an toàn được cho `ChungTuCoSo` khi kiểm toán.
- **D.** Vi phạm DIP; `BoKiemToanChungTu` bị buộc phải tham chiếu ngược trực tiếp sang assembly `NhaThuoc.HaTang`.

### Câu 28
Xét cây kế thừa LSP thứ hai — `DoiTuongNguoiCoSo` (`NguoiDung` ở **Shared**, `NhaCungCap` ở **TV2**, `KhachHang` ở **TV1**). Phương thức nào là `abstract` và phương thức nào là `virtual` (đều được 3 lớp con override nối tiếp `base`)?

- **A.** `LayHoSoHienThi()` là `virtual`; `LayTomTatLienHe()` là `abstract`.
- **B.** Cả `LayHoSoHienThi()` và `LayTomTatLienHe()` đều là `abstract`.
- **C.** Cả `LayHoSoHienThi()` và `LayTomTatLienHe()` đều là `virtual` có cài đặt mặc định.
- **D.** `LayHoSoHienThi()` là `abstract`; `LayTomTatLienHe()` là `virtual`.

### Câu 29
Trong `PhieuXuatHuy.cs`, thuộc tính `TuPhieuDoiTraHangLoi` được cài đặt như sau:

```csharp
public const string TienToTuPhieuDoiTra = "PXH-RT-";
public bool TuPhieuDoiTraHangLoi =>
    MaPhieuXuatHuy.StartsWith(TienToTuPhieuDoiTra, StringComparison.OrdinalIgnoreCase);
```

Khi `BoKiemToanChungTu` xử lý một `PhieuXuatHuy` có mã `"pxh-rt-20260501-01"` ở trạng thái `HoanTat`, thuộc tính `TuPhieuDoiTraHangLoi` và `MaLoaiChungTu` trả về lần lượt là gì, và nó có ép kiểu trong `BoKiemToanChungTu` không?

- **A.** `true`, `"PXH"`, và `BoKiemToanChungTu` hoàn toàn không ép kiểu hay kiểm tra tiền tố `"PXH-RT-"`.
- **B.** `false`, `"PXH"`, vì mã phiếu viết thường nên không khớp tiền tố `"PXH-RT-"`.
- **C.** `true`, `"PXH-RT"`, để `BoKiemToanChungTu` tách riêng nhóm xuất hủy từ đổi trả hàng lỗi.
- **D.** `true`, `"PXH"`, và `BoKiemToanChungTu` dùng `is PhieuXuatHuy` để bỏ qua không cộng tiền thiệt hại.

### Câu 30
Xét đoạn mã kiểm toán đa hình trên `ChiTietHoaDon` và `ChiTietPhieuXuatHuy`:

```csharp
// ChiTietHoaDon.cs:
if (giaVonLichSu < 0m)
    throw new NgoaiLeDuLieuKhongHopLe("Đơn giá vốn lịch sử không được âm (BR08).");

// ChiTietPhieuXuatHuy.cs:
if (giaVonLichSu <= 0m)
    throw new NgoaiLeDuLieuKhongHopLe("Đơn giá vốn lịch sử của lô hủy phải lớn hơn 0.");
```

Một lô thuốc hàng mẫu khuyến mãi có giá vốn bằng `0m`. Kết luận nào sau đây là đúng khi tạo dòng chi tiết với `giaVonLichSu: 0m`?

- **A.** Cả `ChiTietHoaDon` và `ChiTietPhieuXuatHuy` đều từ chối `giaVonLichSu == 0m` với `NgoaiLeDuLieuKhongHopLe`.
- **B.** `ChiTietHoaDon` chấp nhận `0m`, còn `ChiTietPhieuXuatHuy` ném `NgoaiLeDuLieuKhongHopLe` do ràng buộc `<= 0m`.
- **C.** `ChiTietPhieuXuatHuy` chấp nhận `0m`, còn `ChiTietHoaDon` ném `NgoaiLeDuLieuKhongHopLe` do ràng buộc `<= 0m`.
- **D.** Cả `ChiTietHoaDon` và `ChiTietPhieuXuatHuy` đều chấp nhận `0m` nhưng ném lỗi nếu gọi `TinhTongTien()`.

---

## Phần 4: Phân biệt 6 Quan hệ UML & Đối chiếu `04_UML_Class_Diagram.md` với Mã C# Thật (Câu 31–40)

### Câu 31
Đối chiếu `04_UML_Class_Diagram.md` với khai báo trong `HoaDon.cs` (`public int? IdKhachHang { get; private set; }`):

```mermaid
KhachHang "0..1" --> "*" HoaDon : mua hang
HoaDon "1" *-- "1..*" ChiTietHoaDon : gom dong hoa don
```

Vì sao `KhachHang → HoaDon` được mô hình hóa là **Association (`-->`)** chứ **KHÔNG** phải **Composition (`*--`)** hay **Aggregation (`o--`)**?

- **A.** Vì trong `HoaDon.cs` tồn tại trường `private readonly List<KhachHang>` được khởi tạo mặc định trong constructor.
- **B.** Vì `HoaDon` kế thừa trực tiếp từ `KhachHang` thông qua `DoiTuongNguoiCoSo` để dùng chung thông tin liên hệ.
- **C.** Vì mỗi `KhachHang` phải luôn có ít nhất 1 `HoaDon` hợp lệ trước khi được lưu xuống CSDL SQL Server.
- **D.** Vì `HoaDon` chỉ giữ tham chiếu khóa ngoại tùy chọn `int? IdKhachHang` và có vòng đời độc lập với `KhachHang`.

### Câu 32
Trong `04_UML_Class_Diagram.md`, cặp lớp nào dưới đây biểu diễn quan hệ **Composition (`*--`)** trong cả 4 chứng từ chính?

- **A.** `BoChonChienLuocGiamGia *-- IChienLuocGiamGiaStrategy` và `HoaDon *-- ChiTietHoaDon`.
- **B.** `HoaDon *-- PhieuDoiTra` và `NhaCungCap *-- PhieuNhap`.
- **C.** `PhieuNhap *-- ChiTietPhieuNhap` và `PhieuXuatHuy *-- ChiTietPhieuXuatHuy`.
- **D.** `NhaMayXuatBaoCaoFactory *-- IBoXuatBaoCao` và `TrucSuKienNhaThuoc *-- IBoQuanSatSuKien`.

### Câu 33
So sánh cách đăng ký phần tử trùng mã giữa `BoChonChienLuocGiamGia` (**TV1**) và `NhaMayXuatBaoCaoFactory` (**TV2**):

```csharp
// BoChonChienLuocGiamGia.cs:
if (!traCuu.TryAdd(maChuanHoa, chienLuoc))
    throw new NgoaiLeDuLieuKhongHopLe($"Mã chiến lược giảm giá '{maChuanHoa}' bị đăng ký trùng lặp.");

// NhaMayXuatBaoCaoFactory.cs:
lock (_khoaDongBo)
{
    _soDangKy[maChuanHoa] = (tuyChon, boTao);
}
```

Khi đăng ký lần thứ hai cùng mã `"EXCEL"` (với `NhaMayXuatBaoCaoFactory`) hoặc cùng mã `"DONLON"` (với `BoChonChienLuocGiamGia`), điều gì xảy ra?

- **A.** `BoChonChienLuocGiamGia` ném `NgoaiLeDuLieuKhongHopLe`; `NhaMayXuatBaoCaoFactory` ghi đè mục cũ trong `_soDangKy`.
- **B.** Cả hai lớp đều dùng `TryAdd` và ném `NgoaiLeDuLieuKhongHopLe` khi phát hiện mã đã tồn tại.
- **C.** `BoChonChienLuocGiamGia` giữ chiến lược đăng ký trước không báo lỗi; `NhaMayXuatBaoCaoFactory` ném `NgoaiLeQuyTacNghiepVu`.
- **D.** Cả hai lớp đều ghi đè bằng indexer `[maChuanHoa]` và ưu tiên bản đăng ký sau cùng trong danh sách.

### Câu 34
Cả ba lớp `BoChonChienLuocGiamGia`, `NhaMayXuatBaoCaoFactory`, và `TrucSuKienNhaThuoc` đều mang quan hệ **Aggregation (`o--`)** trong `04_UML_Class_Diagram.md`. Dấu hiệu chung trong code C# chứng minh chúng là **Aggregation** (không phải **Composition**) là gì?

- **A.** Cả ba đều gọi `new` để khởi tạo cứng `ConcreteStrategy` / `BoXuat` / `Observer` ngay trong constructor.
- **B.** Các đối tượng con tạo bên ngoài rồi truyền vào Constructor hoặc `DangKy(...)`, vòng đời độc lập.
- **C.** Cả ba đều khai báo các đối tượng con dạng hàm `static` không lưu trạng thái trong đối tượng chứa.
- **D.** Khi đối tượng chứa bị giải phóng, C# runtime buộc xóa toàn bộ `Strategy` và `Exporter` khỏi DI.

### Câu 35
Xét cơ chế phát sự kiện trong `TrucSuKienNhaThuoc.cs`:

```csharp
IBoQuanSatSuKien<TSuKien>[] banChup;
lock (_khoaDongBo)
{
    if (!_danhSachDangKy.TryGetValue(typeof(TSuKien), out List<object>? danhSach) || danhSach.Count == 0)
        return;
    banChup = danhSach.OfType<IBoQuanSatSuKien<TSuKien>>().ToArray();
}
foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup)
{
    try { boQuanSat.XuLy(suKienMien); }
    catch (Exception ngoaiLe) { Trace.TraceError(...); }
}
```

Nếu có 2 Observer (`A` và `B`) đăng ký `SuKienHoaDonHoanTat`; khi phát sự kiện, `A.XuLy(...)` ném `InvalidOperationException` và bên trong `B.XuLy(...)` gọi `HuyDangKy(B)`. Điều gì xảy ra?

- **A.** Ngoại lệ từ `A` dừng vòng lặp ngay lập tức khiến lệnh gọi `B.XuLy(...)` bị bỏ qua hoàn toàn.
- **B.** Lời gọi `HuyDangKy(B)` gây deadlock trên `_khoaDongBo` vì `lock` giữ suốt vòng lặp `foreach`.
- **C.** `HuyDangKy(B)` ném `InvalidOperationException` khi đang duyệt danh sách `_danhSachDangKy`.
- **D.** Lỗi của `A` bị bắt qua `try/catch`, `B` vẫn chạy trên `banChup` và hủy đăng ký an toàn.

### Câu 36
Trong `04_UML_Class_Diagram.md`, hãy phân biệt đúng ký hiệu Mermaid và quan hệ của **2 lớp hiện thực đa giao diện** thực sự trong repo:

- **A.** `DichVuKho` hiện thực `IDichVuKho`, `IBoQuanSatSuKien` (`<|..`); `DonViCongViecSql` hiện thực `IDonViCongViec`, `ITrucSuKienNhaThuoc` (`<|..`).
- **B.** `DichVuKho` kế thừa `IDichVuKho`, `IDichVuTruyVanKho` (`<|--`); `DonViCongViecSql` kế thừa `IDonViCongViec`, `IDangKySauCommit` (`<|--`).
- **C.** `DichVuKho` hiện thực `IDichVuKho`, `IDichVuTruyVanKho` (`<|..`); `DonViCongViecSql` hiện thực `IDonViCongViec`, `IDangKySauCommit` (`<|..`).
- **D.** `DichVuKho` phụ thuộc `IDichVuKho`, `IDichVuTruyVanKho` (`..>`); `DonViCongViecSql` kết hợp `IDonViCongViec`, `IDangKySauCommit` (`-->`).

### Câu 37
Xét đoạn Mermaid trích từ `04_UML_Class_Diagram.md`:

```mermaid
GiamGiaKhuyenMaiStrategy "1" --> "1" KhuyenMai : boc quy tac KM
ThanhToanFacade ..> BoChonChienLuocGiamGia : chon Strategy
BoKiemToanChungTu ..> ChungTuCoSo : kiem toan da hinh LSP
NguoiDung ..> IBoBamMatKhau : bam & xac thuc
```

Phát biểu nào sau đây là **SAI** khi đối chiếu với 6 loại quan hệ UML trong tài liệu?

- **A.** `NguoiDung ..> IBoBamMatKhau` là quan hệ **Realization** (`<|..`) vì `NguoiDung` cài đặt trực tiếp thuật toán PBKDF2-SHA256.
- **B.** `BoKiemToanChungTu ..> ChungTuCoSo` là quan hệ **Dependency** vì `ChungTuCoSo` chỉ xuất hiện ở tham số phương thức `TaoTomTatKiemToan`.
- **C.** `GiamGiaKhuyenMaiStrategy --> KhuyenMai` là quan hệ **Association** vì Strategy giữ property tham chiếu `public KhuyenMai KhuyenMai`.
- **D.** `ThanhToanFacade ..> BoChonChienLuocGiamGia` được phân loại là **Dependency** (nhận qua Constructor Injection).

### Câu 38
Trong bảng thống kê tổng quan 52 lớp & interface thực chất tại Mục 1 của `04_UML_Class_Diagram.md`, phân bố chính xác giữa 4 project (`DungChung`, `KhoThuoc` – **TV2**, `BanHang` – **TV1**, `HaTang`) là gì?

- **A.** `DungChung`: 12, `KhoThuoc`: 18, `BanHang`: 18, `HaTang`: 4.
- **B.** `DungChung`: 15, `KhoThuoc`: 17, `BanHang`: 16, `HaTang`: 4.
- **C.** `DungChung`: 14, `KhoThuoc`: 16, `BanHang`: 17, `HaTang`: 5.
- **D.** `DungChung`: 15, `KhoThuoc`: 16, `BanHang`: 17, `HaTang`: 4.

### Câu 39
Kiểm tra `BoTaoChuoiVietQrBuilder` (mẫu **Builder** trong `04_UML_Class_Diagram.md`) và phân công **TV1 / TV2** chính thức của nhóm. Phát biểu nào sau đây đúng?

- **A.** `BoTaoChuoiVietQrBuilder` thuộc `NhaThuoc.KhoThuoc` (TV2), gọi `new BoTaoChuoiVietQrBuilder().SetAmount(...).Build()`.
- **B.** `BoTaoChuoiVietQrBuilder` thuộc `NhaThuoc.BanHang` (TV1), chỉ sinh mã QR tĩnh không nhúng số tiền.
- **C.** `BoTaoChuoiVietQrBuilder` thuộc `NhaThuoc.BanHang` (TV1), có hàm tĩnh `TaoChuoi(...)` chuẩn EMVCo / NAPAS 247.
- **D.** `BoTaoChuoiVietQrBuilder` thuộc `NhaThuoc.DungChung`, hiện thực `IBoXuatBaoCao` để xuất QR sang tệp PDF.

### Câu 40
Xét phát biểu về **Composition** vs **Aggregation** vs **Association** với 3 trường hợp cụ thể từ code thật:
1. `PhieuDoiTra` khai báo `private readonly List<ChiTietPhieuDoiTra> _danhSachChiTiet = [];` và expose `public IReadOnlyList<ChiTietPhieuDoiTra> ChiTiet => _danhSachChiTiet.AsReadOnly();`.
2. `BoChonChienLuocGiamGia` nhận `IEnumerable<IChienLuocGiamGiaStrategy>` từ DI.
3. `HoaDon` khai báo `public int? IdKhachHang { get; private set; }`.

Thứ tự phân loại UML lần lượt `(1) – (2) – (3)` nào là chính xác?

- **A.** Aggregation – Composition – Association.
- **B.** Composition – Aggregation – Association.
- **C.** Composition – Dependency – Aggregation.
- **D.** Association – Aggregation – Composition.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | Trong `ThucTheCoSo.GanId(int id)`, điều kiện chặn ghi đè là `if (Id > 0 && Id != id)`. Vì thế `GanId(12)` khi `Id == 12` không vào nhánh ném lỗi (idempotent); `GanId(15)` mới vào nhánh ném `NgoaiLeQuyTacNghiepVu`. A sai vì không kiểm tra `Id != id`; C sai loại ngoại lệ (`NgoaiLeDuLieuKhongHopLe` chỉ ném khi `id <= 0`); D sai vì gán lại cùng `Id` được cho phép. |
| 2 | **D** | `Equals` kiểm tra `ReferenceEquals(this, thucTheKhac)` trước, nên `a.Equals(a)` trả về `true`. Với `a.Equals(b)`, hai thực thể khác tham chiếu và đều có `Id == 0` nên biểu thức `Id > 0 && thucTheKhac.Id > 0 && Id == thucTheKhac.Id` trả về `false`. |
| 3 | **A** | `MauSoDienThoai` là `^[0-9+\-\s]{8,15}$` VÀ đếm số chữ số `soChuSo` trong `[8, 15]`. `"090-123-4567"` (len 12, 10 số) và `"+84 912 345 678"` (len 15, 11 số) đều đạt. B sai vì `"1234-567"` chỉ có 7 chữ số dù dài 8 ký tự; C sai vì `"+84 912 345 6789"` dài 16 ký tự; D sai vì chứa dấu ngoặc `(` và `)` không có trong Regex. |
| 4 | **C** | `KiemTraEmail` so sánh `string.Equals(diaChiMail.Address, chuoiDaCat, StringComparison.OrdinalIgnoreCase)`. Với `"Ten <a@b.vn>"`, `diaChiMail.Address` chỉ là `"a@b.vn"` khác `"Ten <a@b.vn>"` nên bị ném `NgoaiLeDuLieuKhongHopLe`. A, B, D đều đúng theo mã nguồn thật. |
| 5 | **A** | `KiemTraDinhMuc(0)` hợp lệ (chỉ chặn `< 0`) và `0 < 50`. `KiemTraDinhMucToiDa(null, 0)` trả về `null` (gỡ giới hạn tối đa). B sai vì `50 <= 50` ném lỗi; C sai vì `10 <= 10` ném lỗi; D sai vì `dinhMucToiDa.Value <= 0` ném lỗi. |
| 6 | **B** | Cả `maVach` và `dieuKienBaoQuan` đều khác `null` (`"   "`) nên vào nhánh `if`: `ChuanHoaMaVach("   ")` trả về `null`; `DieuKienBaoQuan` đổi chuỗi trắng thành `"Thường"`. Còn `duocPhepDoiTra` là `null` (`HasValue == false`) nên giữ nguyên `false`. |
| 7 | **D** | Trong `ThucTheCoSo`/`ChungTuCoSo`/`DoiTuongNguoiCoSo`, `protected set` cho phép các lớp con miền cập nhật trạng thái nội bộ (qua `DamBaoTrangThai` và các hàm hành vi). Các lớp con `sealed` không có lớp cháu nên thu hẹp xuống `private set` để khóa ghi từ bên ngoài. A, B, C đều sai về ngữ nghĩa C# và thiết kế OOP. |
| 8 | **C** | `decimal.Floor(19_999m / 10_000m) == 1` → `DiemTichLuy = 99 + 1 = 100` → `HangKhachHang.Bac`. Sau đó `TruDiem(150)` dùng `Math.Min(100, 150) == 100`, trừ về `0` và tính lại hạng thành `CoBan` (không ném lỗi). A sai do làm tròn lên; B sai vì `TruDiem` kẹp về 0; D sai vì `19_999 / 10_000` được 1 điểm chứ không phải 0. |
| 9 | **B** | Constructor của `KhachHang` gọi `TinhHang(500)` ra `HangKhachHang.Vang`. Khi tham số `hangKhachHang` có giá trị và khác `hangMongDoi`, constructor ném `NgoaiLeDuLieuKhongHopLe` (chú ý: không phải `NgoaiLeQuyTacNghiepVu` như nhiễu C). |
| 10 | **A** | `KhachHang.CapNhatHoSo` truyền lại thuộc tính `Email` hiện có vào `CapNhatThongTinLienHe(..., Email, ...)`. Còn `TruDiem(0)` kiểm tra `if (diem == 0 || DiemTichLuy == 0) return 0;` trước khi gọi `DanhDauCapNhat`. |
| 11 | **D** | Sau khi xóa Lô 1, `TamTinh` giảm từ `140_000m` xuống `40_000m`. Vì `SoTienGiam` (`60_000m`) > `TamTinh` (`40_000m`), `TinhLaiTaiChinh()` tự reset `SoTienGiam = 0m` và `MaChienLuocGiamGia = "NONE"`, rồi đặt `TongThanhToan = 40_000m`. |
| 12 | **C** | Cả hai hàm hydrate đều không gọi `DamBaoTrangThai` và đều chặn trùng `IdLoThuoc`. Điểm khác là `HoaDon.NapDongChiTietDaCo` chỉ `_danhSachChiTiet.Add(dong)` (giữ nguyên tài chính đã lưu DB), trong khi `PhieuDoiTra.NapDongChiTietDaCo` gọi `TinhLaiTong()` nếu `!_coTongTienHoanBanDau` (tức lúc tạo truyền `tongTienHoan == 0m`). |
| 13 | **A** | Truy vết đúng thứ tự các lệnh `if` trong `HoaDon.Huy`: nhánh `if (TrangThai == TrangThaiChungTu.DaHuy)` đứng trên cùng, trước `thoiDiemHuy < NgayLap` và trước nhánh kiểm tra vai trò, nên ném `NgoaiLeChuyenTrangThaiKhongHopLe`. |
| 14 | **D** | Khác `HoaDon.Huy`, `PhieuDoiTra.Huy` kiểm tra `if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)` ở ngay dòng đầu tiên của hàm — trước cả `DaHuy` và không có nhánh ngoại lệ cho `DuocSi` khi phiếu ở `Nhap`. Vì thế cả hai kịch bản với `DuocSi` đều ném `NgoaiLeKhongCoQuyenTruyCap`. |
| 15 | **B** | `PhieuDoiTra.DamBaoTrongThoiHanDoiTra` so sánh theo `.Date`: `(2026-05-08 - 2026-05-01).Days == 7`. Điều kiện từ chối là `soNgayDaQua > gioiHanNgay` (`7 > 7` là `false`), nên vẫn hợp lệ. |
| 16 | **C** | Trong `HoaDon.HoanTat`, nhánh `if (!IdKhachHang.HasValue && diemThuong > 0)` ném `NgoaiLeQuyTacNghiepVu` trước hai dòng gán `DiemTichLuyNhanDuoc` và `TrangThai = HoanTat`, nên hóa đơn giữ nguyên `Nhap`. |
| 17 | **A** | `PhieuNhap` chưa có `IdLoThuoc` nên kiểm tra trùng theo `(IdThuoc, SoLo)` dùng `StringComparison.OrdinalIgnoreCase`. Ngược lại, `HoaDon` bán từ lô đã tồn tại nên chặn trùng theo `IdLoThuoc` (tương tự `PhieuDoiTra` và `PhieuXuatHuy`). |
| 18 | **B** | `PhieuNhap.DuyetPhieu` gọi `dong.KiemTraHanDungKhiNhap(ngayDuyet)` theo ngày duyệt (`20/05/2026`), không theo `NgayLap` (`10/05/2026`). Khoảng cách 26 ngày `<= 30` nên ném `NgoaiLeQuyTacNghiepVu` trước khi đổi `TrangThai = HoanTat`. |
| 19 | **D** | Vì `PhanTramVat > 0m`, `TinhTongTien()` bỏ qua `SoTienVat = 50_000m` cũ và tính lại: `sauChietKhau = 900_000m`, `tienVatHieuLuc = 900_000 * 10% = 90_000m`, `TongTien = 990_000m`. `SoTienTangCongNo = Math.Max(0m, 990_000 - 200_000) = 790_000m`. |
| 20 | **C** | Trong `PhieuXuatHuy.DuyetPhieu`, kiểm tra tách bạch nhiệm vụ `if (idNguoiDuyet == IdNguoiLap)` (BR04) chạy trước `KiemTraBatBienNghiepVu()`. Cả hai đều ném `NgoaiLeQuyTacNghiepVu`, nhưng thông điệp lỗi là vi phạm tách bạch nhiệm vụ chứ không phải rỗng danh sách lô (phân biệt kỹ A vs C). |
| 21 | **B** | `PhieuNhap.HuyPhieu(bool coLoDaSuDung, ...)` cho phép hủy cả `Nhap` lẫn `HoanTat` khi `!coLoDaSuDung`. Còn `PhieuXuatHuy.HuyPhieu` gọi `DamBaoTrangThai(TrangThaiChungTu.Nhap, ...)` nên chỉ hủy được phiếu nháp. |
| 22 | **A** | Ở `PhieuThanhToanCongNo.HuyPhieu`: nhánh `thoiDiemHuy < NgayThanhToan` nằm trong `if (TrangThai == TrangThaiChungTu.HoanTat)` và ném `NgoaiLeQuyTacNghiepVu` (khác `HoaDon`/`PhieuDoiTra` ném `NgoaiLeDuLieuKhongHopLe`); khi phiếu ở `Nhap` không có kiểm tra `vaiTroThucHien`. C sai vì `LayTomTatSoCai()` hardcode `SoDongChiTiet: 1`. |
| 23 | **C** | `BoKiemToanChungTu` chỉ gọi `chungTu.KiemTraBatBienNghiepVu()` khi `chungTu.TrangThai == TrangThaiChungTu.HoanTat`. Do đó `PhieuNhap` rỗng ở trạng thái `Nhap` không bị ném lỗi, vẫn được gọi `LayTomTatSoCai()` và `TinhTongTien()` rồi thống kê vào `SoNhap`. |
| 24 | **D** | `BaoCaoKiemToanChungTu.TongTienHoanTat` và `PhanBo.TongTienHoanTat` chỉ cộng trạng thái `HoanTat` (`100_000m`). Riêng `PhanBo.SoLuong` đếm tất cả 3 chứng từ (`3`) và `PhanBo.TongTien` cộng cả 3 trạng thái (`100_000 + 200_000 + 50_000 = 350_000m`). |
| 25 | **A** | Kiểm tra trực tiếp property `MaLoaiChungTu` của 5 lớp con: `HoaDon`=`"HD"`, `PhieuThanhToanCongNo`=`"PCN"`, `PhieuNhap`=`"PN"`, `PhieuXuatHuy`=`"PXH"`, `PhieuDoiTra`=`"RETURN"`. Thứ tự bảng chữ cái: `"HD"`, `"PCN"`, `"PN"`, `"PXH"`, `"RETURN"`. |
| 26 | **B** | `BoKiemToanChungTu` (TV2) phụ thuộc duy nhất abstraction `ChungTuCoSo` (`NhaThuoc.DungChung`), xử lý được cả 3 chứng từ TV2 lẫn 2 chứng từ TV1 với 0 `is`/`as`/cast. A, C, D đều trái ngược hoàn toàn với mã nguồn. |
| 27 | **C** | Khi lớp con không bảo toàn hợp đồng hành vi mà `BoKiemToanChungTu` kỳ vọng (kiểm tra bất biến an toàn khi `HoanTat`, trả đúng tổng tiền chứng từ) thì vi phạm **Liskov Substitution Principle (LSP)**. |
| 28 | **D** | Trong `DoiTuongNguoiCoSo.cs`: `public abstract string LayHoSoHienThi();` (bắt buộc mọi lớp con tự cài đặt) và `public virtual string LayTomTatLienHe()` (có cài đặt chung ghép SĐT/Email/Đ/c, để `NguoiDung`, `NhaCungCap`, `KhachHang` override nối thêm qua `base.LayTomTatLienHe()`). |
| 29 | **A** | `TuPhieuDoiTraHangLoi` dùng `StringComparison.OrdinalIgnoreCase` nên `"pxh-rt-20260501-01"` trả về `true`. `MaLoaiChungTu` vẫn là `"PXH"`. `BoKiemToanChungTu` không ép kiểu và không phân nhánh `"PXH-RT-"`. |
| 30 | **B** | Truy vết hai constructor: `ChiTietHoaDon` kiểm tra `giaVonLichSu < 0m` (cho phép `0m`), trong khi `ChiTietPhieuXuatHuy` kiểm tra `giaVonLichSu <= 0m` (bắt buộc `> 0m`, ném `NgoaiLeDuLieuKhongHopLe` khi bằng `0m`). |
| 31 | **D** | `HoaDon` chỉ lưu khóa ngoại nullable `int? IdKhachHang` (hỗ trợ khách vãng lai), không sở hữu hay hủy vòng đời `KhachHang`. Vì thế trong UML nó là **Association (`-->`)** với multiplicity `"0..1" --> "*"`. |
| 32 | **C** | Composition (`*--`) áp dụng cho 4 cặp chứng từ cha–dòng chi tiết (`_danhSachChiTiet` nội bộ, vòng đời gắn chặt): `PhieuNhap *-- ChiTietPhieuNhap`, `PhieuXuatHuy *-- ChiTietPhieuXuatHuy`, `HoaDon *-- ChiTietHoaDon`, `PhieuDoiTra *-- ChiTietPhieuDoiTra`. A và D là Aggregation (`o--`); B là Association (`-->`). |
| 33 | **A** | `BoChonChienLuocGiamGia` dùng `traCuu.TryAdd(maChuanHoa, chienLuoc)` và ném `NgoaiLeDuLieuKhongHopLe` khi trùng mã. Ngược lại, `NhaMayXuatBaoCaoFactory` dùng indexer `_soDangKy[maChuanHoa] = (tuyChon, boTao)` nên âm thầm ghi đè bản đăng ký cũ. |
| 34 | **B** | Trong Aggregation (`o--`), đối tượng chứa quản lý danh sách/dictionary tham chiếu tới các đối tượng được tạo độc lập bên ngoài (`CauHinhPhuThuoc.cs` hoặc caller) rồi truyền/đăng ký vào qua Constructor hoặc `DangKy(...)`. |
| 35 | **D** | `TrucSuKienNhaThuoc.PhatSuKien` sao chép `banChup` bên trong `lock (_khoaDongBo)`, rồi nhả khóa trước khi chạy `foreach`. Mỗi lời gọi `boQuanSat.XuLy` được bọc `try/catch` ghi `Trace.TraceError`, nên lỗi của `A` không chặn `B`, và `B` gọi `HuyDangKy(B)` không deadlock hay lỗi duyệt collection. |
| 36 | **C** | Theo `04_UML_Class_Diagram.md`: `DichVuKho` hiện thực (`<|..`) cả `IDichVuKho` và `IDichVuTruyVanKho`; `DonViCongViecSql` hiện thực (`<|..`) cả `IDonViCongViec` và `IDangKySauCommit`. |
| 37 | **A** | `NguoiDung` **không** hiện thực `IBoBamMatKhau` (lớp hiện thực là `BoBamMatKhauPbkdf2` ở `NhaThuoc.HaTang`). `NguoiDung` chỉ nhận `IBoBamMatKhau` làm tham số phương thức (`TaoVoiMatKhauThuan`, `XacThucMatKhau`, `DoiMatKhau`, `DatLaiMatKhau`), nên đúng là **Dependency (`..>`)**. |
| 38 | **D** | Theo bảng Mục 1 của `04_UML_Class_Diagram.md`: `NhaThuoc.DungChung` = **15**, `NhaThuoc.KhoThuoc` (**TV2**) = **16**, `NhaThuoc.BanHang` (**TV1**) = **17**, `NhaThuoc.HaTang` = **4** (tổng **52** lớp & interface thực chất). |
| 39 | **C** | Theo phân công chính thức và `04_UML_Class_Diagram.md`, `BoTaoChuoiVietQrBuilder` thuộc `NhaThuoc.BanHang` (**TV1**), cung cấp phương thức tĩnh `TaoChuoi(...)` tạo chuỗi TLV chuẩn EMVCo / NAPAS 247 (`QRIBFTTA`) kèm CRC-16/CCITT-FALSE. |
| 40 | **B** | (1) `PhieuDoiTra` giữ `_danhSachChiTiet` nội bộ và expose `IReadOnlyList` (vòng đời phụ thuộc cha) → **Composition**; (2) `BoChonChienLuocGiamGia` nhận tập hợp Strategy độc lập từ DI → **Aggregation**; (3) `HoaDon` chỉ lưu khóa ngoại nullable `int? IdKhachHang` → **Association**. |

</details>
