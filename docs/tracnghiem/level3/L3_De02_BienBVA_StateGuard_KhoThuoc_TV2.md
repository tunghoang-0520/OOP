# Level 3 — Đề 02: Ca biên BVA, Chạy tay & State Guard TV2 (`NhaThuoc.KhoThuoc`)

> **Ánh xạ Checklist:** `Tiêu chí 3.3, 4.2, 4.4` (Phân hệ TV2 — `NhaThuoc.KhoThuoc`, Hoàng Vũ Tùng: quy tắc nghiệp vụ `BR01–BR04`, `BR13`, `BR15`, sơ đồ trạng thái/State Guard và bất biến miền `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `NhaCungCap`, `BoPhanBoFefo`, `DichVuKho`, `DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc`).

---

## Phần 1: Ca biên Hạn sử dụng, Cận hạn & Vòng đời `LoThuoc` (Câu 1–10)

### Câu 1

Trong `LoThuoc.cs`, một lô thuốc ở trạng thái `TrangThaiLoThuoc.DangBan` có `SoLuongTon = 20`, `HanSuDung = 15/06/2026`. Khi gọi `lo.TruTonKho(5, new DateTime(2026, 6, 15))` rồi gọi lại đúng lệnh đó lần thứ hai trên cùng thực thể `lo`, diễn biến ngoại lệ và trạng thái lần lượt là gì?

```csharp
if (TrangThai == TrangThaiLoThuoc.DaHuy || TrangThai == TrangThaiLoThuoc.HetHan)
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(TrangThai.ToString(), "TruTonKho", ...);
if (DaHetHanTai(ngayBan))
{
    TrangThai = TrangThaiLoThuoc.HetHan;
    DanhDauCapNhat(thoiDiemHienTai);
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```

- **A.** Lần 1 giữ nguyên `DangBan` và ném `NgoaiLeDuLieuKhongHopLe` (400); lần 2 vẫn ném `NgoaiLeDuLieuKhongHopLe` (400).
- **B.** Lần 1 đổi sang `HetHan` rồi ném `NgoaiLeQuyTacNghiepVu` (422); lần 2 ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422).
- **C.** Lần 1 giữ nguyên `DangBan` và ném `NgoaiLeQuyTacNghiepVu` (422); lần 2 tiếp tục ném `NgoaiLeQuyTacNghiepVu` (422).
- **D.** Lần 1 đổi sang `HetHan` và ném `NgoaiLeKhongDuTonKho` (409); lần 2 ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422).

### Câu 2

Xét hàm `DaHetHanTai` và `CanHanTai` của `LoThuoc` (giả sử `TrangThai == DangBan`, `SoLuongTon == 10`, `ngayThamChieu = 01/05/2026`, `soNgayCanhBao = 30`). Cặp ngày `HanSuDung` nào làm `CanHanTai` trả về đúng `(false, true, false)`?

```csharp
public bool DaHetHanTai(DateTime ngayThamChieu) => HanSuDung.Date <= ngayThamChieu.Date;
public bool CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao = 30)
{
    if (soNgayCanhBao <= 0) throw new NgoaiLeDuLieuKhongHopLe(...);
    return TrangThai == TrangThaiLoThuoc.DangBan && SoLuongTon > 0
        && HanSuDung.Date > ngayThamChieu.Date
        && HanSuDung.Date <= ngayThamChieu.Date.AddDays(soNgayCanhBao);
}
```

- **A.** `02/05/2026`, `31/05/2026`, `01/06/2026` tương ứng `(false, true, false)`.
- **B.** `01/05/2026`, `01/06/2026`, `02/06/2026` tương ứng `(false, true, false)`.
- **C.** `30/04/2026`, `30/05/2026`, `31/05/2026` tương ứng `(false, true, false)`.
- **D.** `01/05/2026`, `31/05/2026`, `01/06/2026` tương ứng `(false, true, false)`.

### Câu 3

Một lô `LoThuoc` được tạo với `SoLuongNhapBanDau = 50`, `SoLuongTon = 0`, `TrangThai = HetTon`, `HanSuDung = 10/06/2026`. Khi gọi `lo.HoanTonKho(10, new DateTime(2026, 6, 10))`, kết quả cuối cùng trên thực thể `lo` là gì?

```csharp
if (TrangThai == TrangThaiLoThuoc.DaHuy)
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(...);
SoLuongTon += soLuong;
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0)
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan : TrangThaiLoThuoc.DangBan;
```

- **A.** `SoLuongTon` tăng thành `10` và `TrangThai` chuyển từ `HetTon` sang `HetHan`, không ném ngoại lệ.
- **B.** Phương thức bị chặn ngay đầu hàm và ném `NgoaiLeChuyenTrangThaiKhongHopLe`, giữ nguyên `SoLuongTon = 0`.
- **C.** `SoLuongTon` tăng thành `10` và `TrangThai` chuyển từ `HetTon` sang `DangBan` vì `soLuong` hợp lệ.
- **D.** Phương thức ném `NgoaiLeQuyTacNghiepVu` do lô đã hết hạn tại ngày hoàn, giữ nguyên trạng thái `HetTon`.

### Câu 4

Cho một lô `LoThuoc` có `SoLuongNhapBanDau = 30`, `SoLuongTon = 12`, `TrangThai = TrangThaiLoThuoc.HetHan`. Khi gọi `lo.HoanTonKho(18, thoiDiem)` rồi gọi tiếp `lo.HoanTonKho(1, thoiDiem)`, kết quả nào đúng theo mã nguồn `LoThuoc.cs`?

- **A.** Lời gọi 1 ném `NgoaiLeChuyenTrangThaiKhongHopLe` do chặn `HetHan`; lời gọi 2 không được thực thi.
- **B.** Lời gọi 1 tăng tồn lên `30` và đổi sang `DangBan`; lời gọi 2 ném `NgoaiLeDuLieuKhongHopLe` (400).
- **C.** Lời gọi 1 tăng tồn lên `30` và giữ nguyên `HetHan`; lời gọi 2 ném `NgoaiLeQuyTacNghiepVu` (422).
- **D.** Lời gọi 1 tăng tồn lên `30` và giữ nguyên `HetHan`; lời gọi 2 ném `NgoaiLeKhongDuTonKho` (409).

### Câu 5

Trong `LoThuoc.TruNguocTonDaHoan`, một lô `TrangThai = HetHan` đang có `SoLuongTon = 8` (do hoàn hàng vào lô đã quá hạn khi hủy hóa đơn trước đó). Nếu Admin hủy phiếu đổi trả và gọi `lo.TruNguocTonDaHoan(8, ngayThamChieu)`, điều gì xảy ra?

```csharp
if (TrangThai == TrangThaiLoThuoc.DaHuy)
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(...);
if (SoLuongTon < soLuong)
    throw new NgoaiLeKhongDuTonKho(IdThuoc, soLuong, SoLuongTon, ...);
SoLuongTon -= soLuong;
if (SoLuongTon == 0 && TrangThai == TrangThaiLoThuoc.DangBan)
    TrangThai = TrangThaiLoThuoc.HetTon;
```

- **A.** `SoLuongTon` về `0` và `TrangThai` vẫn giữ nguyên `HetHan`, không đổi sang `HetTon`.
- **B.** `SoLuongTon` về `0` và `TrangThai` tự động chuyển từ `HetHan` sang `HetTon`.
- **C.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422) vì chỉ lô `DangBan` mới được phép trừ ngược.
- **D.** `SoLuongTon` về `0` và `TrangThai` tự động chuyển từ `HetHan` sang `DaHuy` theo `BR15`.

### Câu 6

Phát biểu nào sau đây là **SAI duy nhất** về `CoTheHuyPhieuNhap()` và `DanhDauHuyDoPhieuNhap()` trong `LoThuoc.cs`?

- **A.** Một lô `DangBan` đã xuất bán 5 viên rồi được `HoanTonKho(5)` khi còn hạn sẽ thỏa lại `CoTheHuyPhieuNhap()`.
- **B.** Một lô `HetHan` chưa từng bán (`SoLuongTon == SoLuongNhapBanDau`) vẫn trả về `true` từ `CoTheHuyPhieuNhap()`.
- **C.** `DanhDauHuyDoPhieuNhap` có phạm vi `internal` và tự kiểm tra `!CoTheHuyPhieuNhap()` để ném `NgoaiLeQuyTacNghiepVu`.
- **D.** Khi `DanhDauHuyDoPhieuNhap` chạy thành công, `SoLuongTon` bị đặt về `0` và `TrangThai` chuyển thành `DaHuy`.

### Câu 7

Xét hàm `LoThuoc.DieuChinhSoLuongTon` (BFD 3.3). Một lô `DangBan` có `SoLuongNhapBanDau = 40`, `SoLuongTon = 15`, `HanSuDung = 01/08/2026`. Nếu gọi `lo.DieuChinhSoLuongTon(50, new DateTime(2026, 7, 1))`, giá trị `(SoLuongNhapBanDau, SoLuongTon, TrangThai)` sau lời gọi là gì?

```csharp
if (soLuongThucTe > SoLuongNhapBanDau)
    SoLuongNhapBanDau = soLuongThucTe;
SoLuongTon = soLuongThucTe;
if (TrangThai != TrangThaiLoThuoc.HetHan)
    TrangThai = soLuongThucTe == 0 ? TrangThaiLoThuoc.HetTon
        : (DaHetHanTai(thoiDiemHienTai ?? DateTime.Today) ? TrangThaiLoThuoc.HetHan : TrangThaiLoThuoc.DangBan);
```

- **A.** Ném `NgoaiLeQuyTacNghiepVu` vì `soLuongThucTe = 50` lớn hơn `SoLuongNhapBanDau = 40`.
- **B.** `(40, 50, DangBan)` vì `SoLuongNhapBanDau` là bất biến lịch sử nên giữ nguyên `40`.
- **C.** `(50, 50, HetTon)` vì điều chỉnh dương vượt gốc sẽ buộc tạm khóa lô chờ duyệt lại.
- **D.** `(50, 50, DangBan)` vì `SoLuongNhapBanDau` được nâng lên `50` và lô chưa quá hạn.

### Câu 8

Vẫn xét `LoThuoc.DieuChinhSoLuongTon`: một lô đang có `TrangThai = HetHan`, `SoLuongTon = 12`, `HanSuDung = 01/05/2026`. Khi gọi lần lượt `DieuChinhSoLuongTon(0, 10/05/2026)` rồi `DieuChinhSoLuongTon(5, 10/05/2026)`, trạng thái sau hai lời gọi là gì?

- **A.** Sau lần 1 là `HetTon`; sau lần 2 chuyển sang `DangBan` do tồn dương trở lại.
- **B.** Sau lần 1 là `DaHuy`; sau lần 2 ném `NgoaiLeChuyenTrangThaiKhongHopLe`.
- **C.** Sau lần 1 vẫn giữ `HetHan`; sau lần 2 vẫn giữ `HetHan` do điều kiện `TrangThai != HetHan`.
- **D.** Sau lần 1 là `HetTon`; sau lần 2 chuyển lại `HetHan` do `DaHetHanTai(10/05/2026)` là `true`.

### Câu 9

Trong `LoThuoc.XuatHuyTonKho(int soLuongXuatHuy, DateTime? thoiDiemHienTai = null)`, một lô `DangBan` có `SoLuongTon = 10` bị gọi `XuatHuyTonKho(4)` (hủy một phần). Trạng thái và tồn kho của lô sau lời gọi là gì?

```csharp
SoLuongTon -= soLuongXuatHuy;
if (SoLuongTon == 0)
{
    TrangThai = TrangThaiLoThuoc.DaHuy;
}
DanhDauCapNhat(thoiDiemHienTai);
```

- **A.** `SoLuongTon = 6` và vẫn giữ `DangBan`; chỉ đổi sang `DaHuy` khi tồn kho về `0`.
- **B.** `SoLuongTon = 6` và đổi sang `DaHuy` ngay sau lần gọi xuất hủy đầu tiên này.
- **C.** `SoLuongTon = 6` và đổi sang `HetHan` để khóa xuất bán phần tồn kho còn lại.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (422) vì `XuatHuyTonKho` buộc hủy trọn `SoLuongTon = 10`.

### Câu 10

Kiểm tra các mốc biên trong hàm khởi tạo `LoThuoc(...)`: trường hợp truyền tham số nào dưới đây KHÔNG ném `NgoaiLeDuLieuKhongHopLe`?

```csharp
if (idPhieuNhap < 0) throw new NgoaiLeDuLieuKhongHopLe(...);
if (ngaySanXuat == default || hanSuDung == default || hanSuDung.Date <= ngaySanXuat.Date)
    throw new NgoaiLeDuLieuKhongHopLe(...);
if (soLuongTon < 0 || soLuongTon > soLuongNhapBanDau) throw new NgoaiLeDuLieuKhongHopLe(...);
if (giaVonLichSu <= 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
```

- **A.** `idPhieuNhap = 0`, `ngaySanXuat = 01/05/2026`, `hanSuDung = 01/05/2026`, `soLuongTon = 0`, `giaVonLichSu = 1m`.
- **B.** `idPhieuNhap = 0`, `ngaySanXuat = 01/05/2026`, `hanSuDung = 02/05/2026`, `soLuongTon = 0`, `giaVonLichSu = 1m`.
- **C.** `idPhieuNhap = 1`, `ngaySanXuat = 01/05/2026`, `hanSuDung = 02/05/2026`, `soLuongTon = 0`, `giaVonLichSu = 0m`.
- **D.** `idPhieuNhap = -1`, `ngaySanXuat = 01/05/2026`, `hanSuDung = 02/05/2026`, `soLuongTon = 10`, `giaVonLichSu = 1m`.

---

## Phần 2: Phân bổ `BoPhanBoFefo`, `DichVuKho` & Hoàn/Trừ ngược tồn kho (Câu 11–19)

### Câu 11

Trong `BoPhanBoFefo.PhanBo`, cấu hình `soNgayKhoaCanHan = 30`, `ngayBan = 01/06/2026`. Danh sách lô ứng viên `DangBan` của thuốc `#5` gồm: Lô A (`HSD = 01/07/2026`, tồn `10`), Lô B (`HSD = 02/07/2026`, tồn `5`). Khi gọi `PhanBo(5, 6, 01/06/2026, danhSach, ..., soNgayKhoaCanHan: 30)`, kết quả là gì?

```csharp
int tongTruocKhiKhoa = loDuocPhepBan.Sum(lo => lo.SoLuongTon);
IEnumerable<LoThuoc> loMoKhoa = soNgayKhoaCanHan > 0
    ? loDuocPhepBan.Where(lo => (lo.HanSuDung.Date - ngayBan.Date).Days > soNgayKhoaCanHan)
    : loDuocPhepBan;
int tongKhaDung = loHopLe.Sum(lo => lo.SoLuongTon);
if (tongKhaDung < soLuongYeuCau) { ... }
```

- **A.** Phân bổ `5` đơn vị từ Lô B và `1` từ Lô A, còn lại Lô A tồn `9` và Lô B tồn `0`.
- **B.** Phân bổ `6` đơn vị từ Lô A vì hiệu ngày `30` chưa vượt ngưỡng `soNgayKhoaCanHan`.
- **C.** Ném `NgoaiLeKhongDuTonKho` (409) vì tổng tồn khả dụng sau lọc còn `5 < 6`.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (422) vì `tongTruocKhiKhoa = 15 >= 6`, không trừ lô nào.

### Câu 12

Giữ nguyên 2 lô ở Câu 11 (`Lô A`: `HSD = 01/07/2026`, tồn `10`; `Lô B`: `HSD = 02/07/2026`, tồn `5`), `soNgayKhoaCanHan = 30`, `ngayBan = 01/06/2026`. Nếu gọi `PhanBo(5, 16, 01/06/2026, danhSach, ..., soNgayKhoaCanHan: 30)`, ngoại lệ nào được ném và mã HTTP từ `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** `NgoaiLeQuyTacNghiepVu` (HTTP `422`) vì Lô A nằm trong diện bị khóa cận hạn `30` ngày.
- **B.** `NgoaiLeChuyenTrangThaiKhongHopLe` (HTTP `422`) do Lô A đã bị khóa xuất bán cận hạn.
- **C.** `NgoaiLeKhongDuTonKho` (HTTP `409`) với `soLuongKhaDung = 5` do `15 < 16`.
- **D.** `NgoaiLeKhongDuTonKho` (HTTP `409`) với `soLuongKhaDung = 15` tính gộp cả Lô A cận hạn.

### Câu 13

Trong `BoPhanBoFefo.PhanBo`, thuốc `#7` có Lô 1 (`HSD = 10/08/2026`, tồn `4`) và Lô 2 (`HSD = 20/08/2026`, tồn `5`). Khi gọi `PhanBo(7, 10, 01/06/2026, [lo1, lo2])` (thiếu đúng `1` ĐVT), trạng thái của `lo1` và `lo2` sau ngoại lệ ra sao?

- **A.** `lo1.SoLuongTon` bị trừ về `0` (`HetTon`), `lo2.SoLuongTon` bị trừ về `0` rồi mới ném `NgoaiLeKhongDuTonKho`.
- **B.** `lo1.SoLuongTon` giữ nguyên `4` (`DangBan`), `lo2.SoLuongTon` giữ nguyên `5` vì kiểm tra trước vòng lặp.
- **C.** `lo1.SoLuongTon` bị trừ về `0` (`HetTon`), còn `lo2.SoLuongTon` giữ nguyên `5` vì dừng ở lô thiếu.
- **D.** Cả hai lô bị gọi `DanhDauCapNhat` rồi hoàn tác thủ công bằng `HoanTonKho` trong khối `catch`.

### Câu 14

So sánh thứ tự ưu tiên chọn lô trong `BoPhanBoFefo.PhanBo` khi `chienLuocXuatKho = "FIFO"` so với `"FEFO"` (kể cả khoảng trắng thừa `" fifo "`). Tiêu chí sắp xếp nào khớp đúng mã nguồn?

```csharp
bool dungFifo = string.Equals(chienLuocXuatKho?.Trim(), "FIFO", StringComparison.OrdinalIgnoreCase);
var loHopLe = (dungFifo
    ? loMoKhoa.OrderBy(lo => lo.NgayTao).ThenBy(lo => lo.IdPhieuNhap).ThenBy(lo => lo.Id)
    : loMoKhoa.OrderBy(lo => lo.HanSuDung.Date).ThenBy(lo => lo.Id)).ToList();
```

- **A.** `" fifo "` kích hoạt FIFO: `NgayTao` → `IdPhieuNhap` → `Id`; FEFO: `HanSuDung.Date` → `Id`.
- **B.** `" fifo "` không khớp do thừa khoảng trắng nên rơi về FEFO: `HanSuDung.Date` → `IdPhieuNhap`.
- **C.** FIFO sắp xếp `IdPhieuNhap` → `NgaySanXuat` → `Id`; FEFO sắp xếp `HanSuDung.Date` → `NgayTao`.
- **D.** FIFO sắp xếp `NgayTao.Date` → `Id`; FEFO sắp xếp `HanSuDung.Date` → `SoLuongTon` → `Id`.

### Câu 15

Trong `DichVuKho.PhanBoVaTruKhoFefo(..., bool boQuaKhoaCanHan)`, có hai nhánh gọi khác nhau khi truyền `boQuaKhoaCanHan: true`. Trường hợp nào **không** bị ném `NgoaiLeQuyTacNghiepVu` về cấu hình mở khóa cận hạn?

```csharp
CauHinhNghiepVuHeThong? cauHinh = _cungCapCauHinh?.HienTai;
if (boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true)
{
    throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống không cho phép mở khóa bán lô cận hạn.");
}
int soNgayKhoa = boQuaKhoaCanHan ? 0 : (cauHinh?.SoNgayKhoaCanHan ?? 0);
```

- **A.** `_cungCapCauHinh` khác `null` và `cauHinh` trả về `null` do chưa nạp cấu hình kho.
- **B.** `_cungCapCauHinh` khác `null`, `ChoPhepQuanTriMoKhoaCanHan == false`, `SoNgayKhoaCanHan == 0`.
- **C.** `_cungCapCauHinh` khác `null`, `ChoPhepQuanTriMoKhoaCanHan == false`, `SoNgayKhoaCanHan == 30`.
- **D.** `_cungCapCauHinh` bằng `null` khi khởi tạo `DichVuKho`, khi đó `soNgayKhoa` được đặt `0`.

### Câu 16

Quan sát `DichVuKho.PhanBoVaTruKhoFefo`: giả sử thuốc `#3` có 3 lô được phép bán (Lô 1, Lô 2, Lô 3), nhưng `BoPhanBoFefo.PhanBo` chỉ lấy tồn từ Lô 1 và Lô 2. Các lệnh nào xảy ra sau đó trong `DichVuKho`?

- **A.** Gọi `_khoLoThuoc.CapNhat` cho cả 3 lô rồi phát `SuKienTonKhoThayDoi` ngay trước khi `Commit`.
- **B.** Gọi `_khoLoThuoc.CapNhat` cho Lô 1 và Lô 2 rồi phát `SuKienTonKhoThayDoi` trực tiếp không chờ `Commit`.
- **C.** Gọi `_khoLoThuoc.CapNhat` cho đúng Lô 1, Lô 2 và đăng ký `SuKienTonKhoThayDoi` qua `DangKySauCommit`.
- **D.** Gọi `_khoLoThuoc.CapNhat` cho đúng Lô 1, Lô 2 và bỏ qua phát sự kiện nếu Lô 3 vẫn còn tồn.

### Câu 17

Trong `DichVuKho.HoanTonLoThuoc`, một danh sách hoàn gồm 2 phần tử trỏ cùng `IdLoThuoc = 9`: phần tử 1 có `SoLuong = 6`, phần tử 2 có `SoLuong = 5`. Lô `#9` đang `DangBan`, `SoLuongNhapBanDau = 20`, `SoLuongTon = 10`. Chuyện gì xảy ra?

```csharp
Dictionary<int, int> soLuongTheoLo = GopSoLuongTheoIdLo(danhSachLo, ...);
foreach ((int idLo, int tongSoLuong) in soLuongTheoLo)
{
    LoThuoc lo = _khoLoThuoc.LayTheoId(idLo, donViCongViec) ?? ...;
    lo.HoanTonKho(tongSoLuong, thoiDiemHienTai);
    _khoLoThuoc.CapNhat(lo, donViCongViec);
}
```

- **A.** Hoàn được `6` đơn vị, cập nhật lô `#9` thành tồn `16`, sau đó mới ném `NgoaiLeQuyTacNghiepVu` ở dòng 2.
- **B.** Gộp thành `11`, rồi `lo.HoanTonKho(11)` ném `NgoaiLeQuyTacNghiepVu` (422), chưa gọi `CapNhat`.
- **C.** Ném `NgoaiLeDuLieuKhongHopLe` (400) ngay trong `GopSoLuongTheoIdLo` khi phát hiện trùng `IdLoThuoc`.
- **D.** Gộp thành `11` đơn vị nhưng kẹp trần hoàn tối đa `10` đơn vị cho khớp `SoLuongNhapBanDau = 20`.

### Câu 18

Xét `DichVuKho.GhiNhanHangLoiChoXuatHuy` khi `maPhieuDoiTra` có độ dài `32` ký tự: `"DT-20261226-CHI-NHANH-01-ABCDE99"`. Nếu `_khoPhieuXuatHuy` được truyền là `null` và `danhSachHangLoi` rỗng vs có 1 phần tử, kết quả lần lượt là gì?

```csharp
if (danhSachHangLoi.Count == 0) return;
if (_khoPhieuXuatHuy is null)
    throw new InvalidOperationException("IKhoPhieuXuatHuy chưa được cấu hình cho DichVuKho.");
string maChuan = maPhieuDoiTra.Trim();
string maTho = $"PXH-RT-{maChuan}";
string maXuatHuy = maTho.Length <= 30 ? maTho : $"PXH-RT-{maChuan[^23..]}";
```

- **A.** Khi rỗng ném `InvalidOperationException`; khi có 1 dòng sẽ cắt `PXH-RT-` kèm `23` ký tự đầu của mã.
- **B.** Khi rỗng ném `NgoaiLeDuLieuKhongHopLe`; khi có 1 dòng sẽ cắt chuỗi mã từ trái sang đúng `30` ký tự.
- **C.** Khi rỗng trả về ngay không lỗi; khi có 1 dòng sẽ ném `NgoaiLeQuyTacNghiepVu` (422) do thiếu kho.
- **D.** Khi rỗng trả về ngay; khi có 1 dòng ném `InvalidOperationException` (có kho sẽ lấy `23` ký tự cuối).

### Câu 19

Nếu đổi dòng `if (!donViCongViec.DangCoGiaoDich)` thành bỏ qua trong `DichVuKho.TruTonLoCuThe`, rủi ro nào phát sinh trực tiếp theo cơ chế của `DichVuKho`?

- **A.** `PhatBanChupTonKho` rơi vào nhánh `else`, phát `SuKienTonKhoThayDoi` trước khi giao dịch commit.
- **B.** `GopSoLuongTheoIdLo` mất kiểm tra `checked(...)`, khiến tổng số lượng trừ ngược có thể bị tràn số.
- **C.** `TruNguocTonDaHoan` tự bỏ qua chốt chặn `DaHuy` khi thiếu ngữ cảnh giao dịch `IDonViCongViec`.
- **D.** `_khoThuoc.LayTheoId` buộc phải có giao dịch đang mở nên lập tức ném `NgoaiLeTruyCapDuLieu` (500).

---

## Phần 3: Phiếu nhập kho, Kiểm soát biên `BR01`/`BR02` & `DichVuNhapKho` (Câu 20–27)

### Câu 20

Trong `ChiTietPhieuNhap.cs`, `SoNgayHanDungToiThieuKhiNhap = 30`. Một dòng phiếu nhập có `ngayNhap = 01/06/2026`, `ngaySanXuat = 01/06/2026`. Cặp giá trị `(hanSuDung, ketQua)` nào mô tả đúng `KiemTraHanDungKhiNhap(ngayNhap)`?

```csharp
if (NgaySanXuat.Date > ngayNhap.Date)
    throw new NgoaiLeDuLieuKhongHopLe(...);
if (HanSuDung.Date <= ngayNhap.Date.AddDays(SoNgayHanDungToiThieuKhiNhap))
    throw new NgoaiLeQuyTacNghiepVu(...);
```

- **A.** `01/07/2026` hợp lệ; `30/06/2026` ném `NgoaiLeQuyTacNghiepVu` (422).
- **B.** `01/07/2026` ném `NgoaiLeDuLieuKhongHopLe` (400); `02/07/2026` hợp lệ.
- **C.** `01/07/2026` ném `NgoaiLeQuyTacNghiepVu` (422); `02/07/2026` hợp lệ.
- **D.** `02/07/2026` ném `NgoaiLeQuyTacNghiepVu` (422); `03/07/2026` hợp lệ.

### Câu 21

Khi tạo `ChiTietPhieuNhap` với `donGiaNhap = 0m` hoặc `ngaySanXuat = 02/06/2026` (với `ngayNhap = 01/06/2026`, `hanSuDung = 01/12/2026`), ngoại lệ nào bị ném và mã HTTP tương ứng là gì?

- **A.** Cả hai ném `NgoaiLeDuLieuKhongHopLe` (400); riêng `ngaySanXuat > ngayNhap` chặn ở `KiemTraHanDungKhiNhap`.
- **B.** `donGiaNhap = 0m` ném `NgoaiLeQuyTacNghiepVu` (422); `ngaySanXuat > ngayNhap` ném `NgoaiLeDuLieuKhongHopLe` (400).
- **C.** `donGiaNhap = 0m` hợp lệ cho hàng tặng kèm; `ngaySanXuat > ngayNhap` ném ngay trong Constructor.
- **D.** Cả hai đều bị chặn ngay trong Constructor `ChiTietPhieuNhap` bằng `NgoaiLeQuyTacNghiepVu` (422).

### Câu 22

Một `PhieuNhap` có `NgayLap = 01/05/2026`, chứa 1 dòng thuốc hợp lệ có `HanSuDung = 10/06/2026` (lúc lập cách `40` ngày). Đến ngày `15/05/2026` mới gọi `phieuNhap.DuyetPhieu(new DateTime(2026, 5, 15))`. Điều gì xảy ra?

```csharp
DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt nhập kho");
KiemTraBatBienNghiepVu();
DateTime ngayDuyet = thoiDiemHienTai ?? DateTime.Now;
foreach (var dong in _danhSachChiTiet)
    dong.KiemTraHanDungKhiNhap(ngayDuyet);
TrangThai = TrangThaiChungTu.HoanTat;
```

- **A.** Duyệt thành công vì `KiemTraBatBienNghiepVu()` đã kiểm tra theo `NgayLap = 01/05/2026` (còn 40 ngày).
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` (400) vì `ngayDuyet` trễ hơn `NgayLap` quá 7 ngày.
- **C.** Duyệt thành công nhưng tự động đánh dấu `LoThuoc` mới sinh ở trạng thái `HetHan`.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (422) vì `10/06/2026 <= 15/05/2026 + 30 ngày` (`14/06/2026`).

### Câu 23

Chạy tay `PhieuNhap.TinhTongTien()` và `SoTienTangCongNo` với `TinhTamTinh() = 1005m`, `SoTienChietKhau = 0m`, `PhanTramVat = 5m`, `SoTienDaThanhToan = 500m`. Kết quả đúng theo `PhieuNhap.cs` là bao nhiêu?

```csharp
decimal sauChietKhau = Math.Max(0m, tamTinh - SoTienChietKhau);
decimal tienVatHieuLuc = PhanTramVat > 0m
    ? Math.Round(sauChietKhau * (PhanTramVat / 100m), 0, MidpointRounding.AwayFromZero)
    : SoTienVat;
return Math.Round(sauChietKhau + tienVatHieuLuc, 0, MidpointRounding.AwayFromZero);
```

- **A.** `TongTienNhap = 1055m` (làm tròn `50.25m` xuống `50m`), `SoTienTangCongNo = 555m`; nếu `tamTinh = 1010m` thì VAT `50.5m` làm tròn về `50m` (`ToEven`).
- **B.** `TongTienNhap = 1055m` (`50.25m` → `50m`), `SoTienTangCongNo = 555m`; nếu `tamTinh = 1010m` thì VAT `50.5m` làm tròn lên `51m` (`AwayFromZero`).
- **C.** `TongTienNhap = 1055.25m` giữ nguyên phần thập phân VAT, còn `SoTienTangCongNo` làm tròn thành `555m`.
- **D.** `TongTienNhap = 1056m` (`50.25m` làm tròn lên `51m`), `SoTienTangCongNo = 556m` do luôn làm tròn trần.

### Câu 24

Trong `PhieuNhap.cs`, giả sử `TinhTamTinh() = 500000m`, `PhanTramVat = 0m`, `SoTienVat = 0m`. Giá trị nào của `SoTienChietKhau` và `SoTienDaThanhToan` vượt qua `KiemTraBatBienNghiepVu()` mà không ném ngoại lệ?

- **A.** `SoTienChietKhau = 500001m` và `SoTienDaThanhToan = 0m` (nhờ `Math.Max(0m, ...)` kẹp sàn).
- **B.** `SoTienChietKhau = 100000m` và `SoTienDaThanhToan = 400001m` (nhờ `SoTienTangCongNo` kẹp sàn `0m`).
- **C.** `SoTienChietKhau = 500000m` và `SoTienDaThanhToan = 0m` (biên trên hợp lệ `== tamTinh`).
- **D.** `SoTienChietKhau = 500000m` và `SoTienDaThanhToan = 1m` (chiết khấu tối đa vẫn cho tạm ứng).

### Câu 25

Xét `DichVuNhapKho.DuyetPhieuNhap` (trong tệp `DichVuNhapHang.cs`). Khi phiếu nhập đã trả đủ 100% (`SoTienDaThanhToan == TongTienNhap`) và duyệt thành công 2 dòng thuốc cùng `IdThuoc = 4` (2 số lô khác nhau), trình tự thao tác nào đúng?

```csharp
decimal tienTangCongNo = phieuNhap.SoTienTangCongNo;
if (tienTangCongNo > 0m) { nhaCungCap.TangCongNo(tienTangCongNo, thoiDiemHieuLuc); _khoNhaCungCap.CapNhat(...); }
_donViCongViec.XacNhanGiaoDich();
...
PhatSuKienTonKho(cacLoMoiTao.Select(lo => lo.IdThuoc), ...);
```

- **A.** Gọi `nhaCungCap.TangCongNo(0m)` và phát `SuKienTonKhoThayDoi` 2 lần cho thuốc `#4` trước `Commit`.
- **B.** Bỏ qua cập nhật NCC rồi phát `SuKienTonKhoThayDoi` 2 lần cho thuốc `#4` sau `XacNhanGiaoDich`.
- **C.** Bỏ qua cập nhật NCC rồi đăng ký `SuKienTonKhoThayDoi` qua `DangKySauCommit` của `IDangKySauCommit`.
- **D.** Bỏ qua `TangCongNo`, `CapNhat` NCC; `Commit` rồi phát `SuKienTonKhoThayDoi` 1 lần nhờ `.Distinct()`.

### Câu 26

Trong `DichVuNhapKho.HuyPhieuNhap(idPhieuNhap, lyDo)`: giả sử phiếu nhập đang `HoanTat`, có 2 lô A (`DangBan`, tồn đủ 100%) và B (`DangBan`, đã bán 1 viên). Điều gì xảy ra trong giao dịch?

- **A.** `coLoDaSuDung == true`, ném `NgoaiLeQuyTacNghiepVu` (422), rollback nên hai lô A, B còn nguyên.
- **B.** Lô A bị gọi `DanhDauHuyDoPhieuNhap`, tới lô B mới ném lỗi rồi dừng mà không rollback lô A.
- **C.** Phiếu chuyển sang `DaHuy` nhưng chỉ giảm trừ công nợ NCC cho phần giá trị của lô A chưa bán.
- **D.** `phieuNhap.HuyPhieu` ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422) vì mọi phiếu `HoanTat` đều cấm hủy.

### Câu 27

Trong `PhieuNhap.ThemDongChiTiet`: phiếu `PN01` đã có dòng `(IdThuoc = 2, SoLo = "LO-A1")`. Nếu gọi thêm dòng `(IdThuoc = 2, SoLo = "lo-a1")` và sau đó thử thêm `(IdThuoc = 3, SoLo = "LO-A1")`, kết quả lần lượt là gì?

- **A.** Cả hai lời gọi đều ném `NgoaiLeQuyTacNghiepVu` vì số lô phải duy nhất trên toàn phiếu nhập.
- **B.** Cả hai lời gọi đều thành công vì so sánh số lô phân biệt chữ hoa/chữ thường.
- **C.** Dòng `(2, "lo-a1")` bị chặn bởi `NgoaiLeQuyTacNghiepVu`; dòng `(3, "LO-A1")` được thêm bình thường.
- **D.** Dòng `(2, "lo-a1")` bị chặn bởi `NgoaiLeDuLieuKhongHopLe`; dòng `(3, "LO-A1")` được thêm bình thường.

---

## Phần 4: Phiếu xuất hủy, Tách bạch `BR04` & `PXH-RT-` trong `DichVuXuatHuy` (Câu 28–33)

### Câu 28

Xét thứ tự các chốt bảo vệ trong `PhieuXuatHuy.DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai = null)`. Một phiếu `PXH01` đang ở trạng thái `HoanTat` với `IdNguoiLap = 7`. Nếu gọi `phieu.DuyetPhieu(7)` thì ngoại lệ nào bị ném?

```csharp
DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt xuất hủy");
if (idNguoiDuyet <= 0)
    throw new NgoaiLeDuLieuKhongHopLe("Mã người duyệt xuất hủy phải lớn hơn 0.");
if (idNguoiDuyet == IdNguoiLap)
    throw new NgoaiLeQuyTacNghiepVu("Người lập phiếu xuất hủy không được tự duyệt phiếu của chính mình (BR04).");
KiemTraBatBienNghiepVu();
```

- **A.** `NgoaiLeQuyTacNghiepVu` (422) do vi phạm tách bạch nhiệm vụ `BR04` tự lập tự duyệt.
- **B.** `NgoaiLeChuyenTrangThaiKhongHopLe` (422) vì `DamBaoTrangThai(Nhap)` chạy đầu tiên.
- **C.** `NgoaiLeKhongCoQuyenTruyCap` (403) vì người lập không có quyền duyệt chứng từ.
- **D.** `NgoaiLeDuLieuKhongHopLe` (400) vì không thể duyệt lại phiếu đã có `IdNguoiDuyet`.

### Câu 29

Một Quản trị viên có `IdNguoiDung = 1` tự lập `PhieuXuatHuy` có 1 lô thuốc hợp lệ (`TrangThai = Nhap`, `IdNguoiLap = 1`), sau đó tự gọi `DichVuXuatHuy.DuyetPhieuXuatHuy(id)` (trong tệp `DichVuXuatHuyKho.cs`). Điều gì xảy ra?

- **A.** Qua cổng RBAC `QuanTriVien`, nhưng `phieu.DuyetPhieu(1)` ném `NgoaiLeQuyTacNghiepVu` (422) theo `BR04`.
- **B.** Duyệt thành công sang `HoanTat` vì `QuanTriVien` được phép bỏ qua quy tắc tách bạch `BR04`.
- **C.** Bị `KiemTraVaiTro.YeuCauVaiTro` chặn ngay đầu hàm và ném `NgoaiLeKhongCoQuyenTruyCap` (403).
- **D.** Bị chặn sớm tại `TaoPhieuXuatHuyTam` vì `QuanTriVien` không có quyền tự lập phiếu xuất hủy.

### Câu 30

Trong `DichVuXuatHuy.DuyetPhieuXuatHuy`, khi duyệt một phiếu tự sinh từ đổi trả hàng lỗi có mã `"PXH-RT-DT20261201"` (lập bởi `ThuKho #3`, duyệt bởi `Admin #1`), hiệu ứng lên tồn kho và sự kiện `SuKienTonKhoThayDoi` là gì?

```csharp
if (!phieu.TuPhieuDoiTraHangLoi)
{
    lo.XuatHuyTonKho(dong.SoLuongXuatHuy, thoiDiemHieuLuc);
    _khoLoThuoc.CapNhat(lo, _donViCongViec);
    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
}
```

- **A.** Vẫn trừ tồn kho trên lô lỗi như phiếu thường nhưng bỏ qua bước phát `SuKienTonKhoThayDoi`.
- **B.** Không trừ tồn kho trên lô lỗi nhưng vẫn phát `SuKienTonKhoThayDoi` ngay sau `Commit`.
- **C.** Bỏ qua chốt `BR04` cho phép `ThuKho #3` tự duyệt phiếu lỗi và không trừ tồn kho lần 2.
- **D.** Bỏ qua `XuatHuyTonKho` lẫn `cacIdThuocBiAnhHuong.Add` nên không phát sự kiện tồn kho.

### Câu 31

Phát biểu nào sau đây là **ĐÚNG** khi `ThuKho` cố tình gọi `DichVuXuatHuy.TaoPhieuXuatHuyTam` với mã `"pxh-rt-FAKE01"` (chữ thường)?

- **A.** Lọt qua kiểm tra vì `StartsWith` phân biệt hoa thường nên tạo thành phiếu xuất hủy thường.
- **B.** Bị chặn bằng `NgoaiLeQuyTacNghiepVu` (422) sau khi đã mở giao dịch và kiểm tra trùng mã.
- **C.** Bị chặn trước khi mở giao dịch bằng `NgoaiLeDuLieuKhongHopLe` (400) nhờ `OrdinalIgnoreCase`.
- **D.** Bị chặn bằng `NgoaiLeKhongCoQuyenTruyCap` (403) vì chỉ `QuanTriVien` dùng tiền tố `PXH-RT-`.

### Câu 32

So sánh State Guard của hàm `HuyPhieu` trên ba chứng từ TV2 (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`) khi chứng từ đang ở trạng thái `HoanTat`. Nhận định nào chính xác?

- **A.** Cả ba chứng từ đều cho phép hủy từ `HoanTat` khi chưa quá `24` giờ kể từ lúc duyệt xong.
- **B.** `PhieuXuatHuy` chỉ hủy từ `Nhap`; `PhieuNhap` xét lô đã dùng; `PhieuThanhToanCongNo` xét Admin, `24`h.
- **C.** `PhieuNhap` và `PhieuXuatHuy` đều cấm hủy từ `HoanTat`; chỉ `PhieuThanhToanCongNo` cho phép hủy.
- **D.** `PhieuXuatHuy` cho phép Admin hủy từ `HoanTat` để hoàn tồn kho, giống `PhieuNhap` chưa bán.

### Câu 33

Trong `DichVuXuatHuy.DuyetPhieuXuatHuy` với một phiếu xuất hủy thường (không có tiền tố `PXH-RT-`), nếu có dòng `idLoThuoc = 12` hợp lệ và dòng `idLoThuoc = 15` có `SoLuongXuatHuy > lo15.SoLuongTon`, chuyện gì xảy ra?

- **A.** `lo12` bị trừ tồn và cập nhật trong CSDL, `lo15` bị bỏ qua và phiếu vẫn chuyển `HoanTat`.
- **B.** `lo12` không bị trừ vì `KiemTraCacDongNhap` chạy trước `phieu.DuyetPhieu` trong `DuyetPhieuXuatHuy`.
- **C.** `lo15` ném `NgoaiLeQuyTacNghiepVu` (422) rồi `XacNhanGiaoDich` chỉ lưu phần hủy của `lo12`.
- **D.** `lo15` ném `NgoaiLeKhongDuTonKho` (409), kích hoạt `HoanTacGiaoDich()` hoàn tác cả `lo12` lẫn phiếu.

---

## Phần 5: Công nợ NCC, `PhieuThanhToanCongNo` & `DichVuCongNoNcc` (Câu 34–40)

### Câu 34

Trong `PhieuThanhToanCongNo.HoanTat(decimal congNoNccHienTai)`, một nhà cung cấp có `CongNoHienTai = 5000000m`. Kết quả khi lần lượt thử `HoanTat` cho hai phiếu mới có `SoTienThanhToan = 5000000m` và `5000001m` là gì?

```csharp
DamBaoTrangThai(TrangThaiChungTu.Nhap, "Hoàn tất thanh toán công nợ");
if (congNoNccHienTai <= 0m)
    throw new NgoaiLeQuyTacNghiepVu("Nhà cung cấp hiện không còn dư nợ để thanh toán (BR13).");
if (SoTienThanhToan > congNoNccHienTai)
    throw new NgoaiLeQuyTacNghiepVu(...);
TrangThai = TrangThaiChungTu.HoanTat;
```

- **A.** `5000000m` chuyển `HoanTat` (đúng dư nợ); `5000001m` ném `NgoaiLeQuyTacNghiepVu` (422).
- **B.** Cả hai đều bị chặn vì quy tắc bắt buộc để lại số dư công nợ lớn hơn `0m` sau thanh toán.
- **C.** `5000000m` chuyển `HoanTat` bình thường; `5000001m` ném `NgoaiLeDuLieuKhongHopLe` (400).
- **D.** `5000000m` chuyển `HoanTat`; `5000001m` tự động kẹp mức chi tối đa về đúng `5000000m`.

### Câu 35

Một `PhieuThanhToanCongNo` đang `HoanTat` có `NgayThanhToan = 10/06/2026 08:00:00`, `soGioChoPhepHuyToiDa = 24`. Admin gọi `HuyPhieu` tại hai mốc `11/06/2026 08:00:00` và `11/06/2026 08:01:00`. Kết quả lần lượt là gì?

```csharp
int soGioHieuLuc = soGioChoPhepHuyToiDa is > 0 ? soGioChoPhepHuyToiDa.Value : SoGioChoPhepHuyToiDa;
double soGioDaTroiQua = (thoiDiemHuy - NgayThanhToan).TotalHours;
if (soGioDaTroiQua > soGioHieuLuc)
    throw new NgoaiLeQuyTacNghiepVu(...);
```

- **A.** Mốc `08:00:00` ném `NgoaiLeQuyTacNghiepVu` (`>= 24`); mốc `08:01:00` cũng ném `NgoaiLeQuyTacNghiepVu`.
- **B.** Cả hai mốc đều hủy thành công sang `DaHuy` vì so sánh theo `Date` (`11/06 - 10/06 = 1 ngày`).
- **C.** Mốc `08:00:00` (`24.0h`) hủy sang `DaHuy`; mốc `08:01:00` ném `NgoaiLeQuyTacNghiepVu` (422).
- **D.** Mốc `08:00:00` (`24.0h`) hủy thành công; mốc `08:01:00` ném `NgoaiLeChuyenTrangThaiKhongHopLe`.

### Câu 36

Nếu gọi `phieu.HuyPhieu(VaiTroNguoiDung.QuanTriVien, 1, thoiDiemHuy, "Sai số tiền", soGioChoPhepHuyToiDa: 0)` với phiếu đã trôi qua `20` giờ kể từ `NgayThanhToan`, hệ thống xử lý `soGioHieuLuc` thế nào?

- **A.** Đặt `soGioHieuLuc = 0` nên mọi phiếu `HoanTat` đều bị khóa hủy ngay sau khi lập.
- **B.** Dùng `SoGioChoPhepHuyToiDa = 24` mặc định nên `20 <= 24` vẫn cho phép hủy thành công.
- **C.** Ném `NgoaiLeDuLieuKhongHopLe` (400) vì `soGioChoPhepHuyToiDa` không được nhỏ hơn hoặc bằng `0`.
- **D.** Bỏ qua kiểm tra thời hạn hủy hoàn toàn khi tham số cấu hình truyền vào bằng `0`.

### Câu 37

So sánh hành vi hủy một `PhieuThanhToanCongNo` ở trạng thái `Nhap` khi do `ThuKho` thực hiện trực tiếp trên **Entity** `phieu.HuyPhieu(...)` so với gọi qua **Service** `DichVuCongNoNcc.HuyPhieuThanhToan(...)` (trong tệp `DichVuThanhToanCongNo.cs`). Khác biệt đúng là gì?

- **A.** Entity cho phép (check vai trò chỉ nằm trong nhánh `HoanTat`); `DichVuCongNoNcc` chặn `403`.
- **B.** Cả Entity lẫn `DichVuCongNoNcc` đều ném `NgoaiLeKhongCoQuyenTruyCap` (403) khi `ThuKho` gọi hủy.
- **C.** Entity chặn `403`; `DichVuCongNoNcc` cho phép `ThuKho` hủy phiếu đang ở trạng thái `Nhap`.
- **D.** Cả Entity lẫn `DichVuCongNoNcc` đều cho phép `ThuKho` hủy phiếu `Nhap`, chỉ cấm phiếu `HoanTat`.

### Câu 38

Một `PhieuThanhToanCongNo` đã ở trạng thái `DaHuy`. Khi `ThuKho` gọi `phieu.HuyPhieu(VaiTroNguoiDung.ThuKho, 2, thoiDiemHuy, "Hủy lại")` thì ngoại lệ nào bị ném theo đúng thứ tự kiểm tra trong `PhieuThanhToanCongNo.cs`?

```csharp
if (idNguoiThucHien <= 0) throw new NgoaiLeDuLieuKhongHopLe(...);
if (string.IsNullOrWhiteSpace(lyDo)) throw new NgoaiLeDuLieuKhongHopLe(...);
if (TrangThai == TrangThaiChungTu.DaHuy)
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(TrangThai.ToString(), TrangThaiChungTu.DaHuy.ToString(), ...);
if (TrangThai == TrangThaiChungTu.HoanTat) { if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien) ... }
```

- **A.** `NgoaiLeKhongCoQuyenTruyCap` (403) vì kiểm tra vai trò `QuanTriVien` chạy trước mọi nhánh.
- **B.** `NgoaiLeQuyTacNghiepVu` (422) vì quy tắc `BR13` cấm hủy trùng lặp phiếu chi công nợ.
- **C.** `NgoaiLeDuLieuKhongHopLe` (400) vì chuỗi lý do hủy không được trùng với phiếu đã hủy.
- **D.** `NgoaiLeChuyenTrangThaiKhongHopLe` (422) do nhánh `DaHuy` chạy trước nhánh `HoanTat`.

### Câu 39

Trong `DichVuCongNoNcc.HuyPhieuThanhToan`, hệ thống lấy giới hạn số giờ cho phép hủy từ thuộc tính cấu hình nào của `_cungCapCauHinh`, và điều gì xảy ra khi hủy một phiếu `Nhap`?

```csharp
bool daHoanTatTruocDo = phieu.TrangThai == TrangThaiChungTu.HoanTat;
phieu.HuyPhieu(_nguoiDungHienTai.VaiTro!.Value, idNguoiThucHien, thoiDiemHieuLuc, lyDo,
    _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
_khoThanhToanCongNo.CapNhat(phieu, _donViCongViec);
if (daHoanTatTruocDo) { nhaCungCap.TangCongNo(phieu.SoTienThanhToan, thoiDiemHieuLuc); ... }
```

- **A.** Dùng `SoNgayKhoaCanHan`; hủy phiếu `Nhap` vẫn gọi `nhaCungCap.TangCongNo` để khôi phục dư nợ.
- **B.** Dùng `SoGioChoPhepHuyPhieuChi`; hủy phiếu `Nhap` không cập nhật công nợ NCC.
- **C.** Dùng `SoGioChoPhepHuyHoaDon`; hủy phiếu `Nhap` không gọi `nhaCungCap.TangCongNo`.
- **D.** Dùng `SoGioChoPhepHuyHoaDon`; hủy phiếu `Nhap` vẫn gọi `nhaCungCap.TangCongNo` rồi rollback.

### Câu 40

Xét `NhaCungCap.cs` và `DichVuCongNoNcc.ThanhToanCongNoNcc`: khi một nhà cung cấp có `DangHoatDong = false`, `CongNoHienTai = 1000000m`, và `ThuKho` gọi `ThanhToanCongNoNcc("PCN-01", idNcc, 500000m)` với mã chưa trùng, kết quả là gì?

- **A.** Vẫn cho thanh toán để tất toán công nợ cũ còn tồn của nhà cung cấp ngừng hợp tác.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` (422) `"đã ngừng hợp tác"`, rollback và không lưu `PCN-01`.
- **C.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422) do chặn trạng thái ngừng hoạt động của NCC.
- **D.** Ném `NgoaiLeKhongCoQuyenTruyCap` (403) vì chỉ `QuanTriVien` được trả nợ NCC đã ngừng.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | Tại `LoThuoc.TruTonKho`: `DaHetHanTai(15/06/2026)` là `true` (dấu `<=`), nên lần 1 đổi `TrangThai = HetHan`, gọi `DanhDauCapNhat` rồi ném `NgoaiLeQuyTacNghiepVu` (422). Lần 2 chạy vào chốt đầu tiên `TrangThai == HetHan` nên ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422). A/C sai vì bỏ qua việc tự chuyển trạng thái; D sai ngoại lệ `409`. |
| 2 | **D** | `CanHanTai` kiểm tra `ngay < HanSuDung <= ngay + 30`. Với `01/05/2026`: `01/05` bằng `ngay` nên `false` (đã hết hạn); `31/05` đúng `+30` nên `true`; `01/06` là `+31` nên `false`. A sai vì `02/05` là `true`; B sai vì `01/06` là `+31` (`false`); C sai vì `30/05` là `+29` (`true`) và `31/05` vẫn `true`. |
| 3 | **A** | `HoanTonKho` chỉ chặn `DaHuy` (không chặn `HetHan`). Khi lô từ `HetTon` tăng lên `10`, nó xét `DaHetHanTai(10/06/2026)` → `true` (vì `<=`) nên chuyển sang `HetHan` thay vì `DangBan`. B/D nhầm rằng hoàn vào lô quá hạn bị chặn; C sai nhánh `DaHetHanTai`. |
| 4 | **C** | `HoanTonKho` cho phép hoàn vào lô `HetHan` khi không vượt `SoLuongNhapBanDau - SoLuongTon` (`30 - 12 = 18`). Lời gọi 1 tăng lên `30` và giữ nguyên `HetHan` (vì không phải `HetTon`). Lời gọi 2 truyền `1 > 30 - 30 = 0` nên ném `NgoaiLeQuyTacNghiepVu` (422). A sai vì không chặn `HetHan`; B/D sai ngoại lệ và trạng thái. |
| 5 | **A** | Trong `TruNguocTonDaHoan`, dòng cuối viết `if (SoLuongTon == 0 && TrangThai == TrangThaiLoThuoc.DangBan) TrangThai = HetTon;`. Vì lô đang `HetHan`, dù `SoLuongTon` về `0`, trạng thái vẫn giữ nguyên `HetHan`. B quên điều kiện `&& TrangThai == DangBan`; C nhầm có chặn `HetHan`; D nhầm sang `DaHuy` (chỉ `XuatHuyTonKho` mới đặt `DaHuy`). |
| 6 | **B** | `CoTheHuyPhieuNhap()` viết `TrangThai == TrangThaiLoThuoc.DangBan && SoLuongTon == SoLuongNhapBanDau`, nên lô `HetHan` luôn trả về `false` dù chưa bán viên nào. A đúng vì hoàn lại đủ và còn hạn thì quay về `DangBan` + đủ tồn; C và D khớp đúng `internal void DanhDauHuyDoPhieuNhap`. |
| 7 | **D** | `DieuChinhSoLuongTon` có `if (soLuongThucTe > SoLuongNhapBanDau) SoLuongNhapBanDau = soLuongThucTe;` nên nâng lên `50`. Do lô đang `DangBan` và `01/08/2026 > 01/07/2026`, trạng thái giữ `DangBan`. A nhầm với `HoanTonKho`; B bỏ qua dòng nâng `SoLuongNhapBanDau`; C sai trạng thái đích. |
| 8 | **C** | Vì `if (TrangThai != TrangThaiLoThuoc.HetHan)` bao trọn cả nhánh `soLuongThucTe == 0` lẫn nhánh `else`, lô đang `HetHan` không bao giờ đổi sang `HetTon` hay `DangBan` qua `DieuChinhSoLuongTon`. A/D nhầm rằng nhánh `0` nằm ngoài `if`; B nhầm sang `DaHuy`. |
| 9 | **A** | `XuatHuyTonKho` chỉ đặt `TrangThai = DaHuy` khi `SoLuongTon == 0` sau khi trừ. Xuất hủy `4` trên `10` còn `6`, nên giữ nguyên `TrangThai` hiện tại (`DangBan`). B/C nhầm rằng hủy một phần cũng khóa lô; D sai vì code hỗ trợ hủy một phần. |
| 10 | **B** | Constructor `LoThuoc` cho phép `idPhieuNhap == 0` (chỉ chặn `< 0`), `soLuongTon == 0`, `giaVonLichSu > 0m` và yêu cầu `hanSuDung.Date > ngaySanXuat.Date`. B thỏa cả 4 (`02/05 > 01/05`, `1m > 0m`). A vi phạm `hanSuDung <= ngaySanXuat`; C vi phạm `giaVonLichSu <= 0m`; D vi phạm `idPhieuNhap < 0`. |
| 11 | **D** | `(01/07 - 01/06).Days == 30`, điều kiện mở khóa là `> 30` (ngặt), nên Lô A bị khóa cận hạn, chỉ còn Lô B (`5`). Vì `tongKhaDung = 5 < 6` và `tongTruocKhiKhoa = 15 >= 6` (với `soNgayKhoaCanHan > 0`), `BoPhanBoFefo` ném `NgoaiLeQuyTacNghiepVu` (422) trước vòng lặp trừ kho. A/B nhầm dấu `>=`; C nhầm sang `409`. |
| 12 | **C** | Khi yêu cầu `16`, `tongTruocKhiKhoa = 15 < 16` nên không rơi vào nhánh khóa cận hạn (`NgoaiLeQuyTacNghiepVu`) mà rơi vào `NgoaiLeKhongDuTonKho(5, 16, tongKhaDung = 5)` — HTTP `409` theo `BoXuLyNgoaiLeNghiepVuMiddleware`. A/B sai ngoại lệ; D sai `soLuongKhaDung` vì truyền `tongKhaDung`, không phải `tongTruocKhiKhoa`. |
| 13 | **B** | `BoPhanBoFefo.PhanBo` kiểm tra `tongKhaDung < soLuongYeuCau` (`9 < 10`) và ném `NgoaiLeKhongDuTonKho` trước khi bước vào vòng lặp `foreach` gọi `lo.TruTonKho(...)`. Do đó cả `lo1` lẫn `lo2` đều không bị thay đổi trạng thái hay tồn kho. A/C/D mô tả sai cơ chế. |
| 14 | **A** | `chienLuocXuatKho?.Trim()` chuẩn hóa bỏ khoảng trắng và so sánh `OrdinalIgnoreCase`, nên `" fifo "` chọn FIFO với thứ tự `NgayTao` → `IdPhieuNhap` → `Id`; mặc định FEFO sắp `HanSuDung.Date` → `Id`. B sai vì quên `.Trim()`; C/D sai tiêu chí sắp xếp thứ cấp. |
| 15 | **D** | Điều kiện chặn là `boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true`. Khi `_cungCapCauHinh` là `null`, biểu thức là `false`, nên không ném lỗi và `soNgayKhoa` được đặt bằng `0`. A/B/C đều thỏa cả 3 vế nên bị chặn `422`. |
| 16 | **C** | `DichVuKho.PhanBoVaTruKhoFefo` lọc `loDuocPhepBan.Where(lo => tapIdDaPhanBo.Contains(lo.Id))` nên chỉ cập nhật Lô 1 và Lô 2. Sau đó `PhatBanChupTonKho` đăng ký qua `dangKySauCommit.DangKySauCommit(...)` khi `donViCongViec.DangCoGiaoDich`. A cập nhật thừa; B/D sai cách phát sự kiện. |
| 17 | **B** | `GopSoLuongTheoIdLo` gộp hai dòng cùng `IdLoThuoc = 9` thành `tongSoLuong = 11` (dùng `checked`). Sau đó `lo.HoanTonKho(11)` kiểm tra `11 > 20 - 10 = 10` và ném `NgoaiLeQuyTacNghiepVu` (422) trước dòng `_khoLoThuoc.CapNhat`. A bỏ qua bước gộp; C nhầm bị cấm trùng ID; D nhầm có cơ chế kẹp trần. |
| 18 | **D** | Trong `GhiNhanHangLoiChoXuatHuy`, `if (danhSachHangLoi.Count == 0) return;` nằm trước `if (_khoPhieuXuatHuy is null) throw new InvalidOperationException(...)`. Khi `maTho = "PXH-RT-" + 32 ký tự = 39 > 30`, mã được rút gọn thành `$"PXH-RT-{maChuan[^23..]}"` (7 + 23 = 30 ký tự, lấy 23 ký tự cuối). A/B/C sai thứ tự hoặc sai hướng cắt chuỗi. |
| 19 | **A** | `PhatBanChupTonKho` kiểm tra `if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)`. Nếu chạy ngoài giao dịch, nó rơi vào nhánh `else` phát trực tiếp `SuKienTonKhoThayDoi` ngay cả khi caller sau đó gặp lỗi và không lưu CSDL. B/C/D không liên quan đến `DangCoGiaoDich`. |
| 20 | **C** | `KiemTraHanDungKhiNhap` chặn khi `HanSuDung.Date <= ngayNhap.Date.AddDays(30)`. Với `ngayNhap = 01/06/2026`, mốc `+30` là `01/07/2026` nên vẫn bị ném `NgoaiLeQuyTacNghiepVu` (422); phải từ `02/07/2026` trở đi mới hợp lệ. A sai dấu `<=` thành `<`; B sai loại ngoại lệ (`400`); D lệch thêm 1 ngày. |
| 21 | **A** | `KiemTraDonGia` chạy ngay trong Constructor `ChiTietPhieuNhap` và ném `NgoaiLeDuLieuKhongHopLe` (400). Kiểm tra `NgaySanXuat.Date > ngayNhap.Date` nằm trong `KiemTraHanDungKhiNhap` (vì Constructor không nhận `ngayNhap`) và cũng ném `NgoaiLeDuLieuKhongHopLe` (400). B/C/D sai loại ngoại lệ hoặc nơi kiểm tra. |
| 22 | **D** | `PhieuNhap.DuyetPhieu` gọi `KiemTraBatBienNghiepVu()` (check theo `NgayLap = 01/05` → qua), rồi kiểm tra lại toàn bộ dòng theo `ngayDuyet = 15/05/2026`. Vì `10/06/2026 <= 15/05/2026 + 30 ngày` (`14/06/2026`), nó ném `NgoaiLeQuyTacNghiepVu` (422). A bỏ sót bước kiểm tra theo `ngayDuyet`; B/C sai quy tắc thật. |
| 23 | **B** | `1005 * 0.05 = 50.25m` làm tròn thành `50m`, `TongTienNhap = 1055m`, `SoTienTangCongNo = 1055 - 500 = 555m`. Vì code chỉ định rõ `MidpointRounding.AwayFromZero`, với `1010m` thì `50.5m` làm tròn thành `51m` (không phải `50m` theo `ToEven`). A nhầm `ToEven`; C/D sai phép làm tròn. |
| 24 | **C** | `KiemTraBatBienNghiepVu` kiểm tra `SoTienChietKhau > tamTinh` (cho phép `== tamTinh = 500000m`) và `SoTienDaThanhToan > tongTien` (lúc này `tongTien = 0m` nên chỉ cho phép `0m`). A sai biên chiết khấu; B/D vượt `tongTien`. |
| 25 | **D** | Trong `DichVuNhapKho.DuyetPhieuNhap`, `if (tienTangCongNo > 0m)` nên trả đủ 100% sẽ bỏ qua cả `TangCongNo` lẫn `_khoNhaCungCap.CapNhat`. Sau `_donViCongViec.XacNhanGiaoDich()`, hàm `PhatSuKienTonKho` gọi `cacIdThuoc.Distinct()` nên chỉ phát 1 sự kiện cho thuốc `#4`. A/B/C sai điều kiện `> 0m`, `.Distinct()` hoặc nhầm dùng `DangKySauCommit` (vốn ở `DichVuKho`). |
| 26 | **A** | `DichVuNhapKho.HuyPhieuNhap` tính `coLoDaSuDung = cacLo.Any(lo => !lo.CoTheHuyPhieuNhap())`. Vì lô B đã bán 1 viên nên `coLoDaSuDung = true`, `phieuNhap.HuyPhieu(true, ...)` ném `NgoaiLeQuyTacNghiepVu` (422) trước vòng lặp hủy lô, rồi `catch` gọi `HoanTacGiaoDich()`. B/C/D sai logic. |
| 27 | **C** | Điều kiện trùng trong `PhieuNhap.ThemDongChiTiet` là cùng `IdThuoc` VÀ cùng `SoLo` (so sánh `StringComparison.OrdinalIgnoreCase`). Do đó `(2, "lo-a1")` trùng với `(2, "LO-A1")` nên ném `NgoaiLeQuyTacNghiepVu` (422), còn `(3, "LO-A1")` khác thuốc nên được phép thêm. A/B/D sai khóa trùng hoặc sai ngoại lệ. |
| 28 | **B** | `PhieuXuatHuy.DuyetPhieu` gọi `DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt xuất hủy")` ở dòng đầu tiên, trước khi kiểm tra `idNguoiDuyet <= 0` và `idNguoiDuyet == IdNguoiLap`. Do đó phiếu `HoanTat` bị ném `NgoaiLeChuyenTrangThaiKhongHopLe` (422). A/C/D sai thứ tự chốt bảo vệ. |
| 29 | **A** | `DichVuXuatHuy.DuyetPhieuXuatHuy` chỉ yêu cầu vai trò `QuanTriVien` nên Admin qua được cổng RBAC. Tuy nhiên vào tới `phieu.DuyetPhieu(1)`, chốt `BR04` (`idNguoiDuyet == IdNguoiLap`) vẫn chặn bằng `NgoaiLeQuyTacNghiepVu` (422). B/C/D hiểu sai `BR04` và quyền lập phiếu. |
| 30 | **D** | Với phiếu có tiền tố `PXH-RT-`, `TuPhieuDoiTraHangLoi` là `true` nên `DichVuXuatHuy.DuyetPhieuXuatHuy` bỏ qua toàn bộ khối `lo.XuatHuyTonKho(...)`, `_khoLoThuoc.CapNhat(...)` và `cacIdThuocBiAnhHuong.Add(...)` để không trừ tồn lần 2. Vì `cacIdThuocBiAnhHuong.Count == 0`, sự kiện `SuKienTonKhoThayDoi` cũng không được phát. A/B/C sai. |
| 31 | **C** | `TuPhieuDoiTraHangLoi` dùng `StringComparison.OrdinalIgnoreCase`, nên `"pxh-rt-FAKE01"` trả về `true`. Trong `TaoPhieuXuatHuyTam`, kiểm tra này nằm trước `_donViCongViec.BatDauGiaoDich()` và ném `NgoaiLeDuLieuKhongHopLe` (400). A/B/D sai phân biệt hoa thường, thứ tự giao dịch hoặc ngoại lệ. |
| 32 | **B** | `PhieuXuatHuy.HuyPhieu` gọi `DamBaoTrangThai(TrangThaiChungTu.Nhap, ...)` nên cấm hủy từ `HoanTat`. `PhieuNhap.HuyPhieu` cho hủy `HoanTat` khi `!coLoDaSuDung`. `PhieuThanhToanCongNo.HuyPhieu` cho `QuanTriVien` hủy `HoanTat` trong vòng `24` giờ. A/C/D gộp sai quy tắc 3 chứng từ. |
| 33 | **D** | Trong `DichVuXuatHuy.DuyetPhieuXuatHuy`, không gọi `KiemTraCacDongNhap` (chỉ gọi ở `Tao`/`CapNhat`). Khi vòng lặp tới `lo15`, `lo15.XuatHuyTonKho` ném `NgoaiLeKhongDuTonKho` (409), khối `catch` gọi `_donViCongViec.HoanTacGiaoDich()` nên hoàn tác sạch cả `lo12` lẫn phiếu. A/B/C sai luồng thực thi. |
| 34 | **A** | `PhieuThanhToanCongNo.HoanTat` chỉ chặn `congNoNccHienTai <= 0m` và `SoTienThanhToan > congNoNccHienTai` (dấu ngặt `>`). Vì vậy trả đúng `5000000m` hợp lệ (đưa công nợ về `0m`), còn `5000001m` ném `NgoaiLeQuyTacNghiepVu` (422). B/C/D sai dấu biên hoặc loại ngoại lệ. |
| 35 | **C** | `soGioDaTroiQua = (thoiDiemHuy - NgayThanhToan).TotalHours`. Điều kiện chặn là `soGioDaTroiQua > soGioHieuLuc` (`>`), nên đúng `24.0h` (`08:00:00`) vẫn hủy thành công sang `DaHuy`, còn `24h01p` (`~24.017h > 24`) ném `NgoaiLeQuyTacNghiepVu` (422). A sai dấu `>`; B sai phép trừ theo `Date`; D sai loại ngoại lệ. |
| 36 | **B** | Biểu thức `soGioChoPhepHuyToiDa is > 0 ? soGioChoPhepHuyToiDa.Value : SoGioChoPhepHuyToiDa` tự động rơi về hằng số mặc định `24` giờ nếu truyền `null`, `0` hoặc số âm. Vì `20 <= 24`, lệnh hủy thành công. A/C/D hiểu sai pattern matching `is > 0`. |
| 37 | **A** | Trong Entity `PhieuThanhToanCongNo.HuyPhieu`, kiểm tra `vaiTroThucHien != QuanTriVien` nằm bên trong `if (TrangThai == HoanTat)` nên phiếu `Nhap` bỏ qua. Ngược lại `DichVuCongNoNcc.HuyPhieuThanhToan` gọi `KiemTraVaiTro.YeuCauVaiTro(..., QuanTriVien)` ở ngay dòng đầu nên `ThuKho` bị chặn `403` cho cả phiếu `Nhap`. B/C/D sai. |
| 38 | **D** | Trong `PhieuThanhToanCongNo.HuyPhieu`, thứ tự kiểm tra là `idNguoiThucHien <= 0` → `lyDo` rỗng → `TrangThai == DaHuy` (`NgoaiLeChuyenTrangThaiKhongHopLe`, 422) → `TrangThai == HoanTat` (kiểm tra vai trò `QuanTriVien`). Vì vậy `ThuKho` hủy lại phiếu `DaHuy` nhận `422` thay vì `403`. A/B/C sai thứ tự hoặc ngoại lệ. |
| 39 | **C** | `DichVuCongNoNcc.HuyPhieuThanhToan` truyền `_cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon` vào `phieu.HuyPhieu(...)` và chỉ gọi `nhaCungCap.TangCongNo(...)` trong `if (daHoanTatTruocDo)` (tức phiếu `HoanTat`). Phiếu `Nhap` chưa hề giảm nợ nên hủy không tăng lại nợ. A/B/D sai tên cấu hình hoặc logic công nợ. |
| 40 | **B** | Ngay trong `DichVuCongNoNcc.ThanhToanCongNoNcc`, sau khi lấy `nhaCungCap` có đoạn `if (!nhaCungCap.DangHoatDong) throw new NgoaiLeQuyTacNghiepVu($"Nhà cung cấp '{nhaCungCap.TenNhaCungCap}' đã ngừng hợp tác.");`. Khối `catch` gọi `HoanTacGiaoDich()` và ném lỗi `422`. A/C/D sai quy tắc hoặc ngoại lệ. |

</details>
