# Level 2 — Đề 02: Truy vết 5 Mẫu GoF, SOLID & Dependency Injection (`PharmCare Pro`)

> **Ánh xạ Checklist:** `Tiêu chí 4.3, 4.5, 4.6 & Khóa 5`
> **Phạm vi mã nguồn:** `src/NhaThuoc.BanHang/MauThietKe/`, `src/NhaThuoc.KhoThuoc/MauThietKe/`, `src/NhaThuoc.DungChung/HopDong/`, `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`, `src/NhaThuoc.WebApi/DichVu/BoPhatSuKienThoiGianThuc.cs`, `src/NhaThuoc.BanHang/DichVu/DichVuVietQr.cs`
> **Phân công chính thức:** TV1 = `NhaThuoc.BanHang` (Lâm Quý Đô) | TV2 = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng) — bỏ qua XML-doc cũ bị đảo số thành viên trong một số tệp.
> **Số câu:** 40 câu trắc nghiệm chuyên sâu (có trích đoạn mã nguồn thật, truy vết luồng gọi, phát hiện lỗi tinh vi và phân biệt cấu trúc thiết kế).

---

## Phần 1: Truy vết Facade & Tách trách nhiệm SRP trong `ThanhToanFacade` (Câu 1–9)

### Câu 1

Cho đoạn mã khởi đầu của `ThanhToanFacade.HoanTatBanHang` trong `src/NhaThuoc.BanHang/MauThietKe/ThanhToanFacade.cs`:

```csharp
int idNguoiThucHien = BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang(
    _nguoiDungHienTai, _cungCapCauHinh, yeuCau, out DateTime ngayBan);
Dictionary<int, List<YeuCauDongBanHang>> nhomMatHang =
    BoKiemTraHopLeThanhToan.NhomVaKiemTraMatHang(yeuCau.DanhSachMatHang, out List<int> danhSachIdThuoc);
(IChienLuocGiamGiaStrategy chienLuocGiamGia, KhuyenMai? khuyenMaiApDung) =
    BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai(_boChonChienLuoc, yeuCau.MaChienLuocGiamGia, ngayBan);
Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc =
    BoKiemTraHopLeThanhToan.NapThuocDangHoatDong(_dichVuTruyVanKho, danhSachIdThuoc);
```

Nếu `NhaThuoc` gặp sự cố mất kết nối SQL khi gọi `ThucThiGiaoDichBanHang` ngay sau 4 dòng trên, nhận định nào phản ánh đúng hành vi của `HoanTatBanHang`?

- **A.** `PhanBoVaThemDongHoaDon` đã kịp trừ tồn kho tạm thời nên `BoKiemTraHopLeThanhToan` phải gọi hàm `HoanTonLoThuoc` để bù lại ngay.
- **B.** `_trucSuKien.PhatSuKien` chưa chạy vì nằm sau `ThucThiGiaoDichBanHang`, còn transaction bị hoàn tác bên trong khối `catch`.
- **C.** `_trucSuKien.PhatSuKien` vẫn phát `SuKienHoaDonDaHuy` để báo `QuanSatDashboardObserver` cập nhật lại số đếm giao dịch thất bại.
- **D.** `NapThuocDangHoatDong` đã mở sẵn transaction trên `IDonViCongViec` nên ngoại lệ phía sau không thể tự gọi `HoanTacGiaoDich`.

### Câu 2

Đoạn mã sau trích từ `BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang`:

```csharp
if (yeuCau.BoQuaKhoaCanHan)
{
    if (nguoiDungHienTai.VaiTro != VaiTroNguoiDung.QuanTriVien)
    {
        throw new NgoaiLeKhongCoQuyenTruyCap([VaiTroNguoiDung.QuanTriVien], nguoiDungHienTai.VaiTro,
            "Chỉ Admin mới có quyền mở khóa xuất bán lô thuốc đang bị khóa cận hạn.");
    }
    if (cungCapCauHinh is not null && !cungCapCauHinh.HienTai.ChoPhepQuanTriMoKhoaCanHan)
        throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống hiện không cho phép mở khóa xuất bán lô cận hạn.");
}
```

Khi một `DuocSi` gửi `YeuCauHoanTatBanHang` có `BoQuaKhoaCanHan = true` trong lúc cấu hình `ChoPhepQuanTriMoKhoaCanHan = false`, middleware `BoXuLyNgoaiLeNghiepVuMiddleware` trả về mã HTTP nào?

- **A.** `422 Unprocessable Entity` vì cấu hình `ChoPhepQuanTriMoKhoaCanHan` bị tắt là kiểm tra quy tắc được ưu tiên.
- **B.** `400 Bad Request` vì cờ `BoQuaKhoaCanHan = true` bị xem là dữ liệu đầu vào không hợp lệ ở tầng kiểm tra.
- **C.** `409 Conflict` vì lô thuốc đang ở trạng thái bị khóa cận hạn không thể phân bổ xuất bán bằng FEFO hiện tại.
- **D.** `403 Forbidden` vì nhánh kiểm tra vai trò `QuanTriVien` chạy trước và ném `NgoaiLeKhongCoQuyenTruyCap`.

### Câu 3

Đoạn mã sau trích từ `ThanhToanFacade.ThucThiGiaoDichBanHang`:

```csharp
if (khuyenMaiApDung is not null && _khoKhuyenMai is not null)
{
    khuyenMaiApDung = _khoKhuyenMai.LayTheoMa(khuyenMaiApDung.MaKhuyenMai, _donViCongViec)
        ?? throw new NgoaiLeQuyTacNghiepVu(
            $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không còn tồn tại (BR14).");
    chienLuocGiamGia = new GiamGiaKhuyenMaiStrategy(khuyenMaiApDung);
}
BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich(khuyenMaiApDung, khachHang, banDoThuoc, ngayBan);
```

Tại sao `ThanhToanFacade` nạp lại `khuyenMaiApDung` qua `_khoKhuyenMai.LayTheoMa(..., _donViCongViec)` và khởi tạo lại `GiamGiaKhuyenMaiStrategy` dù `BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai` đã kiểm tra trước đó?

- **A.** Đọc trạng thái mới nhất (lượt dùng, hiệu lực) trong cùng transaction đang mở để chặn tranh chấp giữa hai quầy POS.
- **B.** `BoChonChienLuocGiamGia.ChonChienLuoc` chỉ trả về `KhongGiamGiaStrategy` khi nhận mã bắt đầu bằng tiền tố `KM:`.
- **C.** `GiamGiaKhuyenMaiStrategy` không giữ tham chiếu `KhuyenMai` nên buộc phải tạo mới trước `ApDungGiamGiaHoaDon`.
- **D.** Tự động tăng trước `SoLuotDaDung` thêm 1 đơn vị trong `dbo.KhuyenMai` trước khi `HoaDon` tính xong `SoTienGiam`.

### Câu 4

Đoạn mã sau trích từ `ThanhToanFacade.ThucThiGiaoDichBanHang`:

```csharp
if (khuyenMaiApDung is not null && hoaDon.SoTienGiam > 0m)
{
    _khoKhuyenMai?.TangLuotSuDung(khuyenMaiApDung.Id, ngayBan, _donViCongViec);
}

if (khachHang is not null && (diemTichLuyNhanDuoc > 0 || yeuCau.SoDiemQuyDoi > 0))
{
    _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, ngayBan, _donViCongViec);
}
```

Xét giao dịch có `khachHang` đạt hạng Bạc, `SoDiemQuyDoi = 0`, `TamTinh = 50000`, `khuyenMaiApDung` có `DonHangToiThieu = 100000` (giả sử qua được kiểm tra hiệu lực và phạm vi) và `diemTichLuyNhanDuoc = 0`. Lời gọi kho dữ liệu nào xảy ra ngay trước `XacNhanGiaoDich()`?

- **A.** Gọi cả `TangLuotSuDung` lẫn `CapNhatDiemVaHang` vì `khuyenMaiApDung` và `khachHang` trong transaction đều khác `null`.
- **B.** Chỉ gọi `CapNhatDiemVaHang` để đồng bộ `NgayCapNhat` của khách hàng, còn `TangLuotSuDung` được bỏ qua do chưa đạt ngưỡng.
- **C.** Không gọi hàm nào vì `hoaDon.SoTienGiam` bằng `0m` và cả hai điều kiện điểm đều bằng `0`.
- **D.** Chỉ gọi `TangLuotSuDung` vì hóa đơn vẫn lưu mã khuyến mãi trên `hoaDon.MaChienLuocGiamGia`, còn điểm khách hàng không đổi.

### Câu 5

Trong `ThanhToanFacade.PhanBoVaThemDongHoaDon`, giỏ hàng có 2 dòng cùng `IdThuoc = 7`:
- Dòng 1: `SoLuong = 1`, `IdQuyDoiDonVi = 10` (hộp, `HeSoQuyDoi = 10`, `GiaBan = 95000`).
- Dòng 2: `SoLuong = 2`, `IdQuyDoiDonVi = null`, `DonGiaGhiDe = null`, thuốc có `GiaNiemYet = 10000`.

Cho biết `tongSoLuong` truyền vào `PhanBoVaTruKhoFefo` và `donGiaCoSoHieuLuc` ghi vào từng dòng `ChiTietHoaDon` là bao nhiêu?

- **A.** `tongSoLuong = 12` và `donGiaCoSoHieuLuc = 9583.33m` (làm tròn `MidpointRounding.AwayFromZero` tới 2 chữ số thập phân).
- **B.** `tongSoLuong = 12` và `donGiaCoSoHieuLuc = 10000m` vì hệ thống bỏ qua `quyDoi.GiaBan` để thống nhất theo giá niêm yết.
- **C.** `tongSoLuong = 3` và `donGiaCoSoHieuLuc = 38333.33m` vì hàm chỉ nhân `HeSoQuyDoi` khi có thêm `DonGiaGhiDe` khác `null`.
- **D.** `tongSoLuong = 12` và `donGiaCoSoHieuLuc = 9583m` vì biểu thức dùng `Math.Round(..., 0, MidpointRounding.AwayFromZero)`.

### Câu 6

Xét điều kiện ghi đè đơn giá trong `ThanhToanFacade.PhanBoVaThemDongHoaDon`:

```csharp
else if (dong.DonGiaGhiDe.HasValue && dong.DonGiaGhiDe.Value > 0m
    && _cungCapCauHinh?.HienTai.ChoPhepNhanVienGiamGiaThuCong == true)
{
    donGiaChuan = dong.DonGiaGhiDe.Value;
}
```

Giả sử một `QuanTriVien` gửi dòng hàng có `IdQuyDoiDonVi = null` và `DonGiaGhiDe = 8000m` trong khi `ChoPhepNhanVienGiamGiaThuCong = false` (và `SoTienGiamThuCong = 0m`). Điều gì sẽ xảy ra?

- **A.** Ném `NgoaiLeKhongCoQuyenTruyCap` (HTTP `403`) ngay tại `PhanBoVaThemDongHoaDon` vì cấu hình cấm nhân viên tự giảm giá tay trên POS.
- **B.** Áp dụng `donGiaChuan = 8000m` vì vai trò hiện tại là `QuanTriVien` nên vượt qua điều kiện cấu hình `ChoPhepNhanVienGiamGiaThuCong`.
- **C.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) tại `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon` do phát hiện `coDonGiaGhiDe = true`.
- **D.** Bỏ qua nhánh `DonGiaGhiDe` để dùng `thuoc.GiaNiemYet`, dù `BoApDungGiamGiaThanhToan` vẫn đếm `coDonGiaGhiDe = true`.

### Câu 7

Đoạn mã sau trích từ `ThanhToanFacade.HuyHoaDon`:

```csharp
daHoanTatTruocDo = hoaDon.TrangThai == TrangThaiChungTu.HoanTat;
hoaDon.Huy(_nguoiDungHienTai.VaiTro!.Value, idNguoiThucHien, thoiDiemHuyHieuLuc, lyDo,
    _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
DamBaoKhongCoPhieuDoiTraHieuLuc(idHoaDon);
ThucThiCapNhatHuyTrongGiaoDich(hoaDon, daHoanTatTruocDo, thoiDiemHuyHieuLuc);
_donViCongViec.XacNhanGiaoDich();
```

Chọn phát biểu **SAI duy nhất** khi truy vết luồng `HuyHoaDon` đối với một hóa đơn có `TrangThai == TrangThaiChungTu.HoanTat` đã phát sinh một `PhieuDoiTra` ở trạng thái `Nhap`:

- **A.** `DamBaoKhongCoPhieuDoiTraHieuLuc` ném `NgoaiLeQuyTacNghiepVu` vì kiểm tra cả trạng thái `HoanTat` lẫn `Nhap`.
- **B.** Dù ném ngoại lệ ở `DamBaoKhongCoPhieuDoiTraHieuLuc`, hàm vẫn gọi `_trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(...))` ở cuối để ghi nhật ký hủy thất bại.
- **C.** Khối `catch` gọi `_donViCongViec.HoanTacGiaoDich()` trước khi ném lại ngoại lệ nên dữ liệu trong DB không bị đổi trạng thái.
- **D.** Nếu `hoaDon` trước đó đã ở trạng thái `DaHuy`, `hoaDon.Huy(...)` ném `NgoaiLeChuyenTrangThaiKhongHopLe` trước khi chạm tới `DamBaoKhongCoPhieuDoiTraHieuLuc`.

### Câu 8

Trong `ThanhToanFacade.ThucThiCapNhatHuyTrongGiaoDich`, xét thứ tự hoàn và trừ điểm khi hủy một hóa đơn đã `HoanTat` có `MaChienLuocGiamGia = "POINTS:50"` và `DiemTichLuyNhanDuoc = 10`:

```csharp
if (diemCanHoan > 0)
{
    khachHang.HoanDiem(diemCanHoan, thoiDiemHuyHieuLuc);
}
if (diemCanTru > 0)
{
    khachHang.TruDiem(diemCanTru, thoiDiemHuyHieuLuc);
}
if (khachHang.DiemTichLuy != diemTruoc)
{
    _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, thoiDiemHuyHieuLuc, _donViCongViec);
}
```

Giả sử khách hàng hiện có `diemTruoc = 5` điểm. Kết quả của đoạn mã trên khi thực thi hủy hóa đơn là gì?

- **A.** Ném `NgoaiLeQuyTacNghiepVu` ở bước `TruDiem(10)` vì hệ thống luôn trừ điểm nhận được trước khi hoàn 50 điểm đã đổi.
- **B.** Không gọi `CapNhatDiemVaHang` vì `diemCanHoan` được bỏ qua do `MaChienLuocGiamGia` chỉ xử lý tiền tố `"KM:"`.
- **C.** Điểm tăng lên `55` rồi giảm còn `45`, khác `diemTruoc = 5` nên gọi `CapNhatDiemVaHang` để lưu mức điểm mới.
- **D.** Không gọi `CapNhatDiemVaHang` vì `DiemTichLuy` được cập nhật bằng trigger SQL sau khi `CapNhatTrangThaiVaHuy` chạy xong.

### Câu 9

Khi phân tích nguyên lý **SRP (Single Responsibility Principle)** trong thư mục `src/NhaThuoc.BanHang/MauThietKe/`, cặp lớp `BoKiemTraHopLeThanhToan` và `BoApDungGiamGiaThanhToan` tách trách nhiệm khỏi `ThanhToanFacade` như thế nào?

- **A.** `BoKiemTraHopLeThanhToan` kiểm tra quyền, dữ liệu yêu cầu, gom hàng, nạp thuốc; `BoApDungGiamGiaThanhToan` xử lý khuyến mãi, `POINTS:`, `MANUAL`.
- **B.** `BoKiemTraHopLeThanhToan` mở/commit transaction `IDonViCongViec` và gọi `BoPhanBoFefo`; `BoApDungGiamGiaThanhToan` quản lý `ITrucSuKienNhaThuoc`.
- **C.** `BoKiemTraHopLeThanhToan` tính chiết khấu hạng thành viên và đơn lớn; `BoApDungGiamGiaThanhToan` gọi `_khoHoaDon.ThemMoi` và `CapNhatDiemVaHang`.
- **D.** `BoKiemTraHopLeThanhToan` kiểm tra phiếu đổi trả còn hiệu lực trước khi hủy; `BoApDungGiamGiaThanhToan` chỉ được dùng trong `DichVuDoiTra`.

---

## Phần 2: Strategy, `BoChonChienLuocGiamGia` & `BoApDungGiamGiaThanhToan` (Câu 10–18)

### Câu 10

Quan sát `IChienLuocGiamGiaStrategy` trong `src/NhaThuoc.BanHang/MauThietKe/IChienLuocGiamGiaStrategy.cs`:

```csharp
public interface IChienLuocGiamGiaStrategy
{
    string Ma { get; }
    string TenHienThi { get; }
    bool CanChiTietThuoc => false;
    KhuyenMai? KhuyenMaiLienKet => null;
    decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang);
    decimal TinhGiamGiaChoThuoc(HoaDon hoaDon, KhachHang? khachHang,
        IReadOnlyDictionary<int, ThongTinTomTatThuocDto> banDoThuoc) => TinhGiamGia(hoaDon, khachHang);
}
```

Lợi ích thiết kế trực tiếp của 3 **default interface member** (`CanChiTietThuoc`, `KhuyenMaiLienKet`, `TinhGiamGiaChoThuoc`) đối với các Concrete Strategy cũ như `KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy` là gì?

- **A.** Bắt buộc mọi Concrete Strategy cũ thêm tham số `IKhoKhuyenMai` vào constructor để tương thích ngược khi biên dịch dự án.
- **B.** Cho phép `BoChonChienLuocGiamGia` gọi `TinhGiamGiaChoThuoc` bằng phản xạ (`Reflection`) mà không cần ép kiểu qua interface.
- **C.** Giữ nguyên mã các chiến lược cũ không cần sửa, riêng `GiamGiaKhuyenMaiStrategy` ghi đè cả 3 để xử lý khuyến mãi theo thuốc.
- **D.** Cho phép `IChienLuocGiamGiaStrategy` lưu trạng thái `SoTienGiam` trực tiếp trong interface để chia sẻ giữa nhiều `HoaDon`.

### Câu 11

Đoạn mã sau trích từ hàm dựng của `BoChonChienLuocGiamGia`:

```csharp
var traCuu = new Dictionary<string, IChienLuocGiamGiaStrategy>(StringComparer.OrdinalIgnoreCase);
...
string maChuanHoa = chienLuoc.Ma.Trim();
if (!traCuu.TryAdd(maChuanHoa, chienLuoc))
{
    throw new NgoaiLeDuLieuKhongHopLe(
        $"Mã chiến lược giảm giá '{maChuanHoa}' bị đăng ký trùng lặp.");
}
```

Nếu trong `CauHinhPhuThuoc.cs` ai đó vô tình đăng ký thêm một lớp mới có `Ma => "bulk_order"` bên cạnh `GiamGiaDonLonStrategy` (`"BULK_ORDER"`), hành vi nào sẽ xảy ra?

- **A.** Ghi đè mục `GiamGiaDonLonStrategy` trong `traCuu` vì từ điển dùng cơ chế gán indexer `_chienLuocTheoMa[maChuanHoa] = chienLuoc`.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` khi khởi tạo do `StringComparer.OrdinalIgnoreCase` coi hai mã trùng nhau nên `TryAdd` trả `false`.
- **C.** Cả hai chiến lược cùng lưu trong `traCuu` và `ChonChienLuoc("BULK_ORDER")` sẽ cộng dồn số tiền giảm giá từ hai chiến lược này.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) tại lần đầu mở quầy POS do `"bulk_order"` không được viết hoa toàn bộ trước khi đăng ký.

### Câu 12

Trong `BoChonChienLuocGiamGia.ChonChienLuoc(string? ma)`:

```csharp
if (string.IsNullOrWhiteSpace(ma))
{
    if (_chienLuocTheoMa.TryGetValue(KhongGiamGiaStrategy.MaChienLuoc, out IChienLuocGiamGiaStrategy? macDinh))
        return macDinh;
    return _danhSachChienLuoc[0];
}
```

Với cấu hình đăng ký trong `CauHinhPhuThuoc.cs` (`KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy` + `_khoKhuyenMai`), phát biểu nào **ĐÚNG** về hai phương thức `LayTatCaChienLuoc()` và `ChonChienLuoc("km:tet2026")`?

- **A.** `LayTatCaChienLuoc()` trả 4 phần tử gồm cả `GiamGiaKhuyenMaiStrategy`; `ChonChienLuoc("km:tet2026")` ném lỗi do viết thường.
- **B.** `LayTatCaChienLuoc()` nạp lại danh sách khuyến mãi mỗi lần gọi; `ChonChienLuoc("km:tet2026")` fallback về `KhongGiamGiaStrategy`.
- **C.** `ChonChienLuoc("km:tet2026")` kiểm tra `CoHieuLucNgay` rồi ném `NgoaiLeQuyTacNghiepVu` ngay trong `ThuChonChienLuocKhuyenMai` nếu hết hạn.
- **D.** `LayTatCaChienLuoc()` trả 3 strategy tĩnh; `ChonChienLuoc("km:tet2026")` cắt `KM:` và tạo động `GiamGiaKhuyenMaiStrategy` nếu có trong DB.

### Câu 13

Xét `BoChonChienLuocGiamGia.LayTatCaChienLuocKemKhuyenMai(DateTime? taiNgay = null)`:

```csharp
IReadOnlyList<KhuyenMai> danhSachKhuyenMai = _khoKhuyenMai.TimKiem(dangHoatDong: true, ngayHieuLuc: ngayHieuLuc);
...
foreach (KhuyenMai khuyenMai in danhSachKhuyenMai)
{
    if (khuyenMai.CoHieuLucNgay(ngayHieuLuc) && khuyenMai.ConLuotSuDung())
    {
        ketHop.Add(new GiamGiaKhuyenMaiStrategy(khuyenMai));
    }
}
```

Cho biết số lượng phần tử tối thiểu của danh sách trả về khi `_khoKhuyenMai` là `null`, và điểm khác biệt nếu so với `ChonChienLuoc("KM:HETLUOT")`:

- **A.** Trả về mảng rỗng khi `_khoKhuyenMai == null`; còn `ChonChienLuoc("KM:HETLUOT")` tự động fallback về `KhongGiamGiaStrategy` để giao dịch không lỗi.
- **B.** Trả về `_danhSachChienLuoc`; còn `ChonChienLuoc("KM:HETLUOT")` vẫn trả `GiamGiaKhuyenMaiStrategy` rồi để tầng sau kiểm tra chặn hết lượt.
- **C.** Trả về `_danhSachChienLuoc`; còn `ChonChienLuoc("KM:HETLUOT")` ném `NgoaiLeQuyTacNghiepVu` ngay bên trong hàm `ThuChonChienLuocKhuyenMai`.
- **D.** Ném `ArgumentNullException` khi `_khoKhuyenMai == null`; còn `ChonChienLuoc("KM:HETLUOT")` kiểm tra `ConLuotSuDung()` trước khi bọc đối tượng.

### Câu 14

Xét `GiamGiaDonLonStrategy.TinhGiamGia` trong `src/NhaThuoc.BanHang/MauThietKe/ChienLuocGiamTheoDonLonStrategy.cs` với cấu hình mặc định (`TamTinhToiThieu = 1_000_000m`, `PhanTram = 5`, `GiamToiDa = 200_000m`):

```csharp
if (hoaDon.TamTinh < tamTinhToiThieu)
{
    return 0m;
}
decimal tyLeGiam = phanTramGiam / 100m;
decimal giamTho = Math.Round(hoaDon.TamTinh * tyLeGiam, 0, MidpointRounding.AwayFromZero);
decimal giamSauTran = Math.Min(giamTho, tranGiam);
return Math.Min(giamSauTran, hoaDon.TamTinh);
```

Với ba hóa đơn có `TamTinh` lần lượt là `999_999m`, `1_000_000m`, và `5_000_000m`, kết quả tiền giảm lần lượt là:

- **A.** `0m`, `50_000m`, `200_000m`.
- **B.** `0m`, `0m`, `200_000m`.
- **C.** `0m`, `50_000m`, `250_000m`.
- **D.** `50_000m`, `50_000m`, `200_000m`.

### Câu 15

Trong `GiamGiaHangThanhVienStrategy.TinhGiamGia`:

```csharp
if (khachHang is null || hoaDon.TamTinh <= 0m) return 0m;
decimal tyLe = LayTyLeTheoHang(khachHang.HangKhachHang);
if (tyLe <= 0m) return 0m;
decimal tienGiam = Math.Round(hoaDon.TamTinh * tyLe, 0, MidpointRounding.AwayFromZero);
return Math.Min(tienGiam, hoaDon.TamTinh);
```

Với khách vãng lai (`khachHang == null`) mua đơn `2_000_000m`, và một khách hạng `Vang` mua đơn `10_010m`, kết quả trả về lần lượt là bao nhiêu?

- **A.** `0m` và `500m` (do làm tròn về số chẵn gần nhất `MidpointRounding.ToEven`).
- **B.** Ném `NgoaiLeQuyTacNghiepVu` với khách vãng lai và trả `501m` cho hạng `Vang`.
- **C.** `0m` và `801m` (do `HangKhachHang.Vang` có tỷ lệ `TyLeHangVang = 0.08m`).
- **D.** `0m` và `501m` (do `500.5` làm tròn theo `MidpointRounding.AwayFromZero`).

### Câu 16

Đoạn mã sau trích từ `GiamGiaKhuyenMaiStrategy.TinhGiamGiaChoThuoc` và `KhuyenMai.TinhSoTienGiamChoDanhSachHang`:

```csharp
if (KhuyenMai.PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon)
    return KhuyenMai.TinhSoTienGiam(hoaDon.NgayLap, hoaDon.TamTinh);
...
if (thuoc.LaThuocKeDon) continue;
bool khop = PhamViApDung switch { PhamViApDungKhuyenMai.TheoThuoc => thuoc.IdThuoc == IdThuocApDung, _ => false };
```

Một khuyến mãi có `PhamViApDung = TheoThuoc`, `IdThuocApDung = 5`, `DonHangToiThieu = 200_000m`, `LoaiGiamGia = PhanTram`, `GiaTriGiam = 10%`. Giỏ hàng gồm: Thuốc #5 không kê đơn (`ThanhTien = 100_000m`) và Thuốc #8 không kê đơn (`ThanhTien = 150_000m`). `TinhGiamGiaChoThuoc` trả về bao nhiêu?

- **A.** `0m` vì riêng Thuốc #5 có `ThanhTien = 100_000m`, nhỏ hơn `DonHangToiThieu = 200_000m` khi kiểm tra.
- **B.** `10_000m` vì `hoaDon.TamTinh = 250_000m` đạt ngưỡng tối thiểu, còn `10%` chỉ tính trên Thuốc #5.
- **C.** `25_000m` vì khi `hoaDon.TamTinh` đạt ngưỡng tối thiểu, `10%` được áp dụng lên cả hai dòng thuốc.
- **D.** `0m` vì `GiamGiaKhuyenMaiStrategy` loại bỏ cả hai dòng khi giỏ chứa nhiều hơn một `IdThuoc` khác nhau.

### Câu 17

Đoạn mã sau trích từ `BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich`:

```csharp
if (khuyenMaiApDung.PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon) return;
bool coThuocKhop = banDoThuoc.Values.Any(thuoc => KhopPhamVi(khuyenMaiApDung, thuoc));
bool coThuocKhongKeDonHopLe = banDoThuoc.Values.Any(thuoc => !thuoc.LaThuocKeDon && KhopPhamVi(khuyenMaiApDung, thuoc));
if (!coThuocKhongKeDonHopLe)
{
    string loiPhamVi = coThuocKhop
        ? $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không áp dụng cho thuốc kê đơn (Rx)."
        : $"Giỏ hàng không có thuốc không kê đơn phù hợp phạm vi áp dụng của khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}'.";
    throw new NgoaiLeQuyTacNghiepVu(loiPhamVi);
}
```

Giỏ hàng chỉ có duy nhất Thuốc #5 có `LaThuocKeDon = true`. Khi áp dụng khuyến mãi `TheoThuoc` với `IdThuocApDung = 5`, ngoại lệ và thông báo nào được ném ra?

- **A.** `NgoaiLeDuLieuKhongHopLe` với thông báo không tìm thấy thuốc không kê đơn phù hợp phạm vi áp dụng.
- **B.** `NgoaiLeKhongCoQuyenTruyCap` với thông báo dược sĩ không được gắn khuyến mãi cho thuốc kê đơn (Rx).
- **C.** `NgoaiLeQuyTacNghiepVu` với thông báo giỏ hàng không có thuốc không kê đơn phù hợp phạm vi áp dụng.
- **D.** `NgoaiLeQuyTacNghiepVu` với thông báo chương trình khuyến mãi không áp dụng cho thuốc kê đơn (Rx).

### Câu 18

Đoạn mã sau trích từ `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon`:

```csharp
bool coChienLuocGiamGia = !string.IsNullOrWhiteSpace(yeuCau.MaChienLuocGiamGia)
    && !string.Equals(yeuCau.MaChienLuocGiamGia.Trim(), HoaDon.MaChienLuocGiamGiaMacDinh, StringComparison.OrdinalIgnoreCase);
bool coDonGiaGhiDe = yeuCau.DanhSachMatHang.Any(dong => dong is not null && dong.DonGiaGhiDe.HasValue);
int soCheDoGiamGia = (coChienLuocGiamGia ? 1 : 0) + (yeuCau.SoDiemQuyDoi > 0 ? 1 : 0)
    + (yeuCau.SoTienGiamThuCong > 0m ? 1 : 0) + (coDonGiaGhiDe ? 1 : 0);
if (soCheDoGiamGia > 1) throw new NgoaiLeQuyTacNghiepVu(...);
```

Chọn trường hợp **DUY NHẤT** vượt qua được kiểm tra `soCheDoGiamGia > 1` mà không ném ngoại lệ:

- **A.** `MaChienLuocGiamGia = "BULK_ORDER"` và `SoDiemQuyDoi = 10` (hai hình thức đều được áp dụng tự động trên POS).
- **B.** `MaChienLuocGiamGia = " none "` và `SoTienGiamThuCong = 15_000m` (sau `Trim()` khớp `"NONE"` nên chỉ tính 1 chế độ).
- **C.** `MaChienLuocGiamGia = "MEMBER_TIER"` và 1 dòng có `DonGiaGhiDe = 9000m` (giá ghi đè không tính là giảm giá tay).
- **D.** `SoDiemQuyDoi = 20` và `SoTienGiamThuCong = 5_000m` (đổi điểm thành viên được phép cộng dồn với giảm giá tay).

---

## Phần 3: GoF Observer (`TrucSuKienNhaThuoc` & 4 Concrete Observer) (Câu 19–25)

### Câu 19

Đoạn mã sau trích từ `TrucSuKienNhaThuoc.PhatSuKien<TSuKien>`:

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

Thiết kế tạo bản chụp `banChup` bên trong `lock` rồi mới chạy `foreach` bên ngoài `lock` nhằm giải quyết đồng thời hai vấn đề nào?

- **A.** Tăng gấp đôi tốc độ ghi vào SQL Server và giữ mọi observer thực thi tuần tự trên cùng một luồng giao diện React.
- **B.** Bắt buộc observer ném lại ngoại lệ ra ngoài để `ThanhToanFacade` kịp hoàn tác transaction `IDonViCongViec` khi lỗi.
- **C.** Tránh deadlock khi observer gọi ngược `DangKy`/`HuyDangKy` và tránh lỗi sửa đổi `_danhSachDangKy` lúc đang duyệt.
- **D.** Sắp xếp observer nhận sự kiện theo thứ tự chữ cái tên lớp và ngăn một observer giữ khóa quá 1 giây khi xử lý.

### Câu 20

Nếu có 3 observer cùng đăng ký `SuKienHoaDonHoanTat` trên `TrucSuKienNhaThuoc` là `QuanSatDashboardObserver`, `QuanSatCanHanObserver` và `BoPhatSuKienThoiGianThuc`. Khi `QuanSatCanHanObserver.XuLy` ném `InvalidOperationException`, kết quả nào xảy ra?

- **A.** Bắt lỗi trong `try/catch` và ghi `Trace.TraceError`; hai observer còn lại vẫn nhận sự kiện, hóa đơn đã commit giữ nguyên.
- **B.** Vòng lặp dừng ngay sau `QuanSatCanHanObserver`; chỉ `QuanSatDashboardObserver` nhận sự kiện còn `BoPhatSuKienThoiGianThuc` không nhận.
- **C.** `TrucSuKienNhaThuoc` tự gọi `HuyDangKy` đối với `QuanSatCanHanObserver` để các lần phát sự kiện kế tiếp không lặp lại ngoại lệ.
- **D.** Ngoại lệ lan lên `ThanhToanFacade.HoanTatBanHang` và `BoXuLyNgoaiLeNghiepVuMiddleware` trả về HTTP `500 Internal Server Error`.

### Câu 21

Đoạn mã sau trích từ `QuanSatTonThapObserver.XuLy(SuKienTonKhoThayDoi)`:

```csharp
if (suKienMien.SoLuongTonHienTai <= suKienMien.DinhMucTonToiThieu)
{
    MucDoCanhBaoKho mucDo = suKienMien.SoLuongTonHienTai == 0
        ? MucDoCanhBaoKho.NghiemTrong
        : MucDoCanhBaoKho.CanhBao;
    _cacCanhBaoDangHoatDong[suKienMien.IdThuoc] = new MucCanhBaoKho(...);
    coThayDoi = true;
}
else if (_cacCanhBaoDangHoatDong.Remove(suKienMien.IdThuoc))
{
    coThayDoi = true;
}
```

Thuốc #3 có `DinhMucTonToiThieu = 10` và đang không nằm trong `_cacCanhBaoDangHoatDong`. Chuỗi 3 sự kiện liên tiếp: (1) tồn = `10`, (2) tồn = `0`, (3) tồn = `25`, (4) tồn = `30`. Cho biết sự kiện nào **KHÔNG** kích hoạt `CanhBaoDaThayDoi` và mức độ cảnh báo ở bước (1) là gì?

- **A.** Bước (1) không kích hoạt vì chỉ cảnh báo khi tồn `< 10`; mức độ ở bước (2) là `NghiemTrong`.
- **B.** Bước (4) không kích hoạt vì bước (3) đã xóa key khỏi dictionary; bước (1) là `CanhBao` (dấu `<=`).
- **C.** Bước (3) không kích hoạt vì xóa khỏi dictionary không gán `coThayDoi = true`; bước (1) là `ThongTin`.
- **D.** Bước (2) không kích hoạt vì key Thuốc #3 đã nằm trong dictionary nên không tính thay đổi mới.

### Câu 22

So sánh hai hàm `XuLy` trong `QuanSatCanHanObserver.cs`:
- `XuLy(SuKienTonKhoThayDoi)` chỉ gọi `CanhBaoDaThayDoi?.Invoke(banChup)` khi `coThayDoi == true`.
- `XuLy(SuKienHoaDonHoanTat)` cập nhật `_thoiDiemHoaDonHoanTatCuoi` và `_maHoaDonCuoi` rồi gọi thẳng `CanhBaoDaThayDoi?.Invoke(banChup)`.

Ngoài ra, hãy xét biểu thức tính ngưỡng cận hạn trong `QuanSatCanHanObserver.XuLy(SuKienTonKhoThayDoi)`:

```csharp
int nguongHieuLuc = _cungCapSoNgayCanhBao?.Invoke() ?? _soNgayCanhBao;
if (nguongHieuLuc <= 0)
{
    nguongHieuLuc = _soNgayCanhBao;
}
```

Phát biểu nào sau đây là **ĐÚNG** về `QuanSatCanHanObserver`?

- **A.** Khi Admin đặt `SoNgayCanhBaoCanHan = 0`, observer tắt hoàn toàn toàn bộ cơ chế phát cảnh báo cận hạn.
- **B.** Khi `SoLuongTonHienTai == 0`, observer giữ nguyên cảnh báo cũ trong dictionary để dược sĩ tra cứu lịch sử hết hạn.
- **C.** Khi `soNgayConLai == 0`, mức độ cảnh báo là `CanhBao` chứ không phải `NghiemTrong` vì lô còn hạn trong ngày hôm đó.
- **D.** Ngưỡng `<= 0` sẽ quay về `_soNgayCanhBao`; còn `SuKienHoaDonHoanTat` phát `CanhBaoDaThayDoi` dù danh sách không đổi.

### Câu 23

Đoạn mã sau trích từ `QuanSatDashboardObserver.XuLy(SuKienHoaDonDaHuy)` và `TaoBanChupKhongKhoa`:

```csharp
_soHoaDonDaHuy++;
if (suKienMien.DaHoanTatTruocDo)
{
    _tongTienDaHuy += suKienMien.TongThanhToan;
}
...
DoanhThuThuanPhien: _tongDoanhThuHoanTat - _tongTienDaHuy - _tongTienHoanDoiTra,
```

Từ trạng thái phiên mới, lần lượt phát 3 sự kiện:
1. `SuKienHoaDonHoanTat` (`TongThanhToan = 500_000m`)
2. `SuKienHoaDonDaHuy` (`TongThanhToan = 120_000m`, `DaHoanTatTruocDo = false`)
3. `SuKienPhieuDoiTraHoanTat` (`TongTienHoan = 80_000m`)

Bản chụp `BanChupChiSoDashboard` sau sự kiện thứ 3 có giá trị nào?

- **A.** `SoHoaDonDaHuy = 1`, `TongTienDaHuy = 0m`, `DoanhThuThuanPhien = 420_000m`.
- **B.** `SoHoaDonDaHuy = 0`, `TongTienDaHuy = 0m`, `DoanhThuThuanPhien = 420_000m`.
- **C.** `SoHoaDonDaHuy = 1`, `TongTienDaHuy = 120_000m`, `DoanhThuThuanPhien = 300_000m`.
- **D.** `SoHoaDonDaHuy = 1`, `TongTienDaHuy = 0m`, `DoanhThuThuanPhien = 500_000m`.

### Câu 24

Xét phương thức `Dispose()` và `HuyDangKy()` trong `QuanSatDashboardObserver.cs`:

```csharp
public void Dispose()
{
    lock (_khoaDongBo)
    {
        if (_daGiaiPhong) return;
        _daGiaiPhong = true;
        ChiSoThayDoi = null;
        if (_daDangKy) { /* HuyDangKy 4 sự kiện */ _daDangKy = false; }
    }
}
```

Điểm khác biệt cốt lõi giữa việc gọi `observer.HuyDangKy()` so với `observer.Dispose()` là gì?

- **A.** `HuyDangKy()` chỉ gỡ `SuKienHoaDonHoanTat` và `SuKienHoaDonDaHuy`, còn `Dispose()` mới gỡ thêm cả 2 sự kiện đổi trả.
- **B.** `HuyDangKy()` xóa sạch `_hoatDongGanDay` và đặt lại KPI phiên về `0`, còn `Dispose()` giữ nguyên toàn bộ chỉ số cũ.
- **C.** `HuyDangKy()` cho phép gọi `DangKy()` lại và giữ `ChiSoThayDoi`; còn `Dispose()` chặn đăng ký lại và gán `ChiSoThayDoi = null`.
- **D.** `HuyDangKy()` không khóa `_khoaDongBo` nên dễ gây race condition, còn `Dispose()` khóa toàn bộ `TrucSuKienNhaThuoc`.

### Câu 25

Đoạn mã sau trích từ `BoPhatSuKienThoiGianThuc.cs` (`src/NhaThuoc.WebApi/DichVu/BoPhatSuKienThoiGianThuc.cs`):

```csharp
var kenh = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
{
    FullMode = BoundedChannelFullMode.DropOldest
});
```

Chọn phát biểu **SAI duy nhất** về `BoPhatSuKienThoiGianThuc`:

- **A.** Đăng ký lắng nghe 3 loại sự kiện: `SuKienTonKhoThayDoi`, `SuKienHoaDonHoanTat` và `SuKienHoaDonDaHuy`.
- **B.** Ánh xạ `SuKienTonKhoThayDoi` thành tên sự kiện `"cap-nhat-canh-bao"` và hai sự kiện hóa đơn thành `"cap-nhat-chi-so"`.
- **C.** Khi một client SSE chậm không kịp đọc quá 32 thông điệp trong `Channel`, thông điệp mới nhất sẽ bị bỏ qua để ưu tiên thông điệp cũ.
- **D.** Trong `Dispose()`, nó hủy đăng ký cả 3 sự kiện khỏi `ITrucSuKienNhaThuoc`, gọi `TryComplete()` cho mọi `Channel` và xóa `_danhSachKhach`.

---

## Phần 4: Factory Method (`NhaMayXuatBaoCaoFactory`) & Builder (`BoTaoChuoiVietQrBuilder`) (Câu 26–31)

### Câu 26

Đoạn mã sau trích từ `NhaMayXuatBaoCaoFactory.cs` (`src/NhaThuoc.KhoThuoc/MauThietKe/NhaMayXuatBaoCaoFactory.cs`):

```csharp
public void DangKy(Func<IBoXuatBaoCao> boTao)
{
    ArgumentNullException.ThrowIfNull(boTao);
    IBoXuatBaoCao mau = boTao()
        ?? throw new NgoaiLeDuLieuKhongHopLe("Factory creator trả về bộ xuất báo cáo rỗng.");
    DangKy(mau.MaDinhDang, mau.TenHienThi, mau.PhanMoRongTep, boTao);
}
```

So sánh hành vi giữa `BoChonChienLuocGiamGia` (Strategy) và `NhaMayXuatBaoCaoFactory` (Factory Method) khi đăng ký trùng một mã khóa (ví dụ `"EXCEL"` hoặc `"excel"`):

- **A.** `NhaMayXuatBaoCaoFactory` ghi đè bằng indexer `_soDangKy[maChuanHoa]`; `BoChonChienLuocGiamGia` dùng `TryAdd` và ném lỗi.
- **B.** Cả hai lớp đều dùng `TryAdd` rồi ném `NgoaiLeDuLieuKhongHopLe` khi phát hiện mã khóa đã tồn tại không phân biệt hoa/thường.
- **C.** `BoChonChienLuocGiamGia` ghi đè âm thầm bằng indexer; `NhaMayXuatBaoCaoFactory` ném `NgoaiLeQuyTacNghiepVu` khi mã bị trùng.
- **D.** `NhaMayXuatBaoCaoFactory` phân biệt chữ hoa/thường nên `"EXCEL"` và `"excel"` được lưu làm hai mục tách biệt trong `_soDangKy`.

### Câu 27

Nếu một lập trình viên gọi `factory.DangKy("csv", "Báo cáo CSV", "csv", () => new BoXuatCsv())`, sau đó gọi `factory.LayCacDinhDangHoTro()` và `factory.TaoBoXuat("XML")`, kết quả lần lượt là gì?

- **A.** `TuyChonDinhDangBaoCao` lưu `MaDinhDang = "csv"`, `PhanMoRongTep = "csv"`; `TaoBoXuat("XML")` trả về `null`.
- **B.** `TuyChonDinhDangBaoCao` lưu `MaDinhDang = "CSV"`, `PhanMoRongTep = ".csv"`; `TaoBoXuat("XML")` ném `NgoaiLeDuLieuKhongHopLe` (HTTP `400`).
- **C.** `TuyChonDinhDangBaoCao` lưu `MaDinhDang = "CSV"`, `PhanMoRongTep = "csv"`; `TaoBoXuat("XML")` ném `KeyNotFoundException` (HTTP `500`).
- **D.** `TuyChonDinhDangBaoCao` lưu `MaDinhDang = "CSV"`, `PhanMoRongTep = ".csv"`; `TaoBoXuat("XML")` ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`).

### Câu 28

Khi gọi `NhaMayXuatBaoCaoFactory.DangKy(Func<IBoXuatBaoCao> boTao)` (overload nhận hàm tạo), điều cần lưu ý nếu hàm `boTao` có tác dụng phụ hoặc khởi tạo tài nguyên nặng trong constructor là gì?

- **A.** `boTao()` chưa được gọi trong `DangKy` mà chỉ chạy đúng 1 lần khi `TaoBoXuat` thực thi lần đầu rồi tự lưu vào cache.
- **B.** `DangKy` gọi thử `boTao()` 1 lần để đọc metadata, và mỗi lần `TaoBoXuat` sau đó tiếp tục gọi `boTao()` sinh instance mới.
- **C.** `DangKy` giữ trực tiếp đối tượng `mau` trong `_soDangKy` nên mọi lần gọi `TaoBoXuat` sau đó đều trả về cùng một instance.
- **D.** `DangKy` dùng `Reflection` đọc attribute `[DinhDangBaoCao]` trên kiểu trả về thay vì thực thi delegate `boTao` đã truyền vào.

### Câu 29

Quan sát cách sử dụng `BoTaoChuoiVietQrBuilder` trong `DichVuVietQr.TaoQrDong`:

```csharp
return BoTaoChuoiVietQrBuilder.TaoChuoi(
    cauHinh.MaBinNganHang,
    cauHinh.TenNganHang,
    cauHinh.SoTaiKhoan,
    cauHinh.TenChuTaiKhoan,
    cauHinh.TienToNoiDung,
    maHoaDon,
    soTien);
```

Tại sao `BoTaoChuoiVietQrBuilder` không xuất hiện trong `CauHinhPhuThuoc.cs` (dù comment đầu tệp ghi *"Đăng ký đủ 4 mẫu GoF"*)?

- **A.** `BoTaoChuoiVietQrBuilder` là lớp `internal` thuộc `NhaThuoc.HaTang` nên `NhaThuoc.WebApi` không được phép đăng ký trực tiếp.
- **B.** `BoTaoChuoiVietQrBuilder` được ASP.NET Core tự đăng ký `AddTransient` mỗi khi nhận yêu cầu HTTP tới đường dẫn `/api/vietqr`.
- **C.** `BoTaoChuoiVietQrBuilder` cung cấp hàm `static TaoChuoi(...)` không trạng thái nên gọi thẳng mà không cần tiêm qua DI.
- **D.** `BoTaoChuoiVietQrBuilder` được khởi tạo bên trong `NhaMayXuatBaoCaoFactory` như một bộ xuất báo cáo hình ảnh mã QR.

### Câu 30

Trong `BoTaoChuoiVietQrBuilder.TaoChuoi`, các trường TLV chuẩn EMVCo/NAPAS 247 được nối theo thứ tự sau:

```csharp
boGhepChuoi.Append(DinhDangTlv("00", "01"));
boGhepChuoi.Append(DinhDangTlv("01", "12"));
boGhepChuoi.Append(DinhDangTlv("38", thongTinTaiKhoanNhan));
boGhepChuoi.Append(DinhDangTlv("53", MaTienTeVnd));
boGhepChuoi.Append(DinhDangTlv("54", soTienLamTron.ToString(CultureInfo.InvariantCulture)));
boGhepChuoi.Append(DinhDangTlv("58", MaQuocGiaVn));
...
boGhepChuoi.Append("6304");
ushort crc = TinhCrc16CcittFalse(chuoiChuaCrc);
```

Chọn phát biểu **SAI duy nhất** về các hằng số và quy tắc kiểm tra trong `BoTaoChuoiVietQrBuilder`:

- **A.** Tag `"01"` mang giá trị `"12"` biểu thị Dynamic QR, tag `"53"` là `"704"` (VND), và `thongTinTaiKhoanNhan` chứa `NapasAid = "A000000727"` kèm `"QRIBFTTA"`.
- **B.** `TinhCrc16CcittFalse` dùng đa thức `0x1021`, giá trị khởi tạo `0xFFFF`, không reflect và không XOR cuối; vector kiểm thử `"123456789"` cho kết quả `0x29B1`.
- **C.** `BieuThucMaBin` chấp nhận 6 đến 8 chữ số, `BieuThucSoTaiKhoan` chỉ chấp nhận chữ số (`^\d{4,30}$`), và `soTien` giữ nguyên 2 chữ số thập phân.
- **D.** Khi `tienToNoiDung` và `maHoaDon` tạo ra chuỗi sau chuẩn hóa dài hơn `50` ký tự, `ChuanHoaNoiDungChuyenKhoan` cắt còn tối đa `DoDaiNoiDungToiDa = 50` và `TrimEnd()`.

### Câu 31

Xét hàm `BoTaoChuoiVietQrBuilder.ChuanHoaNoiDungChuyenKhoan("Đơn thuốc #1", "HD-001/2026")`:

```csharp
string thayD = tho.Replace('đ', 'd').Replace('Đ', 'D');
string phanTach = thayD.Normalize(NormalizationForm.FormD);
// Bỏ UnicodeCategory.NonSpacingMark; chỉ giữ A-Z, a-z, 0-9, '-', '_' và gộp khoảng trắng đơn
```

Kết quả trả về của lời gọi trên là chuỗi nào?

- **A.** `"DON THUOC 1 HD-0012026"` (chuyển toàn bộ sang chữ hoa và loại ký tự `#`, `/`).
- **B.** `"Don thuoc 1 HD-0012026"` (thay `Đ`→`D`, bỏ dấu, loại `#`/`/`, giữ `-`).
- **C.** `"Don thuoc #1 HD-001/2026"` (giữ nguyên `#` và `/` vì thuộc bảng mã ASCII chuẩn).
- **D.** `"Don_thuoc_1_HD-001_2026"` (thay toàn bộ khoảng trắng và dấu bằng gạch dưới `_`).

---

## Phần 5: Kiến trúc phân tầng, SOLID (ISP/DIP) & Vòng đời DI (Câu 32–40)

### Câu 32

Từ kết quả kiểm tra `ProjectReference` giữa 5 dự án trong `src/`:
- `NhaThuoc.DungChung`: không tham chiếu dự án nào khác.
- `NhaThuoc.KhoThuoc` và `NhaThuoc.BanHang`: mỗi dự án chỉ tham chiếu `NhaThuoc.DungChung`.
- `NhaThuoc.HaTang`: tham chiếu `DungChung`, `KhoThuoc`, `BanHang`.
- `NhaThuoc.WebApi`: tham chiếu cả 4 dự án còn lại.

Nhận định nào chứng minh đúng **Tiêu chí 4.3** (không vòng phụ thuộc, cô lập lõi nghiệp vụ)?

- **A.** `NhaThuoc.BanHang` không tham chiếu `NhaThuoc.KhoThuoc` hay `NhaThuoc.HaTang`, nên giao tiếp liên phân hệ qua `DungChung`.
- **B.** `NhaThuoc.BanHang` tham chiếu thẳng `NhaThuoc.KhoThuoc` để dùng `DichVuKho`, còn `KhoThuoc` chỉ tham chiếu `DungChung`.
- **C.** `NhaThuoc.DungChung` tham chiếu ngược `NhaThuoc.HaTang` để cung cấp `DonViCongViecSql` cho toàn bộ các dịch vụ miền.
- **D.** `NhaThuoc.HaTang` chỉ tham chiếu `NhaThuoc.DungChung`, còn `NhaThuoc.KhoThuoc` gọi `KhoLoThuocSql` từ `NhaThuoc.HaTang`.

### Câu 33

Xét hai interface trong `src/NhaThuoc.DungChung/HopDong/` và cài đặt `DichVuKho`:

```csharp
public interface IDichVuKho {
    IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(...);
    void HoanTonLoThuoc(...);
    void TruTonLoCuThe(...);
    void GhiNhanHangLoiChoXuatHuy(...);
}
public interface IDichVuTruyVanKho {
    ThongTinTomTatThuocDto? LayThongTinThuoc(int idThuoc);
    IReadOnlyList<ThongTinTomTatThuocDto> TimKiemThuocKhaDung(string? tuKhoa = null);
    IReadOnlyList<ThongTinQuyDoiDonViDto> LayQuyDoiDonViThuoc(int idThuoc) => Array.Empty<ThongTinQuyDoiDonViDto>();
}
```

Tại sao `BoKiemTraHopLeThanhToan.NapThuocDangHoatDong` nhận `IDichVuTruyVanKho` thay vì `IDichVuKho` hay lớp cụ thể `DichVuKho`?

- **A.** Vì `DichVuKho` là lớp `internal` không thể truy cập từ `NhaThuoc.BanHang` nên phải nhận `IDichVuTruyVanKho`.
- **B.** Đúng nguyên lý ISP: tác vụ chỉ đọc danh mục thuốc không cần phụ thuộc các hàm ghi/trừ kho trong `IDichVuKho`.
- **C.** Vì `IDichVuTruyVanKho` mở connection SQL read-only riêng, còn `IDichVuKho` chỉ chạy được trên SQLite in-memory.
- **D.** Vì `IDichVuKho` là interface generic nên không thể khai báo làm tham số constructor trong `ThanhToanFacade`.

### Câu 34

Đoạn mã sau trích từ `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`:

```csharp
services.AddScoped<DichVuKho>();
services.AddScoped<IDichVuKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
services.AddScoped<IDichVuTruyVanKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
```

Điều gì xảy ra trong cùng **1 HTTP request** khi `ThanhToanFacade` yêu cầu cả `IDichVuKho` và `IDichVuTruyVanKho` qua constructor, và nếu ai đó thay thành `AddScoped<IDichVuKho, DichVuKho>()` + `AddScoped<IDichVuTruyVanKho, DichVuKho>()`?

- **A.** Cách hiện tại tạo 2 thực thể `DichVuKho` riêng; đổi sang overload 2 tham số generic mới dùng chung 1 instance duy nhất.
- **B.** Hai cách hoàn toàn tương đương nhau về số lượng instance tạo ra mỗi HTTP request trong DI mặc định của ASP.NET Core.
- **C.** Cách hiện tại biến `DichVuKho` thành `Singleton` vì có lời gọi `GetRequiredService<DichVuKho>()` trong lambda đăng ký.
- **D.** Cách hiện tại trả về cùng 1 instance `DichVuKho` trong 1 request; cách overload 2 tham số generic tạo 2 instance tách biệt.

### Câu 35

Kiểm tra toàn bộ `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`, phân loại vòng đời DI nào sau đây là **CHÍNH XÁC 100%**?

- **A.** `Singleton`: 14 repo, `ITrucSuKienNhaThuoc`, 3 observer, Factory, `BoPhanBoFefo`, `BoKiemToanChungTu`; `Scoped`: `IDonViCongViec`, Strategy, Facade, services; `Transient`: 0.
- **B.** `Singleton`: `ITrucSuKienNhaThuoc`, `NhaMayXuatBaoCaoFactory`, `BoPhanBoFefo`; `Scoped`: 14 repo SQL, `IDonViCongViec`, 3 observer; `Transient`: Strategy và `ThanhToanFacade`.
- **C.** `Singleton`: 14 repo SQL, `IDonViCongViec`, `INguoiDungHienTai`; `Scoped`: `ThanhToanFacade`, 3 observer, `NhaMayXuatBaoCaoFactory`; `Transient`: `BoKiemToanChungTu`, `BoPhanBoFefo`.
- **D.** `Singleton`: `ICungCapCauHinhHeThong`, `BoBamMatKhauPbkdf2`, `BoKiemToanChungTu`; `Scoped`: `ITrucSuKienNhaThuoc`, `BoPhatSuKienThoiGianThuc`; `Transient`: 14 repo SQL.

### Câu 36

Trong `CauHinhPhuThuoc.cs`, nếu một lập trình viên đổi dòng `services.AddScoped<IDonViCongViec, DonViCongViecSql>();` thành `services.AddSingleton<IDonViCongViec, DonViCongViecSql>();`, hậu quả kỹ thuật nghiêm trọng nhất nào sẽ xảy ra khi 2 dược sĩ thanh toán đồng thời ở 2 HTTP request?

- **A.** ASP.NET Core tự động báo lỗi biên dịch vì `IDonViCongViec` kế thừa `IDisposable` nên bị cấm đăng ký vòng đời `AddSingleton`.
- **B.** `BoXuLyNgoaiLeNghiepVuMiddleware` tự động ánh xạ sang HTTP `403 Forbidden` vì phát hiện sai vòng đời kiểm soát phiên đăng nhập.
- **C.** Hai request dùng chung `SqlConnection`/`SqlTransaction`, gây xung đột `DangCoGiaoDich` hoặc commit/rollback chéo dữ liệu.
- **D.** Chỉ ảnh hưởng khi gọi `BoChonChienLuocGiamGia`, còn `ThanhToanFacade` tự mở kết nối SQL độc lập nên vẫn giữ nguyên ACID.

### Câu 37

Đoạn mã sau trích từ `CauHinhPhuThuoc.cs` khi đăng ký `QuanSatCanHanObserver` và `BoChonChienLuocGiamGia`:

```csharp
services.AddSingleton(nhaCungCapDichVu => new QuanSatCanHanObserver(
    nhaCungCapDichVu.GetRequiredService<ITrucSuKienNhaThuoc>(),
    cauHinh.SoNgayCanhBaoCanHan,
    tuDongDangKy: true,
    cungCapSoNgayCanhBao: () => nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>().HienTai.SoNgayCanhBaoCanHan));
```

Tại sao việc `QuanSatCanHanObserver` (Singleton) gọi `GetRequiredService<ICungCapCauHinhHeThong>()` bên trong lambda lại **không** gây lỗi *captive dependency*, và mang lại lợi ích gì?

- **A.** Vì `ICungCapCauHinhHeThong` là `AddTransient` nên hệ thống tạo mới cấu hình ở mỗi lần sự kiện tồn kho được phát ra.
- **B.** Vì `QuanSatCanHanObserver` chỉ được gọi một lần lúc ứng dụng khởi động rồi tự hủy đăng ký khỏi `ITrucSuKienNhaThuoc`.
- **C.** Vì lambda chỉ đóng gói bản sao số nguyên `cauHinh.SoNgayCanhBaoCanHan`, không giữ tham chiếu tới `nhaCungCapDichVu`.
- **D.** Vì `ICungCapCauHinhHeThong` cũng là `AddSingleton`, vừa an toàn vòng đời vừa đọc nóng được ngưỡng cấu hình mới.

### Câu 38

Đoạn mã sau trích từ `CauHinhPhuThuoc.cs` (dòng đăng ký Live OCP #2 và #1):

```csharp
// GoF Factory Method — Live OCP #1 (TV2): thêm BoXuatCsv chỉ cần 1 dòng tại đây
services.AddSingleton(nhaCungCapDichVu => new NhaMayXuatBaoCaoFactory([
    new BoXuatExcel(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>()),
    new BoXuatPdf()
]));
// GoF Strategy — Live OCP #2 (TV1): thêm chien luoc giam gia moi chỉ cần 1 dòng tại đây
services.AddScoped(nhaCungCapDichVu => new BoChonChienLuocGiamGia([
    new KhongGiamGiaStrategy(),
    new GiamGiaHangThanhVienStrategy(),
    new GiamGiaDonLonStrategy(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>())
], nhaCungCapDichVu.GetRequiredService<IKhoKhuyenMai>()));
```

Phát biểu nào sau đây là **ĐÚNG** về hai điểm mở rộng Live OCP và phân công chính thức trong `PharmCare Pro`?

- **A.** OCP #1 thuộc `NhaThuoc.BanHang` (TV1) và cần sửa `BaoCaoController` mới xuất CSV; OCP #2 thuộc `NhaThuoc.KhoThuoc` (TV2).
- **B.** OCP #1 là Factory (`KhoThuoc`, TV2), OCP #2 là Strategy (`BanHang`, TV1); thêm lớp mới chỉ cần 1 dòng ở `CauHinhPhuThuoc.cs`.
- **C.** Cả `NhaMayXuatBaoCaoFactory` và `BoChonChienLuocGiamGia` đều bắt buộc `AddSingleton` để khớp `BoPhatSuKienThoiGianThuc`.
- **D.** Khi thêm `BoXuatCsv` vào `NhaMayXuatBaoCaoFactory`, ta bắt buộc phải thêm một nhánh `case "CSV"` mới trong `TaoBoXuat`.

### Câu 39

Xét hàm `XacDinhDuongDanCauHinh(string thuMucGocNoiDung)` trong `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`:

```csharp
string? duongDanMoiTruong = Environment.GetEnvironmentVariable(BoNapCauHinhUngDung.BienMoiTruongDuongDanCauHinh);
if (!string.IsNullOrWhiteSpace(duongDanMoiTruong) && File.Exists(duongDanMoiTruong.Trim()))
    return Path.GetFullPath(duongDanMoiTruong.Trim());

string[] cacUngVien = [
    Path.Combine(thuMucGocNoiDung, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
    Path.Combine(AppContext.BaseDirectory, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
    Path.Combine(thuMucGocNoiDung, "appsettings.example.json"),
    Path.Combine(AppContext.BaseDirectory, "appsettings.example.json")
];
```

Giả sử biến môi trường trỏ tới đường dẫn **không tồn tại**, còn cả `thuMucGocNoiDung/appsettings.example.json` và `AppContext.BaseDirectory/appsettings.json` đều tồn tại. Tệp nào sẽ được chọn?

- **A.** `thuMucGocNoiDung/appsettings.example.json` vì ưu tiên thư mục gốc nội dung hơn `AppContext.BaseDirectory`.
- **B.** Ném ngay `FileNotFoundException` vì biến môi trường đã khai báo nhưng tệp được trỏ tới lại không tồn tại.
- **C.** `AppContext.BaseDirectory/appsettings.json` vì xếp thứ 2 trong `cacUngVien`, trước hai tệp `example`.
- **D.** Gọi thẳng `BoNapCauHinhUngDung.XacDinhDuongDanTepCauHinh()`, bỏ qua toàn bộ vòng lặp mảng `cacUngVien`.

### Câu 40

Một sinh viên đề xuất chuyển toàn bộ `ThanhToanFacade` sang nhận `KhoLoThuocSql` và `KhoHoaDonSql` trực tiếp thay vì `IDichVuKho` và `IKhoHoaDon`, với lý do *"vẫn chỉ gọi qua constructor injection"*. Theo đúng tiêu chí **4.5** và **5.1**, đánh giá nào chính xác nhất?

- **A.** Vi phạm DIP và ranh giới tầng: `BanHang` dính vào `HaTang`/lớp cụ thể TV2, khó mock chéo khi chạy Unit Test không cần DB.
- **B.** Không vi phạm DIP miễn là `KhoLoThuocSql` và `KhoHoaDonSql` vẫn được đăng ký bằng `AddSingleton` tại `CauHinhPhuThuoc.cs`.
- **C.** Chỉ vi phạm ISP vì `ThanhToanFacade` không dùng hết hàm của `KhoHoaDonSql`, còn tiêm `KhoLoThuocSql` là hoàn toàn hợp lệ.
- **D.** Không ảnh hưởng Unit Test của TV1 vì `DonViCongViecSql` tự động chuyển sang CSDL giả lập khi chạy lệnh `dotnet test`.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | `_trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(...))` nằm sau lời gọi `ThucThiGiaoDichBanHang` nên chỉ chạy khi commit xong; nếu lỗi SQL xảy ra bên trong transaction thì `catch` gọi `_donViCongViec.HoanTacGiaoDich()` rồi ném lại. A sai vì `PhanBoVaThemDongHoaDon` nằm trong transaction chứ không chạy trước; C sai vì `HoanTatBanHang` không bao giờ phát `SuKienHoaDonDaHuy`; D sai vì `NapThuocDangHoatDong` chỉ đọc qua `IDichVuTruyVanKho`, chưa mở transaction. |
| 2 | **D** | Trong `PhanQuyenVaKiemTraYeuCauBanHang`, nhánh kiểm tra `nguoiDungHienTai.VaiTro != VaiTroNguoiDung.QuanTriVien` chạy trước nhánh `ChoPhepQuanTriMoKhoaCanHan`, ném `NgoaiLeKhongCoQuyenTruyCap` → middleware ánh xạ thành `403 Forbidden`. A sai vì cấu hình kiểm tra sau; B sai vì `400` chỉ dành cho `NgoaiLeDuLieuKhongHopLe`; C sai vì `409` dành cho `NgoaiLeKhongDuTonKho`. |
| 3 | **A** | Sau khi mở `BatDauGiaoDich()`, `ThanhToanFacade` nạp lại `khuyenMaiApDung` qua `_khoKhuyenMai.LayTheoMa(..., _donViCongViec)` rồi tạo `new GiamGiaKhuyenMaiStrategy(khuyenMaiApDung)` để kiểm tra lại `ConLuotSuDung()`/`CoHieuLucNgay` trên snapshot trong transaction, tránh race condition giữa hai quầy POS. B, C, D đều sai với code thật của `BoChonChienLuocGiamGia` và `GiamGiaKhuyenMaiStrategy`. |
| 4 | **C** | Điều kiện tăng lượt là `khuyenMaiApDung is not null && hoaDon.SoTienGiam > 0m`; với `TamTinh = 50000 < DonHangToiThieu = 100000` thì `SoTienGiam = 0m` nên bỏ qua `TangLuotSuDung`. Điều kiện cập nhật điểm là `diemTichLuyNhanDuoc > 0 || yeuCau.SoDiemQuyDoi > 0`; cả hai đều bằng `0` nên bỏ qua `CapNhatDiemVaHang`. Do đó A, B, D đều sai. |
| 5 | **A** | Dòng 1: `heSo = 10`, `soLuongCoSo = 10`, `tongDoanhThu += 1 * 95000 = 95000`, `coDonGiaTuyChinh = true`. Dòng 2: `heSo = 1`, `soLuongCoSo = 2`, `tongDoanhThu += 2 * 10000 = 20000`. Tổng: `tongSoLuong = 12`, `tongDoanhThu = 115000`. `Math.Round(115000m / 12, 2, MidpointRounding.AwayFromZero) = 9583.33m`. B bỏ sót `coDonGiaTuyChinh`; C sai `heSo`; D sai số chữ số làm tròn (`2`, không phải `0`). |
| 6 | **D** | Trong `PhanBoVaThemDongHoaDon`, nhánh `else if` cho `DonGiaGhiDe` đòi hỏi `ChoPhepNhanVienGiamGiaThuCong == true` (không xét riêng `QuanTriVien`), nên nó bỏ qua và dùng `thuoc.GiaNiemYet`. Tuy nhiên ở `BoApDungGiamGiaThanhToan`, `coDonGiaGhiDe` chỉ kiểm tra `dong.DonGiaGhiDe.HasValue`, không kiểm tra cờ cấu hình! Đây là chi tiết truy vết tinh vi trong code thật. A, B, C đều đoán sai nhánh xử lý. |
| 7 | **B** | Sai duy nhất là B: khi `DamBaoKhongCoPhieuDoiTraHieuLuc` ném `NgoaiLeQuyTacNghiepVu`, luồng nhảy vào `catch`, gọi `HoanTacGiaoDich()` rồi `throw;` ngay — không bao giờ chạm tới `_trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(...))`. A, C, D đều đúng chính xác theo `ThanhToanFacade.cs` và `HoaDon.Huy`. |
| 8 | **C** | Trong `ThucThiCapNhatHuyTrongGiaoDich`, `diemCanHoan` được tách từ tiền tố `"POINTS:"` (`50`), rồi gọi `HoanDiem(50)` trước (`5 -> 55`), sau đó gọi `TruDiem(10)` (`55 -> 45`). Vì `45 != diemTruoc (5)` nên gọi `_khoKhachHang.CapNhatDiemVaHang`. A sai thứ tự hoàn/trừ; B sai vì hàm có `ThuTachSoDiemQuyDoi`; D sai vì việc cập nhật nằm trong mã C#. |
| 9 | **A** | Đúng phân tách SRP thật: `BoKiemTraHopLeThanhToan` (phân quyền, validate input, `BoQuaKhoaCanHan`, gom mặt hàng, nạp thuốc hoạt động, kiểm tra yêu cầu hủy) và `BoApDungGiamGiaThanhToan` (chọn/kiểm tra khuyến mãi, kiểm tra loại trừ 1 chế độ giảm giá, `POINTS:`, `MANUAL`). B, C, D tráo đổi trách nhiệm với `ThanhToanFacade` và `TrucSuKienNhaThuoc`. |
| 10 | **C** | Default interface members của C# cho phép `KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy` giữ nguyên mã tối giản mà không cần cài đặt 3 thành viên dành riêng cho khuyến mãi danh mục (`GiamGiaKhuyenMaiStrategy`). A, B, D đều sai về ngữ nghĩa C# và kiến trúc interface. |
| 11 | **B** | `traCuu` dùng `StringComparer.OrdinalIgnoreCase` và chèn bằng `TryAdd(maChuanHoa, chienLuoc)`. Khi `"bulk_order"` trùng `"BULK_ORDER"`, `TryAdd` trả `false` và ném `NgoaiLeDuLieuKhongHopLe`. A nhầm với indexer ghi đè của `NhaMayXuatBaoCaoFactory`; C, D đều sai hành vi. |
| 12 | **D** | `LayTatCaChienLuoc()` chỉ trả về `_danhSachChienLuoc` (3 chiến lược tĩnh). `ChonChienLuoc("km:tet2026")` gọi `ThuChonChienLuocKhuyenMai`, dùng `StartsWith("KM:", OrdinalIgnoreCase)` để cắt tiền tố rồi gọi `_khoKhuyenMai.LayTheoMa`, nếu tìm thấy thì bọc vào `new GiamGiaKhuyenMaiStrategy(khuyenMai)`. C sai vì `ThuChonChienLuocKhuyenMai` không kiểm tra `CoHieuLucNgay` (việc đó nằm ở `BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai`). A và B cũng sai hoàn toàn hành vi mã nguồn. |
| 13 | **B** | Khi `_khoKhuyenMai is null`, `LayTatCaChienLuocKemKhuyenMai` trả thẳng `_danhSachChienLuoc`. Trong khi đó `ThuChonChienLuocKhuyenMai` chỉ kiểm tra `khuyenMai is not null` mà không kiểm tra `ConLuotSuDung()` hay `CoHieuLucNgay()`, nên vẫn trả về `GiamGiaKhuyenMaiStrategy` và để `BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai` chặn ở bước tiếp theo. A, C, D đều mô tả sai nhánh `if`. |
| 14 | **A** | Điều kiện là `hoaDon.TamTinh < tamTinhToiThieu` (strict `<`): `999_999 < 1_000_000` → `0m`; `1_000_000` không nhỏ hơn → `1_000_000 * 0.05 = 50_000m`; `5_000_000 * 0.05 = 250_000m`, bị chặn trần `GiamToiDa = 200_000m`. B nhầm dấu `<=`; C quên trần; D sai điều kiện ngưỡng. |
| 15 | **D** | Khi `khachHang is null`, hàm trả về `0m` ngay (không ném lỗi). Với hạng `Vang`, `TyLeHangVang = 0.05m` (`VIP` mới là `0.08m`). `10_010m * 0.05m = 500.5m`, `Math.Round(500.5m, 0, MidpointRounding.AwayFromZero) = 501m`. A sai kiểu làm tròn; B sai vì không ném lỗi; C nhầm tỷ lệ `VIP`. |
| 16 | **B** | Trong `KhuyenMai.TinhSoTienGiamChoDanhSachHang`, `giaTriKiemTra = tamTinhKiemTraDieuKien ?? tongTamTinh` (từ `GiamGiaKhuyenMaiStrategy` truyền `hoaDon.TamTinh = 250_000m >= 200_000m`), còn `tamTinhApDung` cho phạm vi `TheoThuoc` chỉ cộng các dòng khớp không kê đơn (`100_000m`). Vậy `10% * 100_000m = 10_000m`. A nhầm lấy `tamTinhDuDieuKien` đi kiểm tra ngưỡng tối thiểu; C áp nhầm toàn hóa đơn; D sai logic. |
| 17 | **D** | Với giỏ chỉ có Thuốc #5 (`LaThuocKeDon = true`) và KM `TheoThuoc` (`IdThuocApDung = 5`), `coThuocKhop` là `true` còn `coThuocKhongKeDonHopLe` là `false`. Toán tử ba ngôi chọn nhánh `"không áp dụng cho thuốc kê đơn (Rx)."` và ném `NgoaiLeQuyTacNghiepVu`. A, B sai loại ngoại lệ; C chọn nhầm nhánh `coThuocKhop == false`. |
| 18 | **B** | `coChienLuocGiamGia` gọi `.Trim()` rồi so sánh không phân biệt hoa/thường với `HoaDon.MaChienLuocGiamGiaMacDinh` (`"NONE"`), nên `" none "` cho `coChienLuocGiamGia = false`. Chỉ còn `SoTienGiamThuCong > 0` → `soCheDoGiamGia = 1`, vượt qua kiểm tra `> 1`. A, C, D đều có `soCheDoGiamGia = 2`. |
| 19 | **C** | Tạo mảng `banChup` bên trong `lock` rồi nhả khóa trước khi gọi `boQuanSat.XuLy(suKienMien)` tránh giữ khóa khi observer chạy code tùy ý (dễ deadlock nếu gọi ngược `DangKy`/`HuyDangKy`), đồng thời tránh lỗi sửa collection trong lúc duyệt `foreach`. A, B, D đều sai hoàn toàn mục đích thiết kế. |
| 20 | **A** | Khối `try { boQuanSat.XuLy(suKienMien); } catch (Exception ngoaiLe) { Trace.TraceError(...); }` cô lập hoàn toàn lỗi của từng observer để không làm gián đoạn observer khác và không làm lỗi request đã commit DB. B sai vì vẫn tiếp tục vòng lặp; C sai vì không tự hủy đăng ký; D sai vì ngoại lệ không thoát khỏi `PhatSuKien`. |
| 21 | **B** | Điều kiện cảnh báo là `<=` nên bước (1) tồn = `10` kích hoạt `CanhBao`. Bước (2) tồn = `0` ghi đè thành `NghiemTrong`, `coThayDoi = true`. Bước (3) tồn = `25` xóa key khỏi dictionary thành công → `coThayDoi = true`. Bước (4) tồn = `30`, `Remove` trả `false` nên `coThayDoi = false` → không gọi `CanhBaoDaThayDoi`. A, C, D đều sai. |
| 22 | **D** | Nếu `_cungCapSoNgayCanhBao?.Invoke()` trả về `<= 0`, mã gán lại `nguongHieuLuc = _soNgayCanhBao`. Ngoài ra `XuLy(SuKienHoaDonHoanTat)` luôn gọi `CanhBaoDaThayDoi?.Invoke(banChup)` sau khi cập nhật `_thoiDiemHoaDonHoanTatCuoi`/`_maHoaDonCuoi`. A sai vì không tắt cảnh báo; B sai vì khi tồn = `0` hàm gọi `Remove`; C sai vì `soNgayConLai <= 0` là `NghiemTrong`. |
| 23 | **A** | Sự kiện 1: `_soHoaDonHoanTat = 1`, `_tongDoanhThuHoanTat = 500_000`. Sự kiện 2: `_soHoaDonDaHuy++` (lên `1`), nhưng vì `DaHoanTatTruocDo == false` nên **không** cộng `_tongTienDaHuy` (giữ `0`). Sự kiện 3: `_tongTienHoanDoiTra = 80_000`. Do đó `DoanhThuThuanPhien = 500_000 - 0 - 80_000 = 420_000m`. B sai bộ đếm hủy; C cộng nhầm hóa đơn nháp; D quên trừ đổi trả. |
| 24 | **C** | `HuyDangKy()` chỉ gỡ 4 đăng ký và đặt `_daDangKy = false` (có thể `DangKy()` lại và giữ event `ChiSoThayDoi`). `Dispose()` còn đặt `_daGiaiPhong = true` (khiến `DangKy()` bị chặn bởi `if (_daDangKy || _daGiaiPhong) return;`) và gán `ChiSoThayDoi = null`. A, B, D đều sai với mã nguồn. |
| 25 | **C** | Sai duy nhất là C: `BoundedChannelFullMode.DropOldest` sẽ **bỏ thông điệp cũ nhất** để giữ thông điệp mới nhất, ngược lại hoàn toàn với mô tả trong C. A, B, D đều đúng chính xác từng dòng trong `BoPhatSuKienThoiGianThuc.cs`. |
| 26 | **A** | Trong `NhaMayXuatBaoCaoFactory`, `_soDangKy[maChuanHoa] = (tuyChon, boTao)` dùng indexer nên ghi đè mục cũ; còn `BoChonChienLuocGiamGia` dùng `TryAdd` và ném `NgoaiLeDuLieuKhongHopLe`. B, C, D đảo ngược hoặc sai hành vi `StringComparer.OrdinalIgnoreCase`. |
| 27 | **D** | `DangKy` chuẩn hóa `maChuanHoa = maDinhDang.Trim().ToUpperInvariant()` (`"CSV"`) và tự thêm dấu `.` đầu đuôi tệp (`".csv"`). Khi không tìm thấy `"XML"` trong `_soDangKy`, `TaoBoXuat` ném `NgoaiLeQuyTacNghiepVu` → middleware ánh xạ HTTP `422`. A, B, C đều sai chi tiết chuẩn hóa hoặc loại ngoại lệ/HTTP. |
| 28 | **B** | Overload `DangKy(Func<IBoXuatBaoCao> boTao)` gọi thử `boTao()` ngay trong `DangKy` để đọc metadata (`MaDinhDang`, `TenHienThi`, `PhanMoRongTep`), sau đó lưu delegate `boTao` chứ không cache `mau`; mỗi lần `TaoBoXuat` gọi `boTao()` để sinh đối tượng mới. A, C, D đều sai với code thật. |
| 29 | **C** | `BoTaoChuoiVietQrBuilder.TaoChuoi(...)` là phương thức `static` thuần túy (stateless), được `DichVuVietQr.TaoQrDong` gọi thẳng qua tên lớp nên không cần đăng ký trong DI container của `CauHinhPhuThuoc.cs`. A sai vì lớp là `public`; B sai vì ASP.NET Core không tự `AddTransient` lớp không đăng ký; D sai vì không liên quan `NhaMayXuatBaoCaoFactory`. |
| 30 | **C** | Sai duy nhất là C: `[GeneratedRegex(@"^\d{6}$")]` bắt buộc **đúng 6 chữ số** (không phải 6–8); `[GeneratedRegex(@"^[A-Za-z0-9]{4,30}$")]` cho phép cả chữ cái lẫn chữ số; `soTien` được làm tròn thành `long` nguyên đồng (`Math.Round(soTien, 0, MidpointRounding.AwayFromZero)`). A, B, D đều khớp từng dòng mã thật. |
| 31 | **B** | Hàm nối `"Đơn thuốc #1 HD-001/2026"`, thay `'đ'/'Đ'` → `'d'/'D'`, chuẩn hóa `FormD` và bỏ `NonSpacingMark` → `"Don thuoc #1 HD-001/2026"`, sau đó chỉ giữ `A-Z`, `a-z`, `0-9`, `-`, `_` và khoảng trắng đơn → `"Don thuoc 1 HD-0012026"`. A sai vì không `ToUpper`; C giữ sai ký tự `#`/`/`; D sai vì không thay khoảng trắng bằng `_`. |
| 32 | **A** | Kết quả kiểm tra `.csproj`: `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc` chỉ tham chiếu `NhaThuoc.DungChung`, hoàn toàn không tham chiếu lẫn nhau hay `NhaThuoc.HaTang`; do đó 0 circular dependency và không có SQL/UI trong lõi nghiệp vụ. B, C, D mô tả sai chiều phụ thuộc. |
| 33 | **B** | Đúng nguyên lý **ISP (Interface Segregation Principle)**: `NapThuocDangHoatDong` chỉ cần tra cứu thông tin thuốc và kiểm tra `DangHoatDong` nên chỉ nhận `IDichVuTruyVanKho`, tách khỏi các thao tác ghi/trừ/hoàn kho trong `IDichVuKho`. A sai vì `DichVuKho` là `public sealed`; C, D đều không có trong code thật. |
| 34 | **D** | Đăng ký `AddScoped<DichVuKho>()` rồi forward cả `IDichVuKho` và `IDichVuTruyVanKho` qua `GetRequiredService<DichVuKho>()` bảo đảm mọi nơi trong cùng 1 HTTP request dùng chung **đúng 1 instance** `DichVuKho`. Nếu dùng 2 dòng overload generic riêng, container sẽ tạo 2 instance tách biệt trong cùng scope. A, B, C đều sai. |
| 35 | **A** | Đối chiếu trực tiếp `CauHinhPhuThuoc.cs`: 14 repo (13 lõi + `KhoMaTranPhanQuyenSql`), `ITrucSuKienNhaThuoc`, 3 observer, `NhaMayXuatBaoCaoFactory`, `BoPhanBoFefo`, `BoKiemToanChungTu` đều `AddSingleton`; `INguoiDungHienTai`, `IDonViCongViec`, `BoChonChienLuocGiamGia`, `ThanhToanFacade` và các service đều `AddScoped`; không có dòng `AddTransient` nào. B, C, D đều sai vòng đời. |
| 36 | **C** | `DonViCongViecSql` giữ trạng thái `SqlConnection`/`SqlTransaction` của từng giao dịch. Nếu biến thành `AddSingleton`, nhiều request đồng thời sẽ dùng chung 1 instance, phá vỡ cô lập giao dịch ACID và gây xung đột commit/rollback chéo. A sai (ASP.NET Core vẫn cho biên dịch); B sai vì không trả `403`; D sai vì `ThanhToanFacade` dùng `IDonViCongViec` được tiêm. |
| 37 | **D** | `ICungCapCauHinhHeThong` được đăng ký `AddSingleton` (cùng vòng đời với `QuanSatCanHanObserver`) nên không có captive dependency. Dùng lambda `() => ...HienTai.SoNgayCanhBaoCanHan` giúp đọc động ngưỡng mới mỗi khi có sự kiện mà không cần khởi động lại observer. A, B, C đều sai. |
| 38 | **B** | Bám sát phân công chính thức & `CauHinhPhuThuoc.cs`: Live OCP #1 (`NhaMayXuatBaoCaoFactory`) thuộc TV2 (`NhaThuoc.KhoThuoc`), Live OCP #2 (`BoChonChienLuocGiamGia`) thuộc TV1 (`NhaThuoc.BanHang`), đều mở rộng bằng 1 dòng đăng ký không sửa lớp cũ. A đảo TV1/TV2; C sai vì `BoChonChienLuocGiamGia` là `AddScoped`; D sai vì `TaoBoXuat` tra dictionary động, không dùng `switch`. |
| 39 | **C** | Biến môi trường chỉ được trả về khi `!string.IsNullOrWhiteSpace(...) && File.Exists(...)`, nên khi tệp không tồn tại nó rơi xuống mảng `cacUngVien` và duyệt theo thứ tự từ trên xuống. `AppContext.BaseDirectory/appsettings.json` nằm ở vị trí thứ 2, trước `thuMucGocNoiDung/appsettings.example.json` (vị trí thứ 3). A, B, D đều sai thứ tự/điều kiện. |
| 40 | **A** | Phụ thuộc thẳng vào lớp SQL cụ thể (`KhoLoThuocSql`, `KhoHoaDonSql`) vi phạm DIP và làm gãy ranh giới module (kéo `NhaThuoc.HaTang` vào `NhaThuoc.BanHang`), khiến Unit Test của TV1 không thể mock chéo mà không cần SQL Server (trái tiêu chí 4.5 và 5.1). B, C, D đều lập luận sai. |

</details>
