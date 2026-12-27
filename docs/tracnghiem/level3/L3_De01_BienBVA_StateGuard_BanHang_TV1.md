# Level 3 — Đề 01: Ca biên (BVA), Chạy tay & State Guard TV1 (`NhaThuoc.BanHang`)

> **Ánh xạ Checklist:** Tiêu chí 3.3, 4.2, 4.4 — Quy tắc nghiệp vụ (`BR08`, `BR09`, `BR10`, `BR14`, `BR15`), RBAC đa vai trò, sơ đồ trạng thái/State Guard xuyên phân hệ và bất biến đóng gói trên Domain TV1 (`NhaThuoc.BanHang`).
>
> **Cấu trúc:** 40 câu hỏi trắc nghiệm nâng cao bám sát mã nguồn thực tế trong `NhaThuoc.BanHang` (`MienNghiepVu`, `MauThietKe`, `DichVu`), `ChungTuCoSo`, `BoXuLyNgoaiLeNghiepVuMiddleware` và `CauHinhNghiepVuHeThong`.

---

## Phần 1: Ca biên Hủy hóa đơn (`24h`), State Guard & Bất biến `HoaDon` / `ChiTietHoaDon` (Câu 1–10)

### Câu 1
Một `HoaDon` ở trạng thái `HoanTat` có `NgayLap = 10/12/2026 08:00:00`. Quản trị viên (`QuanTriVien`) gọi `Huy(...)` với `soGioHuyToiDa = null` tại hai mốc: **(M1)** `11/12/2026 08:00:00` và **(M2)** `11/12/2026 08:00:01`. Dựa vào đoạn mã trong `HoaDon.cs`:

```csharp
int gioiHanGio = soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa;
TimeSpan khoangThoiGian = thoiDiemHuy - NgayLap;
if (khoangThoiGian > TimeSpan.FromHours(gioiHanGio))
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Hóa đơn {MaHoaDon} đã quá thời hạn hủy {gioiHanGio} giờ ... (BR09).");
}
```

Kết quả xử lý và ánh xạ HTTP status qua `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** (M1) bị chặn vì đúng mốc 24 giờ và (M2) cũng ném `NgoaiLeQuyTacNghiepVu` (HTTP 422).
- **B.** (M1) chuyển sang `DaHuy` thành công và (M2) ném `NgoaiLeQuyTacNghiepVu` (HTTP 422).
- **C.** (M1) chuyển sang `DaHuy` thành công và (M2) ném `NgoaiLeDuLieuKhongHopLe` (HTTP 400).
- **D.** (M1) chuyển sang `DaHuy` thành công và (M2) ném `NgoaiLeChuyenTrangThaiKhongHopLe` (HTTP 409).

### Câu 2
Một `HoaDon` đang ở trạng thái `DaHuy` với `NgayLap = 10/12/2026 10:00`. Người dùng có vai trò `DuocSi` gọi `Huy(VaiTroNguoiDung.DuocSi, idNguoiThucHien: 2, thoiDiemHuy: 10/12/2026 09:00, lyDo: "Nhập nhầm")`. Theo thứ tự kiểm tra trong `HoaDon.Huy`:

```csharp
if (TrangThai == TrangThaiChungTu.DaHuy)
{
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(
        TrangThaiChungTu.DaHuy.ToString(), TrangThaiChungTu.DaHuy.ToString(), ...);
}
if (thoiDiemHuy < NgayLap)
{
    throw new NgoaiLeDuLieuKhongHopLe(...);
}
```

Ngoại lệ nào được ném ra và mã HTTP trả về từ `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** `NgoaiLeKhongCoQuyenTruyCap` — HTTP 403 do `DuocSi` thiếu quyền hủy hóa đơn.
- **B.** `NgoaiLeDuLieuKhongHopLe` — HTTP 400 do `thoiDiemHuy` sớm hơn `NgayLap`.
- **C.** `NgoaiLeQuyTacNghiepVu` — HTTP 422 do vi phạm bất biến thời gian hủy BR09.
- **D.** `NgoaiLeChuyenTrangThaiKhongHopLe` — HTTP 422 do kiểm tra `DaHuy` đứng trước.

### Câu 3
Xét đoạn phân nhánh quyền trong `HoaDon.Huy` khi `TrangThai` khác `DaHuy` và `thoiDiemHuy >= NgayLap`:

```csharp
if (TrangThai == TrangThaiChungTu.HoanTat)
{
    if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
        throw new NgoaiLeKhongCoQuyenTruyCap(new[] { VaiTroNguoiDung.QuanTriVien }, vaiTroThucHien, ...);
    ...
}
else if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien && vaiTroThucHien != VaiTroNguoiDung.DuocSi)
{
    throw new NgoaiLeKhongCoQuyenTruyCap(new[] { VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi }, vaiTroThucHien, ...);
}
```

Phát biểu nào sau đây **ĐÚNG** về ma trận quyền hủy hóa đơn ở tầng Domain?

- **A.** `DuocSi` hủy được `Nhap` nhưng bị HTTP 403 khi hủy `HoanTat`; `NhanVienKho` bị 403 cả hai.
- **B.** `DuocSi` hủy được cả `Nhap` lẫn `HoanTat` trong 24 giờ; `NhanVienKho` chỉ hủy được `Nhap`.
- **C.** `QuanTriVien` và `DuocSi` đều bị HTTP 422 khi hủy `Nhap` do `DamBaoTrangThai` chỉ nhận `HoanTat`.
- **D.** `NhanVienKho` hủy được `Nhap` khi lý do khác rỗng nhưng bị HTTP 403 nếu hủy `HoanTat`.

### Câu 4
Quản trị viên gọi `HoaDon.Huy(VaiTroNguoiDung.QuanTriVien, 1, ngayLap.AddHours(25), "Sai toa", soGioHuyToiDa: 0)` trên hóa đơn `HoanTat`, và sau đó thử lại với `ngayLap.AddHours(20)` cùng `soGioHuyToiDa: -5`. Quan sát biểu thức:

```csharp
int gioiHanGio = soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa;
```

Kết quả tương ứng của hai lời gọi lần lượt là gì?

- **A.** Lời gọi đầu bị chặn ở mốc 0 giờ (400); lời gọi sau ném `NgoaiLeDuLieuKhongHopLe` vì `-5`.
- **B.** Lời gọi đầu thành công do `0` tắt giới hạn; lời gọi sau thành công do bỏ qua kiểm tra giờ.
- **C.** Lời gọi đầu ném `NgoaiLeQuyTacNghiepVu` (422) do rơi về 24 giờ; lời gọi sau hủy thành công.
- **D.** Lời gọi đầu ném `NgoaiLeQuyTacNghiepVu` (422) vì `25 > 0`; lời gọi sau cũng bị chặn vì `-5`.

### Câu 5
Chạy tay chuỗi thao tác sau trên `HoaDon` trạng thái `Nhap` vừa khởi tạo:
1. `ThemDongChiTiet(idThuoc: 1, idLoThuoc: 10, soLuong: 1, donGiaBanLichSu: 100_000m, giaVonLichSu: 60_000m)`
2. `ThemDongChiTiet(idThuoc: 2, idLoThuoc: 20, soLuong: 1, donGiaBanLichSu: 100_000m, giaVonLichSu: 70_000m)`
3. `ApDungSoTienGiam(150_000m, "MANUAL")`
4. `XoaDongChiTiet(idLoThuoc: 20)`

Theo `TinhLaiTaiChinh()` trong `HoaDon.cs`, trạng thái ba thuộc tính sau bước 4 là gì?

- **A.** `TamTinh = 100_000m`, `SoTienGiam = 100_000m`, `MaChienLuocGiamGia = "MANUAL"`.
- **B.** `TamTinh = 100_000m`, `SoTienGiam = 0m`, `MaChienLuocGiamGia = "NONE"`.
- **C.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP 422) vì `SoTienGiam` vượt quá `TamTinh` mới.
- **D.** `TamTinh = 100_000m`, `SoTienGiam = 150_000m`, `TongThanhToan = 0m`.

### Câu 6
Xem bốn đoạn kiểm tra đầu vào trong constructor của `HoaDon.cs`:

```csharp
if (tamTinh < 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
if (soTienGiam < 0m || soTienGiam > tamTinh) throw new NgoaiLeQuyTacNghiepVu(...);
decimal phaiTraMongDoi = tamTinh - soTienGiam;
if (tongThanhToan.HasValue && tongThanhToan.Value != phaiTraMongDoi)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Nếu gọi constructor với `(tamTinh: 100_000m, soTienGiam: -1m, tongThanhToan: 100_000m)`, ngoại lệ nào được ném ra và mã HTTP tương ứng là bao nhiêu?

- **A.** `NgoaiLeQuyTacNghiepVu` — HTTP 422, khác với `ApDungSoTienGiam(-1m)` ném 400.
- **B.** `NgoaiLeDuLieuKhongHopLe` — HTTP 400, giống với `ApDungSoTienGiam(-1m)` ném 400.
- **C.** `NgoaiLeQuyTacNghiepVu` — HTTP 409, giống với nhánh `soTienGiam > tamTinh`.
- **D.** `NgoaiLeDuLieuKhongHopLe` — HTTP 400, nhưng `tongThanhToan` lệch công thức ném 400.

### Câu 7
Một `HoaDon` trạng thái `Nhap` đã có 1 dòng chi tiết hợp lệ, `TamTinh = 50_000m`, `IdKhachHang = null` (khách vãng lai). Chạy ba lời gọi độc lập trên ba bản sao của hóa đơn này:
- `HoanTat(diemThuong: -1)`
- `HoanTat(diemThuong: 1)`
- `HoanTat(diemThuong: 0)`

Cặp kết quả (lời gọi 1 / lời gọi 2 / lời gọi 3) đúng là gì?

- **A.** Ném 422 / Ném 400 / Hoàn tất với `DiemTichLuyNhanDuoc = 0`.
- **B.** Ném 400 / Hoàn tất tự bỏ qua điểm (`= 0`) / Hoàn tất với `DiemTichLuyNhanDuoc = 0`.
- **C.** Ném 400 / Ném 400 / Hoàn tất với `TrangThai = DaHuy`.
- **D.** Ném 400 / Ném 422 / Hoàn tất với `TrangThai = HoanTat`.

### Câu 8
Xem `DamBaoTrangThai` trong `ChungTuCoSo.cs` được `HoaDon.ThemDongChiTiet` gọi:

```csharp
protected void DamBaoTrangThai(TrangThaiChungTu trangThaiMongDoi, string tenHanhDong)
{
    if (TrangThai != trangThaiMongDoi)
        throw new NgoaiLeChuyenTrangThaiKhongHopLe(
            TrangThai.ToString(), tenHanhDong, ...);
}
```

Khi gọi `ThemDongChiTiet(...)` trên `HoaDon` đang `HoanTat`, phát biểu nào **SAI**?

- **A.** `BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ ngoại lệ thành HTTP 422 với `maLoi = "INVALID_STATE_TRANSITION"`.
- **B.** `chiTiet.trangThaiHienTai` trong JSON phản hồi mang giá trị `"HoanTat"`.
- **C.** `chiTiet.trangThaiMucTieu` trong JSON phản hồi mang giá trị `"Nhap"`.
- **D.** Nếu hóa đơn đang `Nhap` nhưng đã có sẵn cùng `idLoThuoc`, phương thức ném `NgoaiLeQuyTacNghiepVu`.

### Câu 9
Đối chiếu constructor `ChiTietHoaDon` với `ChiTietHoaDon.GanVaoHoaDon`:

```csharp
if (donGiaBanLichSu <= 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
if (giaVonLichSu < 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
...
if (IdHoaDon > 0 && IdHoaDon != idHoaDon)
    throw new NgoaiLeQuyTacNghiepVu($"Dòng chi tiết đã thuộc hóa đơn #{IdHoaDon}...");
```

Ca biên nào sau đây **KHÔNG** ném ngoại lệ?

- **A.** `donGiaBanLichSu = 1m`, `giaVonLichSu = 0m`, sau đó `GanVaoHoaDon(5)` hai lần liên tiếp.
- **B.** `donGiaBanLichSu = 0m`, `giaVonLichSu = 0m`, sau đó `GanVaoHoaDon(5)` khi `IdHoaDon = 0`.
- **C.** `donGiaBanLichSu = 10_000m`, `giaVonLichSu = 5_000m`, rồi `GanVaoHoaDon(6)` khi `IdHoaDon = 5`.
- **D.** `donGiaBanLichSu = 10_000m`, `giaVonLichSu = -1m`, sau đó `GanVaoHoaDon(5)` khi `IdHoaDon = 0`.

### Câu 10
So sánh trực tiếp hai phương thức `HoaDon.Huy(...)` và `PhieuDoiTra.Huy(...)` trong `NhaThuoc.BanHang`:

```csharp
// HoaDon.cs
if (lyDoDaCat.Length > 300) throw new NgoaiLeDuLieuKhongHopLe(...);
TimeSpan khoangThoiGian = thoiDiemHuy - NgayLap;
if (khoangThoiGian > TimeSpan.FromHours(gioiHanGio)) ...
// PhieuDoiTra.cs
if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien) throw new NgoaiLeKhongCoQuyenTruyCap(...);
double soGioDaQua = (thoiDiemHuy - NgayLap).TotalHours;
if (soGioDaQua > gioiHanGio) ...
```

Nhận định nào sau đây phản ánh **ĐÚNG** khác biệt giữa hai phương thức?

- **A.** `HoaDon.Huy` cho `QuanTriVien` và `DuocSi` hủy phiếu `HoanTat`; `PhieuDoiTra.Huy` giới hạn 300 ký tự lý do.
- **B.** `PhieuDoiTra.Huy` chặn `DuocSi` ngay cả khi phiếu còn `Nhap` và không cắt kiểm tra độ dài 300 ký tự lý do.
- **C.** `HoaDon.Huy` dùng `TotalHours >= gioiHanGio` còn `PhieuDoiTra.Huy` dùng `TimeSpan > FromHours(gioiHanGio)`.
- **D.** Cả hai phương thức đều kiểm tra `TrangThai == DaHuy` trước khi kiểm tra `vaiTroThucHien`.

---

## Phần 2: Ca biên Tích/Trừ/Hoàn điểm & Hạng thành viên `KhachHang` (Câu 11–16)

### Câu 11
Xem phương thức tĩnh `KhachHang.TinhHang(int diem)` theo BR10:

```csharp
if (diem >= DiemToiThieuHangVip) return HangKhachHang.VIP;       // 1000
if (diem >= DiemToiThieuHangVang) return HangKhachHang.Vang;     // 500
if (diem >= DiemToiThieuHangBac) return HangKhachHang.Bac;       // 100
return HangKhachHang.CoBan;
```

Bộ kết quả ánh xạ `(99, 100, 499, 500, 999, 1000)` đúng theo thứ tự là gì?

- **A.** `(CoBan, CoBan, Bac, Bac, Vang, VIP)`
- **B.** `(CoBan, Bac, Vang, Vang, VIP, VIP)`
- **C.** `(CoBan, Bac, Bac, Vang, Vang, VIP)`
- **D.** `(CoBan, Bac, Bac, Vang, VIP, VIP)`

### Câu 12
Khi tái dựng đối tượng `KhachHang` từ dữ liệu CSDL bị lệch hạng bằng constructor:

```csharp
var kh = new KhachHang(
    maKhachHang: "KH001", hoTen: "Nguyễn An",
    diemTichLuy: 499, hangKhachHang: HangKhachHang.Vang);
```

Điều gì xảy ra tại dòng khởi tạo trên?

- **A.** Constructor tự hạ `HangKhachHang` về `Bac` theo `TinhHang(499)` mà không ném lỗi.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP 422) vì hạng truyền vào không khớp BR10.
- **C.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` (HTTP 422) do vi phạm chuyển hạng `Vang -> Bac`.
- **D.** Ném `NgoaiLeDuLieuKhongHopLe` (HTTP 400) vì `hangKhachHang.Value != hangMongDoi`.

### Câu 13
Chạy tay `KhachHang.TinhDiemTuSoTien(soTienThanhToan, soTienTrenMotDiem)` trong `KhachHang.cs`:

```csharp
decimal mucHieuLuc = soTienTrenMotDiem is > 0m ? soTienTrenMotDiem.Value : SoTienTrenMotDiem;
return (int)decimal.Floor(soTienThanhToan / mucHieuLuc);
```

Ba lời gọi sau trả về lần lượt những giá trị nào?
`(9_999m, null)`, `(19_999m, 10_000m)`, `(25_000m, 0m)`.

- **A.** `1`, `2`, `0`
- **B.** `0`, `1`, `2`
- **C.** `0`, `2`, `2`
- **D.** `0`, `1`, `NgoaiLeDuLieuKhongHopLe`

### Câu 14
Một `KhachHang` khởi tạo với `diemTichLuy = 505`. Chạy tay lần lượt hai thao tác:
1. `int d1 = kh.TruDiem(10);`
2. `int d2 = kh.TruDiem(600);`

Giá trị `(d1, d2, kh.DiemTichLuy, kh.HangKhachHang)` sau bước 2 là gì?

- **A.** `(10, 495, 0, CoBan)`
- **B.** `(10, 600, 0, CoBan)`
- **C.** `(10, 495, 0, Bac)`
- **D.** `(10, Ném 422, 495, Bac)`

### Câu 15
So sánh hai đoạn xử lý biên `0` và cộng điểm trong `KhachHang.cs`:

```csharp
// TichDiem:
int diemCong = TinhDiemTuSoTien(soTienThanhToan, soTienTrenMotDiem);
if (diemCong == 0) return 0;
DiemTichLuy = checked(DiemTichLuy + diemCong);
// HoanDiem:
if (diem < 0) throw new NgoaiLeDuLieuKhongHopLe("Số điểm hoàn lại không được âm.");
if (diem == 0) return 0;
DiemTichLuy = checked(DiemTichLuy + diem);
```

Phát biểu nào sau đây **SAI**?

- **A.** `TichDiem(9_999m)` trả về `0` và không gọi `DanhDauCapNhat(thoiDiemHienTai)`.
- **B.** `HoanDiem(0)` trả về `0` và không cập nhật `NgayCapNhat` của thực thể.
- **C.** Nếu cộng điểm gây tràn kiểu `int`, cả hai ném `OverflowException` nhờ từ khóa `checked`.
- **D.** `TruDiem(0)` khi `DiemTichLuy = 100` vẫn gọi `DanhDauCapNhat` để ghi nhận dấu vết kiểm toán.

### Câu 16
Khi gọi `kh.CapNhatHoSo(...)` trên thực thể `KhachHang`, đoạn kiểm tra và chuẩn hóa chạy như sau:

```csharp
NgaySinh = ngaySinh?.Date;
GioiTinh = KiemTraGioiTinh(gioiTinh); // gioiTinh.Value is not (1 or 2 or 3)
SoCccd = ChuanHoaChuoiTuyChon(soCccd);
GhiChuDiUng = ChuanHoaChuoiTuyChon(ghiChuDiUng);
```

Tổ hợp tham số nào sau đây sẽ thành công và lưu đúng?

- **A.** `ngaySinh: 01/05/1995 14:30`, `gioiTinh: 0`, `ghiChuDiUng: "   "` → `GioiTinh = 0`, `GhiChuDiUng = null`.
- **B.** `ngaySinh: 01/05/1995 14:30`, `gioiTinh: 4`, `ghiChuDiUng: "Penicillin"` → `GioiTinh = null`, `GhiChuDiUng = "Penicillin"`.
- **C.** `ngaySinh: 01/05/1995 14:30`, `gioiTinh: 3`, `ghiChuDiUng: "   "` → `NgaySinh = 01/05/1995 00:00`, `GhiChuDiUng = null`.
- **D.** `ngaySinh: 01/05/1995 14:30`, `gioiTinh: 2`, `ghiChuDiUng: "   "` → `NgaySinh = 01/05/1995 14:30`, `GhiChuDiUng = ""`.

---

## Phần 3: Ca biên Chiến lược Giảm giá, `KhuyenMai` & `BoApDungGiamGiaThanhToan` (Câu 17–28)

### Câu 17
Sử dụng `GiamGiaDonLonStrategy` với cấu hình mặc định (`TamTinhToiThieu = 1_000_000m`, `phanTramGiam = 5`, `tranGiam = 200_000m`):

```csharp
if (hoaDon.TamTinh < tamTinhToiThieu) return 0m;
decimal tyLeGiam = phanTramGiam / 100m;
decimal giamTho = Math.Round(hoaDon.TamTinh * tyLeGiam, 0, MidpointRounding.AwayFromZero);
decimal giamSauTran = Math.Min(giamTho, tranGiam);
return Math.Min(giamSauTran, hoaDon.TamTinh);
```

Kết quả `TinhGiamGia` tại 4 mốc `TamTinh = (999_999m, 1_000_000m, 4_000_000m, 4_500_000m)` là gì?

- **A.** `(0, 50_000, 200_000, 225_000)`
- **B.** `(0, 50_000, 200_000, 200_000)`
- **C.** `(0, 0, 200_000, 200_000)`
- **D.** `(50_000, 50_000, 200_000, 200_000)`

### Câu 18
Quản trị viên truyền cấu hình động sai biên vào `GiamGiaDonLonStrategy`: `GiaTriDonHangLonToiThieu = 500_000`, `PhanTramGiamDonHangLon = 101`, `GiamToiDaDonHangLon = 200_000`. Khi thanh toán hóa đơn `TamTinh = 1_000_000m`, hành vi của `TinhGiamGia` là gì?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP 422) vì tỷ lệ vượt ngưỡng 100%.
- **B.** Tự kẹp `phanTramGiam` về 100% và giảm `200_000m` do trần giảm.
- **C.** Ném `NgoaiLeDuLieuKhongHopLe` (HTTP 400) vì tham số cấu hình ngoài miền.
- **D.** Không ném ngoại lệ và trả thẳng về `0m` do điều kiện bảo vệ ở đầu hàm.

### Câu 19
Với `GiamGiaHangThanhVienStrategy` (`CoBan 0%`, `Bac 3%`, `Vang 5%`, `VIP 8%`, làm tròn `MidpointRounding.AwayFromZero`):

```csharp
decimal tienGiam = Math.Round(hoaDon.TamTinh * tyLe, 0, MidpointRounding.AwayFromZero);
return Math.Min(tienGiam, hoaDon.TamTinh);
```

Với hóa đơn `TamTinh = 150m`, kết quả `(khachHang: null, CoBan, Bac, Vang, VIP)` lần lượt là gì?

- **A.** `(0, 0, 5, 8, 12)`
- **B.** `(0, 0, 4, 7, 12)`
- **C.** `(0, 0, 4, 8, 12)`
- **D.** `(0, 0, 5, 7, 12)`

### Câu 20
Một `KhuyenMai` đang `DangHoatDong = true`, `NgayBatDau = 01/12/2026`, `NgayKetThuc = 07/12/2026`, `GioiHanLuotDung = 10`, `SoLuotDaDung = 9`, `DonHangToiThieu = 200_000m`. Xem `CoHieuLucNgay`:

```csharp
public bool CoHieuLucNgay(DateTime ngayBan)
{
    DateTime ngay = ngayBan.Date;
    return DangHoatDong && ngay >= NgayBatDau.Date && ngay <= NgayKetThuc.Date && ConLuotSuDung();
}
```

Đánh giá `DuDieuKienTai(ngayBan, tamTinh)` tại 3 mốc:
- **(T1)** `01/12/2026 00:00:00`, `tamTinh = 200_000m`
- **(T2)** `07/12/2026 23:59:59`, `tamTinh = 200_000m`
- **(T3)** `08/12/2026 00:00:00`, `tamTinh = 500_000m` (nếu `SoLuotDaDung` vẫn là `9`)

- **A.** (T1) `false`, (T2) `true`, (T3) `false`.
- **B.** (T1) `true`, (T2) `false`, (T3) `false`.
- **C.** (T1) `true`, (T2) `true`, (T3) `false`.
- **D.** (T1) `true`, (T2) `true`, (T3) `true`.

### Câu 21
Kiểm tra bộ ngoại lệ trong `KhuyenMai.KiemTraGiaTriKhuyenMai`:

```csharp
if (giaTriGiam <= 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
if (loaiGiamGia == LoaiGiamGiaKhuyenMai.PhanTram && giaTriGiam > 100m)
    throw new NgoaiLeQuyTacNghiepVu(...);
if (ngayKetThuc.Date < ngayBatDau.Date) throw new NgoaiLeQuyTacNghiepVu(...);
if (gioiHanLuotDung.HasValue && soLuotDaDung > gioiHanLuotDung.Value)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Cặp ngoại lệ nào ánh xạ **SAI** mã HTTP so với mã nguồn `KhuyenMai.cs`?

- **A.** `loaiGiamGia = PhanTram, giaTriGiam = 100.01m` → `NgoaiLeDuLieuKhongHopLe` (400).
- **B.** `giaTriGiam = 0m` (mọi loại giảm giá) → `NgoaiLeDuLieuKhongHopLe` (400).
- **C.** `ngayKetThuc.Date < ngayBatDau.Date` (sai thứ tự) → `NgoaiLeQuyTacNghiepVu` (422).
- **D.** `gioiHanLuotDung = 5, soLuotDaDung = 6` (vượt trần) → `NgoaiLeQuyTacNghiepVu` (422).

### Câu 22
Xem ràng buộc phạm vi `PhamViApDungKhuyenMai` trong `KhuyenMai.KiemTraGiaTriKhuyenMai` và hàm tính trần `TinhGiamGiaNoiBo`:

```csharp
case PhamViApDungKhuyenMai.ToanHoaDon:
    if (idThuocApDung.HasValue) throw new NgoaiLeDuLieuKhongHopLe(...);
    break;
case PhamViApDungKhuyenMai.TheoThuoc:
    if (!idThuocApDung.HasValue || idThuocApDung.Value <= 0) throw new NgoaiLeDuLieuKhongHopLe(...);
    break;
```

Một khuyến mãi `SoTienCoDinh`, `GiaTriGiam = 80_000m`, `GiamToiDa = 50_000m`, `ToanHoaDon`, `idThuocApDung = null` áp cho hóa đơn `TamTinh = 40_000m` (`DonHangToiThieu = 0m`) sẽ hợp lệ không và giảm bao nhiêu?

- **A.** Bị chặn `NgoaiLeDuLieuKhongHopLe` (400) vì `GiaTriGiam > GiamToiDa`.
- **B.** Hợp lệ khi tạo và trả về `40_000m` do kẹp hai lần theo trần và `TamTinh`.
- **C.** Hợp lệ khi tạo và trả về `50_000m` vì chỉ kẹp trần theo `GiamToiDa`.
- **D.** Bị chặn `NgoaiLeQuyTacNghiepVu` (422) khi tính do mức giảm vượt `TamTinh`.

### Câu 23
Một chương trình `KhuyenMai` có `PhamViApDung = TheoThuoc`, `IdThuocApDung = 7`, `PhanTram = 10%`, `GiamToiDa = null`, `DonHangToiThieu = 400_000m`. Giỏ hàng gồm:
- Dòng 1: Thuốc `#7` có `LaThuocKeDon = true` (Rx), `ThanhTien = 300_000m`
- Dòng 2: Thuốc `#7` có `LaThuocKeDon = false` (OTC), `ThanhTien = 200_000m`

Khi `GiamGiaKhuyenMaiStrategy.TinhGiamGiaChoThuoc` gọi `TinhSoTienGiamChoDanhSachHang(..., tamTinhKiemTraDieuKien: hoaDon.TamTinh)`, số tiền giảm trả về là bao nhiêu?

- **A.** `0m` vì giỏ hàng chứa thuốc kê đơn (Rx) trùng `IdThuocApDung = 7`.
- **B.** `50_000m` vì tổng tạm tính cả hai dòng đạt `500_000m >= 400_000m`.
- **C.** `30_000m` vì tính tỷ lệ `10%` trên dòng thuốc Rx giá trị lớn hơn.
- **D.** `20_000m` vì xét ngưỡng trên `500_000m`, giảm riêng dòng OTC `200_000m`.

### Câu 24
Xem `KiemTraDieuKienKhuyenMaiTrongGiaoDich` trong `BoApDungGiamGiaThanhToan.cs`:

```csharp
bool coThuocKhop = banDoThuoc.Values.Any(thuoc => KhopPhamVi(khuyenMaiApDung, thuoc));
bool coThuocKhongKeDonHopLe = banDoThuoc.Values.Any(thuoc => !thuoc.LaThuocKeDon && KhopPhamVi(khuyenMaiApDung, thuoc));
if (!coThuocKhongKeDonHopLe)
{
    string loiPhamVi = coThuocKhop
        ? $"... không áp dụng cho thuốc kê đơn (Rx)."
        : $"Giỏ hàng không có thuốc không kê đơn phù hợp phạm vi ...";
    throw new NgoaiLeQuyTacNghiepVu(loiPhamVi);
}
```

Xét hai giỏ hàng với khuyến mãi `TheoThuoc` (`IdThuocApDung = 7`):
- **(G1)** Chỉ chứa thuốc `#7` là thuốc kê đơn (`LaThuocKeDon = true`).
- **(G2)** Chỉ chứa thuốc `#9` là thuốc không kê đơn (`LaThuocKeDon = false`).

Kết quả chính xác là gì?

- **A.** (G1) ném 422 báo không áp dụng cho thuốc Rx; (G2) ném 422 báo thiếu thuốc phù hợp.
- **B.** (G1) ném 403 cấm áp giảm trên thuốc Rx; (G2) bỏ qua khuyến mãi và trả giảm `0m`.
- **C.** (G1) ném 422 báo thiếu thuốc phù hợp; (G2) ném 400 báo sai `IdThuocApDung`.
- **D.** (G1) và (G2) đều trả mức giảm `0m` thay vì ném ngoại lệ trong giao dịch.

### Câu 25
Xem đoạn chống cộng dồn giảm giá trong `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon`:

```csharp
bool coChienLuocGiamGia = !string.IsNullOrWhiteSpace(yeuCau.MaChienLuocGiamGia)
    && !string.Equals(yeuCau.MaChienLuocGiamGia.Trim(), HoaDon.MaChienLuocGiamGiaMacDinh, StringComparison.OrdinalIgnoreCase);
bool coDonGiaGhiDe = yeuCau.DanhSachMatHang.Any(dong => dong is not null && dong.DonGiaGhiDe.HasValue);
int soCheDoGiamGia = (coChienLuocGiamGia ? 1 : 0)
    + (yeuCau.SoDiemQuyDoi > 0 ? 1 : 0)
    + (yeuCau.SoTienGiamThuCong > 0m ? 1 : 0)
    + (coDonGiaGhiDe ? 1 : 0);
if (soCheDoGiamGia > 1) throw new NgoaiLeQuyTacNghiepVu(...);
```

Tổ hợp yêu cầu nào sau đây **KHÔNG** bị chặn bởi `soCheDoGiamGia > 1`?

- **A.** `MaChienLuocGiamGia = "NONE"`, `SoDiemQuyDoi = 0`, `SoTienGiamThuCong = 5_000m`, có 1 dòng `DonGiaGhiDe = 90_000m`.
- **B.** `MaChienLuocGiamGia = "MEMBER_TIER"`, `SoDiemQuyDoi = 10`, `SoTienGiamThuCong = 0m`, `DonGiaGhiDe = null`.
- **C.** `MaChienLuocGiamGia = "NONE"`, `SoDiemQuyDoi = 20`, `SoTienGiamThuCong = 0m`, `DonGiaGhiDe = null`.
- **D.** `MaChienLuocGiamGia = "BULK_ORDER"`, `SoDiemQuyDoi = 0`, `SoTienGiamThuCong = 10_000m`, `DonGiaGhiDe = null`.

### Câu 26
Cấu hình mặc định trong `CauHinhNghiepVuHeThong`: `MacDinhGiaTriQuyDoiMotDiem = 1_000`, `MacDinhPhanTramDoiDiemToiDa = 50`. Khách hàng có `200` điểm mua đơn `TamTinh = 199_999m`. Xem `ApDungGiamGiaQuyDoiDiem`:

```csharp
decimal soTienQuyDoi = soDiemQuyDoi * giaTriMotDiem;
decimal hanMucToiDa = decimal.Floor(hoaDon.TamTinh * phanTramToiDa / 100m);
if (soTienQuyDoi > hanMucToiDa)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Số điểm tối đa khách hàng đổi được và kết quả khi thử đổi `100` điểm lần lượt là gì?

- **A.** Tối đa `100` điểm (`100_000m` do làm tròn lên); đổi `100` điểm thành công.
- **B.** Tối đa `99` điểm (`hanMucToiDa = 99_999m`); đổi `100` điểm ném `NgoaiLeDuLieuKhongHopLe` (400).
- **C.** Tối đa `99` điểm (`hanMucToiDa = 99_999m`); đổi `100` điểm thành công do kẹp trần tự động.
- **D.** Tối đa `99` điểm (`hanMucToiDa = 99_999m`); đổi `100` điểm ném `NgoaiLeQuyTacNghiepVu` (422).

### Câu 27
Với cấu hình mặc định `ChoPhepNhanVienGiamGiaThuCong = false`, xét hai tình huống trong `BoApDungGiamGiaThanhToan.cs`:
- **(T1)** `DuocSi` thanh toán với `SoTienGiamThuCong = 10_000m`.
- **(T2)** Áp dụng `KM:TET2026` (có `KhuyenMaiLienKet != null`) nhưng đơn chưa đạt `DonHangToiThieu` nên `tienGiam == 0m`.

Kết quả đúng của **(T1)** và **(T2)** là gì?

- **A.** (T1) ném `NgoaiLeKhongCoQuyenTruyCap` (403); (T2) lưu `hoaDon.MaChienLuocGiamGia = "NONE"`.
- **B.** (T1) ném `NgoaiLeQuyTacNghiepVu` (422); (T2) lưu `hoaDon.MaChienLuocGiamGia = "KM:TET2026"`.
- **C.** (T1) ném `NgoaiLeKhongCoQuyenTruyCap` (403); (T2) ném `NgoaiLeQuyTacNghiepVu` (422).
- **D.** (T1) cho phép nếu giảm `<= 5%`; (T2) lưu `hoaDon.MaChienLuocGiamGia = "NONE"`.

### Câu 28
Xét hai hàm kiểm tra trong `BoApDungGiamGiaThanhToan.cs` và `BoKiemTraHopLeThanhToan.cs`:

```csharp
// ThuTachSoDiemQuyDoi:
return int.TryParse(chuoiDiem, out soDiemQuyDoi) && soDiemQuyDoi > 0;
// PhanQuyenVaKiemTraYeuCauBanHang (BoQuaKhoaCanHan == true):
if (nguoiDungHienTai.VaiTro != VaiTroNguoiDung.QuanTriVien)
    throw new NgoaiLeKhongCoQuyenTruyCap(...);
if (cungCapCauHinh is not null && !cungCapCauHinh.HienTai.ChoPhepQuanTriMoKhoaCanHan)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Phát biểu nào sau đây **ĐÚNG**?

- **A.** `ThuTachSoDiemQuyDoi("POINTS:0", out d)` trả `true` với `d = 0`; `DuocSi` bật `BoQuaKhoaCanHan` bị HTTP 422.
- **B.** `ThuTachSoDiemQuyDoi("POINTS:0", out d)` trả `false`; `DuocSi` bật `BoQuaKhoaCanHan` bị HTTP 403 dù cấu hình tắt.
- **C.** `ThuTachSoDiemQuyDoi("points:25", out d)` trả `false` do phân biệt hoa thường; `QuanTriVien` nhận 403 khi cấu hình tắt.
- **D.** `HeSoQuyDoi = 0` trong `NhomVaKiemTraMatHang` ném `NgoaiLeQuyTacNghiepVu` (HTTP 422) thay vì `NgoaiLeDuLieuKhongHopLe`.

---

## Phần 4: Ca biên Đổi/Trả hàng `PhieuDoiTra`, `ChiTietPhieuDoiTra` & `DichVuDoiTra` (Câu 29–40)

### Câu 29
Một hóa đơn gốc có `NgayLap = 01/12/2026 23:55:00`. `PhieuDoiTra` dùng `soNgayDoiTraToiDa = null` (mặc định `7` ngày). Xem `DamBaoTrongThoiHanDoiTra`:

```csharp
int gioiHanNgay = soNgayDoiTraToiDa is > 0 ? soNgayDoiTraToiDa.Value : SoNgayDoiTraToiDa;
int soNgayDaQua = (NgayLap.Date - ngayLapHoaDonGoc.Date).Days;
if (soNgayDaQua > gioiHanNgay)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

Xét hai phiếu đổi trả: **(P1)** `NgayLap = 08/12/2026 00:05:00` và **(P2)** `NgayLap = 09/12/2026 00:01:00`. Kết quả đúng là gì?

- **A.** (P1) hợp lệ; (P2) ném `NgoaiLeChuyenTrangThaiKhongHopLe` (HTTP 422).
- **B.** (P1) hợp lệ (`6.01` ngày theo `TotalDays`); (P2) hợp lệ (`7.004` ngày vì cắt giờ).
- **C.** (P1) bị chặn vì vượt `7` ngày lịch; (P2) ném `NgoaiLeDuLieuKhongHopLe` (HTTP 400).
- **D.** (P1) hợp lệ (`soNgayDaQua = 7`); (P2) ném `NgoaiLeQuyTacNghiepVu` (HTTP 422).

### Câu 30
So sánh xử lý khi ngày thực hiện trước `NgayLap` của hóa đơn gốc ở `PhieuDoiTra.DamBaoTrongThoiHanDoiTra` với `HoaDon.Huy`:

```csharp
// PhieuDoiTra.DamBaoTrongThoiHanDoiTra:
if (NgayLap.Date < ngayLapHoaDonGoc.Date)
    throw new NgoaiLeQuyTacNghiepVu(...);
// HoaDon.Huy:
if (thoiDiemHuy < NgayLap)
    throw new NgoaiLeDuLieuKhongHopLe(...);
```

Nếu hóa đơn gốc lập `10/12/2026 14:00` và người dùng thao tác lúc `10/12/2026 10:00` (cùng ngày, sớm hơn 4 giờ), kết quả nào đúng?

- **A.** `PhieuDoiTra` ném `NgoaiLeQuyTacNghiepVu` (422); `HoaDon.Huy` ném `NgoaiLeDuLieuKhongHopLe` (400).
- **B.** `PhieuDoiTra` ném `NgoaiLeDuLieuKhongHopLe` (400); `HoaDon.Huy` ném `NgoaiLeQuyTacNghiepVu` (422).
- **C.** `PhieuDoiTra` vượt kiểm tra `.Date`; `HoaDon.Huy` ném `NgoaiLeDuLieuKhongHopLe` (400).
- **D.** Cả hai đều vượt kiểm tra ngày giờ vì thao tác cùng thuộc ngày `10/12/2026`.

### Câu 31
Khi Repository hydrate một `PhieuDoiTra` từ CSDL có sẵn `tongTienHoan = 120_000m`, constructor đặt `_coTongTienHoanBanDau = tongTienHoan > 0m`. Xem `NapDongChiTietDaCo`:

```csharp
if (_danhSachChiTiet.Any(dongHienCo => dongHienCo.IdLoThuoc == dong.IdLoThuoc))
    throw new NgoaiLeQuyTacNghiepVu(...);
_danhSachChiTiet.Add(dong);
if (!_coTongTienHoanBanDau) TinhLaiTong();
```

Giả sử phiếu nạp 1 dòng có `ThanhTienHoan = 100_000m` từ CSDL bị lệch, sau đó gọi `KiemTraBatBienNghiepVu()`. Điều gì xảy ra?

- **A.** `NapDongChiTietDaCo` tự sửa `TongTienHoan` thành `100_000m` nên `KiemTraBatBienNghiepVu` không lỗi.
- **B.** `NapDongChiTietDaCo` giữ `120_000m`, sau đó `KiemTraBatBienNghiepVu` ném `NgoaiLeQuyTacNghiepVu`.
- **C.** `NapDongChiTietDaCo` ném `NgoaiLeDuLieuKhongHopLe` (400) ngay khi phát hiện chênh lệch `20_000m`.
- **D.** `NapDongChiTietDaCo` bỏ qua kiểm tra `IdLoThuoc` trùng và ghi đè dòng chi tiết cũ bằng dòng mới.

### Câu 32
Một `PhieuDoiTra` đang ở trạng thái `Nhap` nhưng chưa thêm dòng chi tiết nào (`_danhSachChiTiet.Count == 0`). Nếu gọi `phieu.HoanTat()`:

```csharp
DamBaoTrangThai(TrangThaiChungTu.Nhap, "Hoàn tất phiếu trả hàng");
if (_danhSachChiTiet.Count == 0)
    throw new NgoaiLeQuyTacNghiepVu($"Phiếu trả hàng {MaPhieuDoiTra} phải có ít nhất một dòng thuốc ...");
```

Và nếu sau khi đã thêm 1 dòng rồi gọi `HoanTat()` thành công, gọi tiếp `ThemDongChiTiet(...)` thì hai ngoại lệ lần lượt là gì?

- **A.** `NgoaiLeQuyTacNghiepVu` (422) rồi `NgoaiLeChuyenTrangThaiKhongHopLe` (422).
- **B.** `NgoaiLeDuLieuKhongHopLe` (400) rồi `NgoaiLeQuyTacNghiepVu` (422).
- **C.** `NgoaiLeChuyenTrangThaiKhongHopLe` (422) cho cả hai lời gọi liên tiếp.
- **D.** `NgoaiLeQuyTacNghiepVu` (422) rồi `NgoaiLeKhongCoQuyenTruyCap` (403).

### Câu 33
Một `PhieuDoiTra` đã ở trạng thái `DaHuy`. Một `DuocSi` cố tình gọi `phieu.Huy(VaiTroNguoiDung.DuocSi, DateTime.Now, "Hủy nhầm")`. So với cùng thao tác trên `HoaDon` đang `DaHuy`, cặp ngoại lệ đúng (`PhieuDoiTra.Huy` / `HoaDon.Huy`) là gì?

- **A.** `NgoaiLeChuyenTrangThaiKhongHopLe` (422) / `NgoaiLeChuyenTrangThaiKhongHopLe` (422).
- **B.** `NgoaiLeKhongCoQuyenTruyCap` (403) / `NgoaiLeChuyenTrangThaiKhongHopLe` (422).
- **C.** `NgoaiLeChuyenTrangThaiKhongHopLe` (422) / `NgoaiLeKhongCoQuyenTruyCap` (403).
- **D.** `NgoaiLeKhongCoQuyenTruyCap` (403) / `NgoaiLeKhongCoQuyenTruyCap` (403).

### Câu 34
Đối chiếu `ChiTietPhieuDoiTra.GanVaoPhieuDoiTra` với `ChiTietHoaDon.GanVaoHoaDon`:

```csharp
// ChiTietPhieuDoiTra.cs
public void GanVaoPhieuDoiTra(int idPhieuDoiTra)
{
    if (idPhieuDoiTra <= 0) throw new NgoaiLeDuLieuKhongHopLe(...);
    IdPhieuDoiTra = idPhieuDoiTra;
}
```

Giả sử một `ChiTietPhieuDoiTra` đã có `IdPhieuDoiTra = 5`. Kết luận nào sau đây **ĐÚNG**?

- **A.** Gọi `GanVaoPhieuDoiTra(9)` ném `NgoaiLeQuyTacNghiepVu` giống `ChiTietHoaDon.GanVaoHoaDon(9)`.
- **B.** Constructor `ChiTietPhieuDoiTra` từ chối `idPhieuDoiTra = 0` và `donGiaHoanLichSu = 0m`.
- **C.** Gọi `GanVaoPhieuDoiTra(0)` được phép để tháo dòng chi tiết khỏi phiếu cũ.
- **D.** Gọi `GanVaoPhieuDoiTra(9)` ghi đè trực tiếp `IdPhieuDoiTra = 9` mà không ném ngoại lệ.

### Câu 35
Xem kiểm tra cờ `Thuoc.DuocPhepDoiTra` trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
ThongTinTomTatThuocDto? thongTinThuoc = _dichVuTruyVanKho?.LayThongTinThuoc(dongGoc.IdThuoc);
if (thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra)
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Thuốc '{thongTinThuoc.TenThuoc}' ({thongTinThuoc.DieuKienBaoQuan}) thuộc danh mục không được phép đổi trả (BR15).");
}
```

Nếu Unit Test khởi tạo `DichVuDoiTra` mà **không** truyền `dichVuTruyVanKho` (mặc định `null`) và đổi trả một thuốc bảo quản lạnh (`DuocPhepDoiTra = false`), điều gì xảy ra?

- **A.** Ném `NullReferenceException` (HTTP 500) ngay khi gọi phương thức `LayThongTinThuoc`.
- **B.** Constructor `DichVuDoiTra` ném `ArgumentNullException` vì thiếu phụ thuộc bắt buộc.
- **C.** Bỏ qua kiểm tra `DuocPhepDoiTra`, thuốc vẫn đổi trả được nếu đủ điều kiện khác.
- **D.** Mặc định coi như `DuocPhepDoiTra = false` và ném `NgoaiLeQuyTacNghiepVu` (HTTP 422).

### Câu 36
Một `HoaDon` gốc gồm đúng 1 dòng: **3 hộp** thuốc A, `DonGiaBanLichSu = 100_000m`, nên `TamTinh = 300_000m`, `SoTienGiam = 100_000m`, `TongThanhToan = 200_000m`. Khách trả làm 3 lần liên tiếp, mỗi lần **1 hộp**. Theo `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
decimal donGiaHoan = coGiamGia
    ? Math.Round((dongGoc.DonGiaBanLichSu * hoaDonGoc.TongThanhToan) / hoaDonGoc.TamTinh, 0, MidpointRounding.AwayFromZero)
    : dongGoc.DonGiaBanLichSu;
...
if (matHang.SoLuongTra * donGiaHoan > hanMucChoDongNay)
    donGiaHoan = Math.Floor(hanMucChoDongNay / matHang.SoLuongTra);
```

Số tiền hoàn ở `(lần 1, lần 2, lần 3)` lần lượt là bao nhiêu?

- **A.** `(66_667, 66_667, 66_667)` (tổng hoàn `200_001m` do làm tròn).
- **B.** `(66_667, 66_667, 66_666)` (tổng đúng `200_000m`, kẹp lần 3).
- **C.** `(66_666, 66_666, 66_666)` (tổng hoàn `199_998m` do cắt lẻ).
- **D.** `(66_667, 66_666, 66_666)` (tổng hoàn `199_999m` do kẹp sớm).

### Câu 37
Tiếp nối đoạn xử lý hạn mức trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
decimal donGiaGioiHan = Math.Floor(hanMucChoDongNay / matHang.SoLuongTra);
if (donGiaGioiHan <= 0m)
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Số tiền hoàn còn lại ({hanMucChoDongNay:N0} VNĐ) ... không đủ để hoàn cho {matHang.SoLuongTra} sản phẩm (BR15).");
}
donGiaHoan = donGiaGioiHan;
```

Giả sử hóa đơn gốc có `coGiamGia = true`, `hanMucHoanConLai = 1m`, `tongHoanPhieuNay = 0m`, khách trả `SoLuongTra = 2` sản phẩm của dòng còn đủ số lượng mua. Kết quả là gì?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP 422) vì `Math.Floor(1m / 2) == 0m`.
- **B.** Đặt `donGiaHoan = 0.5m` và hoàn tổng `1m` để khớp `TongThanhToan`.
- **C.** Đặt `donGiaHoan = 0m` và tạo dòng `ChiTietPhieuDoiTra` thành công.
- **D.** Ném `NgoaiLeDuLieuKhongHopLe` (HTTP 400) từ bên trong constructor `ChiTietPhieuDoiTra`.

### Câu 38
Trong `DichVuDoiTra.TaoVaHoanTatDoiTra`, một phiếu đổi trả có 2 dòng: dòng 1 đặt `HoanTonVeKho = true` và dòng 2 đặt `HoanTonVeKho = false`. Theo `ThucThiCapNhatDoiTraTrongGiaoDich`:

```csharp
if (danhSachHoanTon.Count > 0) _dichVuKho.HoanTonLoThuoc(danhSachHoanTon.AsReadOnly(), _donViCongViec);
if (danhSachHangLoi.Count > 0)
    _dichVuKho.GhiNhanHangLoiChoXuatHuy(phieuDoiTra.MaPhieuDoiTra, danhSachHangLoi.AsReadOnly(), idNguoiThucHien, ngayDoiTra, _donViCongViec);
...
_donViCongViec.XacNhanGiaoDich();
_trucSuKien.PhatSuKien(new SuKienPhieuDoiTraHoanTat(...));
```

Nếu `_dichVuKho.GhiNhanHangLoiChoXuatHuy(...)` ném ngoại lệ giữa chừng, điều gì xảy ra?

- **A.** Dòng 1 vẫn giữ tồn kho đã hoàn nhưng `_trucSuKien` không phát sự kiện hoàn tất.
- **B.** `HoanTacGiaoDich()` không chạy do khối `catch` chỉ bắt `NgoaiLeNghiepVuNhaThuoc`.
- **C.** `HoanTacGiaoDich()` rollback phiếu, tồn dòng 1 và điểm; không phát sự kiện.
- **D.** `SuKienPhieuDoiTraHoanTat` vẫn phát trước khi khối `catch` thực thi lệnh rollback.

### Câu 39
Quan sát thứ tự dòng lệnh trong `DichVuDoiTra.HuyPhieuDoiTra`:

```csharp
bool daHoanTatTruocDo = phieuDoiTra.TrangThai == TrangThaiChungTu.HoanTat;
phieuDoiTra.Huy(_nguoiDungHienTai.VaiTro!.Value, thoiDiemHuyHieuLuc, lyDo, ...);
...
_donViCongViec.BatDauGiaoDich();
```

Nếu Quản trị viên hủy một phiếu `HoanTat` đã quá 24 giờ, kết quả đúng về giao dịch, kho và sự kiện là gì?

- **A.** `BatDauGiaoDich()` đã mở trước nên bắt buộc gọi `HoanTacGiaoDich()`, không gọi `TruTonLoCuThe`.
- **B.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422) sau khi phát `SuKienPhieuDoiTraDaHuy(daHoanTatTruocDo: false)`.
- **C.** Phiếu giữ nguyên `HoanTat` nhưng `khachHang.TichDiem` vẫn bị gọi do thiếu kiểm tra trạng thái.
- **D.** `BatDauGiaoDich()` chưa mở; không trừ tồn kho, không tích điểm, không phát sự kiện hủy.

### Câu 40
Xem dòng truy vấn `daHoanTruocDo` trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
decimal daHoanTruocDo = coGiamGia && daTraTheoLo.Values.Any(sl => sl > 0)
    ? _khoPhieuDoiTra.LayTheoIdHoaDonGoc(hoaDonGoc.Id, _donViCongViec)
        .Where(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat)
        .Sum(phieu => phieu.TongTienHoan)
    : 0m;
```

Nếu lập trình viên **xóa bỏ** điều kiện `.Where(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat)` trên hóa đơn đã từng có 1 phiếu trả `HoanTat` (được tính vào `daTraTheoLo`) và 1 phiếu trả đã `DaHuy`, lỗi nghiệp vụ nào xuất hiện?

- **A.** `LayCacDongCoTheDoiTra` bị lỗi biên dịch vì dùng chung cùng biểu thức LINQ này.
- **B.** Hệ thống tự động hoàn tác luôn cả phiếu `HoanTat` khi tính tổng tiền đã hoàn.
- **C.** Tiền phiếu `DaHuy` bị cộng vào `daHoanTruocDo`, làm giảm sai `hanMucHoanConLai`.
- **D.** Phép tính `daHoanTruocDo` luôn trả về `0m` do phiếu `DaHuy` mang `TongTienHoan` âm.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | `HoaDon.Huy` kiểm tra chặt `khoangThoiGian > TimeSpan.FromHours(gioiHanGio)` nên đúng mốc `24:00:00` vẫn hợp lệ (`DaHuy`). Vượt 1 giây (`24:00:01`) ném `NgoaiLeQuyTacNghiepVu`, được middleware ánh xạ **HTTP 422**. Nhiễu A sai dấu (`>=`), C/D sai lớp ngoại lệ/HTTP. |
| 2 | **D** | Trong `HoaDon.Huy`, khối `if (TrangThai == TrangThaiChungTu.DaHuy)` đứng **trước** cả `if (thoiDiemHuy < NgayLap)` lẫn kiểm tra quyền `QuanTriVien`. Vì vậy kết quả là `NgoaiLeChuyenTrangThaiKhongHopLe` (**HTTP 422**). |
| 3 | **A** | Nhánh `HoanTat` chỉ cho `QuanTriVien` (HTTP 403 nếu khác). Nhánh `else if` (tức `Nhap`) cho `QuanTriVien` và `DuocSi`, chặn `NhanVienKho` bằng `NgoaiLeKhongCoQuyenTruyCap` (HTTP 403). |
| 4 | **C** | Biểu thức `soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa` tự rơi về `24` khi truyền `0` hoặc `-5`. Do đó 25 giờ > 24 giờ → ném `NgoaiLeQuyTacNghiepVu` (422), còn 20 giờ <= 24 giờ → hủy thành công. |
| 5 | **B** | Sau khi xóa lô `#20`, `TamTinh` giảm từ `200_000m` xuống `100_000m`. Vì `SoTienGiam` (`150_000m`) > `TamTinh`, `TinhLaiTaiChinh()` reset `SoTienGiam = 0m` và `MaChienLuocGiamGia = "NONE"`, rồi tính `TongThanhToan = 100_000m`. |
| 6 | **A** | Đây là bẫy tinh vi thật trong `HoaDon.cs`: constructor gộp `soTienGiam < 0m || soTienGiam > tamTinh` thành `NgoaiLeQuyTacNghiepVu` (422), khác với `ApDungSoTienGiam` tách riêng `soTienGiam < 0m` thành `NgoaiLeDuLieuKhongHopLe` (400). |
| 7 | **D** | Trong `HoaDon.HoanTat`: `diemThuong < 0` ném `NgoaiLeDuLieuKhongHopLe` (400); `!IdKhachHang.HasValue && diemThuong > 0` ném `NgoaiLeQuyTacNghiepVu` (422); `diemThuong == 0` chuyển `TrangThai = HoanTat`. |
| 8 | **C** | Phát biểu C **SAI** vì `ChungTuCoSo.DamBaoTrangThai` truyền `tenHanhDong` (ví dụ `"thêm chi tiết hóa đơn"`) vào tham số `trangThaiMucTieu` của `NgoaiLeChuyenTrangThaiKhongHopLe`, **không** phải chuỗi `"Nhap"`. |
| 9 | **A** | `ChiTietHoaDon` dùng `donGiaBanLichSu <= 0m` (chặn `0`) nhưng `giaVonLichSu < 0m` (cho phép `0`). `GanVaoHoaDon(5)` lặp lại không lỗi vì điều kiện chặn là `IdHoaDon > 0 && IdHoaDon != idHoaDon`. |
| 10 | **B** | `PhieuDoiTra.Huy` kiểm tra `vaiTroThucHien != QuanTriVien` ở đầu hàm (nên `DuocSi` bị chặn ngay cả khi phiếu `Nhap`) và không giới hạn `lyDo.Length <= 300` như `HoaDon.Huy`. Nhiễu C đảo ngược dấu/hàm. |
| 11 | **C** | `TinhHang` dùng `>=`: `< 100` → `CoBan`, `100..499` → `Bac`, `500..999` → `Vang`, `>= 1000` → `VIP`. Vậy `(99, 100, 499, 500, 999, 1000)` cho `(CoBan, Bac, Bac, Vang, Vang, VIP)`. |
| 12 | **D** | Khi `hangKhachHang.HasValue && hangKhachHang.Value != hangMongDoi`, constructor `KhachHang` ném `NgoaiLeDuLieuKhongHopLe` (**HTTP 400**), không phải 422 và không tự sửa hạng. |
| 13 | **B** | `decimal.Floor(9_999m / 10_000m) = 0`; `decimal.Floor(19_999m / 10_000m) = 1`; tham số `0m` không thỏa `is > 0m` nên rơi về `10_000m`, cho `decimal.Floor(25_000m / 10_000m) = 2`. |
| 14 | **A** | `505 - 10 = 495` (hạ từ `Vang` xuống `Bac`, `d1 = 10`). Sau đó `TruDiem(600)` dùng `Math.Min(495, 600) = 495`, kẹp `DiemTichLuy = 0`, hạ về `CoBan`, trả `d2 = 495`. |
| 15 | **D** | Phát biểu D **SAI** vì `TruDiem` có câu `if (diem == 0 || DiemTichLuy == 0) return 0;` thoát sớm trước khi gọi `DanhDauCapNhat`. Các phát biểu A, B, C đều khớp mã thật `KhachHang.cs`. |
| 16 | **C** | `KiemTraGioiTinh` chỉ chấp nhận `1, 2, 3` (hoặc `null`); `NgaySinh = ngaySinh?.Date` cắt giờ phút về `00:00`; `ChuanHoaChuoiTuyChon` chuyển chuỗi trắng `"   "` thành `null`. |
| 17 | **B** | `999_999 < 1_000_000` → `0`; `1_000_000 * 0.05 = 50_000`; `4_000_000 * 0.05 = 200_000`; `4_500_000 * 0.05 = 225_000` nhưng bị `Math.Min(..., 200_000m)` kẹp còn `200_000`. |
| 18 | **D** | `GiamGiaDonLonStrategy.TinhGiamGia` có bảo vệ `if (tamTinhToiThieu <= 0m || phanTramGiam <= 0 || phanTramGiam > 100 || tranGiam <= 0m) return 0m;` nên trả `0m` mà không ném ngoại lệ. |
| 19 | **A** | `null` → `0`; `CoBan` → `0`; `Bac`: `150 * 0.03 = 4.5` → `AwayFromZero` = `5`; `Vang`: `150 * 0.05 = 7.5` → `8`; `VIP`: `150 * 0.08 = 12`. |
| 20 | **C** | `CoHieuLucNgay` so sánh `.Date` trên đoạn đóng `[01/12/2026, 07/12/2026]` nên cả `01/12 00:00:00` và `07/12 23:59:59` đều `true`; `08/12 00:00:00` vượt `NgayKetThuc.Date` nên `false`. |
| 21 | **A** | Phương án A **SAI** vì điều kiện `PhanTram && giaTriGiam > 100m` ném `NgoaiLeQuyTacNghiepVu` (**HTTP 422**), không phải `NgoaiLeDuLieuKhongHopLe` (400). |
| 22 | **B** | `KiemTraGiaTriKhuyenMai` không cấm `GiaTriGiam > GiamToiDa`. Khi tính, `TinhGiamGiaNoiBo` kẹp `min(80_000, 50_000) = 50_000`, rồi kẹp tiếp `min(50_000, 40_000) = 40_000m`. |
| 23 | **D** | `tamTinhKiemTraDieuKien` nhận `hoaDon.TamTinh = 500_000m >= 400_000m` nên đạt điều kiện tối thiểu, nhưng trong vòng lặp `if (thuoc.LaThuocKeDon) continue;` nên `tamTinhDuDieuKien = 200_000m`, giảm `10% = 20_000m`. |
| 24 | **A** | Trong `BoApDungGiamGiaThanhToan`: (G1) có `coThuocKhop = true` và `coThuocKhongKeDonHopLe = false` → ném 422 báo không áp dụng cho Rx; (G2) cả hai đều `false` → ném 422 báo giỏ không có thuốc phù hợp phạm vi. |
| 25 | **C** | `coChienLuocGiamGia` loại trừ `"NONE"` (không phân biệt hoa thường), nên tổ hợp C chỉ có `soCheDoGiamGia = 1` (chỉ đổi điểm). Các tổ hợp A, B, D đều có `soCheDoGiamGia = 2` → bị chặn 422. |
| 26 | **D** | `hanMucToiDa = decimal.Floor(199_999m * 50 / 100m) = 99_999m`. Đổi 99 điểm (`99_000m`) hợp lệ; đổi 100 điểm (`100_000m > 99_999m`) ném `NgoaiLeQuyTacNghiepVu` (**HTTP 422**). |
| 27 | **A** | (T1) `ApDungGiamGiaThuCong` ném `NgoaiLeKhongCoQuyenTruyCap` (403) khi `DuocSi` giảm tay lúc cấu hình `false`. (T2) `maApDung` tự đổi sang `HoaDon.MaChienLuocGiamGiaMacDinh` (`"NONE"`) khi CTKM trả `tienGiam <= 0m`. |
| 28 | **B** | `ThuTachSoDiemQuyDoi` yêu cầu `soDiemQuyDoi > 0` nên `"POINTS:0"` trả `false`. Khi `BoQuaKhoaCanHan == true`, kiểm tra vai trò `QuanTriVien` (403) chạy trước kiểm tra cấu hình `ChoPhepQuanTriMoKhoaCanHan` (422). |
| 29 | **D** | `DamBaoTrongThoiHanDoiTra` lấy `(NgayLap.Date - ngayLapHoaDonGoc.Date).Days`: `08/12 - 01/12 = 7 <= 7` (hợp lệ), `09/12 - 01/12 = 8 > 7` → ném `NgoaiLeQuyTacNghiepVu` (**HTTP 422**). |
| 30 | **C** | `PhieuDoiTra` so sánh `.Date` nên cùng `10/12/2026` vẫn đi qua (`soNgayDaQua = 0`). `HoaDon.Huy` so sánh đầy đủ ngày giờ `thoiDiemHuy < NgayLap` nên ném `NgoaiLeDuLieuKhongHopLe` (**HTTP 400**). |
| 31 | **B** | Vì `_coTongTienHoanBanDau == true`, `NapDongChiTietDaCo` không gọi `TinhLaiTong()`, giữ nguyên `TongTienHoan = 120_000m`. Sau đó `KiemTraBatBienNghiepVu()` phát hiện `120_000 != 100_000` và ném `NgoaiLeQuyTacNghiepVu` (422). |
| 32 | **A** | `HoanTat()` trên phiếu rỗng ném `NgoaiLeQuyTacNghiepVu` (422) ở điều kiện `_danhSachChiTiet.Count == 0`. Khi phiếu đã `HoanTat`, `ThemDongChiTiet` bị `DamBaoTrangThai` ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422). |
| 33 | **B** | `PhieuDoiTra.Huy` kiểm tra quyền `QuanTriVien` đầu tiên → ném `NgoaiLeKhongCoQuyenTruyCap` (403). Ngược lại `HoaDon.Huy` kiểm tra `TrangThai == DaHuy` trước quyền → ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422). |
| 34 | **D** | Khác với `ChiTietHoaDon.GanVaoHoaDon`, `ChiTietPhieuDoiTra.GanVaoPhieuDoiTra` chỉ kiểm tra `idPhieuDoiTra <= 0` rồi gán đè `IdPhieuDoiTra = idPhieuDoiTra`, không chặn đổi từ phiếu `#5` sang `#9`. |
| 35 | **C** | Tham số `dichVuTruyVanKho` mặc định `null`, và lệnh dùng null-conditional `?.` kèm `thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra`, nên khi `null` kiểm tra này bị bỏ qua hoàn toàn. |
| 36 | **B** | `Math.Round(100_000 * 200_000 / 300_000, 0, AwayFromZero) = 66_667m`. Lần 1 hoàn `66_667` (còn `133_333`); lần 2 hoàn `66_667` (còn `66_666`); lần 3 bị kẹp bởi `hanMucChoDongNay` nên hoàn `66_666m`, tổng đúng `200_000m`. |
| 37 | **A** | `donGiaGioiHan = Math.Floor(1m / 2) = 0m`, thỏa `if (donGiaGioiHan <= 0m)` nên `DichVuDoiTra` ném `NgoaiLeQuyTacNghiepVu` (**HTTP 422**) trước khi tạo `ChiTietPhieuDoiTra`. |
| 38 | **C** | Toàn bộ thao tác lưu phiếu, hoàn tồn dòng 1, ghi nhận hàng lỗi dòng 2 và trừ điểm nằm trong cùng một `IDonViCongViec`. Khối `catch` (bắt mọi `Exception`) gọi `HoanTacGiaoDich()` rồi `throw`, nên không phát `SuKienPhieuDoiTraHoanTat`. |
| 39 | **D** | `phieuDoiTra.Huy(...)` được gọi **trước** `_donViCongViec.BatDauGiaoDich()`. Do quá 24 giờ, `Huy` ném 422 ngay lập tức nên không mở transaction, không gọi `TruTonLoCuThe`, không tích điểm và không phát sự kiện hủy. |
| 40 | **C** | Vì `LayTheoIdHoaDonGoc` trả cả phiếu `HoanTat` lẫn `DaHuy`, nếu bỏ `.Where(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat)` thì `TongTienHoan` của phiếu đã hủy vẫn bị tính vào `daHoanTruocDo`, làm giảm sai hạn mức hoàn còn lại. |

</details>
