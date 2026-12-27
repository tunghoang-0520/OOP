# L4 – Đề 02: Thực nghiệm Live OCP & Thiết kế Mở rộng (0 sửa lớp cũ)

> **Ánh xạ Checklist:** `Tiêu chí 4.4, 4.5, 4.6 & Live Probes OCP`
>
> **Phạm vi mã nguồn đối chiếu:** `CauHinhPhuThuoc.cs`, `Program.cs`, `IChienLuocGiamGiaStrategy.cs`, `BoChonChienLuocGiamGia.cs`, `BoApDungGiamGiaThanhToan.cs`, `ThanhToanFacade.cs`, `NhaMayXuatBaoCaoFactory.cs`, `TroGiupXuatBaoCaoStream.cs`, `IBoXuatBaoCao.cs`, `ITrucSuKienNhaThuoc.cs`, `TrucSuKienNhaThuoc.cs`, `QuanSatTonThapObserver.cs`, `QuanSatCanHanObserver.cs`, `QuanSatDashboardObserver.cs`, `BoPhatSuKienThoiGianThuc.cs`, `IDichVuKho.cs`, `IDichVuTruyVanKho.cs`, `DichVuKho.cs`, `IDonViCongViec.cs`, `DonViCongViecSql.cs`, `TroGiupKhoSql.cs`, `ChungTuCoSo.cs`, `BoKiemToanChungTu.cs`, `BoXuLyNgoaiLeNghiepVuMiddleware.cs`, `01_TaoLuocDo_3NF.sql`.
>
> **Quy ước phân công chính thức:** TV1 = `NhaThuoc.BanHang` (Lâm Quý Đô), TV2 = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng). Toàn bộ 40 câu bám chặt kịch bản diễn tập **Live OCP tắt AI** với ràng buộc **0 sửa lớp cũ**.

---

## Phần 1: Live OCP #2 — Thêm `HolidayDiscountStrategy` (TV1: `NhaThuoc.BanHang`)

### Câu 1

Khi thêm lớp mới `HolidayDiscountStrategy : IChienLuocGiamGiaStrategy` tại phần mở rộng TV1 (`NhaThuoc.BanHang`), dựa trên định nghĩa giao diện dưới đây, tập hợp thành viên **tối thiểu bắt buộc** phải cài đặt trong lớp mới là gì?

```csharp
public interface IChienLuocGiamGiaStrategy
{
    string Ma { get; }
    string TenHienThi { get; }
    bool CanChiTietThuoc => false;
    KhuyenMai? KhuyenMaiLienKet => null;
    decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang);
    decimal TinhGiamGiaChoThuoc(HoaDon hoaDon, KhachHang? khachHang,
        IReadOnlyDictionary<int, ThongTinTomTatThuocDto> banDoThuoc)
        => TinhGiamGia(hoaDon, khachHang);
}
```

- **A.** Phải cài đặt đủ cả 6 thành viên vì `KhuyenMaiLienKet` và `CanChiTietThuoc` là thuộc tính bắt buộc khi dùng `BoChonChienLuocGiamGia`.
- **B.** Chỉ cần cài đặt `Ma`, `TenHienThi`, `TinhGiamGia(HoaDon, KhachHang?)` vì 3 thành viên còn lại có mặc định trên interface.
- **C.** Chỉ cần cài đặt `Ma` và `TinhGiamGiaChoThuoc(...)` vì `TenHienThi` được tự sinh từ tên lớp và `TinhGiamGia` sẽ tự ủy quyền ngược lại.
- **D.** Phải cài đặt `Ma`, `TenHienThi`, `TinhGiamGia` và `TinhGiamGiaChoThuoc` vì `BoApDungGiamGiaThanhToan` gọi trực tiếp `TinhGiamGiaChoThuoc`.

### Câu 2

Trong buổi diễn tập Live OCP, lập trình viên tạo `HolidayDiscountStrategy` nhưng lỡ khai báo `Ma => "bulk_order"` (khác chữ hoa/thường với `"BULK_ORDER"` của `GiamGiaDonLonStrategy`) rồi đăng ký vào `CauHinhPhuThuoc.cs`. Quan sát đoạn code trong `BoChonChienLuocGiamGia.cs`:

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

Điều gì xảy ra khi `BoChonChienLuocGiamGia` được khởi tạo từ DI container?

- **A.** `HolidayDiscountStrategy` ghi đè lặng lẽ `GiamGiaDonLonStrategy` trong `traCuu` nhưng danh sách `sapXep` vẫn giữ cả hai phần tử.
- **B.** Hệ thống chấp nhận cả hai vì `"bulk_order"` và `"BULK_ORDER"` không gọi `.ToUpperInvariant()` trước khi nạp vào `traCuu`.
- **C.** Hệ thống ném `NgoaiLeQuyTacNghiepVu` và ánh xạ thành HTTP `422 Unprocessable Entity` qua `BoXuLyNgoaiLeNghiepVuMiddleware`.
- **D.** Hệ thống ném `NgoaiLeDuLieuKhongHopLe` do `StringComparer.OrdinalIgnoreCase` coi hai mã trùng nhau và `TryAdd` trả về `false`.

### Câu 3

Tại `CauHinhPhuThuoc.cs`, hai điểm mở Live OCP được đăng ký với vòng đời khác nhau:

```csharp
// GoF Factory Method — Live OCP #1 (TV2)
services.AddSingleton(nhaCungCapDichVu => new NhaMayXuatBaoCaoFactory([
    new BoXuatExcel(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>()),
    new BoXuatPdf()
]));
// GoF Strategy — Live OCP #2 (TV1)
services.AddScoped(nhaCungCapDichVu => new BoChonChienLuocGiamGia([
    new KhongGiamGiaStrategy(),
    new GiamGiaHangThanhVienStrategy(),
    new GiamGiaDonLonStrategy(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>())
], nhaCungCapDichVu.GetRequiredService<IKhoKhuyenMai>()));
```

Nếu khi thêm `HolidayDiscountStrategy`, lập trình viên muốn tiêm `INguoiDungHienTai` (đăng ký `Scoped`) vào constructor của nó, cách xử lý nào khớp đúng vòng đời DI hiện hành?

- **A.** Khởi tạo `new HolidayDiscountStrategy(nhaCungCapDichVu.GetRequiredService<INguoiDungHienTai>())` trong lambda `AddScoped` hiện có.
- **B.** Đổi `BoChonChienLuocGiamGia` sang `AddSingleton` để dùng chung instance `HolidayDiscountStrategy` cho mọi request bán hàng nhằm tối ưu bộ nhớ.
- **C.** Chuyển `INguoiDungHienTai` sang `AddSingleton` để tránh lỗi captive dependency khi truyền vào `BoChonChienLuocGiamGia` ở tầng `ThanhToanFacade`.
- **D.** Gọi `new NguCanhNguoiDungHienTai()` trực tiếp bên trong `HolidayDiscountStrategy.TinhGiamGia` thay vì nhận qua constructor từ `CauHinhPhuThuoc.cs`.

### Câu 4

Cho đoạn mã `BoChonChienLuocGiamGia.ChonChienLuoc(string? ma)`:

```csharp
if (string.IsNullOrWhiteSpace(ma))
{
    if (_chienLuocTheoMa.TryGetValue(KhongGiamGiaStrategy.MaChienLuoc, out IChienLuocGiamGiaStrategy? macDinh))
        return macDinh;
    return _danhSachChienLuoc[0];
}
string maChuanHoa = ma.Trim();
if (_chienLuocTheoMa.TryGetValue(maChuanHoa, out IChienLuocGiamGiaStrategy? khop))
    return khop;
if (ThuChonChienLuocKhuyenMai(maChuanHoa, out IChienLuocGiamGiaStrategy? chienLuocKhuyenMai))
    return chienLuocKhuyenMai!;
throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy chiến lược giảm giá có mã '{maChuanHoa}'.");
```

Phát biểu nào sau đây **CHÍNH XÁC** khi gọi `ChonChienLuoc` qua API bán hàng (`BoXuLyNgoaiLeNghiepVuMiddleware`)?

- **A.** Truyền `ma = "   "` sẽ ném `NgoaiLeDuLieuKhongHopLe` (`400`) nếu danh sách đăng ký có chứa `HolidayDiscountStrategy`.
- **B.** Truyền `ma = "HOLIDAY_MISS"` chưa đăng ký và không khớp DB sẽ ném `NgoaiLeQuyTacNghiepVu` và trả mã HTTP `422`.
- **C.** Truyền `ma = "HOLIDAY_MISS"` trả HTTP `400`, còn `ma = null` trả `"NONE"` hoặc `_danhSachChienLuoc[0]`.
- **D.** Nếu `HolidayDiscountStrategy` đứng đầu mảng và không có `"NONE"`, truyền `ma = null` sẽ ném `NgoaiLeQuyTacNghiepVu` (`422`).

### Câu 5

Trong `ChienLuocGiamTheoKhuyenMaiStrategy.cs` có `TienToMa = "KM:"` và trong `BoApDungGiamGiaThanhToan.cs` có tiền tố `"POINTS:"`. Nếu một lập trình viên thêm `HolidayDiscountStrategy` với `Ma => "KM:TET2026"` trong khi bảng `dbo.KhuyenMai` cũng tồn tại bản ghi có `MaKhuyenMai = "TET2026"`, hệ quả thực tế là gì?

- **A.** `_chienLuocTheoMa` khớp trước nên che khuất DB `KM:TET2026`, còn lúc hủy đơn `ThuTachMaKhuyenMai` lại giảm lượt dùng bản ghi `"TET2026"`.
- **B.** `BoChonChienLuocGiamGia` ném `NgoaiLeDuLieuKhongHopLe` ngay lúc khởi động vì `_khoKhuyenMai.LayTheoMa("TET2026")` xung đột với danh sách OCP trong constructor.
- **C.** `ThuChonChienLuocKhuyenMai` được ưu tiên trước `_chienLuocTheoMa` nên `GiamGiaKhuyenMaiStrategy` che khuất `HolidayDiscountStrategy` và bỏ qua giảm giá ngày lễ.
- **D.** `HoaDon.ApDungSoTienGiam` tự động cắt bỏ tiền tố `"KM:"` khi lưu vào cột `MaChienLuocGiamGia` để tránh nhầm với chương trình khuyến mãi danh mục.

### Câu 6

Đối chiếu ràng buộc tại `HoaDon.cs` và lược đồ `01_TaoLuocDo_3NF.sql`:

```csharp
// HoaDon.cs
if (daCat.Length > 40)
    throw new NgoaiLeDuLieuKhongHopLe("Mã chiến lược giảm giá không được vượt quá 40 ký tự.");
// 01_TaoLuocDo_3NF.sql:411
MaChienLuocGiamGia NVARCHAR(40) NOT NULL CONSTRAINT DF_HoaDon_MaChienLuocGiamGia DEFAULT (N'NONE'),
```

Giả sử `HolidayDiscountStrategy` có `Ma` dài 45 ký tự, hoặc trả về số tiền giảm `> hoaDon.TamTinh`, hoặc trả về số âm. Bộ ba mã HTTP trả về tương ứng từ `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** `422` (mã > 40 ký tự), `400` (tiền giảm > tạm tính), `400` (tiền giảm âm).
- **B.** `500` (mã > 40 ký tự do lỗi SQL), `422` (tiền giảm > tạm tính), `422` (tiền giảm âm).
- **C.** `400` (mã > 40 ký tự), `400` (tiền giảm > tạm tính), `422` (tiền giảm âm).
- **D.** `400` (mã > 40 ký tự), `422` (tiền giảm > tạm tính), `400` (tiền giảm âm).

### Câu 7

Xem đoạn kiểm tra trong `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon`:

```csharp
bool coChienLuocGiamGia = !string.IsNullOrWhiteSpace(yeuCau.MaChienLuocGiamGia)
    && !string.Equals(yeuCau.MaChienLuocGiamGia.Trim(), HoaDon.MaChienLuocGiamGiaMacDinh, StringComparison.OrdinalIgnoreCase);
int soCheDoGiamGia = (coChienLuocGiamGia ? 1 : 0)
    + (yeuCau.SoDiemQuyDoi > 0 ? 1 : 0)
    + (yeuCau.SoTienGiamThuCong > 0m ? 1 : 0)
    + (coDonGiaGhiDe ? 1 : 0);
if (soCheDoGiamGia > 1)
    throw new NgoaiLeQuyTacNghiepVu("Chỉ được áp dụng 1 hình thức giảm giá trên mỗi hóa đơn...");
```

Khách hàng chọn `MaChienLuocGiamGia = "HOLIDAY_2026"` đồng thời nhập `SoDiemQuyDoi = 50` (và không giảm tay, không ghi đè đơn giá). Kết quả xảy ra là gì?

- **A.** Hệ thống trừ 50 điểm tích lũy trước, sau đó áp dụng tiếp `HolidayDiscountStrategy` lên phần `TongThanhToan` còn lại của hóa đơn.
- **B.** Hệ thống ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) ngay trước khi gọi `HolidayDiscountStrategy.TinhGiamGiaChoThuoc(...)`.
- **C.** Hệ thống ưu tiên `SoDiemQuyDoi = 50`, tự động bỏ qua `HolidayDiscountStrategy` và lưu `MaChienLuocGiamGia = "POINTS:50"`.
- **D.** Hệ thống ném `NgoaiLeDuLieuKhongHopLe` (HTTP `400`) tại `BoChonChienLuocGiamGia.ChonChienLuoc` do tham số xung đột nhau.

### Câu 8

Trong `GiamGiaDonLonStrategy.cs` (mặc định ngưỡng `1_000_000m`, giảm `5%`, trần `200_000m`):

```csharp
if (hoaDon.TamTinh < tamTinhToiThieu)
    return 0m;
decimal tyLeGiam = phanTramGiam / 100m;
decimal giamTho = Math.Round(hoaDon.TamTinh * tyLeGiam, 0, MidpointRounding.AwayFromZero);
decimal giamSauTran = Math.Min(giamTho, tranGiam);
return Math.Min(giamSauTran, hoaDon.TamTinh);
```

Nếu dùng `GiamGiaDonLonStrategy` với cấu hình mặc định và thêm `HolidayDiscountStrategy` (để không sửa lớp cũ), phát biểu nào sau đây **SAI**?

- **A.** Với `TamTinh = 999_999m`, `GiamGiaDonLonStrategy` trả về `0m`; với `TamTinh = 1_000_000m`, trả về đúng `50_000m`.
- **B.** Với `TamTinh = 5_000_000m`, `giamTho` là `250_000m` nhưng bị cắt xuống trần `200_000m` trước khi trả về.
- **C.** Nên thêm tham số `bool laNgayLe` vào `GiamGiaDonLonStrategy.TinhGiamGia` để tính giảm 10% dịp Tết theo cùng trần.
- **D.** Nếu cấu hình động đặt `PhanTramGiamDonHangLon = 120`, điều kiện biên đầu hàm trả về `0m` thay vì ném ngoại lệ nghiệp vụ.

### Câu 9

Quan sát đoạn xử lý trong `ThanhToanFacade.ThucThiGiaoDichBanHang`:

```csharp
if (khuyenMaiApDung is not null && _khoKhuyenMai is not null)
{
    khuyenMaiApDung = _khoKhuyenMai.LayTheoMa(khuyenMaiApDung.MaKhuyenMai, _donViCongViec)
        ?? throw new NgoaiLeQuyTacNghiepVu($"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không còn tồn tại (BR14).");
    chienLuocGiamGia = new GiamGiaKhuyenMaiStrategy(khuyenMaiApDung);
}
```

Khi áp dụng `HolidayDiscountStrategy` mới (không sửa `ThanhToanFacade`), hành vi của khối `if` trên là gì?

- **A.** Do `KhuyenMaiLienKet` mặc định trả `null`, `khuyenMaiApDung` là `null` nên `ThanhToanFacade` giữ nguyên `HolidayDiscountStrategy`.
- **B.** `ThanhToanFacade` luôn gọi `_khoKhuyenMai.LayTheoMa(yeuCau.MaChienLuocGiamGia)` nên bắt buộc phải chèn thêm dòng `"HOLIDAY_2026"` vào bảng `dbo.KhuyenMai`.
- **C.** `ThanhToanFacade` bỏ qua `HolidayDiscountStrategy` và khởi tạo `GiamGiaKhuyenMaiStrategy` với bản ghi khuyến mãi gần nhất để đồng bộ lượt sử dụng.
- **D.** `BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich` chặn `HolidayDiscountStrategy` vì không gắn phạm vi `ToanHoaDon` hay `TheoThuoc`.

### Câu 10

Trong bài kiểm tra **Live OCP tắt AI**, giám khảo yêu cầu thêm chính sách `HolidayDiscountStrategy` giảm 10% cho mọi hóa đơn dịp lễ với tiêu chí **0 sửa lớp cũ**. Phương án nào sau đây **VI PHẠM** trực tiếp nguyên lý OCP?

- **A.** Tạo tệp mới `ChienLuocGiamNgayLeStrategy.cs` cài đặt `IChienLuocGiamGiaStrategy` và bổ sung 1 dòng khởi tạo trong lambda `BoChonChienLuocGiamGia` tại `CauHinhPhuThuoc.cs`.
- **B.** Tạo lớp `HolidayDiscountStrategy` triển khai `Ma`, `TenHienThi`, `TinhGiamGia(HoaDon, KhachHang?)` và đăng ký song song cùng 3 chiến lược gốc trong Composition Root.
- **C.** Đóng gói thêm unit test mới kiểm tra biên `HolidayDiscountStrategy` thông qua `BoChonChienLuocGiamGia([..., new HolidayDiscountStrategy()])` mà không sửa file test cũ.
- **D.** Mở `BoChonChienLuocGiamGia.ChonChienLuoc` để bổ sung nhánh `if (maChuanHoa == "HOLIDAY") return new HolidayDiscountStrategy();` trước khi tra `_chienLuocTheoMa`.

---

## Phần 2: Live OCP #1 — Thêm `BoXuatCsv` (TV2: `NhaThuoc.KhoThuoc`)

### Câu 11

So sánh cách đăng ký trùng mã giữa `NhaMayXuatBaoCaoFactory.cs` và `BoChonChienLuocGiamGia.cs`:

```csharp
// NhaMayXuatBaoCaoFactory.cs
string maChuanHoa = maDinhDang.Trim().ToUpperInvariant();
string duoiChuanHoa = phanMoRongTep.Trim().StartsWith('.') ? phanMoRongTep.Trim() : $".{phanMoRongTep.Trim()}";
var tuyChon = new TuyChonDinhDangBaoCao(maChuanHoa, tenHienThi.Trim(), duoiChuanHoa);
lock (_khoaDongBo)
{
    _soDangKy[maChuanHoa] = (tuyChon, boTao);
}
```

Nếu trong `CauHinhPhuThuoc.cs`, lập trình viên vô tình khai báo `BoXuatCsv` mới nhưng lại copy nhầm `MaDinhDang => "pdf"` (trùng với `BoXuatPdf` đứng trước), điều gì xảy ra?

- **A.** `NhaMayXuatBaoCaoFactory` ném `NgoaiLeDuLieuKhongHopLe` ngay lúc khởi động ứng dụng giống hệt `BoChonChienLuocGiamGia`.
- **B.** `BoXuatPdf` vẫn được giữ lại vì `_soDangKy` phân biệt chữ hoa/thường (`"PDF"` khác `"pdf"`), khiến `BoXuatCsv` trở thành mã thứ ba riêng biệt.
- **C.** `BoXuatCsv` ghi đè lặng lẽ mục `"PDF"` trong `_soDangKy` mà không ném ngoại lệ; mọi yêu cầu xuất `"PDF"` sau đó chạy vào `BoXuatCsv`.
- **D.** `NhaMayXuatBaoCaoFactory` lưu cả hai trong danh sách nội bộ và ném `NgoaiLeQuyTacNghiepVu` khi `BaoCaoController` gọi `LayCacDinhDangHoTro()`.

### Câu 12

Xem đoạn trích từ `TroGiupXuatBaoCaoStream.cs`:

```csharp
IBoXuatBaoCao boXuat = nhaMayXuat.TaoBoXuat(maDinhDang);
string phanMoRong = boXuat.PhanMoRongTep.StartsWith('.') ? boXuat.PhanMoRongTep : $".{boXuat.PhanMoRongTep}";
...
string loaiNoiDung = phanMoRong.ToLowerInvariant() switch
{
    ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    ".pdf" => "application/pdf",
    ".csv" => "text/csv; charset=utf-8",
    _ => "application/octet-stream"
};
```

Khi thêm lớp `BoXuatCsv : IBoXuatBaoCao` (có `MaDinhDang => "CSV"`, `PhanMoRongTep => ".csv"`) và thêm đúng 1 dòng `new BoXuatCsv()` vào `CauHinhPhuThuoc.cs`, kết quả nào xảy ra mà **không sửa** `BaoCaoController.cs` hay `TroGiupXuatBaoCaoStream.cs`?

- **A.** `GET /api/bao-cao/dinh-dang-xuat` tự hiện thêm `"CSV"`, nhưng `TroGiupXuatBaoCaoStream` trả sai header `application/octet-stream`.
- **B.** `GET /api/bao-cao/dinh-dang-xuat` tự động trả thêm `CSV`, đồng thời tệp tải về nhận đúng `Content-Type: text/csv; charset=utf-8`.
- **C.** Phải sửa thêm `DichVuBaoCaoKho` và `DichVuBaoCaoTongHop` để `TaoYeuCauXuatBc01..05` hỗ trợ cấu trúc cột phẳng của CSV.
- **D.** Tệp tạm được tạo đúng đuôi `.csv`, nhưng `BaoCaoController.LayDinhDangXuat()` phải cập nhật enum nội bộ mới hiển thị được `"CSV"`.

### Câu 13

Xét nạp chồng `DangKy(Func<IBoXuatBaoCao> boTao)` trong `NhaMayXuatBaoCaoFactory.cs`:

```csharp
public void DangKy(Func<IBoXuatBaoCao> boTao)
{
    ArgumentNullException.ThrowIfNull(boTao);
    IBoXuatBaoCao mau = boTao()
        ?? throw new NgoaiLeDuLieuKhongHopLe("Factory creator trả về bộ xuất báo cáo rỗng.");
    DangKy(mau.MaDinhDang, mau.TenHienThi, mau.PhanMoRongTep, boTao);
}
```

Giả sử lập trình viên đăng ký `factory.DangKy(() => new BoXuatCsv())` với một bộ đếm số lần khởi tạo bên trong constructor `BoXuatCsv`, sau đó gọi `factory.TaoBoXuat("CSV")` đúng **2 lần**. Bộ đếm bằng bao nhiêu và vì sao?

- **A.** Bằng `1`, vì instance `mau` được cache lại trong `_soDangKy` và tái sử dụng nguyên vẹn cho cả hai lần gọi `TaoBoXuat("CSV")`.
- **B.** Bằng `2`, vì `DangKy(Func<...>)` chỉ phân tích biểu thức lambda để lấy metadata mà không thực thi `boTao()`.
- **C.** Bằng `0`, vì `NhaMayXuatBaoCaoFactory` chỉ tạo instance khi `HoTro("CSV")` hoặc `LayCacDinhDangHoTro()` được gọi.
- **D.** Bằng `3`, vì `boTao()` bị gọi ngay 1 lần trong `DangKy` để đọc metadata, sau đó gọi thêm 1 lần ở mỗi lệnh `TaoBoXuat`.

### Câu 14

Quan sát hai phương thức `TaoBoXuat` và `HoTro` của `NhaMayXuatBaoCaoFactory.cs`:

```csharp
public virtual IBoXuatBaoCao TaoBoXuat(string maDinhDang)
{
    if (string.IsNullOrWhiteSpace(maDinhDang))
        throw new NgoaiLeDuLieuKhongHopLe("Vui lòng chọn định dạng xuất báo cáo.");
    string maChuanHoa = maDinhDang.Trim().ToUpperInvariant();
    lock (_khoaDongBo)
    {
        if (!_soDangKy.TryGetValue(maChuanHoa, out var muc))
            throw new NgoaiLeQuyTacNghiepVu($"Định dạng xuất báo cáo '{maDinhDang}' chưa được hỗ trợ.");
        boTao = muc.BoTao;
    }
    ...
}
```

Kết quả nào đúng khi gọi `factory.TaoBoXuat("")`, `factory.TaoBoXuat("XML")` (chưa đăng ký), và `factory.HoTro("  csv  ")` (đã đăng ký `"CSV"`)?

- **A.** `TaoBoXuat("")` ném `NgoaiLeDuLieuKhongHopLe` (`400`); `TaoBoXuat("XML")` ném `NgoaiLeQuyTacNghiepVu` (`422`); `HoTro("  csv  ")` trả về `true`.
- **B.** `TaoBoXuat("")` ném `NgoaiLeQuyTacNghiepVu` (`422`); `TaoBoXuat("XML")` ném `NgoaiLeDuLieuKhongHopLe` (`400`); `HoTro("  csv  ")` trả về `false`.
- **C.** Cả `TaoBoXuat("")` và `TaoBoXuat("XML")` đều ném `NgoaiLeDuLieuKhongHopLe` (`400`); `HoTro("  csv  ")` trả về `true`.
- **D.** `TaoBoXuat("")` ném `NgoaiLeDuLieuKhongHopLe` (`400`); `TaoBoXuat("XML")` trả về `null`; `HoTro("  csv  ")` trả về `false` vì thiếu `.ToUpperInvariant()`.

### Câu 15

Một `BoXuatCsv` được đăng ký với `MaDinhDang => "  csv "`, `TenHienThi => "  CSV (.csv)  "`, `PhanMoRongTep => "csv"` (không có dấu chấm đầu). Khi `LayCacDinhDangHoTro()` chạy cùng `BoXuatExcel` và `BoXuatPdf`, bản ghi `TuyChonDinhDangBaoCao` và thứ tự sắp xếp là gì?

- **A.** Bản ghi `("csv", "CSV (.csv)", "csv")` đứng cuối danh sách sau `"EXCEL"` và `"PDF"` theo thứ tự đăng ký.
- **B.** Bản ghi `("CSV", "CSV (.csv)", "csv")` đứng giữa `"EXCEL"` và `"PDF"` vì `PhanMoRongTep` không được tự thêm dấu chấm.
- **C.** Bản ghi `("CSV", "CSV (.csv)", ".csv")` đứng đầu trước `"EXCEL"`, `"PDF"` theo `OrderBy(MaDinhDang)`.
- **D.** Lệnh `DangKy` ném `NgoaiLeDuLieuKhongHopLe` vì `PhanMoRongTep` bắt buộc phải bắt đầu bằng ký tự dấu chấm `.`.

### Câu 16

Bảng so sánh giữa điểm mở **Live OCP #1 (`NhaMayXuatBaoCaoFactory`)** và **Live OCP #2 (`BoChonChienLuocGiamGia`)** có phát biểu nào sau đây **ĐÚNG HOÀN TOÀN**?

- **A.** Cả hai đều được đăng ký `Singleton`, đều dùng `TryAdd` để cấm trùng mã và đều ném `NgoaiLeQuyTacNghiepVu` khi không tìm thấy mã.
- **B.** `NhaMayXuatBaoCaoFactory` (`Singleton`) ghi đè bằng indexer trong `lock`; `BoChonChienLuocGiamGia` (`Scoped`) dùng `TryAdd`, không `lock`.
- **C.** `NhaMayXuatBaoCaoFactory` là `Scoped` dùng indexer ghi đè và không có `lock`; `BoChonChienLuocGiamGia` là `Singleton` dùng `TryAdd` và có `lock`.
- **D.** Cả hai đều chấp nhận khởi tạo với danh sách rỗng và trả về định dạng hoặc chiến lược mặc định đầu tiên khi gặp mã chưa đăng ký.

### Câu 17

Nhìn vào cách `BoXuatExcel` được khởi tạo trong `CauHinhPhuThuoc.cs`:

```csharp
services.AddSingleton(nhaCungCapDichVu => new NhaMayXuatBaoCaoFactory([
    new BoXuatExcel(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>()),
    new BoXuatPdf()
]));
```

Nếu khi thêm `BoXuatCsv`, lập trình viên muốn ghi thêm tên người xuất lấy từ `INguoiDungHienTai` (đang đăng ký `Scoped`) bằng cách viết `new BoXuatCsv(nhaCungCapDichVu.GetRequiredService<INguoiDungHienTai>())` ngay trong đoạn code trên, điều gì xảy ra?

- **A.** ASP.NET Core tự động nâng vòng đời `INguoiDungHienTai` lên `Singleton` và tách riêng theo từng `HttpContext` thông qua cookie phiên.
- **B.** `BoXuatCsv` chỉ tạo một lần khi có request đầu tiên nên vẫn đọc đúng người dùng hiện tại của mọi request tiếp theo nhờ `AsyncLocal`.
- **C.** Hợp đồng `IBoXuatBaoCao.XuatBaoCao` bị lỗi biên dịch vì `BoXuatCsv` không được phép nhận thêm tham số trong constructor.
- **D.** Gây lỗi captive dependency (bật validate scopes sẽ ném `InvalidOperationException` khi resolve `Scoped` từ `Singleton`).

### Câu 18

Khi mở rộng thêm định dạng `BoXuatJson` hoặc `BoXuatCsv` trong `PharmCare Pro`, thao tác nào sau đây là **SAI** nếu xét đúng mục tiêu *0 sửa lớp cũ (Live OCP)* và kiến trúc hiện tại?

- **A.** Thêm `if (maDinhDang == "JSON") return new BoXuatJson();` tại `TroGiupXuatBaoCaoStream` và ép kiểu `as BoXuatJson`.
- **B.** Tạo lớp `BoXuatJson : IBoXuatBaoCao` đặt tại `NhaThuoc.HaTang.XuatBaoCao` với `MaDinhDang => "JSON"` và `PhanMoRongTep => ".json"`.
- **C.** Thêm 1 dòng `new BoXuatJson()` vào mảng khởi tạo `NhaMayXuatBaoCaoFactory` tại Composition Root `CauHinhPhuThuoc.cs`.
- **D.** Để nguyên `NhaMayXuatBaoCaoFactory.cs` và `BaoCaoController.cs` vì `LayDinhDangXuat()` tự động đọc danh sách từ `_soDangKy`.

---

## Phần 3: Mở rộng Observer — Thêm cảnh báo Telegram / Email mới qua `ITrucSuKienNhaThuoc`

### Câu 19

Trong `CauHinhPhuThuoc.cs`, 3 observer và bộ phát SSE được đăng ký `Singleton`, đồng thời `Program.cs` gọi resolve sớm như sau:

```csharp
// Program.cs:106-109
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatTonThapObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatCanHanObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.BanHang.MauThietKe.QuanSatDashboardObserver>();
ungDung.Services.GetRequiredService<BoPhatSuKienThoiGianThuc>();
```

Một lập trình viên thêm `QuanSatTelegramObserver : IBoQuanSatSuKien<SuKienTonKhoThayDoi>` (tự gọi `trucSuKien.DangKy(this)` trong constructor), đăng ký `services.AddSingleton<QuanSatTelegramObserver>()` ở `CauHinhPhuThuoc.cs`, nhưng **quên** thêm dòng `GetRequiredService` trong `Program.cs` (và không controller nào tiêm nó). Chuyện gì xảy ra khi bán thuốc dưới định mức?

- **A.** `TrucSuKienNhaThuoc` tự quét assembly qua reflection lúc `PhatSuKien` nên `QuanSatTelegramObserver` vẫn được khởi tạo và gửi cảnh báo bình thường.
- **B.** DI container tự động khởi tạo mọi dịch vụ `Singleton` ngay sau khi `boTaoUngDung.Build()` chạy xong nên observer vẫn nhận sự kiện `SuKienTonKhoThayDoi`.
- **C.** Do DI khởi tạo lười (lazy), constructor của `QuanSatTelegramObserver` chưa từng được gọi nên nó không đăng ký và không nhận bất kỳ sự kiện nào.
- **D.** ASP.NET Core ném `InvalidOperationException` khi khởi động vì phát hiện có dịch vụ `IBoQuanSatSuKien<T>` chưa được ánh xạ vào endpoint.

### Câu 20

Xem đoạn phát sự kiện trong `TrucSuKienNhaThuoc.cs`:

```csharp
foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup)
{
    try
    {
        boQuanSat.XuLy(suKienMien);
    }
    catch (Exception ngoaiLe)
    {
        Trace.TraceError($"[TrucSuKienNhaThuoc] Observer {boQuanSat.GetType().Name} threw...");
    }
}
```

Giả sử `QuanSatEmailObserver` (đăng ký trước `QuanSatDashboardObserver`) bị lỗi mạng SMTP và ném `HttpRequestException` khi nhận `SuKienHoaDonHoanTat` sau khi `ThanhToanFacade` đã commit giao dịch. Hệ quả nào xảy ra?

- **A.** Giao dịch bán thuốc bị `HoanTacGiaoDich()` hoàn tác, `QuanSatDashboardObserver` không chạy và client nhận HTTP `500`.
- **B.** Lỗi bị cô lập và ghi qua `Trace.TraceError`; `QuanSatDashboardObserver` vẫn chạy và hóa đơn đã commit trả về bình thường.
- **C.** `TrucSuKienNhaThuoc` dừng vòng lặp ngay tại `QuanSatEmailObserver`, bỏ qua `QuanSatDashboardObserver` nhưng vẫn trả HTTP `200` cho client.
- **D.** `BoXuLyNgoaiLeNghiepVuMiddleware` bắt `HttpRequestException`, gói lại thành `NgoaiLeTruyCapDuLieu` và trả mã lỗi HTTP `500` cho client.

### Câu 21

Trong `TrucSuKienNhaThuoc.PhatSuKien<TSuKien>`, việc sao chép danh sách observer sang mảng `banChup` được thực hiện bên trong `lock (_khoaDongBo)`, sau đó nhả khóa rồi mới gọi `boQuanSat.XuLy(suKienMien)`. Mục đích kỹ thuật chính của thiết kế này là gì?

- **A.** Ngăn deadlock và lỗi sửa đổi tập hợp đang duyệt nếu observer gọi `DangKy`/`HuyDangKy` hoặc chờ I/O bên trong `XuLy`.
- **B.** Đảm bảo các observer luôn chạy song song trên nhiều thread khác nhau của ThreadPool để giảm tổng độ trễ khi gửi đồng thời Email và Telegram.
- **C.** Giúp `TrucSuKienNhaThuoc` tự động lưu trữ tạm thời các sự kiện bị bỏ lỡ để phát lại khi một observer mới gọi `DangKy` muộn.
- **D.** Ngăn `QuanSatTonThapObserver` và `QuanSatCanHanObserver` nhận cùng một thực thể `SuKienTonKhoThayDoi` khi bán hàng đa luồng.

### Câu 22

Quan sát chữ ký `public interface IBoQuanSatSuKien<in TSuKien>` và hành vi `Dispose()` giữa `QuanSatDashboardObserver` với `QuanSatTonThapObserver`:

```csharp
// QuanSatDashboardObserver.cs
public void DangKy() {
    lock (_khoaDongBo) {
        if (_daDangKy || _daGiaiPhong) return;
        ...
    }
}
// QuanSatTonThapObserver.cs
public void GanTheoDoi() {
    lock (_khoaDongBo) {
        if (_daDangKy) return;
        _trucSuKien.DangKy(this); _daDangKy = true;
    }
}
```

Nhận định nào sau đây **ĐÚNG** về khả năng mở rộng observer mới?

- **A.** Từ khóa `out` trên `TSuKien` cho phép `QuanSatTelegramObserver : IBoQuanSatSuKien<SuKienTonKhoThayDoi>` lắng nghe mọi kiểu sự kiện kế thừa từ `object`.
- **B.** `QuanSatTonThapObserver` chặn đăng ký lại sau khi đã `Dispose()` nhờ cờ `_daGiaiPhong`, còn `QuanSatDashboardObserver` cho phép đăng ký lại.
- **C.** `TrucSuKienNhaThuoc.DangKy` dùng `Dictionary<Type, List<object>>` nên tự động gọi `QuanSatTelegramObserver : IBoQuanSatSuKien<object>` khi phát `SuKienHoaDonHoanTat`.
- **D.** `QuanSatDashboardObserver` có `_daGiaiPhong` chặn đăng ký lại sau `Dispose()`; `QuanSatTonThapObserver` chưa có cờ này; `in` là nghịch biến.

### Câu 23

Quan sát thứ tự thực thi trong `DonViCongViecSql.XacNhanGiaoDich()`:

```csharp
try {
    _giaoDich.Commit();
    daXacNhan = true;
    if (_cacHanhDongSauCommit.Count > 0) danhSachCanChay.AddRange(_cacHanhDongSauCommit);
}
finally {
    _cacHanhDongSauCommit.Clear();
    _giaoDich.Dispose();
    _giaoDich = null;
}
if (daXacNhan) { foreach (Action hanhDong in danhSachCanChay) hanhDong(); }
```

Tại sao thiết kế trên đặc biệt quan trọng khi gắn thêm `QuanSatTelegramObserver` hoặc `QuanSatEmailObserver`?

- **A.** Vì nếu `_giaoDich` còn mở khi gửi Telegram, `TrucSuKienNhaThuoc` sẽ tự động chuyển sự kiện vào bảng hàng đợi SQL để thử lại sau.
- **B.** Vì các observer chỉ nhận sự kiện khi `Commit()` thất bại nhằm báo động khẩn cấp cho quản trị viên về giao dịch bị hoàn tác.
- **C.** Vì hành động sau commit chỉ chạy khi `Commit()` thành công và transaction đã giải phóng, tránh phát cảnh báo "ma" cho dữ liệu chưa được lưu.
- **D.** Vì `danhSachCanChay` chạy bên trong khối `finally` trước khi `_giaoDich.Dispose()`, đảm bảo observer đọc lại được trạng thái trước khi đóng kết nối.

### Câu 24

Xem đoạn mã phát `SuKienTonKhoThayDoi` tại `DichVuKho.cs:369-376`:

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

Giả sử khi thay thế SQL Server sang SQLite, lập trình viên tạo `DonViCongViecSqlite` chỉ cài đặt `IDonViCongViec` mà **quên** cài đặt `IDangKySauCommit`. Chuyện gì xảy ra nếu bước trừ kho FEFO thành công nhưng bước lưu `HoaDon` sau đó ném lỗi và transaction rollback?

- **A.** Hệ thống ném `InvalidCastException` tại dòng 369 của `DichVuKho.cs` ngay khi kiểm tra `donViCongViec is IDangKySauCommit`.
- **B.** Rơi vào nhánh `else`, phát `SuKienTonKhoThayDoi` giữa transaction chưa commit, gây cảnh báo tồn thấp giả cho observer.
- **C.** `DichVuKho` tự động giữ sự kiện trong bộ nhớ tạm cho tới khi `ThanhToanFacade.HoanTatBanHang` gọi `XacNhanGiaoDich()` rồi mới phát bù.
- **D.** `SuKienTonKhoThayDoi` bị hủy bỏ hoàn toàn vì `DangCoGiaoDich` bằng `true` nhưng `donViCongViec` không hỗ trợ `IDangKySauCommit`.

### Câu 25

Xem cách `BoPhatSuKienThoiGianThuc.cs` kết nối giữa `ITrucSuKienNhaThuoc` và SSE cho giao diện React:

```csharp
var kenh = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
{
    FullMode = BoundedChannelFullMode.DropOldest
});
```

Nếu bạn muốn đẩy cảnh báo cho người dùng qua trình duyệt bằng **một loại sự kiện mới** (ví dụ `SuKienPhieuNhapHoanTat`) mà **không sửa** `TrucSuKienNhaThuoc.cs`, đâu là thiết kế phù hợp?

- **A.** Tạo observer mới cài đặt `IBoQuanSatSuKien<SuKienPhieuNhapHoanTat>`, đăng ký với `ITrucSuKienNhaThuoc` và giải phóng bằng `HuyDangKy` trong `Dispose()`.
- **B.** Thêm phương thức `PhatSuKienPhieuNhap(SuKienPhieuNhapHoanTat sk)` vào `ITrucSuKienNhaThuoc` để tách riêng khỏi `PhatSuKien<TSuKien>` dùng chung.
- **C.** Đổi `TrucSuKienNhaThuoc` từ `Dictionary<Type, List<object>>` sang danh sách `List<BoPhatSuKienThoiGianThuc>` cố định để bảo đảm kiểu mạnh lúc biên dịch.
- **D.** Bỏ giới hạn `BoundedChannelOptions(32)` và chuyển sang gọi trực tiếp `Channel.Writer.TryWrite` từ trong `DichVuNhapKho` thay vì qua trục sự kiện.

### Câu 26

Đâu là thiết kế **vi phạm đồng thời OCP và ISP** khi được giao yêu cầu bổ sung cảnh báo tồn thấp qua Telegram và Email?

- **A.** Tạo hai lớp độc lập `QuanSatTelegramObserver` và `QuanSatEmailObserver` cùng cài đặt `IBoQuanSatSuKien<SuKienTonKhoThayDoi>` và dùng `ITrucSuKienNhaThuoc`.
- **B.** Đặt `QuanSatTelegramObserver` bên trong `NhaThuoc.HaTang` để cô lập phụ thuộc HTTP client khỏi các lớp miền nghiệp vụ của `NhaThuoc.KhoThuoc`.
- **C.** Tách `IGuiThongBao` thành `IGuiTelegram` và `IGuiEmail` nếu mỗi kênh cần cấu hình API token hoặc SMTP host riêng biệt nhau.
- **D.** Thêm trực tiếp `GuiCanhBaoTelegram()` và `GuiCanhBaoEmail()` vào `IBoQuanSatSuKien<in TSuKien>` và sửa `ThanhToanFacade` để gọi thêm hai dịch vụ đó.

---

## Phần 4: Mở rộng đa hình `ChungTuCoSo` qua `BoKiemToanChungTu` (Cross-Module LSP)

### Câu 27

Xem phần trừu tượng ở cuối `ChungTuCoSo.cs`:

```csharp
public abstract string MaLoaiChungTu { get; }
public abstract decimal TinhTongTien();
public abstract void KiemTraBatBienNghiepVu();
public abstract TomTatSoCaiChungTu LayTomTatSoCai();
```

Để thêm một chứng từ mới (ví dụ `PhieuChuyenKhoNoiBo : ChungTuCoSo`) và chạy qua `BoKiemToanChungTu` với **0 sửa lớp cũ**, điều nào sau đây là bắt buộc?

- **A.** Ghi đè 4 thành viên trừu tượng trên và bổ sung thêm một nhánh `case "PCK":` bên trong `BoKiemToanChungTu.TaoTomTatKiemToan`.
- **B.** Ghi đè đủ 4 thành viên trừu tượng trên và bảo đảm hành vi khớp hợp đồng tiền điều kiện/hậu điều kiện của `ChungTuCoSo` (0 cast).
- **C.** Ghi đè `TinhTongTien()`, `LayTomTatSoCai()` và cài đặt thêm `IDichVuKho` để `BoKiemToanChungTu` xác thực số lượng tồn kho.
- **D.** Kế thừa trực tiếp từ `ThucTheCoSo`, sau đó khai báo phương thức mở rộng (extension method) cho `BoKiemToanChungTu` để tránh đụng lớp cũ.

### Câu 28

Chạy tay `BoKiemToanChungTu.TaoTomTatKiemToan` với 3 chứng từ cùng `MaLoaiChungTu = "PCK"`: (1) `HoanTat` với `TinhTongTien() = 500_000m`, (2) `Nhap` với `TinhTongTien() = 200_000m`, (3) `DaHuy` với `TinhTongTien() = 300_000m`. Quan sát code thật:

```csharp
if (chungTu.TrangThai == TrangThaiChungTu.HoanTat)
    chungTu.KiemTraBatBienNghiepVu();
TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
decimal soTien = chungTu.TinhTongTien();
...
if (nhomTheoLoai.TryGetValue(tomTat.MaLoaiChungTu, out var hienTai))
    nhomTheoLoai[tomTat.MaLoaiChungTu] = (hienTai.SoLuong + 1, hienTai.TongTien + soTien, hienTai.HoanTat + phanHoanTat);
```

Bộ kết quả trả về nào là **chính xác**?

- **A.** `TongSoChungTu = 3`; `KiemTraBatBienNghiepVu()` chạy 3 lần; `TongTienHoanTat = 500_000m`; phân bổ `"PCK"` có `TongTien = 500_000m`, `HoanTat = 500_000m`.
- **B.** `TongSoChungTu = 2` (loại `DaHuy`); `KiemTraBatBienNghiepVu()` chạy 1 lần; `TongTienHoanTat = 500_000m`; phân bổ `"PCK"` có `TongTien = 700_000m`.
- **C.** `TongSoChungTu = 3`; `KiemTraBatBienNghiepVu()` chạy 1 lần; `TongTienHoanTat = 500_000m`; phân bổ `"PCK"` có `TongTien = 1_000_000m`, `TongTienHoanTat = 500_000m`.
- **D.** `TongSoChungTu = 3`; `KiemTraBatBienNghiepVu()` chạy 2 lần (`HoanTat` + `Nhap`); `TongTienHoanTat = 700_000m`; phân bổ `"PCK"` có `TongTien = 1_000_000m`.

### Câu 29

Trong 4 cách cài đặt lớp con `PhieuDieuChinhGia : ChungTuCoSo` dưới đây, cách nào là **vi phạm LSP rõ ràng nhất** khi truyền danh sách hỗn hợp vào `BoKiemToanChungTu.TaoTomTatKiemToan`?

- **A.** Cài đặt `KiemTraBatBienNghiepVu()` ném `NotImplementedException` vì cho rằng phiếu điều chỉnh giá không cần kiểm toán khi `HoanTat`.
- **B.** Trả về `MaLoaiChungTu => "PDCG"` chưa từng xuất hiện trong 5 lớp hiện hữu (`"HD"`, `"RETURN"`, `"PN"`, `"PCN"`, `"PXH"`).
- **C.** Truyền `ghiChu: null` và `trangThai: TrangThaiChungTu.Nhap` vào constructor `base(...)` khi khởi tạo chứng từ nháp chưa duyệt.
- **D.** Trả về `TinhTongTien()` bằng `0m` đối với phiếu điều chỉnh ở trạng thái `Nhap` chưa thêm bất kỳ dòng chi tiết nào.

### Câu 30

Xem các kiểm tra bất biến nền trong `ChungTuCoSo.cs`:

```csharp
if (string.IsNullOrWhiteSpace(maChungTu))
    throw new NgoaiLeDuLieuKhongHopLe("Mã chứng từ không được để trống.");
if (ngayLap == default)
    throw new NgoaiLeDuLieuKhongHopLe("Ngày lập chứng từ không hợp lệ.");
if (idNguoiLap <= 0)
    throw new NgoaiLeDuLieuKhongHopLe("Người lập chứng từ phải lớn hơn 0.");
```

Nếu lớp con mới `PhieuChuyenKhoNoiBo` gọi `base("PCK-01", DateTime.Today, idNguoiLap: 1, TrangThaiChungTu.HoanTat)` rồi sau đó gọi `DamBaoTrangThai(TrangThaiChungTu.Nhap, "hủy nháp")`, kết quả trả về qua `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** Ném `NgoaiLeDuLieuKhongHopLe` và ánh xạ thành HTTP `400 Bad Request` kèm thông báo lỗi dữ liệu đầu vào.
- **B.** Ném `InvalidOperationException` và ánh xạ thành HTTP `500 Internal Server Error`.
- **C.** Ném `NgoaiLeKhongCoQuyenTruyCap` và ánh xạ thành HTTP `403 Forbidden`.
- **D.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` và ánh xạ thành HTTP `422 Unprocessable Entity`.

### Câu 31

Các lớp con `ChungTuCoSo` hiện có trong repo dùng mã: `HoaDon` (`"HD"`), `PhieuDoiTra` (`"RETURN"`), `PhieuNhap` (`"PN"`), `PhieuThanhToanCongNo` (`"PCN"`), `PhieuXuatHuy` (`"PXH"`). Nếu một lớp con mới cố tình trả về `MaLoaiChungTu => "hd"` (chữ thường), chuyện gì xảy ra khi chạy `BoKiemToanChungTu.TaoTomTatKiemToan([hoaDon, chungTuMoi])`?

- **A.** `BoKiemToanChungTu` ném `NgoaiLeDuLieuKhongHopLe` vì phát hiện trùng mã loại chứng từ với `HoaDon`.
- **B.** Do `nhomTheoLoai` dùng `StringComparer.OrdinalIgnoreCase`, `chungTuMoi` được gộp chung vào nhóm `"HD"` với `SoLuong = 2`.
- **C.** `BoKiemToanChungTu` tách riêng hai nhóm `"HD"` và `"hd"` rồi sắp xếp `"hd"` đứng ngay sau `"RETURN"` theo thứ tự bảng mã ASCII.
- **D.** `BoKiemToanChungTu` giữ riêng `"hd"` trong `PhanBoTheoLoai` nhưng loại bỏ tiền của `chungTuMoi` khỏi `TongTienHoanTat`.

### Câu 32

Vì `ChungTuCoSo` kế thừa `ThucTheCoSo`, hãy chạy tay `Equals` của `ThucTheCoSo.cs`:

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

Xét 2 cặp so sánh: (1) hai thể hiện khác nhau cùng kiểu `PhieuNhap` có `Id == 0`; (2) một `HoaDon` có `Id == 5` và một `PhieuNhap` có `Id == 5`. Kết quả lần lượt là gì?

- **A.** Cặp (1) trả về `true`, cặp (2) trả về `true`.
- **B.** Cặp (1) trả về `true`, cặp (2) trả về `false`.
- **C.** Cặp (1) trả `false`, cặp (2) trả `false`.
- **D.** Cặp (1) trả về `false`, cặp (2) trả về `true`.

### Câu 33

Vì sao `BoKiemToanChungTu` được xếp vào minh chứng **Cross-Module LSP** (Tiêu chí 4.4) đồng thời thỏa mãn **OCP** khi thêm chứng từ mới giữa TV1 (`NhaThuoc.BanHang`) và TV2 (`NhaThuoc.KhoThuoc`)?

- **A.** Vì `BoKiemToanChungTu` nằm ở `NhaThuoc.DungChung` và dùng `dynamic` để gọi đúng hàm `TinhTongTien` của từng phân hệ.
- **B.** Vì `BoKiemToanChungTu` giữ tham chiếu tới cả 5 kho dữ liệu `IKhoHoaDon`, `IKhoPhieuNhap`, `IKhoPhieuXuatHuy`, `IKhoPhieuDoiTra`, `IKhoPhieuThanhToanCongNo`.
- **C.** Vì mọi chứng từ đều phải ghi đè `ThucTheCoSo.GanId` để tự định tuyến sang đúng bảng SQL tương ứng khi kiểm toán.
- **D.** Vì nó chỉ nhận `IEnumerable<ChungTuCoSo>`, thực hiện 0 phép ép kiểu (`is`/`as`/cast) và không cần sửa đổi khi có thêm lớp con mới.

---

## Phần 5: Thay SQL Server sang SQLite/InMemory tại Composition Root & Chẩn đoán SOLID

### Câu 34

Trong kịch bản thực nghiệm thay SQL Server bằng SQLite, giả sử lập trình viên chỉ viết `DonViCongViecSqlite : IDonViCongViec` và đổi đúng dòng `services.AddScoped<IDonViCongViec, DonViCongViecSqlite>();` trong `CauHinhPhuThuoc.cs`, **nhưng vẫn giữ nguyên các `Kho*Sql`** (như `KhoHoaDonSql`). Quan sát `TroGiupKhoSql.cs`:

```csharp
if (donViCongViec is not null)
{
    if (donViCongViec is not DonViCongViecSql donViSql)
    {
        throw new ArgumentException("IDonViCongViec phải là thực thể DonViCongViecSql.", nameof(donViCongViec));
    }
    ...
}
```

Khi API `POST /api/ban-hang` chạy vào `KhoHoaDonSql.ThemMoi(hoaDon, _donViCongViec)`, chuyện gì xảy ra?

- **A.** Ném `ArgumentException`, rơi vào nhánh `default:` của `BoXuLyNgoaiLeNghiepVuMiddleware` và trả HTTP `500 INTERNAL_SERVER_ERROR`.
- **B.** `TroGiupKhoSql` tự động chuyển sang mở kết nối `nhaMayKetNoi.TaoKetNoi()` độc lập và bỏ qua `DonViCongViecSqlite`.
- **C.** Ném `NgoaiLeDuLieuKhongHopLe` và ánh xạ thành HTTP `400 Bad Request` kèm thông báo `"IDonViCongViec phải là thực thể DonViCongViecSql."`.
- **D.** Ném `NgoaiLeTruyCapDuLieu` do `SqlConnection` không đọc được chuỗi kết nối SQLite và trả HTTP `503 Service Unavailable`.

### Câu 35

Nhìn vào `CauHinhPhuThuoc.cs`, nếu muốn chuyển toàn bộ tầng lưu trữ từ SQL Server sang **InMemory/SQLite** mà **0 sửa code** trong `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc`, nhận định nào sau đây là **CHÍNH XÁC**?

- **A.** Chỉ cần thay duy nhất dòng `services.AddSingleton<NhaMayKetNoiSql>();` vì tất cả 14 kho dữ liệu SQL sẽ tự động chuyển sang dùng driver SQLite.
- **B.** Phải thay đăng ký `IDonViCongViec` và 14 giao diện kho (`IKhoMaTranPhanQuyen` + 13 kho lõi) sang các bản InMemory/SQLite tương ứng.
- **C.** Phải sửa constructor của `ThanhToanFacade` và `DichVuKho` vì chúng đang nhận trực tiếp `DonViCongViecSql` và `KhoHoaDonSql`.
- **D.** Không thể thay thế nếu không xóa `NhaMayKetNoiSql` khỏi project `NhaThuoc.HaTang` vì `BoChonChienLuocGiamGia` phụ thuộc trực tiếp vào nó.

### Câu 36

Xem 3 dòng đăng ký `DichVuKho` tại `CauHinhPhuThuoc.cs:101-103`:

```csharp
services.AddScoped<DichVuKho>();
services.AddScoped<IDichVuKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
services.AddScoped<IDichVuTruyVanKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
```

Kỹ thuật này minh họa nguyên lý nào và khác gì so với việc viết `AddScoped<IDichVuKho, DichVuKho>(); AddScoped<IDichVuTruyVanKho, DichVuKho>();`?

- **A.** Minh họa LSP; cách viết ngắn hơn vẫn tạo cùng một instance `DichVuKho` trong 1 request nhưng không hỗ trợ truyền thêm `ITrucSuKienNhaThuoc`.
- **B.** Minh họa DIP; tách làm 2 dòng trực tiếp sẽ khiến `IDichVuKho` có vòng đời `Transient` còn `IDichVuTruyVanKho` có vòng đời `Scoped`.
- **C.** Minh họa ISP; bảo đảm `IDichVuKho` và `IDichVuTruyVanKho` trỏ tới **cùng 1 instance `Scoped`** mỗi request thay vì tạo 2 instance tách biệt.
- **D.** Minh họa SRP; cách trong repo bắt buộc phải dùng vì ASP.NET Core cấm 1 lớp cài đặt đồng thời hai interface được đăng ký chung trong `IServiceCollection`.

### Câu 37

Trong `IDonViCongViec.cs`, hai hợp đồng `IDonViCongViec` và `IDangKySauCommit` được tách thành hai interface riêng biệt thay vì gộp chung `DangKySauCommit(Action)` vào `IDonViCongViec`. Lợi ích thiết kế chính khi viết fake/mock trong kiểm thử hoặc cài đặt mới ở Live OCP là gì?

- **A.** Cho phép `DonViCongViecSql` đăng ký `Singleton` trong khi các lớp cài đặt `IDangKySauCommit` được đăng ký `Scoped` riêng theo từng HTTP request.
- **B.** Bắt buộc mọi repository SQL phải gọi `DangKySauCommit` thay vì `XacNhanGiaoDich` nhằm gom chung giao dịch ghi giữa TV1 và TV2.
- **C.** Ngăn `ThanhToanFacade` gọi `HoanTacGiaoDich()` trước khi các action sau commit trong `IDangKySauCommit` kịp thực thi xong.
- **D.** Tuân thủ ISP: các fake/test `IDonViCongViec` tối giản chỉ cần triển khai 4 thành viên giao dịch mà không bị ép cài đặt hook sau commit.

### Câu 38

Một mở rộng Live OCP (ví dụ `HolidayDiscountStrategy` hoặc `BoXuatCsv`) phát sinh một trong 4 ngoại lệ sau trong lúc chạy API. Dựa trên `BoXuLyNgoaiLeNghiepVuMiddleware.cs`, cặp ánh xạ **(Ngoại lệ → HTTP Status)** nào là **ĐÚNG**?

- **A.** `NgoaiLeDuLieuKhongHopLe → 400`, `NgoaiLeKhongDuTonKho → 409`, `NgoaiLeChuyenTrangThaiKhongHopLe → 422`, `ArgumentException → 500`.
- **B.** `NgoaiLeDuLieuKhongHopLe → 422`, `NgoaiLeKhongDuTonKho → 400`, `NgoaiLeChuyenTrangThaiKhongHopLe → 409`, `ArgumentException → 400`.
- **C.** `NgoaiLeDuLieuKhongHopLe → 400`, `NgoaiLeKhongDuTonKho → 422`, `NgoaiLeChuyenTrangThaiKhongHopLe → 409`, `ArgumentException → 500`.
- **D.** `NgoaiLeDuLieuKhongHopLe → 400`, `NgoaiLeKhongDuTonKho → 409`, `NgoaiLeChuyenTrangThaiKhongHopLe → 400`, `ArgumentException → 422`.

### Câu 39

Đọc 4 phát biểu dưới đây về kiến trúc mở rộng SOLID của `PharmCare Pro` và chọn phát biểu **SAI duy nhất**:

- **A.** `ThanhToanFacade` không phụ thuộc lớp cụ thể `DichVuKho` mà phụ thuộc hai giao diện tách biệt `IDichVuKho` và `IDichVuTruyVanKho` (DIP + ISP).
- **B.** `BoKiemToanChungTu` sử dụng `switch (chungTu)` theo 5 kiểu chứng từ cụ thể để chọn hàm tính tổng tiền phù hợp cho từng phân hệ (LSP).
- **C.** `TrucSuKienNhaThuoc` cô lập ngoại lệ của từng observer bằng `try/catch` và `Trace.TraceError` để một kênh cảnh báo lỗi không chặn kênh khác.
- **D.** `CauHinhPhuThuoc.cs` đóng vai trò Composition Root duy nhất ghép nối `NhaMayXuatBaoCaoFactory`, `BoChonChienLuocGiamGia`, 3 observer và 14 kho dữ liệu.

### Câu 40

Trong buổi bảo vệ **Live OCP tắt AI (15 phút)**, 4 kịch bản mở rộng được so sánh trên đúng mã nguồn hiện tại của `PharmCare Pro`. Kịch bản nào **không thể** hoàn tất chỉ bằng việc tạo lớp mới và thêm 1 dòng tại `CauHinhPhuThuoc.cs` (sẽ cần chú ý thêm vị trí khác ngoài `CauHinhPhuThuoc.cs`)?

- **A.** Thêm `HolidayDiscountStrategy : IChienLuocGiamGiaStrategy` với `Ma = "HOLIDAY_2026"` (dài 12 ký tự, không trùng tiền tố `"KM:"`/`"POINTS:"`).
- **B.** Thêm `BoXuatCsv : IBoXuatBaoCao` với `MaDinhDang = "CSV"`, `PhanMoRongTep = ".csv"` để xuất qua `BaoCaoController` và `TroGiupXuatBaoCaoStream`.
- **C.** Thêm `QuanSatTelegramObserver : IBoQuanSatSuKien<SuKienTonKhoThayDoi>` tự đăng ký trong constructor mà không được bất kỳ controller nào tiêm.
- **D.** Thêm `PhieuChuyenKhoNoiBo : ChungTuCoSo` cài đặt đủ 4 thành viên trừu tượng rồi truyền vào `BoKiemToanChungTu.TaoTomTatKiemToan`.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | Trong `IChienLuocGiamGiaStrategy.cs`, `CanChiTietThuoc => false`, `KhuyenMaiLienKet => null` và `TinhGiamGiaChoThuoc(...) => TinhGiamGia(hoaDon, khachHang)` đều là default interface implementations (C# 8+). Do đó `HolidayDiscountStrategy` chỉ bắt buộc cài đặt `Ma`, `TenHienThi` và `TinhGiamGia`. A/C/D sai vì hiểu nhầm 3 thành viên mặc định là bắt buộc. |
| 2 | **D** | `BoChonChienLuocGiamGia` khởi tạo `traCuu` với `StringComparer.OrdinalIgnoreCase` rồi gọi `traCuu.TryAdd(maChuanHoa, chienLuoc)`. `"bulk_order"` trùng `"BULK_ORDER"` nên `TryAdd` trả `false` và ném `NgoaiLeDuLieuKhongHopLe` (400), KHÔNG ghi đè lặng lẽ như `NhaMayXuatBaoCaoFactory` (A), không chấp nhận trùng (B), và không ném `NgoaiLeQuyTacNghiepVu` 422 (C). |
| 3 | **A** | `BoChonChienLuocGiamGia` đang đăng ký `AddScoped`, cùng vòng đời với `INguoiDungHienTai`, nên lấy `nhaCungCapDichVu.GetRequiredService<INguoiDungHienTai>()` ngay trong lambda `AddScoped` là hợp lệ và sạch captive dependency. B gây captive dependency; C phá vỡ ngữ cảnh người dùng theo từng HTTP request; D bỏ qua DI/DIP và làm mất thông tin user đã nạp bởi middleware. |
| 4 | **C** | Dòng cuối `ChonChienLuoc` ném `NgoaiLeDuLieuKhongHopLe` (`BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ sang HTTP `400`, không phải `422` như B). Khi `ma` là `null`/whitespace, hàm trả `"NONE"` nếu có, ngược lại trả `_danhSachChienLuoc[0]` (A và D sai). |
| 5 | **A** | Trong `BoChonChienLuocGiamGia.ChonChienLuoc`, `_chienLuocTheoMa.TryGetValue(...)` được kiểm tra **trước** `ThuChonChienLuocKhuyenMai(...)`, nên `Ma = "KM:TET2026"` che khuất khuyến mãi DB `"TET2026"`. Chưa hết, trong `ThanhToanFacade.ThucThiCapNhatHuyTrongGiaoDich`, `ThuTachMaKhuyenMai` chỉ kiểm tra `StartsWith("KM:")` nên lúc hủy hóa đơn lại giảm lượt dùng DB `"TET2026"`. |
| 6 | **D** | `HoaDon.ChuanHoaMaChienLuoc` kiểm tra `daCat.Length > 40` trước khi xuống SQL → `NgoaiLeDuLieuKhongHopLe` (`400`, khớp `NVARCHAR(40)`). Trong `HoaDon.ApDungSoTienGiam`, `soTienGiam < 0m` → `NgoaiLeDuLieuKhongHopLe` (`400`), còn `soTienGiam > TamTinh` → `NgoaiLeQuyTacNghiepVu` (`422`). |
| 7 | **B** | Cả `coChienLuocGiamGia` (khác `"NONE"`) và `yeuCau.SoDiemQuyDoi > 0` đều cộng 1 vào `soCheDoGiamGia`, làm `soCheDoGiamGia == 2 > 1`, nên ném `NgoaiLeQuyTacNghiepVu` (`422`) trước cả nhánh `else { chienLuocGiamGia.TinhGiamGiaChoThuoc(...); }`. Không cộng dồn (A), không bỏ qua chiến lược (C), không phải `400` (D). |
| 8 | **C** | Thêm cờ `bool laNgayLe` vào `GiamGiaDonLonStrategy` buộc sửa lớp chiến lược cũ và vi phạm OCP (phải tạo lớp mới cài đặt `IChienLuocGiamGiaStrategy`). A, B, D đều đúng theo công thức trong `ChienLuocGiamTheoDonLonStrategy.cs` (`999_999 < 1_000_000`→`0`, `1_000_000*5%`→`50_000`, `5_000_000*5%=250_000` bị cắt trần `200_000`, `phanTramGiam > 100`→`0m`). |
| 9 | **A** | `IChienLuocGiamGiaStrategy.KhuyenMaiLienKet` mặc định trả về `null`. Vì vậy với `HolidayDiscountStrategy` thông thường, `khuyenMaiApDung` bằng `null`, bỏ qua khối nạp lại từ `_khoKhuyenMai` và giữ nguyên `HolidayDiscountStrategy` khi chạy trong transaction. B/C/D đều sai vì hiểu nhầm rằng mọi strategy đều phải có dòng trong `dbo.KhuyenMai`. |
| 10 | **D** | Sửa `BoChonChienLuocGiamGia.ChonChienLuoc` thêm `if (maChuanHoa == "HOLIDAY")` làm phình logic rẽ nhánh trong lớp Context cũ (gãy OCP). A, B, C đều mở rộng qua interface và chỉ ghép nối ở Composition Root / test mới. |
| 11 | **C** | `NhaMayXuatBaoCaoFactory.DangKy` chuẩn hóa `maDinhDang.Trim().ToUpperInvariant()` thành `"PDF"` rồi gán trực tiếp bằng indexer `_soDangKy[maChuanHoa] = (tuyChon, boTao);`. Khác với `TryAdd` trong `BoChonChienLuocGiamGia`, đăng ký trùng mã `"PDF"`/`"pdf"` sẽ **ghi đè lặng lẽ** không ném lỗi! |
| 12 | **B** | `BaoCaoController.LayDinhDangXuat()` đọc trực tiếp `_nhaMayXuatBaoCao.LayCacDinhDangHoTro()`, còn `TroGiupXuatBaoCaoStream.cs` đã có sẵn nhánh `".csv" => "text/csv; charset=utf-8"`. Do đó chỉ cần thêm `BoXuatCsv` tại `CauHinhPhuThuoc.cs` (1 dòng) là chạy thông suốt đầu-cuối. |
| 13 | **D** | Xem `DangKy(Func<IBoXuatBaoCao> boTao)`: dòng đầu tiên gọi `IBoXuatBaoCao mau = boTao()` **ngay lập tức** để đọc `MaDinhDang`, `TenHienThi`, `PhanMoRongTep` (1 lần). Sau đó mỗi lần gọi `TaoBoXuat("CSV")` lại gọi `boTao()` thêm 1 lần (2 lần). Tổng cộng = `1 + 2 = 3`. |
| 14 | **A** | `TaoBoXuat("")` ném `NgoaiLeDuLieuKhongHopLe` (`400`); `TaoBoXuat("XML")` khi không có trong `_soDangKy` ném `NgoaiLeQuyTacNghiepVu` (`422` — khác với `BoChonChienLuocGiamGia` ném `400`!); `HoTro` dùng dictionary `StringComparer.OrdinalIgnoreCase` kèm `.Trim()` nên trả `true`. |
| 15 | **C** | `DangKy` gọi `.Trim().ToUpperInvariant()` cho `MaDinhDang` → `"CSV"`, `.Trim()` cho `TenHienThi`, và tự thêm dấu `.` đầu cho `PhanMoRongTep` → `".csv"`. `LayCacDinhDangHoTro()` sắp xếp `OrderBy(MaDinhDang)` nên `"CSV"` đứng đầu trước `"EXCEL"` và `"PDF"`. |
| 16 | **B** | Đúng theo mã nguồn thật: `NhaMayXuatBaoCaoFactory` là `Singleton`, dùng `_soDangKy[maChuanHoa] = ...` (ghi đè) bên trong `lock (_khoaDongBo)`; `BoChonChienLuocGiamGia` là `Scoped`, dùng `TryAdd` (ném lỗi khi trùng) và không dùng `lock`. A/C/D đều đảo sai một hoặc nhiều chi tiết. |
| 17 | **D** | `NhaMayXuatBaoCaoFactory` được đăng ký `Singleton`, còn `INguoiDungHienTai` là `Scoped`. Gọi `nhaCungCapDichVu.GetRequiredService<INguoiDungHienTai>()` từ root provider trong lambda `Singleton` tạo captive dependency (ASP.NET Core dev/validate scopes ném `InvalidOperationException`). |
| 18 | **A** | Thêm nhánh `if (maDinhDang == "JSON")` và ép kiểu `as BoXuatJson` trong `TroGiupXuatBaoCaoStream` phá vỡ OCP và làm rò rỉ lớp cụ thể `BoXuatJson` thay vì lập trình qua hợp đồng `IBoXuatBaoCao`. B, C, D đều đúng chuẩn Live OCP. |
| 19 | **C** | Trong ASP.NET Core DI, `AddSingleton` là **khởi tạo lười**. 3 observer cũ và `BoPhatSuKienThoiGianThuc` hoạt động là nhờ 4 dòng `ungDung.Services.GetRequiredService<...>()` trong `Program.cs:106-109`. Thêm `QuanSatTelegramObserver` ở `CauHinhPhuThuoc.cs` nhưng quên resolve nó thì constructor không bao giờ chạy! |
| 20 | **B** | Trong `TrucSuKienNhaThuoc.PhatSuKien`, từng lệnh `boQuanSat.XuLy(suKienMien)` được bọc `try/catch (Exception ngoaiLe)` và ghi `Trace.TraceError(...)`. Lỗi từ `QuanSatEmailObserver` bị cô lập hoàn toàn, không ảnh hưởng `QuanSatDashboardObserver` hay giao dịch đã commit DB. |
| 21 | **A** | Chụp mảng `banChup` trong `lock (_khoaDongBo)` rồi nhả khóa trước khi gọi `XuLy` giúp an toàn đa luồng: tránh deadlock (nếu `XuLy` gọi lại `DangKy`/`HuyDangKy`), tránh `InvalidOperationException` khi sửa đổi `List` lúc duyệt, và không giữ lock khi observer thực hiện I/O chậm. |
| 22 | **D** | `QuanSatDashboardObserver` giữ cờ `_daGiaiPhong` nên `DangKy()` sau `Dispose()` bị bỏ qua; `QuanSatTonThapObserver` chỉ kiểm tra `_daDangKy`. `IBoQuanSatSuKien<in TSuKien>` dùng `in` (contravariance, không phải `out` như A), còn `TrucSuKienNhaThuoc` tra chính xác `typeof(TSuKien)` nên không tự khớp `object` (C). |
| 23 | **C** | `DonViCongViecSql.XacNhanGiaoDich` chỉ đặt `daXacNhan = true` sau `_giaoDich.Commit()`, dọn và đóng `_giaoDich` trong `finally`, rồi MỚI chạy `danhSachCanChay`. Do đó các observer không phát cảnh báo "ma" khi giao dịch bị rollback và không bị giữ trong phạm vi transaction. |
| 24 | **B** | `DichVuKho.cs:369` kiểm tra mẫu `if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)` nên không ném `InvalidCastException` (A). Nếu thiếu `IDangKySauCommit`, code rơi vào nhánh `else` và phát `SuKienTonKhoThayDoi` **ngay trước khi commit**, gây cảnh báo giả nếu hóa đơn lỗi và rollback. |
| 25 | **A** | `ITrucSuKienNhaThuoc` là trục tổng quát (`DangKy<TSuKien>`, `HuyDangKy<TSuKien>`, `PhatSuKien<TSuKien>`). Tạo observer mới cài đặt `IBoQuanSatSuKien<SuKienPhieuNhapHoanTat>` và hủy đăng ký trong `Dispose()` không đòi hỏi sửa `TrucSuKienNhaThuoc.cs` (đúng OCP). B/C/D đều phá vỡ tính tổng quát hoặc làm chặt phụ thuộc. |
| 26 | **D** | Nhồi `GuiCanhBaoTelegram()` và `GuiCanhBaoEmail()` vào `IBoQuanSatSuKien<in TSuKien>` làm phình giao diện buộc mọi observer khác phải triển khai (gãy ISP), đồng thời sửa `ThanhToanFacade` gọi trực tiếp hai dịch vụ này làm gãy OCP và tăng ghép nối. |
| 27 | **B** | Mọi chứng từ mới kế thừa `ChungTuCoSo` chỉ cần ghi đè 4 thành viên trừu tượng (`MaLoaiChungTu`, `TinhTongTien`, `KiemTraBatBienNghiepVu`, `LayTomTatSoCai`) và giữ đúng hợp đồng LSP là chạy qua `BoKiemToanChungTu` với 0 cast, 0 sửa lớp cũ. |
| 28 | **C** | Theo `BoKiemToanChungTu.cs`: `TongSoChungTu` đếm cả 3 chứng từ (`HoanTat` + `Nhap` + `DaHuy`); `KiemTraBatBienNghiepVu()` **chỉ** chạy khi `TrangThai == TrangThaiChungTu.HoanTat` (1 lần); `TongTienHoanTat` chỉ cộng `500_000m`; còn `nhomTheoLoai.TongTien` cộng tổng tất cả trạng thái (`500k + 200k + 300k = 1_000_000m`), `nhomTheoLoai.HoanTat` = `500_000m`. |
| 29 | **A** | `BoKiemToanChungTu` giả định mọi `ChungTuCoSo` ở trạng thái `HoanTat` đều thực thi an toàn `KiemTraBatBienNghiepVu()`. Việc ném `NotImplementedException` làm vỡ hợp đồng thay thế (LSP) ngay khi lớp con được đưa vào tập chứng từ kiểm toán. B, C, D đều hợp lệ. |
| 30 | **D** | `ChungTuCoSo.DamBaoTrangThai` kiểm tra `TrangThai != trangThaiMongDoi` và ném `NgoaiLeChuyenTrangThaiKhongHopLe`. Trong `BoXuLyNgoaiLeNghiepVuMiddleware`, ngoại lệ này ánh xạ sang HTTP `422 Unprocessable Entity` (khác `NgoaiLeDuLieuKhongHopLe` → `400`). |
| 31 | **B** | `BoKiemToanChungTu` khởi tạo `nhomTheoLoai` bằng `new Dictionary<string, ...>(StringComparer.OrdinalIgnoreCase)`. Do đó `"hd"` và `"HD"` được xem là cùng một khóa và bị gộp vào cùng một mục `PhanBoTheoLoaiChungTu` (`SoLuong = 2`). |
| 32 | **C** | `ThucTheCoSo.Equals` kiểm tra `GetType() != thucTheKhac.GetType()` → `HoaDon` và `PhieuNhap` cùng `Id == 5` vẫn trả `false` (2). Và với hai thực thể khác tham chiếu cùng kiểu nhưng `Id == 0`, điều kiện `Id > 0 && thucTheKhac.Id > 0` trả `false` (1). |
| 33 | **D** | `BoKiemToanChungTu` thao tác hoàn toàn trên kiểu trừu tượng `IEnumerable<ChungTuCoSo>`, 0 lệnh `is`/`as`/cast, và không phụ thuộc bất kỳ kho SQL nào hay `dynamic`. Do đó chứng minh trực tiếp cả LSP lẫn OCP xuyên phân hệ TV1 ↔ TV2. |
| 34 | **A** | `TroGiupKhoSql.ThucThiVoiKetNoi` ép kiểu `if (donViCongViec is not DonViCongViecSql donViSql)` và ném `ArgumentException`. Vì `ArgumentException` không kế thừa `NgoaiLeNghiepVuNhaThuoc`, nó rơi vào nhánh `default:` của `BoXuLyNgoaiLeNghiepVuMiddleware` và trả HTTP `500 INTERNAL_SERVER_ERROR`. |
| 35 | **B** | Các dịch vụ nghiệp vụ TV1/TV2 chỉ phụ thuộc vào giao diện `IDonViCongViec` và 14 giao diện kho (`IKhoMaTranPhanQuyen` + 13 kho lõi). Do đó khi thay SQL Server sang InMemory/SQLite phải thay đồng bộ `IDonViCongViec` và 14 kho đó tại Composition Root (`CauHinhPhuThuoc.cs`). |
| 36 | **C** | Tách `IDichVuKho` (ghi/trừ FEFO) và `IDichVuTruyVanKho` (chỉ đọc) là minh họa điển hình của **ISP**. Cách lambda `nhaCungCapDichVu.GetRequiredService<DichVuKho>()` bảo đảm cả hai giao diện trỏ tới **cùng 1 instance `Scoped`** trong mỗi request; còn đăng ký `AddScoped<I1, T>; AddScoped<I2, T>` sẽ tạo 2 instance riêng. |
| 37 | **D** | `IDangKySauCommit` được tách riêng khỏi `IDonViCongViec` trong `IDonViCongViec.cs` đúng theo **ISP**: các bản cài đặt tối giản hoặc mock kiểm thử chỉ cần triển khai 4 thành viên giao dịch (`DangCoGiaoDich`, `BatDauGiaoDich`, `XacNhanGiaoDich`, `HoanTacGiaoDich`) mà không bị ép cài đặt hook sau commit. |
| 38 | **A** | Đối chiếu trực tiếp `BoXuLyNgoaiLeNghiepVuMiddleware.cs`: `NgoaiLeDuLieuKhongHopLe → 400`, `NgoaiLeKhongCoQuyenTruyCap → 403`, `NgoaiLeKhongDuTonKho → 409`, `NgoaiLeChuyenTrangThaiKhongHopLe → 422`, `NgoaiLeQuyTacNghiepVu → 422`, `NgoaiLeTruyCapDuLieu → 500`, còn `default` (`ArgumentException`) → `500`. |
| 39 | **B** | `BoKiemToanChungTu` **không hề** dùng `switch (chungTu)` theo kiểu cụ thể (điều đó sẽ phá vỡ LSP & OCP); `switch` duy nhất trong `BoKiemToanChungTu.cs` là `switch (tomTat.TrangThai)` theo enum `TrangThaiChungTu`. Các phát biểu A, C, D đều đúng hoàn toàn với code thật. |
| 40 | **C** | Vì ASP.NET Core DI khởi tạo `Singleton` lười (lazy), thêm `QuanSatTelegramObserver` ở `CauHinhPhuThuoc.cs` mà không ai tiêm thì constructor không chạy nên cần thêm 1 dòng `ungDung.Services.GetRequiredService<QuanSatTelegramObserver>()` tại `Program.cs` (giống 3 observer hiện có). Ba kịch bản A, B, D đều cắm vào là chạy qua `CauHinhPhuThuoc.cs` hoặc truyền trực tiếp vào `BoKiemToanChungTu`. |

</details>
