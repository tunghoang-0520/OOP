# Level 4 — Đề 03: Fault-Injection, Mutation Check & 5 Test Quality Gates (PharmCare Pro)

> **Ánh xạ Checklist:** `Tiêu chí 5.1, 5.2, 5.3 & Khóa 4` (đối chiếu 5/5 Test Quality Gates `G1–G5` tại `docs/Test_Matrix.md` và `docs/huongdanchamdiem.md`).  
> **Phân công dọc chính thức:** **TV1** = `NhaThuoc.BanHang` (Lâm Quý Đô) · **TV2** = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng).

---

## Phần 1: Đột biến biên (`>= → >`, `<= → <`, `> → >=`) trên `LoThuoc`, `BoPhanBoFefo`, `PhieuNhap` & `PhieuDoiTra`

### Câu 1

Trong `LoThuoc.TruTonKho` (`src/NhaThuoc.KhoThuoc/MienNghiepVu/LoThuoc.cs`), xét đoạn code sau:

```csharp
if (SoLuongTon < soLuong)
{
    throw new NgoaiLeKhongDuTonKho(IdThuoc, soLuong, SoLuongTon);
}
SoLuongTon -= soLuong;
if (SoLuongTon == 0)
{
    TrangThai = TrangThaiLoThuoc.HetTon;
}
```

Khi giảng viên tiêm lỗi đổi `SoLuongTon < soLuong` thành `SoLuongTon <= soLuong`, điều gì xảy ra khi chạy `KiemThuLoThuoc.cs`?

- **A.** Cả `UT-01` và `UT-02` đều PASS vì `lo.TruTonKho(20, ...)` chỉ kiểm tra ngoại lệ khi vượt tồn kho 1 đơn vị.
- **B.** `UT-01` FAIL đỏ do ném `NgoaiLeKhongDuTonKho` tại biên `20 == 20`, còn `UT-02` vẫn PASS vì `20 <= 21`.
- **C.** `UT-02` FAIL đỏ do ném `NgoaiLeQuyTacNghiepVu` thay vì `NgoaiLeKhongDuTonKho`, còn `UT-01` vẫn PASS xanh.
- **D.** `UT-01` vẫn PASS nhưng `lo.TrangThai` dừng ở `DangBan` thay vì `HetTon`, làm `UT-07` bị FAIL đỏ gián tiếp.

### Câu 2

Xét `LoThuoc.DaHetHanTai` và bài test `UT02_TruTonKho_KhiLoHetHanTruocHoacBangNgayBan...` trong `KiemThuLoThuoc.cs`:

```csharp
public bool DaHetHanTai(DateTime ngayThamChieu) => HanSuDung.Date <= ngayThamChieu.Date;

[Theory]
[InlineData("2026-12-01")]
[InlineData("2026-11-30")]
public void UT02_TruTonKho_KhiLoHetHanTruocHoacBangNgayBan_PhaiNemNgoaiLeQuyTacVaDanhDauHetHan(string chuoiHanSuDung)
```

Nếu tiêm lỗi đổi `<=` thành `<` trong `DaHetHanTai`, kết quả chạy `dotnet test` trên cặp `[InlineData]` trên sẽ là gì?

- **A.** Cả hai ca `UT-03` (`2026-12-01`) và `UT-04` (`2026-11-30`) đều PASS vì `NgayBanCoDinh` là ngày `2026-12-02`.
- **B.** Cả hai ca `UT-03` và `UT-04` đều FAIL đỏ vì `TrangThai` vẫn là `DangBan` và không ném `NgoaiLeQuyTacNghiepVu`.
- **C.** Chỉ ca `UT-04` (`2026-11-30`) FAIL đỏ vì ném `NgoaiLeChuyenTrangThaiKhongHopLe`, còn `UT-03` vẫn PASS bình thường.
- **D.** Chỉ ca `UT-03` (`2026-12-01`) FAIL đỏ do không ném `NgoaiLeQuyTacNghiepVu`, còn `UT-04` (`2026-11-30`) vẫn PASS.

### Câu 3

Trong `LoThuoc.HoanTonKho`, đoạn code xử lý phục hồi trạng thái lô đang `HetTon` được viết như sau:

```csharp
SoLuongTon += soLuong;
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0)
{
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan
        : TrangThaiLoThuoc.DangBan;
}
```

Nếu giảng viên tiêm lỗi bỏ nhánh `? TrangThaiLoThuoc.HetHan` và gán thẳng `TrangThai = TrangThaiLoThuoc.DangBan`, nhận định nào sau đây về `KiemThuLoThuoc.cs` là **chính xác**?

- **A.** Cả `UT-07`, `UT-08`, `UT-09` đều PASS xanh (đột biến sống sót) vì `UT-07` dùng `hanSuDung` mặc định `2027-06-30`.
- **B.** `UT-07` FAIL đỏ ngay vì `thoiDiemHoan` trong bài test lớn hơn `hanSuDung` của `TaoLoThuoc` nên trạng thái bị lệch.
- **C.** `UT-08` FAIL đỏ vì `SoLuongTon` vượt quá `SoLuongNhapBanDau` nên trạng thái đích bắt buộc phải chuyển `HetHan`.
- **D.** `UT-09` FAIL đỏ vì lô ở trạng thái `DaHuy` vẫn lọt vào nhánh kiểm tra `TrangThai == TrangThaiLoThuoc.HetTon`.

### Câu 4

Xét bài test `TruNguocTonDaHoan_BaoVeLoDaHuyKhongDuTonVaBienHetTon` (`UT-10`) trong `KiemThuLoThuoc.cs`:

```csharp
Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() => loDaHuy.TruNguocTonDaHoan(1, thoiDiemHuy));
Assert.Throws<NgoaiLeKhongDuTonKho>(() => loTonThap.TruNguocTonDaHoan(3, thoiDiemHuy));
Assert.Equal(2, loTonThap.SoLuongTon);
loTonThap.TruNguocTonDaHoan(2, thoiDiemHuy);
Assert.Equal(0, loTonThap.SoLuongTon);
Assert.Equal(TrangThaiLoThuoc.HetTon, loTonThap.TrangThai);
```

Nếu đột biến trong `LoThuoc.TruNguocTonDaHoan` đổi `if (SoLuongTon == 0 && TrangThai == TrangThaiLoThuoc.DangBan)` thành `if (SoLuongTon == 0)` (bỏ kiểm tra `TrangThai == DangBan`), kết quả nào xảy ra?

- **A.** `UT-10` FAIL đỏ ngay tại dòng `Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>` do `loDaHuy` không còn được bảo vệ.
- **B.** `UT-10` FAIL đỏ tại `Assert.Equal(0, loTonThap.SoLuongTon)` vì `loTonThap` ném `NgoaiLeKhongDuTonKho` tại biên `2 == 2`.
- **C.** `UT-10` vẫn PASS xanh (đột biến sống sót) vì bài test chưa có lô `HetHan` có tồn bằng đúng số lượng trừ ngược.
- **D.** `UT-07` FAIL đỏ do `HoanTonKho` không còn phục hồi lô `HetTon` về `DangBan` khi `thoiDiemHoan` hợp lệ.

### Câu 5

Trong `BoPhanBoFefo.PhanBo` (`src/NhaThuoc.KhoThuoc/DichVu/BoPhanBoFefo.cs`) và `KiemThuBoPhanBoFefo.cs`:

```csharp
int tongKhaDung = loHopLe.Sum(lo => lo.SoLuongTon);
if (tongKhaDung < soLuongYeuCau)
{
    if (soNgayKhoaCanHan > 0 && tongTruocKhiKhoa >= soLuongYeuCau)
        throw new NgoaiLeQuyTacNghiepVu(...);
    throw new NgoaiLeKhongDuTonKho(idThuoc, soLuongYeuCau, tongKhaDung);
}
```

Nếu tiêm lỗi đổi `if (tongKhaDung < soLuongYeuCau)` thành `if (tongKhaDung <= soLuongYeuCau)`, ca test nào trong `KiemThuBoPhanBoFefo.cs` bắt được đột biến này?

- **A.** `UT-12` (`soLuongYeuCau: 40` bằng tổng tồn `18 + 22`) FAIL đỏ do ném `NgoaiLeKhongDuTonKho`.
- **B.** `UT-11` (`soLuongYeuCau: 15`, lô sớm nhất còn `30`) FAIL đỏ vì `loHetHan` bị tính vào `tongKhaDung`.
- **C.** `UT-13` (`soLuongYeuCau: 41`, tổng tồn `40`) FAIL đỏ vì hàm không còn ném `NgoaiLeKhongDuTonKho`.
- **D.** Cả `UT-11`, `UT-12` và `UT-13` đều PASS vì `soNgayKhoaCanHan` mặc định bằng `0` khi gọi hàm.

### Câu 6

Xét đoạn sắp xếp lô ứng viên trong `BoPhanBoFefo.PhanBo`:

```csharp
var loHopLe = (dungFifo
    ? loMoKhoa
        .OrderBy(lo => lo.NgayTao)
        .ThenBy(lo => lo.IdPhieuNhap)
        .ThenBy(lo => lo.Id)
    : loMoKhoa
        .OrderBy(lo => lo.HanSuDung.Date)
        .ThenBy(lo => lo.Id))
    .ToList();
```

Nếu tiêm lỗi đổi `.OrderBy(lo => lo.HanSuDung.Date)` thành `.OrderBy(lo => lo.Id)` khi chạy `KiemThuBoPhanBoFefo.cs`, ca test nào FAIL đỏ?

- **A.** Chỉ `UT-12` FAIL đỏ vì `loHanThuNhat` có `id = 10` nhỏ hơn `loHanThuHai` có `id = 11` nên thứ tự bị đảo.
- **B.** Chỉ `UT-11` FAIL đỏ vì `loMuonHon` (`id = 2`, HSD `2027-08-15`) bị chọn thay cho `loSomNhat` (`id = 3`).
- **C.** Cả `UT-11` và `UT-12` đều FAIL đỏ do cả hai bài test đều xếp lô hạn xa đứng trước lô hạn gần.
- **D.** Chỉ `UT-13` FAIL đỏ do tổng tồn sau khi đổi thứ tự sắp xếp không còn đủ `41` đơn vị yêu cầu.

### Câu 7

Trong `KiemThuBoPhanBoFefo.cs`, `UT-11` truyền `danhSachLoUngVien: [loMuonHon, loHetHan, loThuocKhac, loSomNhat]`, trong đó `loThuocKhac` có `id = 4, idThuoc = 2, hanSuDung = 2026-12-10`, còn `loSomNhat` có `id = 3, idThuoc = 1, hanSuDung = 2026-12-20`. Nếu tiêm lỗi xóa điều kiện `lo.IdThuoc == idThuoc` trong `BoPhanBoFefo.PhanBo`, chuyện gì xảy ra ở `UT-11`?

- **A.** `UT-11` ném `NgoaiLeDuLieuKhongHopLe` do phát hiện danh sách ứng viên chứa hai `IdThuoc` khác nhau.
- **B.** `UT-11` vẫn PASS xanh vì `loSomNhat` có `id = 3` nhỏ hơn `id = 4` của `loThuocKhac` nên vẫn được ưu tiên.
- **C.** `UT-11` FAIL đỏ ở `Assert.Single(ketQua)` vì hàm trả về đồng thời cả hai lô `loThuocKhac` và `loSomNhat`.
- **D.** `UT-11` FAIL đỏ tại `Assert.Equal(3, loDuocPhanBo.IdLoThuoc)` vì `loThuocKhac` (`id = 4`) bị chọn trước.

### Câu 8

Xét `ChiTietPhieuNhap.KiemTraHanDungKhiNhap` (`src/NhaThuoc.KhoThuoc/MienNghiepVu/ChiTietPhieuNhap.cs`):

```csharp
if (HanSuDung.Date <= ngayNhap.Date.AddDays(SoNgayHanDungToiThieuKhiNhap))
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Lô thuốc '{SoLo}' có hạn sử dụng ({HanSuDung:dd/MM/yyyy}) phải lớn hơn ngày nhập tối thiểu {SoNgayHanDungToiThieuKhiNhap} ngày (BR01).");
}
```

Khi đột biến đổi toán tử `<=` thành `<` tại dòng trên, điều gì xảy ra với `UT-16` (`UT06_ThemDongChiTiet_KhiHanDungConLaiDuoiHoacBang30Ngay...`)?

- **A.** `UT-16` vẫn PASS xanh do cả hai biên `AddDays(30)` và `AddDays(31)` đều vượt qua kiểm tra `BR01`.
- **B.** `UT-16` FAIL đỏ tại `Assert.Equal(450_000m, phieuNhap.TinhTongTien())` do `LOT-31D` bị từ chối nhầm.
- **C.** `UT-16` FAIL đỏ tại `Assert.Throws<NgoaiLeQuyTacNghiepVu>` vì `LOT-30D` (còn 30 ngày) bị nhận sai.
- **D.** `UT-14` FAIL đỏ thay cho `UT-16` do kiểm tra `HanSuDung <= NgaySanXuat` cũng dùng chung hàm này.

### Câu 9

Trong `KiemThuPhieuNhapVaMauThietKe.cs`, `UT-14` và `UT-15` gọi `phieuNhap.ThemDongChiTiet` với hai cặp dữ liệu:

```csharp
[Theory]
[InlineData("2026-06-01", "2026-06-01")]
[InlineData("2026-06-01", "2026-05-30")]
public void UT06_ThemDongChiTiet_KhiHanSuDungTruocHoacBangNgaySanXuat_PhaiNemNgoaiLeDuLieu(
    string chuoiNgaySanXuat, string chuoiHanSuDung)
```

Nếu đột biến trong `ChiTietPhieuNhap.KiemTraNgaySanXuatVaHanDung` đổi `hanSuDung.Date <= ngaySanXuat.Date` thành `hanSuDung.Date < ngaySanXuat.Date`, kết quả nào xảy ra?

- **A.** `UT-14` (`HSD == NSX`) FAIL đỏ vì ném `NgoaiLeQuyTacNghiepVu` (BR01) ở bước sau thay vì `NgoaiLeDuLieuKhongHopLe`.
- **B.** `UT-14` (`HSD == NSX`) vẫn PASS xanh vì `KiemTraHanDungKhiNhap` tự động đổi kiểu ngoại lệ về `NgoaiLeDuLieuKhongHopLe`.
- **C.** Cả `UT-14` và `UT-15` đều FAIL đỏ vì `PhieuNhap` không còn ném bất kỳ ngoại lệ nào khi `NSX >= HSD`.
- **D.** Chỉ `UT-15` (`HSD < NSX`) FAIL đỏ do điều kiện `<` chỉ bắt trường hợp bằng nhau và bỏ lọt ngày âm.

### Câu 10

Xét `PhieuDoiTra.DamBaoTrongThoiHanDoiTra` (`src/NhaThuoc.BanHang/MienNghiepVu/PhieuDoiTra.cs`):

```csharp
int gioiHanNgay = soNgayDoiTraToiDa is > 0 ? soNgayDoiTraToiDa.Value : SoNgayDoiTraToiDa;
int soNgayDaQua = (NgayLap.Date - ngayLapHoaDonGoc.Date).Days;
if (soNgayDaQua > gioiHanNgay)
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```

Khi đột biến đổi `soNgayDaQua > gioiHanNgay` thành `soNgayDaQua >= gioiHanNgay`, phần nào trong `UT-59` (`KiemThuDoiTra.cs`) chuyển FAIL đỏ?

- **A.** Phần Act & Assert 1 (`PDT-DAY8`, ngày `28/11/2026` > `20/11 + 7 ngày`) do không còn ném `NgoaiLeQuyTacNghiepVu`.
- **B.** Phần Act & Assert 3 (`PDT-DAY7-OK`, ngày `27/11/2026` == `20/11 + 7 ngày`) do bị từ chối nhầm là quá hạn BR15.
- **C.** Phần Act & Assert 2 (`PDT-OVER`, trả 3 khi còn 2 hộp) do lỗi vượt SL bị đổi thành `NgoaiLeDuLieuKhongHopLe`.
- **D.** Phần Act & Assert 4 (`ChungTuCoSo`) do `LayTomTatSoCai()` trả sai `MaLoaiChungTu` khác `"RETURN"`.

---

## Phần 2: Tiêm lỗi Giao dịch ACID, `HoanTacGiaoDich()`, `SqlConnection` & Thứ tự `PhatSuKien`

### Câu 11

Xét khối `try/catch` trong `ThanhToanFacade.ThucThiGiaoDichBanHang` (`src/NhaThuoc.BanHang/MauThietKe/ThanhToanFacade.cs`):

```csharp
_donViCongViec.BatDauGiaoDich();
try
{
    ...
    _donViCongViec.XacNhanGiaoDich();
    return hoaDon;
}
catch
{
    _donViCongViec.HoanTacGiaoDich();
    throw;
}
```

Nếu giảng viên tạm comment dòng `_donViCongViec.HoanTacGiaoDich();` rồi chạy toàn bộ solution, cặp test nào sẽ đồng loạt báo lỗi trực tiếp do thiếu lệnh hoàn tác?

- **A.** `UT-46` và `IT02`, vì cả hai đều kiểm chứng `Verify(HoanTacGiaoDich(), Times.Never)` ở bước cuối giao dịch.
- **B.** `UT-48` và `IT07`, vì giao dịch còn mở khiến truy vấn `BC05` cộng thêm các hóa đơn đang ở trạng thái `Nhap`.
- **C.** `UT-49` và `IT10`, vì chặn kết hợp nhiều giảm giá buộc phải gọi `BatDauGiaoDich()` trước khi kiểm tra cấu hình.
- **D.** `UT-47` (`UT-50` cùng nhóm) và `IT04`, vì `Verify(HoanTacGiaoDich(), Times.Once)` và Assert DB đều nổ đỏ.

### Câu 12

Trong `ThanhToanFacade.HoanTatBanHang`, lời gọi phát sự kiện được đặt sau khi `ThucThiGiaoDichBanHang` trả về:

```csharp
HoaDon hoaDon = ThucThiGiaoDichBanHang(
    yeuCau, idNguoiThucHien, ngayBan, nhomMatHang, danhSachIdThuoc,
    chienLuocGiamGia, khuyenMaiApDung, banDoThuoc,
    out KhachHang? khachHang, out HangKhachHang? hangTruocDo, out int diemTichLuyNhanDuoc);

// Observer: chỉ phát sự kiện sau khi Transaction Commit thành công
_trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(...));
```

Nếu dời dòng `_trucSuKien.PhatSuKien(...)` vào trong `ThucThiGiaoDichBanHang`, ngay **trước** `_khoKhachHang.CapNhatDiemVaHang(...)` và `_donViCongViec.XacNhanGiaoDich()`, kết quả nào xảy ra khi chạy `IT04`?

- **A.** `IT04` vẫn PASS xanh vì `TrucSuKienNhaThuoc` tự động lưu đệm sự kiện và chỉ đẩy ra khi SQL Commit thành công.
- **B.** `IT04` FAIL đỏ ở `Assert.Equal(40, _csdl.LayBanChupLoThuoc(7).SoLuongTon)` do sự kiện khóa bảng lô thuốc.
- **C.** `IT04` FAIL đỏ ở `Assert.Empty(boQuanSatHoanTat.DanhSachSuKien)` vì sự kiện ma đã phát trước khi rollback.
- **D.** `IT04` FAIL đỏ ở `Assert.Equal(1, boBocLoi.SoLanTiemLoi)` vì lỗi bị nuốt bởi cơ chế cô lập của Observer.

### Câu 13

Xét đoạn cuối `DichVuKho.PhatBanChupTonKho` (`src/NhaThuoc.KhoThuoc/DichVu/DichVuKho.cs`):

```csharp
if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
{
    dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
}
else
{
    _trucSuKien.PhatSuKien(suKienTonKho);
}
```

Nếu đột biến bỏ nhánh `if` và gọi thẳng `_trucSuKien.PhatSuKien(suKienTonKho);`, hai bài test `UT-21` và `UT-24` trong `KiemThuPhieuNhapVaMauThietKe.cs` phản ứng thế nào?

- **A.** `UT-21` vẫn PASS do mock không cài `IDangKySauCommit`, còn `UT-24` FAIL đỏ tại `Assert.Empty(danhSachSuKien)` trước khi commit.
- **B.** Cả `UT-21` và `UT-24` đều FAIL đỏ vì `trucSuKienGia.Verify(..., Times.Once)` không còn nhận được sự kiện tồn kho.
- **C.** `UT-21` FAIL đỏ do `MockBehavior.Strict` phát hiện thiếu setup `DangKySauCommit`, còn `UT-24` vẫn PASS xanh bình thường.
- **D.** Cả `UT-21` và `UT-24` đều PASS xanh vì `DonViCongViecGiaSauCommit` chỉ xóa hàng đợi sau khi `PhanBoVaTruKhoFefo` kết thúc.

### Câu 14

Trong `TroGiupKhoSql.ThucThiVoiKetNoi`, khi `donViCongViec` khác `null`, repository buộc phải dùng `donViSql.DamBaoMoKetNoi()` và `donViSql.GiaoDichHienTai`:

```csharp
if (donViCongViec is not null)
{
    var ketNoi = donViSql.DamBaoMoKetNoi();
    return hanhDong(ketNoi, donViSql.GiaoDichHienTai);
}
using var ketNoiDocLap = nhaMayKetNoi.TaoKetNoi();
```

Nếu trong `KhoHoaDonSql.ThemMoi` (hoặc `KhoLoThuocSql.CapNhat`), lập trình viên tiêm lỗi bỏ qua tham số `donViCongViec` và luôn tự mở `SqlConnection` riêng, kiểm thử nào bắt được lỗi mất tính nguyên tử (ACID) xuyên bảng?

- **A.** `UT-46` và `UT-47` (`KiemThuThanhToanFacade.cs`) vì `Mock<IKhoHoaDon>` từ chối mọi lời gọi không truyền `IDonViCongViec`.
- **B.** `IT04` FAIL đỏ vì bước ghi đã tự commit trên kết nối riêng nên không rollback theo `KhoKhachHangGiaLapLoi`.
- **C.** `UT-24` (`KiemThuPhieuNhapVaMauThietKe.cs`) vì `DonViCongViecGiaSauCommit` chỉ giữ các hành động trong bộ nhớ RAM.
- **D.** `UT-60` (`KiemThuDoiTra.cs`) vì `MockBehavior.Strict` trên `IKhoPhieuDoiTra` bắt buộc kiểm tra transaction SQL Server.

### Câu 15

Xét đoạn kiểm thử Fault-Injection Rollback trong `UT-60` (`KiemThuDoiTra.cs`):

```csharp
Assert.Throws<NgoaiLeTruyCapDuLieu>(() => dichVuLoi.TaoVaHoanTatDoiTra(yeuCau with { MaPhieuDoiTra = "PDT-FAULT" }));
uowRollback.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
uowRollback.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Never);
trucSuKienLoi.Verify(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraHoanTat>()), Times.Never);
```

Vì sao `uowRollback` dùng `MockBehavior.Strict` nhưng chỉ setup `BatDauGiaoDich()` và `HoanTacGiaoDich()`, không setup `XacNhanGiaoDich()`?

- **A.** Để `Moq` tự động bỏ qua `XacNhanGiaoDich()` nếu xảy ra lỗi và chỉ đếm số lần `HoanTacGiaoDich()` ở cuối bài test.
- **B.** Vì `DichVuDoiTra.TaoVaHoanTatDoiTra` không bao giờ gọi `XacNhanGiaoDich()` dù luồng xử lý thành công hay thất bại.
- **C.** Để nếu code vô tình gọi `XacNhanGiaoDich()` trước lúc ném lỗi, `Moq` ném `MockException` ngay tại điểm gọi.
- **D.** Vì `IDonViCongViec` cấm khai báo `Setup` cho `XacNhanGiaoDich()` trên cùng mock đã `Setup(HoanTacGiaoDich)`.

### Câu 16

Trong `DichVuDoiTra.HuyPhieuDoiTra` (`src/NhaThuoc.BanHang/DichVu/DichVuDoiTra.cs`):

```csharp
_donViCongViec.BatDauGiaoDich();
try
{
    _khoPhieuDoiTra.CapNhatTrangThai(phieuDoiTra, _donViCongViec);
    if (danhSachTruTon.Count > 0)
        _dichVuKho.TruTonLoCuThe(danhSachTruTon.AsReadOnly(), thoiDiemHuyHieuLuc, _donViCongViec);
    ...
    _donViCongViec.XacNhanGiaoDich();
}
catch { _donViCongViec.HoanTacGiaoDich(); throw; }
_trucSuKien.PhatSuKien(new SuKienPhieuDoiTraDaHuy(...));
```

Nếu tiêm lỗi dời `_trucSuKien.PhatSuKien(...)` vào ngay sau `_dichVuKho.TruTonLoCuThe(...)` (trước `CapNhatDiemVaHang`), ca test nào trong `KiemThuDoiTra.cs` bắt được lỗi?

- **A.** `UT-60` (tạo mới đổi trả) FAIL đỏ ngay tại dòng `Verify(PhatSuKien<SuKienPhieuDoiTraHoanTat>, Times.Never)`.
- **B.** `UT-59` (biên hạn 7 ngày) FAIL đỏ vì `HuyPhieuDoiTra` bị gọi ngay sau khi hoàn tất phiếu `PDT-DAY7-OK`.
- **C.** `UT-62` (thuốc bảo quản lạnh) FAIL đỏ vì `Insulin Mixtard 30/70` phát nhầm `SuKienPhieuDoiTraDaHuy`.
- **D.** `UT-61` FAIL đỏ khi `trucSuKienLoi` ném `MockException` do chưa `Setup(PhatSuKien)` trên chế độ `Strict`.

### Câu 17

Khi đối chiếu `Mock<IDonViCongViec>` trong `UT-21` với `DonViCongViecGiaSauCommit` trong `UT-24` (`KiemThuPhieuNhapVaMauThietKe.cs`), phát biểu nào mô tả **đúng** sự khác biệt bản chất giữa hai test double này?

- **A.** `Mock<IDonViCongViec>` ở `UT-21` kết nối thật tới SQL Server để xác minh transaction, còn `DonViCongViecGiaSauCommit` chạy headless không cần DB.
- **B.** `UT-21` chỉ xác minh gọi `PhatSuKien` khi không có `IDangKySauCommit`, còn `UT-24` giả lập hoãn đến `Commit` và hủy hàng đợi khi `Rollback`.
- **C.** `DonViCongViecGiaSauCommit` bỏ qua kiểm tra `DangCoGiaoDich` nên không phát hiện được lỗi nếu `DichVuKho` gọi thẳng `_trucSuKien.PhatSuKien`.
- **D.** `UT-21` kiểm tra được nhánh `HoanTacGiaoDich()` xóa sạch sự kiện tồn kho, còn `UT-24` chỉ kiểm tra nhánh thành công sau `XacNhanGiaoDich()`.

### Câu 18

So sánh GoF Decorator `KhoKhachHangGiaLapLoi` (`IT04`, `IT06`, `IT13`) với `Mock<IKhoKhachHang>(MockBehavior.Strict)` (`UT-60`, `UT-61`), nhận định nào sau đây là **chính xác**?

- **A.** Decorator ủy quyền mọi hàm khác sang `KhoKhachHangSql` thật và chỉ chặn `CapNhatDiemVaHang`; `Strict` mock phải setup từng hàm riêng.
- **B.** `KhoKhachHangGiaLapLoi` chặn mọi phương thức của `IKhoKhachHang` bằng `MockException` để chạy kiểm thử tích hợp không cần script SQL.
- **C.** `Mock<IKhoKhachHang>(MockBehavior.Strict)` chỉ dùng được khi đã tham chiếu `NhaThuoc.HaTang`, còn Decorator đặt trong `NhaThuoc.KiemThuDonVi`.
- **D.** `KhoKhachHangGiaLapLoi` nuốt ngoại lệ `NgoaiLeTruyCapDuLieu` và ghi log nội bộ thay vì ném ra ngoài như hành vi `Throws` của `Moq`.

### Câu 19

Xét đoạn `DonViCongViecSql.XacNhanGiaoDich` (`src/NhaThuoc.HaTang/DuLieu/DonViCongViecSql.cs`):

```csharp
try
{
    _giaoDich.Commit();
    daXacNhan = true;
    if (_cacHanhDongSauCommit.Count > 0)
        danhSachCanChay.AddRange(_cacHanhDongSauCommit);
}
catch (SqlException ngoaiLe)
{
    throw new NgoaiLeTruyCapDuLieu(...);
}
finally
{
    _cacHanhDongSauCommit.Clear();
    _giaoDich.Dispose();
    _giaoDich = null;
}
if (daXacNhan)
    foreach (Action hanhDong in danhSachCanChay) hanhDong();
```

Vì sao `DonViCongViecSql` phải dời vòng lặp `foreach (Action hanhDong in danhSachCanChay)` ra **sau** khối `try/finally` thay vì gọi `_cacHanhDongSauCommit` ngay trước `_giaoDich.Commit()`?

- **A.** Vì SQL Server không cho phép gọi bất kỳ lệnh C# delegate nào khi biến `_giaoDich` chưa được gọi `Dispose()` trên cùng luồng.
- **B.** Vì gọi trước `Commit` giúp `HoanTacGiaoDich()` tự động chạy lại các sự kiện Observer hai lần để đồng bộ Dashboard SSE.
- **C.** Vì `finally` bắt buộc phải chạy trước khi `Commit` hoàn tất nhằm giải phóng `SqlConnection` cho các subscriber dùng lại.
- **D.** Vì nếu gọi trước `Commit` và `Commit` ném `SqlException`, sự kiện/tác vụ phụ sẽ bị phát ra dù giao dịch DB chưa bền vững.

---

## Phần 3: Tiêm lỗi RBAC (`KiemTraVaiTro`), `DuocPhepDoiTra`, `WHERE TrangThai = 2` & Luồng liên phân hệ

### Câu 20

Xét cơ chế khóa chống leo thang quyền trong `KiemTraVaiTro.YeuCauVaiTro` (`src/NhaThuoc.DungChung/BaoMat/KiemTraVaiTro.cs`):

```csharp
bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
bool duocPhep = chiQuanTriVien
    ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien
    : (vaiTroDong is not null
        ? vaiTroDong.Contains(nguCanh.VaiTro!.Value)
        : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value));
```

Nếu tiêm lỗi bỏ chốt `chiQuanTriVien` và luôn ưu tiên `vaiTroDong.Contains(...)`, những ca test nào trong `KiemThuKiemTraVaiTro.cs` chuyển FAIL đỏ?

- **A.** Chỉ `UT-66`, vì `ThuKho` không còn được cấp quyền động tạm thời khi mở khối `BatDauPhamViChucNangDong`.
- **B.** Chỉ `UT-68` (`DuocSi`), vì `ThuKho` vốn thuộc nhánh `chiQuanTriVien` bị từ chối ngay tại `YeuCauDaDangNhap`.
- **C.** Cả `UT-67` (`ThuKho`) và `UT-68` (`DuocSi`), vì bị nâng quyền trái phép vào chốt chỉ dành cho `QuanTriVien`.
- **D.** Không ca nào FAIL trong `KiemThuKiemTraVaiTro.cs` vì `AsyncLocal` tự xóa sạch mọi vai trò khác `QuanTriVien`.

### Câu 21

Trong `KiemThuKiemTraVaiTro.cs` (`UT-66`), test kiểm tra trạng thái trước, trong và sau khối `using`:

```csharp
using (KiemTraVaiTro.BatDauPhamViChucNangDong([VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho]))
{
    KiemTraVaiTro.YeuCauVaiTro(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
    Assert.True(KiemTraVaiTro.CoBatKyVaiTroNao(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi));
}
Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
    KiemTraVaiTro.YeuCauVaiTro(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi));
```

Nếu đột biến bỏ dòng `CacVaiTroChucNangDong.Value = _truocDo;` trong `TayCamPhamViDong.Dispose()`, hậu quả nào xảy ra khi chạy `UT-66`?

- **A.** Dòng `Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>` sau khối `using` FAIL đỏ do quyền động bị rò rỉ trên `AsyncLocal`.
- **B.** Dòng `Assert.True(KiemTraVaiTro.CoBatKyVaiTroNao(...))` trong khối `using` FAIL đỏ vì `ThuKho` mất quyền sớm.
- **C.** Dòng `Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>` đầu tiên trước `using` FAIL đỏ vì `_truocDo` không khởi tạo `null`.
- **D.** Toàn bộ `UT-66` vẫn PASS xanh nhưng `UT-67` và `UT-68` chuyển FAIL đỏ do `QuanTriVien` bị mất phiên đăng nhập.

### Câu 22

Nếu bỏ lệnh `KiemTraVaiTro.YeuCauVaiTro(...)` ở đầu phương thức `DichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop` và `LayBaoCaoDonThuoc` (trong khi Frontend React vẫn ẩn menu báo cáo theo vai trò), bộ kiểm thử `PharmCare Pro` phản ứng ra sao?

- **A.** Tất cả test đều PASS xanh vì `BoLocMaTranPhanQuyenFilter` tại API Controller đã tự động chặn mọi lời gọi trong `IT10`.
- **B.** Chỉ `UT-55` FAIL đỏ vì `IT10` chạy qua `DichVuBaoCaoTongHop` giả lập nên không kiểm tra quyền truy cập của `ThuKho`.
- **C.** `IT07` FAIL đỏ vì mất bước kiểm tra quyền khiến truy vấn SQL `BC05` trả về thêm các hóa đơn ở trạng thái `DaHuy`.
- **D.** Cả `UT-55` (chặn `ThuKho` ở BC04) lẫn `IT10` (chặn `DuocSi` ở BC05 và `ThuKho` ở BC04 ở tầng Service) đều FAIL đỏ.

### Câu 23

Trong `KiemThuTichHopBaoCaoVaPhanQuyen.cs` (`IT10`), sau khi `phamVi.DangNhapThuKho()` được gọi, test thực thi:

```csharp
Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
    phamVi.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
        MaHoaDon: "HD-IT10-BLOCKED-WH",
        DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 2)],
        IdKhachHang: 4,
        NgayBan: thoiDiemThamChieu)));
```

Nếu tiêm lỗi xóa `KiemTraVaiTro.YeuCauVaiTro(...)` trong `BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang`, hậu quả nào xảy ra ở `IT10`?

- **A.** `ThanhToanFacade.HoanTatBanHang` vẫn ném `NgoaiLeKhongCoQuyenTruyCap` do `DichVuKho.PhanBoVaTruKhoFefo` tự kiểm tra vai trò `DuocSi`.
- **B.** `IT10` FAIL đỏ vì `ThuKho` lập thành công hóa đơn `HD-IT10-BLOCKED-WH`, vi phạm kiểm soát RBAC tầng Service (`HTTP 403`).
- **C.** `IT10` FAIL đỏ vì ném `NgoaiLeQuyTacNghiepVu` (`HTTP 422`) do thuốc `#1` đã hết tồn kho trong Seed Data tại mốc `01/12/2026`.
- **D.** `IT10` vẫn PASS xanh nhưng `IT07` FAIL đỏ ở chỉ số `SoHoaDonHoanTat` tăng từ `7` lên `8` do dư hóa đơn của `ThuKho`.

### Câu 24

Xét kiểm tra thuốc không được phép đổi trả trong `DichVuDoiTra.TaoCacDongDoiTra` (`src/NhaThuoc.BanHang/DichVu/DichVuDoiTra.cs`):

```csharp
ThongTinTomTatThuocDto? thongTinThuoc = _dichVuTruyVanKho?.LayThongTinThuoc(dongGoc.IdThuoc);
if (thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra)
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Thuốc '{thongTinThuoc.TenThuoc}' ({thongTinThuoc.DieuKienBaoQuan}) thuộc danh mục không được phép đổi trả (BR15).");
}
```

Khi comment bỏ khối `if` này và chạy `KiemThuDoiTra.cs`, điều gì xảy ra tại `UT-62` (`TaoVaHoanTatDoiTra_ThuocBaoQuanLanhKhongChoDoiTra_NemNgoaiLeQuyTac`)?

- **A.** `UT-62` vẫn PASS xanh vì `PhieuDoiTra.ThemDongChiTiet` có sẵn kiểm tra `DuocPhepDoiTra` cho thuốc `Insulin Mixtard 30/70`.
- **B.** `UT-62` FAIL đỏ ở `Assert.Contains("Bảo quản lạnh 2-8°C", ...)` nhưng `HoanTacGiaoDich()` vẫn được gọi đúng một lần.
- **C.** `UT-62` FAIL đỏ do luồng chạy tới `khoDoiTra.ThemMoi` và nổ `MockException` khi dùng `MockBehavior.Strict`.
- **D.** `UT-62` ném `NgoaiLeKhongCoQuyenTruyCap` do thuốc bảo quản lạnh chỉ cho phép `QuanTriVien` thực hiện đổi trả hàng.

### Câu 25

Xét kiểm tra số lượng đổi trả cộng dồn trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
int daTra = daTraTheoLo.GetValueOrDefault(matHang.IdLoThuoc, 0);
int soLuongConLai = dongGoc.SoLuong - daTra;
if (matHang.SoLuongTra > soLuongConLai)
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```

Nếu tiêm lỗi đổi `int soLuongConLai = dongGoc.SoLuong - daTra;` thành `int soLuongConLai = dongGoc.SoLuong;`, kết quả nào xảy ra ở `UT-59` (`KiemThuDoiTra.cs`, đã trả `3`, mua `5`, xin trả thêm `3`)?

- **A.** `UT-59` FAIL đỏ tại Act & Assert 3 (`PDT-DAY7-OK`) vì `soLuongConLai` bị âm nên chặn cả trường hợp trả `2` hộp cuối.
- **B.** `UT-59` vẫn PASS xanh vì `PhieuDoiTra.ThemDongChiTiet` tự động tra cứu ngược lại số lượng đã trả trong `IDonViCongViec`.
- **C.** `UT-59` FAIL đỏ tại Act & Assert 1 (`PDT-DAY8`) vì kiểm tra hạn 7 ngày bị bỏ qua khi số lượng cộng dồn thay đổi.
- **D.** `UT-59` FAIL đỏ tại Act & Assert 2 (`PDT-OVER`) vì `3 <= 5` nên không ném `NgoaiLeQuyTacNghiepVu` theo `BR15`.

### Câu 26

Trong `KhoBaoCaoTongHopSql.LayBaoCaoLoiNhuanTongHop` (`src/NhaThuoc.HaTang/KhoDuLieu/BanHang/KhoBaoCaoTongHopSql.cs`), xét `CTE InvoiceSummary` & `CogsSummary`:

```sql
WHERE inv.TrangThai = 2
  AND inv.NgayLap >= @TuNgay
  AND inv.NgayLap < @DenNgayLoaiTru
```

Theo `Test_Matrix.md` (Seed Data `02_DuLieuMau_120Plus.sql` có HĐ `#5` `HD-202611-001` trạng thái `DaHuy` trị giá `150,000 VNĐ`), nếu bỏ điều kiện `inv.TrangThai = 2` ở phần tính `TongTamTinh` và `GrossRevenue` thì `IT07` FAIL đỏ với độ lệch nào?

- **A.** `bc05.TongTamTinh` tăng lên `1,570,000m`, kéo `DoanhThuThuan` và `LoiNhuanGop` sai lệch theo `HD-202611-001`.
- **B.** `bc05.SoHoaDonHoanTat` giảm từ `7` xuống `6`, còn `TongTamTinh` giữ nguyên `1,420,000m` do `GROUP BY` loại bỏ đơn hủy.
- **C.** `bc05.TongGiamGia` tăng thêm `150,000m`, còn `DoanhThuThuan` vẫn giữ nguyên `1,305,000m` do được bù trừ trực tiếp.
- **D.** `IT07` vẫn PASS xanh vì `DichVuBaoCaoTongHop` lọc lại `TrangThai == HoanTat` trên tầng C# sau khi nhận dữ liệu từ SQL.

### Câu 27

Trong `KhoBaoCaoTongHopSql.LayBaoCaoDoanhThu` (`BC03`), xét nhánh `UNION ALL` cộng phần hoàn đổi trả từ `dbo.PhieuDoiTra`:

```sql
FROM dbo.PhieuDoiTra rr
INNER JOIN dbo.HoaDon origInv ON origInv.IdHoaDon = rr.IdHoaDonGoc
LEFT JOIN RestoredCogsByReturn rc ON rc.IdPhieuDoiTra = rr.IdPhieuDoiTra
WHERE rr.TrangThai = 2
  AND rr.NgayLap >= @TuNgay
  AND rr.NgayLap < @DenNgayLoaiTru
```

Nếu tiêm lỗi bỏ dòng `WHERE rr.TrangThai = 2` (trong khi Seed Data có `TH-202611-002` `DaHuy`, `40,000 VNĐ`), Assert nào trong `IT07` nổ đỏ ngay?

- **A.** `Assert.Equal(60_000m, bc05.TongTienHoanDoiTra)` nổ đỏ đầu tiên vì `BC05` và `BC03` dùng chung một câu lệnh SQL duy nhất.
- **B.** `Assert.Equal(7, bc03All.Sum(dong => dong.SoHoaDon))` nổ đỏ vì `TH-202611-002` bị gán `InvoiceCount = 1` trong `UNION ALL`.
- **C.** `bc03All.Sum(TongTienHoanDoiTra)` tăng lên `100,000m` (dư `40,000m`), làm `DoanhThuThuan` giảm và FAIL đỏ `IT07`.
- **D.** `Assert.Equal(1_017_750m, bc03All.Sum(dong => dong.TongGiaVon))` giữ nguyên vì `RestoredCogsByReturn` luôn cộng cả phiếu `DaHuy`.

### Câu 28

Trong `KhoBaoCaoTongHopSql.LayBaoCaoLoiNhuanTongHop`, xét `CTE DisposalSummary` (`BC05`):

```sql
DisposalSummary AS (
    SELECT ISNULL(SUM(dr.TongGiaTriThietHai), 0) AS TotalDisposalLoss
    FROM dbo.PhieuXuatHuy dr
    WHERE dr.TrangThai = 2
      AND dr.NgayLap >= @TuNgay
      AND dr.NgayLap < @DenNgayLoaiTru
)
```

Theo `Test_Matrix.md` (Seed Data gồm `XH-202610-001` `HoanTat` `450,000 VNĐ` và `XH-202612-001` `Nhap` `480,000 VNĐ`), nếu bỏ điều kiện `WHERE dr.TrangThai = 2` thì `IT07` sai lệch thế nào?

- **A.** `bc05.TongThietHaiXuatHuy` vẫn là `450,000m` vì `@DenNgayLoaiTru` là ngày `2026-12-01` loại hết mọi chứng từ tháng 12.
- **B.** `bc05.TongThietHaiXuatHuy` bị đội lên `930,000m`, kéo `bc05.LoiNhuanGop` tụt từ `-162,750m` xuống `-642,750m`.
- **C.** `bc05.TongThietHaiXuatHuy` chỉ tính `480,000m` và `bc05.BienLoiNhuanGopPhanTram` vẫn giữ nguyên `-12.47m`.
- **D.** `bc05.TongGiaTriNhap` cũng tăng thêm `480,000m` do `DisposalSummary` được `INNER JOIN` trực tiếp với `ImportSummary`.

---

## Phần 4: Kiểm định 5 Test Quality Gates (`G1–G5`), `Khóa 4`, `MockBehavior.Strict` & Chất lượng Assertion

### Câu 29

Giả sử một sinh viên sửa `UT-60` trong `KiemThuDoiTra.cs` thành chỉ còn duy nhất 1 dòng Assert dưới đây (bỏ toàn bộ 3 dòng `Verify`):

```csharp
Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
    dichVuLoi.TaoVaHoanTatDoiTra(yeuCau with { MaPhieuDoiTra = "PDT-FAULT" }));
```

Đánh giá nào đúng nhất theo **5 Test Quality Gates (`G1–G5`)** và **Khóa 4** (`docs/Test_Matrix.md`, `docs/huongdanchamdiem.md`)?

- **A.** Vi phạm **G3 & G5**: đột biến tắt `HoanTacGiaoDich()` hoặc dời phát event trước `Commit` vẫn sống sót khi dùng `Loose`.
- **B.** Vi phạm **G1** (truy vết `A ↔ TC ↔ B`): bỏ `Verify` làm mất liên kết `TC-ID` trong `Test_Matrix.md` dù đột biến vẫn bị tiêu diệt.
- **C.** Vi phạm **G4** (cô lập Fake/Stub/Mock): dùng `Assert.Throws` buộc test phải mở kết nối trực tiếp tới SQL Server thật để xác minh.
- **D.** Vi phạm **G2** (chuẩn `AAA` & `F.I.R.S.T.`): test thiếu mốc thời gian cố định (`FixedDate`) nên chạy thiếu ổn định giữa các máy.

### Câu 30

Trong các phát biểu sau về **5/5 Test Quality Gates (`G1–G5`)** và **Khóa 4** của `PharmCare Pro`, hãy chọn phát biểu **SAI duy nhất**:

- **A.** **Gate G1** yêu cầu truy vết 2 chiều `A ↔ TC ↔ B`, được chứng minh bằng bảng ánh xạ đủ 85 ca (`68` Unit + `17` Integration) trong `Test_Matrix.md`.
- **B.** **Gate G2** kiểm chuẩn `AAA` & `F.I.R.S.T.`, thể hiện qua `NhaThuoc.KiemThuDonVi` dùng mốc ngày cố định, không phụ thuộc SQL/mạng, chạy `~1 s`.
- **C.** **Gate G3** đòi hỏi Assertion thực chất (`0` `[Ignore]`/`Skip`, `0` `catch {}` nuốt lỗi, kiểm tra tiền tệ chính xác bằng kiểu `decimal`).
- **D.** **Gate G4** bắt buộc `NhaThuoc.KiemThuDonVi.csproj` tham chiếu `NhaThuoc.HaTang` để kiểm thử đầy đủ `DonViCongViecSql` không cần mock.

### Câu 31

Trong bộ test `PharmCare Pro`, `KiemThuDoiTra.cs` dùng `new Mock<IDonViCongViec>(MockBehavior.Strict)`, còn `KiemThuThanhToanFacade.cs` dùng `new Mock<IDonViCongViec>()` (mặc định `Loose`). Hệ quả thực tế nào đúng khi tiêm 1 lời gọi phụ ngoài dự kiến (ví dụ vô tình gọi `CapNhatDiemVaHang` ở nhánh khách vãng lai)?

- **A.** `MockBehavior.Loose` lập tức ném `MockException` để ngăn lời gọi thừa, còn `MockBehavior.Strict` bỏ qua âm thầm để tiếp tục chạy.
- **B.** Cả hai chế độ đều bắt buộc phải `Verify(..., Times.Never)` cho mọi phương thức không dùng, nếu không trình biên dịch báo CS0103.
- **C.** `MockBehavior.Strict` FAIL ngay tại lời gọi chưa `Setup`, còn `MockBehavior.Loose` cho qua trừ khi có `Verify(..., Times.Never)`.
- **D.** `MockBehavior.Strict` chỉ hoạt động với `class` có phương thức `virtual`, còn `MockBehavior.Loose` là chế độ duy nhất dùng cho `interface`.

### Câu 32

Xét một bài test giả định do sinh viên viết để kiểm tra `UT-36` (`HoaDon.TinhLoiNhuanGop`) bị giảng viên tuýt còi theo **Khóa 4**:

```csharp
double expected = (double)(hoaDon.TamTinh - hoaDon.SoTienGiam) - (double)hoaDon.TinhTongGiaVon();
double actual = (double)hoaDon.TinhLoiNhuanGop();
Assert.True(expected == actual);
Assert.NotNull(hoaDon);
```

Bộ lỗi chất lượng test nào xuất hiện đồng thời trong đoạn code trên?

- **A.** Thiếu chuẩn `G1` (truy vết hai chiều), tự gọi `SQL Server` thật (phá `G4`) và dùng `[Ignore]` ẩn ngoại lệ nghiệp vụ.
- **B.** Vi phạm `G3` & `Khóa 4`: chép công thức sản phẩm làm expected (tautology), ép `double` so bằng `==`, và thêm `Assert.NotNull` yếu.
- **C.** Vi phạm `G2` (chậm do dùng `DateTime.Now`) và `G4` (chưa dùng `MockBehavior.Strict` cho đối tượng thực thể miền `HoaDon`).
- **D.** Vi phạm `G5` do `HoaDon.TinhLoiNhuanGop()` luôn trả về `decimal` nên trình biên dịch tự ném `NgoaiLeDuLieuKhongHopLe` khi ép sang `double`.

### Câu 33

Giảng viên kiểm tra **Gate G4** bằng cách mở `tests/NhaThuoc.KiemThuDonVi/NhaThuoc.KiemThuDonVi.csproj`. Thay đổi nào dưới đây lập tức **phá vỡ Gate G4**?

- **A.** Bổ sung `Mock<ITrucSuKienNhaThuoc>` vào `KiemThuPhieuNhapVaMauThietKe.cs` để kiểm chứng sự kiện tồn kho thay đổi ở TV2.
- **B.** Tạo lớp `ChungTuHoaDonGia : ChungTuCoSo` để kiểm chứng đa hình `BoKiemToanChungTu` mà không cần tham chiếu `HoaDon` thật.
- **C.** Thêm lớp `BoXuatBaoCaoGia : IBoXuatBaoCao` để kiểm thử đăng ký động định dạng `"CSV"` trên `NhaMayXuatBaoCaoFactory`.
- **D.** Thêm `ProjectReference` tới `NhaThuoc.HaTang.csproj` và khởi tạo trực tiếp `KhoLoThuocSql` trong test đơn vị.

### Câu 34

Trong `DichVuKho.GhiNhanHangLoiChoXuatHuy`, hệ thống tạo phiếu xuất hủy nháp có tiền tố mã `PXH-RT-` để không cộng lại tồn bán lẻ và không trừ tồn lần 2 khi duyệt. Xét `UT-59` (`KiemThuDoiTra.cs`, `HoanTonVeKho: false`):

```csharp
dichVuKhoGia.Setup(dichVuKho => dichVuKho.GhiNhanHangLoiChoXuatHuy(
    "PDT-DAY7-OK", It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(), 3,
    new DateTime(2026, 11, 27, 16, 0, 0), donViCongViecGia.Object));
...
dichVuKhoGia.Verify(
    dichVuKho => dichVuKho.HoanTonLoThuoc(It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(), It.IsAny<IDonViCongViec>()),
    Times.Never);
```

Nếu tiêm lỗi ở `DichVuDoiTra.TaoCacDongDoiTra`, đưa cả dòng `HoanTonVeKho == false` vào `danhSachHoanTon` thay vì `danhSachHangLoi`, kết quả trên `UT-59` là gì?

- **A.** `UT-59` FAIL ngay do `dichVuKhoGia` (`Strict`) chưa setup `HoanTonLoThuoc` nên ném `MockException`.
- **B.** `UT-59` vẫn PASS xanh vì `GhiNhanHangLoiChoXuatHuy` vẫn được gọi một lần với đúng mã `"PDT-DAY7-OK"` như đã setup.
- **C.** `UT-59` FAIL đỏ tại `Assert.Equal(130_000m, ketQua.PhieuDoiTra.TongTienHoan)` vì hàng hoàn kho bị nhân đôi tiền hoàn.
- **D.** `UT-59` FAIL đỏ tại dòng `Assert.Equal("RETURN", soCai.MaLoaiChungTu)` vì loại chứng từ bị đổi thành `"PXH"`.

### Câu 35

Trong `IT04` (`KiemThuTichHopRollbackAcidBanHang.cs`), nếu lập trình viên vô tình truyền sai cờ `loiKhiCapNhatDiem: false` khi tạo `KhoKhachHangGiaLapLoi`:

```csharp
using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi(khoGoc =>
{
    boBocLoi = new KhoKhachHangGiaLapLoi(khoGoc, loiKhiCapNhatDiem: false);
    return boBocLoi;
});
```

Điều gì sẽ xảy ra khi chạy `IT04`?

- **A.** `IT04` vẫn PASS xanh vì biến `SoLanGoiCapNhatDiem` vẫn tăng lên `1` nên thỏa điều kiện tiêm lỗi của bài test.
- **B.** `IT04` FAIL ở `Assert.Throws<NgoaiLeTruyCapDuLieu>` vì Decorator gọi thẳng `KhoKhachHangSql` và commit thành công.
- **C.** `IT04` ném `InvalidOperationException` ngay trong constructor của `KhoKhachHangGiaLapLoi` do cấm truyền cờ `false`.
- **D.** `IT04` FAIL đỏ tại `Assert.Empty(boQuanSatHoanTat.DanhSachSuKien)` vì `Assert.Throws` trước đó đã nuốt kết quả commit.

---

## Phần 5: Kịch bản Chạy tay Đột biến & Vấn đáp Chéo Phản biện (`Live Fault-Injection`)

### Câu 36

Chạy tay `UT-51` (`HuyHoaDon_Trong24GioSauKhiBanCoDoiDiem_HoanDiemDaTieuVaTruDiemDaCongTrongGiaoDich` trong `KiemThuThanhToanFacade.cs`): ban đầu `KH-BUG1` có `50` điểm; bán hóa đơn `100,000đ` đổi `20` điểm (giảm `20,000đ`, thanh toán `80,000đ`, cộng `8` điểm → còn `38` điểm). Nếu tiêm lỗi trong `ThanhToanFacade.ThucThiCapNhatHuyTrongGiaoDich`, tạm bỏ khối:

```csharp
if (diemCanTru > 0)
{
    khachHang.TruDiem(diemCanTru, thoiDiemHuyHieuLuc);
}
```

Khi `QuanTriVien` hủy hóa đơn ở Act 2, kết quả thực tế và Assert đầu tiên bị FAIL đỏ là gì?

- **A.** `khachHang.DiemTichLuy` giảm về `30` (chỉ trừ `8`, quên hoàn `20`), FAIL đỏ ở `Assert.Equal(50, khachHang.DiemTichLuy)`.
- **B.** `khachHang.DiemTichLuy` giữ nguyên `38` (bỏ cả hoàn lẫn trừ), FAIL đỏ ở `Verify(XacNhanGiaoDich, Times.Exactly(2))`.
- **C.** `khachHang.DiemTichLuy` lên `58` (`38 + 20`, quên trừ `8`), FAIL đỏ tại `Assert.Equal(50, khachHang.DiemTichLuy)`.
- **D.** `khachHang.DiemTichLuy` về đúng `50` vì `khachHang.HoanDiem(20, ...)` đã tự động khấu trừ `diemCanTru = 8`.

### Câu 37

Xét `UT-50` (`HoanTatBanHang_GiamGiaThuCongBoiDuocSi_KhiKhongChoPhep_NemNgoaiLeKhongCoQuyen` trong `KiemThuThanhToanFacade.cs`):

```csharp
Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
    thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
        MaHoaDon: "HD-POS-MANUAL-DENY",
        DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 1)],
        NgayBan: ThoiDiemBan,
        SoTienGiamThuCong: 5_000m)));

donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
```

Nếu tái cấu trúc (refactor) dời bước kiểm tra quyền `SoTienGiamThuCong` của `DuocSi` từ `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon` (trong `try`) lên `BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang` (trước `BatDauGiaoDich()`), điều gì xảy ra khi chạy `UT-50`?

- **A.** `UT-50` FAIL đỏ tại `Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>` do ngoại lệ bị đổi sang `NgoaiLeQuyTacNghiepVu`.
- **B.** `UT-50` vẫn PASS xanh vì `donViCongViecGia` tự động gọi `HoanTacGiaoDich()` mỗi khi `PhanQuyen` ném ngoại lệ.
- **C.** `UT-50` FAIL đỏ tại `Verify(BatDauGiaoDich, Times.Once)` vì `ThanhToanFacade` gọi `BatDauGiaoDich` trước `PhanQuyen`.
- **D.** `UT-50` FAIL đỏ tại `Verify(HoanTacGiaoDich(), Times.Once)` vì giao dịch chưa được mở nên hoàn tác chạy `0` lần.

### Câu 38

Xét phương thức `PhieuNhap.HuyPhieu` (`src/NhaThuoc.KhoThuoc/MienNghiepVu/PhieuNhap.cs`):

```csharp
if (TrangThai == TrangThaiChungTu.HoanTat && coLoDaSuDung)
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Không thể hủy phiếu nhập {MaPhieuNhap} vì đã có lô thuốc phát sinh xuất bán hoặc xuất hủy (BR02).");
}
TrangThai = TrangThaiChungTu.DaHuy;
```

Nếu tiêm lỗi đổi toán tử `&&` thành `||` tại dòng trên, kết quả nào xảy ra khi kiểm thử `PhieuNhap.HuyPhieu`?

- **A.** `UT-18` vẫn PASS (mutant sống sót), nhưng phiếu `HoanTat` có `coLoDaSuDung == false` bị chặn hủy sai BR02.
- **B.** `UT-18` FAIL đỏ ngay do `phieuNhap.HuyPhieu(coLoDaSuDung: true, ...)` chuyển trạng thái thành `DaHuy` thay vì ném lỗi.
- **C.** `UT-17` FAIL đỏ ngay do `DuyetPhieu` gọi `HuyPhieu` ngầm khi `coLoDaSuDung == false` và ném `NgoaiLeQuyTacNghiepVu`.
- **D.** `UT-18` ném `NgoaiLeChuyenTrangThaiKhongHopLe` thay vì `NgoaiLeQuyTacNghiepVu`, vi phạm thông điệp chứa chuỗi `"BR02"`.

### Câu 39

Nhìn lại `UT-10` trong `KiemThuLoThuoc.cs`:

```csharp
var loTonThap = TaoLoThuoc(id: 89, soLuongBanDau: 20, soLuongTon: 2, giaVon: 40_000m, trangThai: TrangThaiLoThuoc.DangBan);
Assert.Throws<NgoaiLeKhongDuTonKho>(() => loTonThap.TruNguocTonDaHoan(3, thoiDiemHuy));
Assert.Equal(2, loTonThap.SoLuongTon);
loTonThap.TruNguocTonDaHoan(2, thoiDiemHuy);
Assert.Equal(0, loTonThap.SoLuongTon);
Assert.Equal(TrangThaiLoThuoc.HetTon, loTonThap.TrangThai);
```

Nếu giảng viên tiêm lỗi đổi `if (SoLuongTon < soLuong)` thành `if (SoLuongTon <= soLuong)` trong `LoThuoc.TruNguocTonDaHoan`, dòng nào của `UT-10` diệt được đột biến này?

- **A.** Dòng `Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() => loDaHuy.TruNguocTonDaHoan(1, thoiDiemHuy))` ở đầu hàm.
- **B.** Dòng `Assert.Throws<NgoaiLeKhongDuTonKho>(() => loTonThap.TruNguocTonDaHoan(3, thoiDiemHuy))` vì `2 <= 3` vẫn ném ngoại lệ.
- **C.** Dòng `loTonThap.TruNguocTonDaHoan(2, thoiDiemHuy);` ném `NgoaiLeKhongDuTonKho` ngay tại biên `2 == 2` nên FAIL đỏ.
- **D.** Không có dòng nào bắt được (đột biến sống sót) vì `UT-10` chưa kiểm tra trạng thái sau khi gọi `TruNguocTonDaHoan(2, ...)`.

### Câu 40

Trong `KhoBaoCaoTongHopSql.LayBaoCaoLoiNhuanTongHop` (`BC05`), xét `CTE RestoredCogsSummary` và kiểm chứng trong `IT07`:

```sql
RestoredCogsSummary AS (
    SELECT ISNULL(SUM(CAST(rri.SoLuongTra AS DECIMAL(18,2)) * ii.GiaVonLichSu), 0) AS TotalRestoredCogs
    FROM dbo.ChiTietPhieuDoiTra rri
    INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = rri.IdPhieuDoiTra
    INNER JOIN dbo.ChiTietHoaDon ii ON ii.IdHoaDon = rr.IdHoaDonGoc AND ii.IdLoThuoc = rri.IdLoThuoc
    WHERE rr.TrangThai = 2 AND rri.HoanTonVeKho = 1
      AND rr.NgayLap >= @TuNgay AND rr.NgayLap < @DenNgayLoaiTru
)
```

Theo `Test_Matrix.md` (`IT07`), Seed Data hiện tại có `TH-202611-001` (`HoanTat`, `HoanTonVeKho = 1`, hoàn COGS `45,000 VNĐ`) và `TH-202611-002` (`DaHuy`). Nếu tiêm lỗi **bỏ riêng điều kiện `AND rri.HoanTonVeKho = 1`** (giữ nguyên `rr.TrangThai = 2`), phát biểu nào là **đúng**?

- **A.** `IT07` FAIL đỏ ngay vì `TH-202611-002` (`40,000đ`) bị tính vào `TongGiaVon` làm lệch từ `1,017,750m` xuống `977,750m`.
- **B.** `IT07` vẫn PASS xanh (đột biến sống sót) vì Seed gốc chưa có phiếu `HoanTat` nào mang cờ `HoanTonVeKho = 0`.
- **C.** `IT07` FAIL đỏ tại `Assert.Equal(-12.47m, bc05.BienLoiNhuanGopPhanTram)` do `DoanhThuThuan` bị chia lại theo `TongTamTinh`.
- **D.** `IT07` ném `NgoaiLeTruyCapDuLieu` vì SQL Server bắt buộc cột bit `HoanTonVeKho` phải xuất hiện trong mệnh đề `WHERE`.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | `UT-01` gọi `lo.TruTonKho(20, ...)` khi `SoLuongTon = 20`. Đổi `<` thành `<=` khiến `20 <= 20` đúng và ném `NgoaiLeKhongDuTonKho` (FAIL đỏ). `UT-02` truyền `21` khi tồn `20` nên `20 <= 21` vẫn ném đúng ngoại lệ (PASS). A sai vì `UT-01` có test biên bằng tồn; C và D sai bản chất nhánh `if`. |
| 2 | **D** | `UT-03` dùng `InlineData("2026-12-01")` trùng `NgayBanCoDinh = 2026-12-01`. Đổi `<=` thành `<` làm `DaHetHanTai` trả `false` với `2026-12-01` → không ném `NgoaiLeQuyTacNghiepVu` (FAIL đỏ), còn `UT-04` (`2026-11-30 < 2026-12-01`) vẫn `true` nên PASS. A, B, C đều nhầm tập con bị ảnh hưởng. |
| 3 | **A** | `TaoLoThuoc` mặc định `hanSuDung = 2027-06-30` trong khi `UT-07` hoàn tồn tại `2026-12-01 + 2h` → `DaHetHanTai` luôn trả `false` nên `UT-07` không phân biệt được nhánh `? HetHan : DangBan` (mutant sống sót). `UT-08` và `UT-09` đều ném lỗi trước nhánh này. Đây là ví dụ thực tế vì sao cần thêm test hoàn tồn vào lô `HetTon` đã quá hạn. |
| 4 | **C** | Trong `UT-10`, `loDaHuy` (đã chặn ở guard `DaHuy` trước) và `loTonThap` (`DangBan`, tồn `2`) đều không phải lô `HetHan` có tồn bằng lượng trừ ngược. Vì vậy bỏ `&& TrangThai == DangBan` vẫn làm `UT-10` PASS xanh (đột biến sống sót nếu thiếu test biên `HetHan`). A, B, D suy đoán sai luồng điều khiển của `LoThuoc`. |
| 5 | **A** | `UT-12` có `loHanThuNhat (18) + loHanThuHai (22) = 40` đúng bằng `soLuongYeuCau = 40`. Đổi `<` thành `<=` khiến `40 <= 40` đúng → ném `NgoaiLeKhongDuTonKho`, diệt đột biến đúng như comment trong code test. `UT-11` (`30 > 15`) và `UT-13` (`40 <= 41`) vẫn PASS. |
| 6 | **B** | `UT-11` có `loMuonHon (id = 2, HSD 2027-08-15)` và `loSomNhat (id = 3, HSD 2026-12-20)`. Sắp theo `Id` khiến `loMuonHon` bị lấy trước → FAIL `UT-11`. `UT-12` có `loHanThuNhat (id = 10)` và `loHanThuHai (id = 11)` trùng thứ tự `Id` và `HSD` nên vẫn PASS. |
| 7 | **D** | Trong `UT-11`, `loThuocKhac` (`id = 4, idThuoc = 2, HSD 2026-12-10`) còn hạn và có `HSD` sớm hơn `loSomNhat` (`id = 3, idThuoc = 1, HSD 2026-12-20`). Khi xóa lọc `IdThuoc == idThuoc`, `BoPhanBoFefo` chọn duy nhất `loThuocKhac` (đủ `15` trên tồn `50`) → `Assert.Single` qua, nhưng `Assert.Equal(3, loDuocPhanBo.IdLoThuoc)` FAIL đỏ. |
| 8 | **C** | `UT-16` kiểm tra biên `HSD == NgayCoDinh.AddDays(30)` (`LOT-30D`) phải bị từ chối với `NgoaiLeQuyTacNghiepVu` (BR01). Đổi `<=` thành `<` làm `LOT-30D` lọt qua kiểm tra và không ném ngoại lệ → `Assert.Throws` FAIL đỏ. `LOT-31D` vẫn hợp lệ. |
| 9 | **A** | Với `("2026-06-01", "2026-06-01")`, khi đổi `<=` thành `<`, `KiemTraNgaySanXuatVaHanDung` cho qua; sau đó `KiemTraHanDungKhiNhap(2026-12-01)` mới ném `NgoaiLeQuyTacNghiepVu` (BR01) thay vì `NgoaiLeDuLieuKhongHopLe` → `UT-14` FAIL đỏ do sai kiểu ngoại lệ. `UT-15` (`05-30 < 06-01`) vẫn PASS. |
| 10 | **B** | `UT-59` Act & Assert 3 lập `PDT-DAY7-OK` ngày `27/11/2026` cho hóa đơn gốc `20/11/2026` → `soNgayDaQua = 7 == gioiHanNgay`. Đổi `>` thành `>=` làm ngày thứ 7 bị chặn sai BR15 → FAIL đỏ tại Act & Assert 3. Act & Assert 1 (`8 > 7`) vẫn ném đúng lỗi. |
| 11 | **D** | Trong `ThanhToanFacade.ThucThiGiaoDichBanHang`, nếu tắt `_donViCongViec.HoanTacGiaoDich()` trong `catch`, `UT-47` FAIL đỏ ngay ở `Verify(HoanTacGiaoDich(), Times.Once)` và `IT04` FAIL đỏ do `DangCoGiaoDich` vẫn `true` / không rollback sạch trên SQL Server. Các ca A/B/C sai trạng thái mong đợi hoặc luồng không gọi rollback. |
| 12 | **C** | `IT04` tiêm `KhoKhachHangGiaLapLoi` nổ ở bước cuối `CapNhatDiemVaHang` và khẳng định `Assert.Empty(boQuanSatHoanTat.DanhSachSuKien)`. Dời `PhatSuKien` lên trước bước lỗi/Commit khiến sự kiện ma được đẩy ra ngay cả khi DB rollback → FAIL đỏ ở `Assert.Empty`. `TrucSuKienNhaThuoc` không tự hoãn sự kiện nếu không đăng ký qua `IDangKySauCommit`. |
| 13 | **A** | `UT-21` tạo `new Mock<IDonViCongViec>(MockBehavior.Strict)` không implement `IDangKySauCommit` nên vốn đã đi vào nhánh `else` (gọi thẳng `PhatSuKien`) → vẫn PASS. Ngược lại, `UT-24` dùng `DonViCongViecGiaSauCommit` có implement `IDangKySauCommit` và assert `Assert.Empty(danhSachSuKien)` trước khi gọi `XacNhanGiaoDich()` → FAIL đỏ ngay. |
| 14 | **B** | Unit Test mock không có `SqlConnection`/`SqlTransaction` thật nên không phát hiện được lỗi bỏ qua transaction trong SQL Repository. Chỉ Integration Test SQL thật như `IT04` (hoặc `IT05`/`IT06`) mới bắt được dữ liệu ghi trên kết nối riêng đã tự commit và không rollback theo `KhoKhachHangGiaLapLoi`. |
| 15 | **C** | Với `MockBehavior.Strict`, mọi lời gọi chưa được `Setup` đều ném `MockException` tức thì. Không setup `XacNhanGiaoDich()` trên `uowRollback` biến nó thành lưới chặn kép: vừa có `Verify(Times.Never)` sau Act, vừa chặn đứng nếu code lỡ gọi commit trước lúc ném lỗi. |
| 16 | **D** | Trong `UT-61` Act & Assert 3, `trucSuKienLoi` là `new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict)` không setup `PhatSuKien`. Nếu dời `PhatSuKien` vào `try` trước `CapNhatDiemVaHang`, `Moq` sẽ ném `MockException` thay vì `NgoaiLeTruyCapDuLieu` → `UT-61` FAIL đỏ ngay. |
| 17 | **B** | `UT-21` xác minh `DichVuKho` gọi `PhatSuKien` đúng payload khi dùng `Mock<IDonViCongViec>` không hỗ trợ `IDangKySauCommit`. `UT-24` dùng Fake `DonViCongViecGiaSauCommit` cài cả `IDonViCongViec` lẫn `IDangKySauCommit` để kiểm chứng đủ 2 nhánh: hoãn phát đến `XacNhanGiaoDich()` và xóa hàng đợi khi `HoanTacGiaoDich()`. |
| 18 | **A** | `KhoKhachHangGiaLapLoi` triển khai `IKhoKhachHang` theo GoF Decorator, chuyển tiếp `LayTheoId`/`LayTheoMa`/`ThemMoi`/`CapNhat` xuống `KhoKhachHangSql` thật và chỉ tiêm `NgoaiLeTruyCapDuLieu` tại `CapNhatDiemVaHang`. `MockBehavior.Strict` dùng trong Unit Test không cần DB và phải setup tường minh từng lời gọi. |
| 19 | **D** | Gọi `_cacHanhDongSauCommit` trước `_giaoDich.Commit()` phá vỡ nguyên tắc post-commit: nếu `Commit()` gặp `SqlException`, hệ thống đã lỡ phát sự kiện/cập nhật Dashboard SSE cho một giao dịch đã thất bại. Gọi sau khối `try/finally` khi `daXacNhan == true` mới bảo đảm an toàn. |
| 20 | **C** | `UT-67` (`ThuKho`) và `UT-68` (`DuocSi`) gọi `KiemTraVaiTro.YeuCauVaiTro(nguoiDung, VaiTroNguoiDung.QuanTriVien)` bên trong `BatDauPhamViChucNangDong([QuanTriVien, ThuKho, DuocSi])`. Nếu bỏ chốt `chiQuanTriVien`, cả hai không bị ném `NgoaiLeKhongCoQuyenTruyCap` → cả `UT-67` và `UT-68` FAIL đỏ. |
| 21 | **A** | `TayCamPhamViDong.Dispose()` chịu trách nhiệm khôi phục `CacVaiTroChucNangDong.Value = _truocDo` (mặc định `null`). Nếu bỏ dòng này, quyền động tiếp tục lưu trong `AsyncLocal` sau khi rời khối `using`, làm dòng `Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>` cuối `UT-66` FAIL đỏ. |
| 22 | **D** | Cả `UT-55` (Unit Test `DichVuBaoCaoTongHop` với `ThuKho` gọi BC04) lẫn `IT10` (Integration Test gọi trực tiếp tầng Service vượt UI với `DuocSi` gọi BC05 và `ThuKho` gọi BC04) đều assert `NgoaiLeKhongCoQuyenTruyCap`. Bỏ `KiemTraVaiTro` tại Service làm cả hai FAIL đỏ ngay. |
| 23 | **B** | `BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang` là chốt RBAC đầu tiên của `ThanhToanFacade.HoanTatBanHang`. Nếu xóa bỏ, `ThuKho` vượt qua kiểm tra tầng Service và lập thành công `HD-IT10-BLOCKED-WH` (không ném `NgoaiLeKhongCoQuyenTruyCap`) → `IT10` FAIL đỏ. |
| 24 | **C** | `UT-62` thiết lập `MockBehavior.Strict` cho `khoDoiTra` chỉ với `LayTheoMa` và `LaySoLuongDaTraTheoHoaDon`, không setup `ThemMoi`. Khi bỏ kiểm tra `!thongTinThuoc.DuocPhepDoiTra`, luồng đi tiếp tới `_khoPhieuDoiTra.ThemMoi` và nổ `MockException` thay vì `NgoaiLeQuyTacNghiepVu`. |
| 25 | **D** | `UT-59` Act & Assert 2 có hóa đơn mua `5`, đã trả `3` (còn `2`), và gửi yêu cầu `PDT-OVER` xin trả `3`. Nếu quên trừ `daTra`, `soLuongConLai = 5` nên `3 > 5` là `false` → không ném `NgoaiLeQuyTacNghiepVu` (BR15) và `Assert.Throws` FAIL đỏ. |
| 26 | **A** | Seed Data có 7 HĐ `HoanTat` (tạm tính `1,420,000 VNĐ`) và HĐ `#5` `HD-202611-001` `DaHuy` (`150,000 VNĐ`). Bỏ `inv.TrangThai = 2` ở phần cộng `TongTamTinh`/`GrossRevenue` sẽ cộng nhầm `150,000 VNĐ` của đơn đã hủy → `bc05.TongTamTinh = 1,570,000m`, làm `IT07` FAIL đỏ. |
| 27 | **C** | `BC03` có nhánh `UNION ALL` cộng `rr.TongTienHoan` từ `dbo.PhieuDoiTra`. Seed Data có `TH-202611-001` (`HoanTat`, `60,000`) và `TH-202611-002` (`DaHuy`, `40,000`). Bỏ `WHERE rr.TrangThai = 2` khiến `bc03All.Sum(TongTienHoanDoiTra)` thành `100,000m` → FAIL đỏ ở `IT07`. |
| 28 | **B** | `Test_Matrix.md` ghi rõ tổn thất xuất hủy `BC05` chỉ lấy `XH-202610-001` (`HoanTat`, `450,000`) và loại `XH-202612-001` (`Nhap`, `480,000`). Do `@DenNgayLoaiTru` được chuẩn hóa hết ngày `01/12/2026`, bỏ `WHERE dr.TrangThai = 2` cộng cả `480,000` thành `930,000m`, kéo `LoiNhuanGop` từ `-162,750m` xuống `-642,750m`. |
| 29 | **A** | Chỉ `Assert.Throws<NgoaiLeTruyCapDuLieu>` không xác nhận transaction đã rollback (`HoanTacGiaoDich()`), chưa commit (`XacNhanGiaoDich() Times.Never`) và không phát sự kiện ma (`PhatSuKien Times.Never`). Điều này vi phạm **G3** (Assertion chưa đủ thực chất) và **G5** (để lọt đột biến tắt rollback/phát event sớm). |
| 30 | **D** | Phát biểu D **SAI** vì **Gate G4** kiểm chứng `NhaThuoc.KiemThuDonVi.csproj` **KHÔNG** tham chiếu `NhaThuoc.HaTang` (cô lập 100% qua Fake/Stub/Mock, không SQL Server). A, B, C đều khớp chính xác với `docs/Test_Matrix.md`. |
| 31 | **C** | `MockBehavior.Strict` ném `MockException` ngay khi một phương thức chưa được `Setup` bị gọi, giúp phát hiện lời gọi ngoài ý muốn sớm. `MockBehavior.Loose` (mặc định) trả về giá trị mặc định và không báo lỗi trừ khi có `Verify(..., Times.Never)` ở bước Assert. |
| 32 | **B** | Đoạn code mắc cả 3 lỗi điển hình của **Khóa 4 & Gate G3**: chép công thức sản phẩm vào `expected` (tautology test), ép `decimal` sang `double` rồi dùng `==` để so sánh tiền tệ, và chèn assertion yếu `Assert.NotNull(hoaDon)`. |
| 33 | **D** | Gate G4 đòi hỏi dự án Unit Test chạy 100% headless không tham chiếu `NhaThuoc.HaTang` hay lớp SQL thật. Thêm `ProjectReference` tới `NhaThuoc.HaTang` và khởi tạo `KhoLoThuocSql` phá vỡ ngay ranh giới cô lập của G4. A, B, C đều là kỹ thuật mock/stub/fake hợp lệ. |
| 34 | **A** | Trong `UT-59`, `dichVuKhoGia` dùng `MockBehavior.Strict` và chỉ setup `GhiNhanHangLoiChoXuatHuy` (không setup `HoanTonLoThuoc`). Nếu `HoanTonVeKho == false` bị đẩy nhầm vào `danhSachHoanTon`, lời gọi `HoanTonLoThuoc` lập tức nổ `MockException` → `UT-59` FAIL đỏ trước cả dòng `Verify(Times.Never)`. |
| 35 | **B** | Khi `loiKhiCapNhatDiem: false`, `KhoKhachHangGiaLapLoi.CapNhatDiemVaHang` không ném `NgoaiLeTruyCapDuLieu` mà chuyển thẳng xuống `_khoGoc.CapNhatDiemVaHang(...)`. Giao dịch commit thành công khiến `Assert.Throws<NgoaiLeTruyCapDuLieu>` trong `IT04` FAIL đỏ ngay. |
| 36 | **C** | Sau Act 1: `50 - 20 + 8 = 38`. Trong Act 2 (`HuyHoaDon`), `diemCanHoan = 20` và `diemCanTru = 8`. Nếu bỏ `khachHang.TruDiem(diemCanTru)`, code chỉ chạy `khachHang.HoanDiem(20)` → `38 + 20 = 58`, FAIL đỏ tại `Assert.Equal(50, khachHang.DiemTichLuy)`. |
| 37 | **D** | Hiện tại `UT-50` mong đợi `donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once)` vì quyền giảm giá tay của `DuocSi` đang được kiểm tra trong `ThucThiGiaoDichBanHang` (sau `BatDauGiaoDich()`). Nếu dời kiểm tra quyền lên trước `BatDauGiaoDich()`, ngoại lệ vẫn đúng kiểu nhưng `HoanTacGiaoDich()` được gọi `0` lần → `Verify` FAIL đỏ. |
| 38 | **A** | `UT-18` gọi `HuyPhieu(coLoDaSuDung: true)` trên phiếu `HoanTat`, nên cả `&&` lẫn `||` đều cho kết quả `true` và ném lỗi BR02 (`UT-18` vẫn PASS xanh, mutant sống sót). Nhưng khi hủy phiếu `HoanTat` chưa dùng lô nào (`coLoDaSuDung == false`), `||` lại đánh giá `true` và chặn hủy sai quy tắc BR02. |
| 39 | **C** | Trong `UT-10`, lời gọi `loTonThap.TruNguocTonDaHoan(2, thoiDiemHuy)` kiểm tra đúng biên `SoLuongTon == soLuong` (`2 == 2`). Đổi `<` thành `<=` khiến điều kiện `2 <= 2` đúng và ném `NgoaiLeKhongDuTonKho` ngay tại dòng này → diệt đột biến trực tiếp. |
| 40 | **B** | Trên Seed Data `02_DuLieuMau_120Plus.sql`, `TH-202611-001` có `TrangThai = 2` và `HoanTonVeKho = 1`, còn `TH-202611-002` có `TrangThai = 3` (`DaHuy`) nên đã bị lọc bởi `rr.TrangThai = 2`. Vì vậy bỏ riêng `AND rri.HoanTonVeKho = 1` vẫn làm `IT07` PASS xanh (đột biến sống sót), đòi hỏi bổ sung Regression Test có phiếu đổi trả `HoanTat` với `HoanTonVeKho = 0`. |

</details>
