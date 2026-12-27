# Đề 01 — Level 4: Phản biện Đánh đổi (W) Kiến trúc & 5 mẫu GoF thật (`PharmCare Pro`)

> **Ánh xạ Checklist:** Tiêu chí 4.3, 4.5, 4.6 & Phản biện Đánh đổi W
> **Phạm vi mã nguồn đối chiếu:** `ThanhToanFacade.cs`, `BoChonChienLuocGiamGia.cs`, `IChienLuocGiamGiaStrategy.cs`, `ChienLuocGiamTheoKhuyenMaiStrategy.cs`, `BoApDungGiamGiaThanhToan.cs`, `BoTaoChuoiVietQrBuilder.cs`, `TrucSuKienNhaThuoc.cs`, `QuanSatDashboardObserver.cs`, `QuanSatTonThapObserver.cs`, `NhaMayXuatBaoCaoFactory.cs`, `DichVuKho.cs`, `NhaThuoc.KhoThuoc.csproj`, `CauHinhPhuThuoc.cs`, `Program.cs`, `DonViCongViecSql.cs`, `ChiTietHoaDon.cs`, `BoXuLyNgoaiLeNghiepVuMiddleware.cs`, `01_TaoLuocDo_3NF.sql`, `huongdanchamdiem.md`.
> **Số câu:** 40 câu trắc nghiệm chuyên sâu (đánh đổi thực tế `Why not Y?`, điểm yếu có thật trong mã nguồn, đối chiếu hành vi lúc chạy).

---

## Phần 1: Phản biện `ThanhToanFacade` & `BoChonChienLuocGiamGia` (Câu 1–9)

### Câu 1
Đọc chữ ký constructor của `ThanhToanFacade` (`src/NhaThuoc.BanHang/MauThietKe/ThanhToanFacade.cs`):

```csharp
public ThanhToanFacade(
    IDichVuKho dichVuKho, IDichVuTruyVanKho dichVuTruyVanKho,
    IKhoHoaDon khoHoaDon, IKhoKhachHang khoKhachHang,
    BoChonChienLuocGiamGia boChonChienLuoc, IDonViCongViec donViCongViec,
    ITrucSuKienNhaThuoc trucSuKien, INguoiDungHienTai nguoiDungHienTai,
    IKhoPhieuDoiTra? khoPhieuDoiTra = null,
    ICungCapCauHinhHeThong? cungCapCauHinh = null,
    IKhoKhuyenMai? khoKhuyenMai = null)
```

Nhận định nào phản biện **đúng nhất** về đánh đổi thiết kế (`W`) của constructor 11 tham số này?

- **A.** Giữ 11 tham số giúp loại bỏ hoàn toàn nhu cầu dùng `IDonViCongViec` vì mọi kho dữ liệu đều tự quản lý kết nối SQL riêng biệt trong từng thao tác nghiệp vụ.
- **B.** Gom luồng bán/hủy vào 1 cửa giao dịch ACID, nhưng làm lớp phình phụ thuộc và tăng chi phí dựng test fixture mỗi khi bổ sung nghiệp vụ liên quan trong `BanHang`.
- **C.** Việc nhận đồng thời `IDichVuKho` và `IDichVuTruyVanKho` làm phát sinh phụ thuộc vòng tròn giữa `NhaThuoc.BanHang` và `NhaThuoc.KhoThuoc` lúc biên dịch dự án.
- **D.** Dùng 11 tham số khiến ASP.NET Core DI bắt buộc đăng ký `ThanhToanFacade` ở vòng đời `Singleton` thay vì `Scoped` để giảm chi phí cấp phát mỗi yêu cầu.

### Câu 2
Trong `ThanhToanFacade`, tham số thứ 5 có kiểu `BoChonChienLuocGiamGia` (lớp `public sealed class`, không có interface) thay vì một hợp đồng trừu tượng:

```csharp
private readonly BoChonChienLuocGiamGia _boChonChienLuoc;
// ...
public ThanhToanFacade(..., BoChonChienLuocGiamGia boChonChienLuoc, ...)
```

Chi phí thực tế lớn nhất của quyết định này khi viết Unit Test cô lập cho `ThanhToanFacade` là gì?

- **A.** `BoChonChienLuocGiamGia` không thể dùng trong `CauHinhPhuThuoc.cs` vì ASP.NET Core DI chỉ cho phép đăng ký các kiểu được khai báo bằng từ khóa `interface` công khai.
- **B.** Hàm `HoanTatBanHang` bắt buộc phải mở kết nối SQL tới `dbo.KhuyenMai` ngay cả khi truyền `KhongGiamGiaStrategy` vì lớp không hỗ trợ tham số `IKhoKhuyenMai?` null.
- **C.** Các chiến lược mới không thể mở rộng theo OCP nếu `ThanhToanFacade` giữ field kiểu `BoChonChienLuocGiamGia` thay vì một từ điển `Dictionary<string, object>`.
- **D.** Không tạo được `Mock<BoChonChienLuocGiamGia>` qua Moq do lớp `sealed` và hàm không `virtual`, buộc dựng thể hiện thật kèm danh sách các Strategy cốt lõi.

### Câu 3
Ba tham số cuối của constructor `ThanhToanFacade` được gán mặc định `null`, và hàm `DamBaoKhongCoPhieuDoiTraHieuLuc` xử lý như sau:

```csharp
private void DamBaoKhongCoPhieuDoiTraHieuLuc(int idHoaDon)
{
    if (_khoPhieuDoiTra is null) return;
    IReadOnlyList<PhieuDoiTra> phieuHienCo = _khoPhieuDoiTra.LayTheoIdHoaDonGoc(idHoaDon, _donViCongViec);
    if (phieuHienCo.Any(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat || phieu.TrangThai == TrangThaiChungTu.Nhap))
        throw new NgoaiLeQuyTacNghiepVu("Không thể hủy hóa đơn đã phát sinh phiếu đổi trả hàng (BR09/BR15).");
}
```

Rủi ro đánh đổi nguy hiểm nhất của việc để `IKhoPhieuDoiTra? = null` (cùng `IKhoKhuyenMai? = null`) là gì?

- **A.** Nếu nơi lắp ráp bỏ quên `IKhoPhieuDoiTra`, ràng buộc BR09/BR15 bị bỏ qua âm thầm lúc hủy hóa đơn mà không ném ngoại lệ cấu hình ngay khi khởi tạo đối tượng.
- **B.** Khi `_khoPhieuDoiTra` là `null`, `BoXuLyNgoaiLeNghiepVuMiddleware` sẽ tự động trả mã `409 Conflict` vì coi đó là lỗi thiếu tồn kho liên phân hệ.
- **C.** Tham số mặc định `= null` khiến trình biên dịch C# từ chối biên dịch `ThanhToanFacade` trong `CauHinhPhuThuoc.cs` khi bật `<Nullable>enable</Nullable>`.
- **D.** Lệnh `return` sớm khi `_khoPhieuDoiTra is null` sẽ làm `ThanhToanFacade.HuyHoaDon` bỏ qua cả `_donViCongViec.XacNhanGiaoDich()` và phát sự kiện trước khi lưu.

### Câu 4
So sánh cách xử lý trùng mã giữa `BoChonChienLuocGiamGia` và `NhaMayXuatBaoCaoFactory`:

```csharp
// BoChonChienLuocGiamGia.cs
if (!traCuu.TryAdd(maChuanHoa, chienLuoc))
    throw new NgoaiLeDuLieuKhongHopLe($"Mã chiến lược giảm giá '{maChuanHoa}' bị đăng ký trùng lặp.");

// NhaMayXuatBaoCaoFactory.cs
lock (_khoaDongBo) { _soDangKy[maChuanHoa] = (tuyChon, boTao); }
```

Phát biểu nào giải thích **đúng bản chất** sự đánh đổi giữa hai cơ chế trên?

- **A.** `TryAdd` cho phép ghi đè chiến lược cũ bằng `GiamGiaKhuyenMaiStrategy` trong lúc chạy, còn indexer của Factory ném `NgoaiLeQuyTacNghiepVu` (`422`) khi trùng mã.
- **B.** Indexer giúp bảo đảm tính bất biến danh mục định dạng khi khởi động Web API, còn `TryAdd` làm mất hoàn toàn phần tử đăng ký trước nếu trùng khóa không phân biệt hoa thường.
- **C.** `TryAdd` phát hiện sớm lỗi đăng ký trùng bằng `NgoaiLeDuLieuKhongHopLe` (`400`), còn indexer tiện thay thế bản xuất lúc test nhưng có nguy cơ âm thầm ghi đè định dạng cũ.
- **D.** Cả hai cơ chế đều ném ngoại lệ giống nhau ở HTTP `400` khi chạy từ `CauHinhPhuThuoc.cs`, chỉ khác nhau ở việc `BoChonChienLuocGiamGia` hỗ trợ đa luồng bằng `lock`.

### Câu 5
Trong `ThanhToanFacade.HoanTatBanHang`, chương trình khuyến mãi được tra cứu lần 1 qua `BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai` (ngoài giao dịch), sau đó bên trong `ThucThiGiaoDichBanHang` lại có đoạn:

```csharp
if (khuyenMaiApDung is not null && _khoKhuyenMai is not null)
{
    khuyenMaiApDung = _khoKhuyenMai.LayTheoMa(khuyenMaiApDung.MaKhuyenMai, _donViCongViec)
        ?? throw new NgoaiLeQuyTacNghiepVu(
            $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không còn tồn tại (BR14).");
    chienLuocGiamGia = new GiamGiaKhuyenMaiStrategy(khuyenMaiApDung);
}
```

Tại sao nhóm chấp nhận chi phí tốn thêm một lượt truy vấn SQL và cấp phát lại `GiamGiaKhuyenMaiStrategy`?

- **A.** Để nạp lại trạng thái mới nhất của `KhuyenMai` trong cùng giao dịch `IDonViCongViec`, giảm rủi ro dữ liệu cũ (TOCTOU) giữa lúc chọn chiến lược và lúc trừ lượt.
- **B.** Vì `BoChonChienLuocGiamGia.ChonChienLuoc` không biết tách tiền tố `KM:` nên bắt buộc `ThanhToanFacade` phải gọi lại `_khoKhuyenMai.LayTheoMa` để giải mã.
- **C.** Vì `GiamGiaKhuyenMaiStrategy` là struct tạm nên mỗi khi đi vào hàm `private` khác trong cùng lớp `ThanhToanFacade` đều bị đặt lại thuộc tính `KhuyenMai` về `null`.
- **D.** Để bỏ qua bước `KiemTraDieuKienKhuyenMaiTrongGiaoDich` phía sau nhằm tối ưu hiệu năng khi khách hàng áp dụng khuyến mãi theo phạm vi `ToanHoaDon`.

### Câu 6
Đọc nhánh xử lý `ma` rỗng trong `BoChonChienLuocGiamGia.ChonChienLuoc`:

```csharp
if (string.IsNullOrWhiteSpace(ma))
{
    if (_chienLuocTheoMa.TryGetValue(KhongGiamGiaStrategy.MaChienLuoc, out IChienLuocGiamGiaStrategy? macDinh))
        return macDinh;
    return _danhSachChienLuoc[0];
}
```

Điểm yếu tinh vi nào tồn tại trong cơ chế fallback `_danhSachChienLuoc[0]` này?

- **A.** Nếu `danhSachChienLuoc` rỗng, dòng `_danhSachChienLuoc[0]` sẽ gây `IndexOutOfRangeException` vì constructor không kiểm tra điều kiện `sapXep.Count == 0`.
- **B.** Hàm luôn ưu tiên `GiamGiaDonLonStrategy` trước `KhongGiamGiaStrategy` khi `ma` bằng chuỗi trắng vì `Dictionary` sắp xếp khóa theo thứ tự bảng chữ cái tăng dần.
- **C.** Việc tra cứu `KhongGiamGiaStrategy.MaChienLuoc` phân biệt chữ hoa/chữ thường, dẫn tới không tìm thấy khóa mặc định nếu đăng ký mã chiến lược viết chữ thường.
- **D.** Nếu cấu hình bỏ quên `KhongGiamGiaStrategy`, mọi hóa đơn để trống mã sẽ âm thầm áp dụng chiến lược đứng đầu danh sách mà không ném ngoại lệ cấu hình.

### Câu 7
So sánh hai cách đảm bảo sự kiện miền chỉ phát sau khi SQL Commit trong `PharmCare Pro`:

```csharp
// ThanhToanFacade.cs (HuyHoaDon)
_donViCongViec.XacNhanGiaoDich();
// ... thoát try/catch
_trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(...));

// DichVuKho.cs (PhatBanChupTonKho)
if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
    dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
```

Phản biện nào đúng nhất về đánh đổi giữa hai cách này?

- **A.** Gọi trực tiếp sau `XacNhanGiaoDich` trong `ThanhToanFacade` gây rò rỉ bộ nhớ `SqlTransaction` do `TrucSuKienNhaThuoc` giữ tham chiếu mạnh tới `IDonViCongViec`.
- **B.** `DangKySauCommit` giúp sự kiện `SuKienTonKhoThayDoi` vẫn phát bình thường ngay cả khi `ThanhToanFacade` gọi `_donViCongViec.HoanTacGiaoDich()` vì danh sách callback được giữ lại.
- **C.** Gọi trực tiếp hợp với nơi tự đóng giao dịch; `DichVuKho` chạy trong giao dịch caller nên dùng `IDangKySauCommit` để tránh phát sự kiện trước khi Commit DB.
- **D.** Hai cách tương đương khi chạy với mock `IDonViCongViec` không cài `IDangKySauCommit`, vì cả hai đều hoãn sự kiện tới sau khi `XacNhanGiaoDich` hoàn tất.

### Câu 8
Khi phản biện `W` ("Khi nào **không nên** dùng `ThanhToanFacade`?"), tình huống nào là lập luận **chính xác và sát kiến trúc** `PharmCare Pro` nhất?

- **A.** Khi hệ thống cần thêm một chiến lược giảm giá ngày lễ mới qua `IChienLuocGiamGiaStrategy`, vì Facade đóng kín mọi điểm mở rộng OCP ở tầng dịch vụ nghiệp vụ.
- **B.** Khi xuất báo cáo Excel/PDF tại `NhaMayXuatBaoCaoFactory`, vì `ThanhToanFacade` là nơi duy nhất quản lý đăng ký các bộ xuất báo cáo trong toàn hệ thống.
- **C.** Khi thực hiện thao tác bán hàng có trừ lô FEFO và cộng điểm khách hàng, vì gọi rời từng repository từ Controller sẽ bảo đảm tính nguyên tử tốt hơn 1 Facade.
- **D.** Khi chỉ đọc tồn kho qua `IDichVuTruyVanKho` hoặc khi tách Bán hàng và Kho thành 2 CSDL riêng không thể dùng chung cùng một `SqlTransaction` ACID.

### Câu 9
Đọc đoạn chọn chế độ giảm giá trong `BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon`:

```csharp
int soCheDoGiamGia = (coChienLuocGiamGia ? 1 : 0)
    + (yeuCau.SoDiemQuyDoi > 0 ? 1 : 0)
    + (yeuCau.SoTienGiamThuCong > 0m ? 1 : 0)
    + (coDonGiaGhiDe ? 1 : 0);
if (soCheDoGiamGia > 1) throw new NgoaiLeQuyTacNghiepVu("Chỉ được áp dụng 1 hình thức giảm giá...");
if (yeuCau.SoDiemQuyDoi > 0) ApDungGiamGiaQuyDoiDiem(...);
else if (yeuCau.SoTienGiamThuCong > 0m) ApDungGiamGiaThuCong(...);
else { decimal tienGiam = chienLuocGiamGia.TinhGiamGiaChoThuoc(...); ... }
```

Nhược điểm kiến trúc **có thật** của đoạn code này so với việc thuần hóa toàn bộ thành GoF Strategy là gì?

- **A.** Nhánh `soCheDoGiamGia > 1` trả HTTP `403 Forbidden` nhầm cho nhân viên thay vì `422 Unprocessable Entity` khi người dùng chọn đồng thời hai chương trình giảm giá.
- **B.** Việc dùng `if/else` gọi `ApDungGiamGiaThuCong` làm vô hiệu hóa `KiemTraVaiTro` khiến dược sĩ tự giảm giá tay được dù `ChoPhepNhanVienGiamGiaThuCong` đang tắt.
- **C.** Nếu người dùng gửi `SoDiemQuyDoi = 10` và `MaChienLuocGiamGia = "KHONGGIAM"`, biểu thức `coChienLuocGiamGia` trả `true` khiến hệ thống ném lỗi cộng dồn sai nghiệp vụ.
- **D.** Các nhánh `POINTS:`, `MANUAL` và ghi đè giá nằm rải ngoài `IChienLuocGiamGiaStrategy`, nên thêm chế độ giảm giá đặc thù mới buộc sửa trực tiếp lớp helper này.

---

## Phần 2: Phản biện `IChienLuocGiamGiaStrategy` & `BoTaoChuoiVietQrBuilder` (Câu 10–17)

### Câu 10
Đọc định nghĩa `IChienLuocGiamGiaStrategy` (`src/NhaThuoc.BanHang/MauThietKe/IChienLuocGiamGiaStrategy.cs`):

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

Đánh đổi thiết kế nào mô tả **đúng nhất** việc đặt 3 default interface members trên hợp đồng này?

- **A.** Giữ nguyên OCP cho các chiến lược cũ như `KhongGiamGiaStrategy`, nhưng kéo khái niệm `KhuyenMai` đặc thù CTKM vào hợp đồng Strategy dùng chung của TV1.
- **B.** Cho phép `GiamGiaKhuyenMaiStrategy` bỏ qua việc cài đặt thuộc tính `Ma` và `TenHienThi` vì trình biên dịch C# tự sinh giá trị mặc định cho hai thuộc tính này.
- **C.** Ngăn chặn hoàn toàn mọi lớp mới kế thừa `IChienLuocGiamGiaStrategy` ghi đè `TinhGiamGiaChoThuoc` để bảo đảm tính đồng nhất giữa các thuật toán giảm giá.
- **D.** Bắt buộc mọi chiến lược giảm giá như `GiamGiaDonLonStrategy` phải nhận `IReadOnlyDictionary<int, ThongTinTomTatThuocDto>` trong constructor dù không dùng tới.

### Câu 11
Giả sử trong một bài test hoặc đoạn code mới, lập trình viên viết như sau với `KhongGiamGiaStrategy` (vốn **không** khai báo lại `CanChiTietThuoc` và `KhuyenMaiLienKet`):

```csharp
var chienLuoc = new KhongGiamGiaStrategy();
bool canChiTiet = chienLuoc.CanChiTietThuoc;
```

Điều gì sẽ xảy ra theo cơ chế Default Interface Member của C#?

- **A.** Biên dịch thành công và trả `false`, sau đó lúc chạy sẽ ném `MissingMethodException` vì `KhongGiamGiaStrategy` chưa nạp assembly `NhaThuoc.DungChung`.
- **B.** Biên dịch thành công và trả `true` vì mặc định mọi lớp triển khai `IChienLuocGiamGiaStrategy` đều kế thừa giá trị ghi đè từ `GiamGiaKhuyenMaiStrategy`.
- **C.** Biên dịch lỗi vì biến kiểu cụ thể `KhongGiamGiaStrategy` không thấy default member; cần khai báo hoặc ép kiểu sang `IChienLuocGiamGiaStrategy`.
- **D.** Biên dịch lỗi trừ khi gắn thêm thuộc tính `[InternalsVisibleTo]` giữa `NhaThuoc.BanHang` và dự án test do default member mặc định có phạm vi `internal`.

### Câu 12
So sánh hai phương thức trong `GiamGiaKhuyenMaiStrategy` (`ChienLuocGiamTheoKhuyenMaiStrategy.cs`):

```csharp
public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)
{
    // ...
    if (KhuyenMai.PhamViApDung == PhamViApDungKhuyenMai.TheoThuoc && hoaDon.ChiTiet.Count == 0)
        return 0m;
    return KhuyenMai.TinhSoTienGiam(hoaDon.NgayLap, hoaDon.TamTinh);
}
```

Rủi ro sai lệch nghiệp vụ nào xảy ra nếu một caller mới gọi nhầm `TinhGiamGia` thay vì `TinhGiamGiaChoThuoc` cho CTKM có phạm vi `TheoThuoc` và hóa đơn đã có dòng chi tiết?

- **A.** Chương trình lập tức ném `NgoaiLeDuLieuKhongHopLe` (`400`) vì `hoaDon.ChiTiet.Count > 0` bị coi là trạng thái không hợp lệ khi không truyền `banDoThuoc`.
- **B.** Kết quả giảm giá bị ép cứng về `0m` do hàm `TinhGiamGia` không kiểm tra quyền `KiemTraVaiTro` của dược sĩ trước khi gọi `KhuyenMai.TinhSoTienGiam`.
- **C.** Thiếu `banDoThuoc` khiến hàm tính giảm trên toàn bộ `hoaDon.TamTinh` thay vì lọc đúng dòng thuốc khớp phạm vi và không kê đơn (Rx), gây sai tiền.
- **D.** Hàm `TinhGiamGia` tự động truy vấn `IKhoThuoc` qua dịch vụ toàn cục để bù dữ liệu thiếu, làm chậm truy vấn và phá vỡ tách tầng `NhaThuoc.BanHang`.

### Câu 13
Quan sát khai báo của `BoTaoChuoiVietQrBuilder` (`src/NhaThuoc.BanHang/MauThietKe/BoTaoChuoiVietQrBuilder.cs`):

```csharp
public sealed partial class BoTaoChuoiVietQrBuilder
{
    public const string NapasAid = "A000000727";
    public static KetQuaChuoiVietQr TaoChuoi(
        string maBinNganHang, string tenNganHang, string soTaiKhoan,
        string tenChuTaiKhoan, string? tienToNoiDung,
        string maHoaDon, decimal soTien)
```

Phản biện trung thực nào đúng nhất khi hội đồng hỏi vì sao `BoTaoChuoiVietQrBuilder` **chưa** phải GoF Builder cổ điển?

- **A.** Lớp dùng từ khóa `partial` nên trình biên dịch tự chuyển thành `Abstract Factory`, khiến nó không thể tạo ra `KetQuaChuoiVietQr` theo từng bước riêng lẻ.
- **B.** Lớp là `sealed` gồm hàm `static` không trạng thái (`TaoChuoi` trả một lượt), thiếu `Director`, `IBuilder` đa hình và chuỗi lời gọi fluent kết thúc bằng `Build()`.
- **C.** Lớp vi phạm GoF Builder vì gọi `TinhCrc16CcittFalse` ở cuối hàm thay vì để tầng `BoXuLyNgoaiLeNghiepVuMiddleware` tính toán checksum sau khi trả JSON.
- **D.** Lớp thiếu thuộc tính `public set` trên `KetQuaChuoiVietQr` nên không thể lắp ghép dần các thẻ TLV `00`, `01`, `38`, `53`, `54`, `58`, `62`, `63` bằng `StringBuilder`.

### Câu 14
Xét danh sách 7 tham số của `BoTaoChuoiVietQrBuilder.TaoChuoi`:

```csharp
public static KetQuaChuoiVietQr TaoChuoi(
    string maBinNganHang,
    string tenNganHang,
    string soTaiKhoan,
    string tenChuTaiKhoan,
    string? tienToNoiDung,
    string maHoaDon,
    decimal soTien)
```

Nhược điểm bảo trì cụ thể nào phát sinh từ việc có 5 tham số `string`/`string?` liên tiếp thay vì Fluent Builder hoặc đối tượng yêu cầu?

- **A.** Mọi nơi gọi `BoTaoChuoiVietQrBuilder.TaoChuoi` đều bắt buộc đăng ký lớp này trong `CauHinhPhuThuoc.cs` bằng `AddScoped` để tránh đè dữ liệu giữa hai luồng.
- **B.** Các biểu thức `[GeneratedRegex]` của C# không thể biên dịch đối với phương thức tĩnh nhận nhiều hơn 4 tham số kiểu `string` trong cùng một lớp `partial`.
- **C.** Việc nhận 7 tham số khiến `DichVuVietQr.TaoQrDong` không thể truyền giá trị `decimal soTien` mà phải chuyển sang kiểu `double`, gây sai số làm tròn tiền tệ.
- **D.** Compiler không bắt lỗi nếu đảo thứ tự `tenNganHang`, `tenChuTaiKhoan`, `tienToNoiDung` hay `maHoaDon` vì đều là các chuỗi không ràng buộc kiểu.

### Câu 15
Kiểm tra đoạn kiểm tra đầu vào và lắp ghép TLV trong `BoTaoChuoiVietQrBuilder.TaoChuoi`:

```csharp
if (string.IsNullOrWhiteSpace(tenNganHangDaCat) || string.IsNullOrWhiteSpace(tenChuTkDaCat))
    throw new NgoaiLeDuLieuKhongHopLe("Thiếu tên ngân hàng hoặc tên chủ tài khoản VietQR...");
// ...
long soTienLamTron = (long)Math.Round(soTien, 0, MidpointRounding.AwayFromZero);
// ...
boGhepChuoi.Append(DinhDangTlv("54", soTienLamTron.ToString(CultureInfo.InvariantCulture)));
boGhepChuoi.Append(DinhDangTlv("58", MaQuocGiaVn));
```

Nhận định nào sau đây là **chính xác** khi đọc kỹ hàm `TaoChuoi`?

- **A.** Giá trị `tenNganHang` và `tenChuTaiKhoan` được mã hóa vào thẻ TLV `59` và `60` của chuỗi QR, còn `soTien = 10000.4m` luôn bị ném lỗi do không chia hết cho `1000`.
- **B.** Thẻ TLV `54` lưu số tiền `soTien` nguyên gốc kể cả phần thập phân, còn `maBinNganHang` chỉ trả về trong `KetQuaChuoiVietQr` chứ không đưa vào `chuoiQr`.
- **C.** `tenNganHang` và `tenChuTaiKhoan` dù bắt buộc kiểm tra nhưng chỉ trả về `KetQuaChuoiVietQr`, không ghi vào `chuoiQr`; `10000.4m` được làm tròn thành `10000`.
- **D.** Nếu `soTien = 0.4m`, hàm vẫn sinh chuỗi QR hợp lệ với thẻ `54010` (`0` đồng) vì bước kiểm tra chỉ chặn `soTien <= 0m` trước khi thực hiện làm tròn.

### Câu 16
Hàm `BoTaoChuoiVietQrBuilder.ChuanHoaNoiDungChuyenKhoan` chuẩn hóa nội dung chuyển khoản VietQR như sau:

```csharp
string thayD = tho.Replace('đ', 'd').Replace('Đ', 'D');
string phanTach = thayD.Normalize(NormalizationForm.FormD);
// Chỉ giữ [A-Za-z0-9-_] và khoảng trắng đơn; bỏ NonSpacingMark
if (chuanHoa.Length > DoDaiNoiDungToiDa)
    chuanHoa = chuanHoa[..DoDaiNoiDungToiDa].TrimEnd();
```

Phản biện đánh đổi (`W`) nào nêu đúng **cả lợi ích lẫn giới hạn** của thuật toán này?

- **A.** Thuật toán giữ nguyên dấu tiếng Việt để ngân hàng hiển thị đẹp hơn, đổi lại phải tăng chiều dài CRC-16 từ 4 ký tự hex lên 8 ký tự hex để khớp chuẩn UTF-8.
- **B.** Chuẩn hóa ASCII ≤50 ký tự giúp tương thích ngân hàng và tính đúng CRC-16, nhưng làm mất dấu, bỏ ký tự `/`, `#` và có thể cắt cụt cuối mã hóa đơn quá dài.
- **C.** Việc gọi `Replace('đ', 'd')` trước `FormD` làm hỏng toàn bộ ký tự tiếng Anh in hoa, nên chỉ dùng được cho các mã hóa đơn thuần chữ số do SQL Server sinh ra.
- **D.** Bước cắt `chuanHoa[..DoDaiNoiDungToiDa]` sẽ ném `ArgumentOutOfRangeException` nếu `maHoaDon` ngắn hơn 50 ký tự do phép toán range trong C# không tự kiểm tra độ dài.

### Câu 17
Xét toàn bộ thiết kế sinh mã VietQR (`BoTaoChuoiVietQrBuilder` + `DichVuVietQr`) trong `PharmCare Pro`, đánh đổi nghiệp vụ & kỹ thuật nào là **thực tế nhất**?

- **A.** Chạy 100% offline giúp không phụ thuộc mạng hay API ngân hàng và vẫn sinh đúng chuẩn EMVCo/CRC-16, đổi lại hệ thống chưa tự đối soát webhook xác nhận tiền về.
- **B.** Nhúng trực tiếp cấu hình VietQR vào bảng `dbo.HoaDon` giúp đổi số tài khoản nhanh hơn `appsettings.json`, đổi lại tăng chi phí JOIN khi chạy báo cáo `BC01`.
- **C.** Dùng `[GeneratedRegex]` buộc dịch vụ phải biên dịch lại ở thời điểm chạy mỗi khi thu ngân tạo QR mới, nên độ trễ cao hơn gọi HTTP tới cổng ngân hàng ngoài.
- **D.** Vì `DichVuVietQr` gọi thẳng `BoTaoChuoiVietQrBuilder.TaoChuoi` không qua `IDonViCongViec`, mỗi lần xem QR đều tự động tạo thêm một hóa đơn trạng thái `Nhap` trong DB.

---

## Phần 3: Phản biện `NhaMayXuatBaoCaoFactory` & Đăng ký DI (Câu 18–25)

### Câu 18
Đọc nạp chồng `DangKy(Func<IBoXuatBaoCao> boTao)` trong `NhaMayXuatBaoCaoFactory`:

```csharp
public void DangKy(Func<IBoXuatBaoCao> boTao)
{
    ArgumentNullException.ThrowIfNull(boTao);
    IBoXuatBaoCao mau = boTao()
        ?? throw new NgoaiLeDuLieuKhongHopLe("Factory creator trả về bộ xuất báo cáo rỗng.");
    DangKy(mau.MaDinhDang, mau.TenHienThi, mau.PhanMoRongTep, boTao);
}
```

Chi phí đánh đổi **có thật** của việc gọi `boTao()` ngay trong `DangKy` là gì?

- **A.** Hàm `boTao` chỉ được phép gọi duy nhất 1 lần nên lần gọi `TaoBoXuat` đầu tiên sẽ trả về `null` và ném `NgoaiLeDuLieuKhongHopLe` (`400`) tại tầng Middleware.
- **B.** Việc gọi `boTao()` ngay khi đăng ký sẽ tự động xuất thử 1 tệp Excel/PDF rỗng xuống đĩa cứng để xác minh phần mở rộng tệp có hợp lệ với hệ điều hành.
- **C.** Buộc tạo sớm 1 instance bị bỏ đi ngay chỉ để đọc metadata định dạng, gây lãng phí cấp phát hoặc lỗi side-effect nếu constructor phụ thuộc tài nguyên nặng.
- **D.** Phép toán `??` biến `boTao` thành delegate bất đồng bộ `Func<Task<IBoXuatBaoCao>>`, làm toàn bộ lời gọi `TaoBoXuat` phải gắn `await` tại tầng Controller.

### Câu 19
Quan sát cách `NhaMayXuatBaoCaoFactory` đăng ký các bộ xuất báo cáo vào `_soDangKy`:

```csharp
lock (_khoaDongBo)
{
    _soDangKy[maChuanHoa] = (tuyChon, boTao);
}
```

Điều gì xảy ra nếu một module mở rộng vô tình gọi `DangKy` lần thứ hai với mã `"excel"` (viết thường) khi `"EXCEL"` đã tồn tại từ `CauHinhPhuThuoc.cs`?

- **A.** `Trim().ToUpperInvariant()` gộp `"excel"` thành `"EXCEL"` nên factory âm thầm ghi đè bộ xuất cũ mà không cảnh báo hay báo lỗi đăng ký trùng khóa.
- **B.** `_soDangKy` phân biệt hoa thường nên sẽ giữ song song cả hai mục `"excel"` và `"EXCEL"`, khiến `LayCacDinhDangHoTro()` trả về hai nút xuất Excel trùng nhau.
- **C.** Factory ném `NgoaiLeQuyTacNghiepVu` (`422`) để bảo vệ bộ xuất gốc đã đăng ký trong `CauHinhPhuThuoc.cs` khỏi bị thay thế lúc đang phục vụ người dùng.
- **D.** Khóa `lock (_khoaDongBo)` phát hiện trùng khóa từ hai lời gọi `DangKy` khác nhau và tự động khôi phục lại bộ xuất đầu tiên trước khi thoát khối `lock`.

### Câu 20
Đọc đồng thời nạp chồng `DangKy(IBoXuatBaoCao)` và cách đăng ký trong `CauHinhPhuThuoc.cs`:

```csharp
// NhaMayXuatBaoCaoFactory.cs
public void DangKy(IBoXuatBaoCao boXuat)
{
    ArgumentNullException.ThrowIfNull(boXuat);
    DangKy(boXuat.MaDinhDang, boXuat.TenHienThi, boXuat.PhanMoRongTep, () => boXuat);
}
// CauHinhPhuThuoc.cs
services.AddSingleton(sp => new NhaMayXuatBaoCaoFactory([
    new BoXuatExcel(sp.GetRequiredService<ICungCapCauHinhHeThong>()), new BoXuatPdf()
]));
```

Ràng buộc thiết kế nào bắt buộc phải giữ khi thêm một `IBoXuatBaoCao` mới (ví dụ `BoXuatCsv`) theo cách này?

- **A.** `BoXuatCsv` phải lưu `MemoryStream` làm field `private` để tái sử dụng bộ đệm giữa các request xuất báo cáo liên tiếp nhằm tránh tạo rác bộ nhớ GC.
- **B.** `BoXuatCsv` bắt buộc phải được đăng ký bằng `AddTransient` trong `CauHinhPhuThuoc.cs`, nếu không `NhaMayXuatBaoCaoFactory` sẽ không thể gọi phương thức `DangKy`.
- **C.** `BoXuatCsv` phải hoàn toàn stateless hoặc tự đồng bộ đa luồng, vì closure `() => boXuat` dùng lại 1 instance `Singleton` cho mọi HTTP request.
- **D.** `BoXuatCsv` phải nhận `IDonViCongViec` qua constructor để tự bắt đầu giao dịch `SqlTransaction` khi chuyển đổi danh sách DTO sang chuỗi định dạng CSV.

### Câu 21
Đối chiếu các ngoại lệ được ném trong `NhaMayXuatBaoCaoFactory.TaoBoXuat`:

```csharp
if (string.IsNullOrWhiteSpace(maDinhDang))
    throw new NgoaiLeDuLieuKhongHopLe("Vui lòng chọn định dạng xuất báo cáo.");
// ...
if (!_soDangKy.TryGetValue(maChuanHoa, out var muc))
    throw new NgoaiLeQuyTacNghiepVu($"Định dạng xuất báo cáo '{maDinhDang}' chưa được hỗ trợ.");
// ...
return boTao()
    ?? throw new NgoaiLeDuLieuKhongHopLe($"Bộ tạo xuất báo cáo cho định dạng '{maChuanHoa}' trả về giá trị rỗng.");
```

Đánh đổi hoặc điểm chưa nhất quán nào đáng phản biện nhất khi đi qua `BoXuLyNgoaiLeNghiepVuMiddleware`?

- **A.** Cả ba lỗi đều bị middleware ép thành HTTP `500 Internal Server Error` làm người dùng cuối tưởng hệ thống sập khi nhập sai định dạng xuất báo cáo.
- **B.** Câu lệnh kiểm tra `string.IsNullOrWhiteSpace(maDinhDang)` nằm ngoài khối `lock` khiến nhiều luồng đồng thời bị `NullReferenceException` thay vì `NgoaiLeDuLieuKhongHopLe`.
- **C.** Mã chưa được hỗ trợ ném `NgoaiLeQuyTacNghiepVu` nên middleware trả `403 Forbidden`, khiến giao diện hiển thị nhầm thông báo thiếu quyền RBAC cho dược sĩ.
- **D.** Khi `boTao()` trả `null` (lỗi cấu hình server), factory lại ném `NgoaiLeDuLieuKhongHopLe` (`400`) khiến client hiểu nhầm thành lỗi dữ liệu đầu vào.

### Câu 22
Xem thứ tự nhả `lock` trong `NhaMayXuatBaoCaoFactory.TaoBoXuat`:

```csharp
Func<IBoXuatBaoCao> boTao;
lock (_khoaDongBo)
{
    if (!_soDangKy.TryGetValue(maChuanHoa, out var muc))
        throw new NgoaiLeQuyTacNghiepVu($"Định dạng xuất báo cáo '{maDinhDang}' chưa được hỗ trợ.");
    boTao = muc.BoTao;
}
return boTao() ?? throw new NgoaiLeDuLieuKhongHopLe(...);
```

Phân tích nào phản ánh **chính xác** cả lý do chọn cách này lẫn đánh đổi đi kèm?

- **A.** Nhả `lock` trước khi gọi `boTao()` ngăn chặn mọi khả năng hai luồng đồng thời cùng xuất báo cáo Excel, nhưng đổi lại làm `TaoBoXuat` chạy chậm gấp đôi khi ít truy cập.
- **B.** Tránh giữ khóa khi tạo đối tượng (giảm nghẽn và deadlock nếu `boTao` gọi ngược factory), đổi lại có thể gọi bản cũ nếu luồng khác vừa ghi đè key.
- **C.** Giữ `boTao` ngoài `lock` làm `_soDangKy` bị xóa mất phần tử vừa đọc khi gặp ngoại lệ trong `boTao()`, nên các request tiếp theo phải đăng ký lại định dạng.
- **D.** Thực thi `boTao()` bên ngoài `lock` đảm bảo chắc chắn mọi bộ xuất được trả về sẽ phản ánh bản đăng ký mới nhất ngay cả khi luồng khác gọi `DangKy` trước lúc thoát hàm.

### Câu 23
Xét quyết định khai báo lớp ở `NhaMayXuatBaoCaoFactory` so với `BoChonChienLuocGiamGia`:

```csharp
// NhaMayXuatBaoCaoFactory.cs
public class NhaMayXuatBaoCaoFactory
{
    public virtual IBoXuatBaoCao TaoBoXuat(string maDinhDang) { ... }
    public bool HoTro(string maDinhDang) { ... }
    public IReadOnlyList<TuyChonDinhDangBaoCao> LayCacDinhDangHoTro() { ... }
}
```

Phản biện `W` nào chỉ ra đúng giới hạn của thiết kế này so với việc trích xuất `INhaMayXuatBaoCaoFactory`?

- **A.** `TaoBoXuat` là `virtual` giúp Moq hoặc lớp con ghi đè hàm tạo, nhưng `HoTro` và `LayCacDinhDangHoTro` không `virtual` nên khó giả lập đầy đủ toàn bộ API công khai.
- **B.** Việc đánh dấu `virtual` trên `TaoBoXuat` bắt buộc lớp con phải ghi đè bằng từ khóa `new` thay vì `override`, khiến đa hình lúc chạy bị vô hiệu hóa hoàn toàn.
- **C.** Do không khai báo `interface`, `NhaMayXuatBaoCaoFactory` không hỗ trợ nạp thêm `BoXuatCsv` qua constructor trong `CauHinhPhuThuoc.cs` mà phải sửa trực tiếp mã nguồn factory.
- **D.** `HoTro` và `LayCacDinhDangHoTro` không `virtual` sẽ ngăn cản `CauHinhPhuThuoc.cs` đăng ký factory dưới dạng `Singleton`, buộc phải chuyển sang vòng đời `Transient`.

### Câu 24
Trong `CauHinhPhuThuoc.cs`, `NhaMayXuatBaoCaoFactory` được đăng ký `AddSingleton`, trong khi `BoChonChienLuocGiamGia` được đăng ký `AddScoped` dù tất cả phụ thuộc hiện tại của nó (`KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy` dùng `ICungCapCauHinhHeThong` Singleton, và `IKhoKhuyenMai` Singleton) đều có thể sống ở `Singleton`. Phản biện nào **hợp lý nhất**?

- **A.** Đăng ký `Scoped` khiến `BoChonChienLuocGiamGia` bị cấm gọi bất kỳ phương thức nào của `IKhoKhuyenMai` (`Singleton`), vì ASP.NET Core DI báo lỗi captive dependency.
- **B.** Tốn chi phí dựng lại `Dictionary` mỗi HTTP request, nhưng an toàn sẵn nếu sau này bổ sung Strategy phụ thuộc dịch vụ `Scoped` như `INguoiDungHienTai` theo request.
- **C.** Đăng ký `Scoped` bắt buộc ASP.NET Core giữ riêng một `SqlConnection` đang mở cho mỗi `IChienLuocGiamGiaStrategy` xuyên suốt thời gian sống của HTTP request đó.
- **D.** `BoChonChienLuocGiamGia` không thể sống ở `Singleton` vì `GiamGiaKhuyenMaiStrategy` lưu danh sách khuyến mãi vào `static List` dùng chung gây xung đột khi đăng nhập đồng thời.

### Câu 25
Đọc 3 dòng đăng ký `DichVuKho` trong `src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs`:

```csharp
services.AddScoped<DichVuKho>();
services.AddScoped<IDichVuKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
services.AddScoped<IDichVuTruyVanKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
```

Phân tích nào nêu đúng **cả ưu điểm ISP lẫn bẫy đăng ký** của 3 dòng này?

- **A.** Cách viết này gộp 2 interface thành 1 lớp để tiết kiệm số file, nhưng lại vi phạm ISP vì `ThanhToanFacade` chỉ cần đọc chứ không bao giờ gọi `IDichVuKho`.
- **B.** Dùng lambda `GetRequiredService<DichVuKho>()` gây lỗi đệ quy vô tận lúc khởi động ứng dụng vì container cố gắng phân giải chính interface đang đăng ký.
- **C.** Đăng ký 2 dòng `AddScoped<IDichVuKho, DichVuKho>()` và `AddScoped<IDichVuTruyVanKho, DichVuKho>()` sẽ cho ra cùng một thể hiện trong 1 request nên gọn hơn cách 3 dòng trên.
- **D.** Giữ chuẩn ISP mà vẫn forward về cùng 1 thể hiện `DichVuKho`/request; nếu viết tắt `AddScoped<I..., DichVuKho>()` riêng lẻ sẽ sinh 2 instance khác nhau.

---

## Phần 4: Phản biện `TrucSuKienNhaThuoc`, Observer & `DonViCongViecSql` (Câu 26–32)

### Câu 26
Đọc phương thức `PhatSuKien` trong `src/NhaThuoc.BanHang/MauThietKe/TrucSuKienNhaThuoc.cs`:

```csharp
IBoQuanSatSuKien<TSuKien>[] banChup;
lock (_khoaDongBo)
{
    if (!_danhSachDangKy.TryGetValue(typeof(TSuKien), out List<object>? danhSach) || danhSach.Count == 0)
        return;
    banChup = danhSach.OfType<IBoQuanSatSuKien<TSuKien>>().ToArray();
}
foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup) { /* XuLy */ }
```

Đánh đổi đồng thời (concurrency trade-off) nào xảy ra trực tiếp do chụp `banChup` trong `lock` rồi duyệt bên ngoài `lock`?

- **A.** Nếu một observer bị `HuyDangKy` từ luồng khác ngay sau khi luồng phát thoát `lock`, observer đó vẫn có thể nhận thêm 1 sự kiện đã nằm sẵn trong `banChup`.
- **B.** Nếu bên trong `boQuanSat.XuLy(suKienMien)` gọi lại `DangKy` hoặc `HuyDangKy`, chương trình chắc chắn rơi vào `InvalidOperationException` do sửa đổi `List` đang duyệt.
- **C.** Mọi observer đều bị khóa tuần tự toàn cục với nhau nên `XuLy` của luồng 2 luôn phải chờ luồng 1 kết thúc toàn bộ vòng lặp `foreach` mới được lấy `banChup`.
- **D.** Lệnh `ToArray()` trong khối `lock` khiến `TrucSuKienNhaThuoc` tự động gỡ bỏ các observer đã nhận sự kiện xong khỏi `_danhSachDangKy` sau khi phát một lần.

### Câu 27
Trong `TrucSuKienNhaThuoc`, bộ sưu tập lưu trữ người nghe là:

```csharp
private readonly Dictionary<Type, List<object>> _danhSachDangKy = new();
```

Hậu quả thực tế nào xảy ra khi một đối tượng vòng đời ngắn (chẳng hạn Form WinForms hoặc helper `Scoped` tạm thời) gọi `DangKy(this)` trên singleton `TrucSuKienNhaThuoc` nhưng quên gọi `HuyDangKy(this)`?

- **A.** Garbage Collector của .NET tự động nhận diện đối tượng đã hết phạm vi và xóa khỏi `List<object>` ngay trong đợt thu gom Gen 0 kế tiếp nhờ weak reference ẩn.
- **B.** ASP.NET Core DI tự động quét mọi `Singleton` khi kết thúc HTTP request để gọi `HuyDangKy` thay cho các đối tượng đã quên triển khai `IDisposable`.
- **C.** `TrucSuKienNhaThuoc` giữ tham chiếu mạnh tới observer, gây rò rỉ bộ nhớ và làm đối tượng đã đóng vẫn tiếp tục nhận lời gọi `XuLy` ngoài ý muốn.
- **D.** Từ khóa `lock (_khoaDongBo)` phát hiện số lượng đăng ký vượt quá 50 phần tử sẽ ném `OutOfMemoryException` để chặn sớm hiện tượng phình bộ nhớ của bus.

### Câu 28
Xem khối `catch` trong `TrucSuKienNhaThuoc.PhatSuKien`:

```csharp
try
{
    boQuanSat.XuLy(suKienMien);
}
catch (Exception ngoaiLe)
{
    Trace.TraceError(
        $"[TrucSuKienNhaThuoc] Observer {boQuanSat.GetType().Name} threw while handling {typeof(TSuKien).Name}: {ngoaiLe}");
}
```

Phản biện **sắc bén nhất** về điểm yếu của khối `catch` này trong môi trường vận hành thật là gì?

- **A.** Khối `catch` này bắt cả `SqlException` trước khi `DonViCongViecSql.XacNhanGiaoDich` chạy nên sẽ tự động rollback hóa đơn ngay khi một observer dashboard gặp lỗi nhỏ.
- **B.** Cô lập lỗi bảo vệ các observer khác và HTTP request đã Commit, nhưng `Trace.TraceError` không kèm cảnh báo hay retry dễ âm thầm che giấu bug trong vận hành.
- **C.** `BoXuLyNgoaiLeNghiepVuMiddleware` sẽ chặn `Trace.TraceError` và trả về JSON HTTP `500` với toàn bộ stack trace của observer bị lỗi xuống trình duyệt người dùng.
- **D.** Khi observer đầu tiên ném ngoại lệ, vòng lặp `foreach` vẫn lập tức dừng lại sau khi ghi `Trace.TraceError`, khiến các observer đứng sau trong `banChup` không được gọi.

### Câu 29
Quan sát `QuanSatDashboardObserver.XuLy(SuKienHoaDonHoanTat)` (`QuanSatDashboardObserver.cs`):

```csharp
BanChupChiSoDashboard banChup;
lock (_khoaDongBo)
{
    _soHoaDonHoanTat++;
    _tongDoanhThuHoanTat += suKienMien.TongThanhToan;
    // ...
    banChup = TaoBanChupKhongKhoa();
}
ChiSoThayDoi?.Invoke(banChup);
```

Tại sao việc gọi `ChiSoThayDoi?.Invoke(banChup)` ngoài `lock` vẫn tiềm ẩn một vấn đề thứ tự tinh vi khi nhiều hóa đơn hoàn tất đồng thời?

- **A.** Vì `_soHoaDonHoanTat` và `_tongDoanhThuHoanTat` không được bảo vệ bởi `lock`, giá trị bên trong hai lần gọi `Invoke` sẽ bị mất cộng dồn (lost update) khi có 2 luồng.
- **B.** Vì `TaoBanChupKhongKhoa()` trả về `Queue<string>` gốc chứ không sao chép mảng, nên giao diện đang duyệt `HoatDongGanDay` sẽ ném lỗi khi luồng tiếp theo gọi `Enqueue`.
- **C.** Vì toán tử `?.Invoke` luôn chạy bất đồng bộ trên `ThreadPool` khác, nên `BanChupChiSoDashboard` bắt buộc sẽ có danh sách `HoatDongGanDay` bị rỗng khi gửi tới `BoPhatSuKienThoiGianThuc`.
- **D.** Luồng 1 nhả `lock` trước luồng 2 nhưng bị hệ điều hành tạm hoãn trước `Invoke`, khiến subscriber có thể nhận bản chụp mới của luồng 2 rồi mới nhận bản cũ.

### Câu 30
Đọc phần cuối phương thức `DonViCongViecSql.XacNhanGiaoDich` (`src/NhaThuoc.HaTang/DuLieu/DonViCongViecSql.cs`):

```csharp
if (daXacNhan)
{
    foreach (Action hanhDong in danhSachCanChay)
    {
        hanhDong();
    }
}
```

Rủi ro nào xảy ra nếu có 2 action được đăng ký qua `DangKySauCommit` và action thứ nhất ném một ngoại lệ chưa được bắt (ví dụ một listener không đi qua `TrucSuKienNhaThuoc`)?

- **A.** `_giaoDich` sẽ bị rollback tự động bên trong khối `finally` phía trên nên toàn bộ thay đổi trong SQL Server đều được hoàn tác an toàn như chưa có gì xảy ra.
- **B.** Dữ liệu SQL đã Commit vĩnh viễn không thể rollback, nhưng action thứ hai trong `danhSachCanChay` bị bỏ dở không chạy và caller nhận ngoại lệ tưởng giao dịch đã thất bại.
- **C.** Khối `catch (SqlException)` phía trên sẽ tóm gọn ngoại lệ của `hanhDong()` và gói lại thành `NgoaiLeTruyCapDuLieu` (`500`) trước khi tiếp tục chạy action thứ hai.
- **D.** `DonViCongViecSql` phát hiện `_cacHanhDongSauCommit` bị lỗi sẽ đánh dấu `_daGiaiPhong = true`, nên `BoXuLyNgoaiLeNghiepVuMiddleware` sẽ tự động gửi lại request bán hàng.

### Câu 31
So sánh thiết kế lưu trữ `Dictionary<Type, List<object>>` và `OfType<IBoQuanSatSuKien<TSuKien>>()` trong `TrucSuKienNhaThuoc` với một bus sự kiện mạnh hơn:

```csharp
public void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
{
    // ...
    if (!danhSach.Contains(boQuanSat)) danhSach.Add(boQuanSat);
}
```

Hạn chế kỹ thuật **có thật** của thiết kế này là gì?

- **A.** Không hỗ trợ đăng ký 1 lớp như `QuanSatDashboardObserver` lắng nghe đồng thời 4 kiểu sự kiện khác nhau vì khóa `Type` chỉ cho phép 1 đối tượng xuất hiện trong toàn bộ từ điển.
- **B.** Kiểm tra `danhSach.Contains(boQuanSat)` sẽ ném `InvalidCastException` mỗi khi gọi `DangKy` cho sự kiện `SuKienTonKhoThayDoi` vì `List<object>` không so sánh được interface.
- **C.** Chỉ khớp chính xác `typeof(TSuKien)` (không dispatch đa hình theo kiểu cơ sở của sự kiện), tốn chi phí duyệt `OfType` lúc chụp ảnh và sẽ phát sinh boxing nếu `TSuKien` là `struct`.
- **D.** Khi `danhSach.Count` giảm về `0` sau `HuyDangKy`, khóa `typeof(TSuKien)` vẫn bị giữ vĩnh viễn trong `_danhSachDangKy`, gây tăng không giới hạn số khóa cho các kiểu sự kiện cố định.

### Câu 32
Đọc nhánh phát sự kiện cuối hàm `DichVuKho.PhatBanChupTonKho`:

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

Chuyện gì xảy ra trong Unit Test nếu ta mock `IDonViCongViec` trả `DangCoGiaoDich = true` nhưng **không** cài đặt thêm `IDangKySauCommit` trên mock?

- **A.** Mock `IDonViCongViec` sẽ tự động chuyển `DangCoGiaoDich` về `false` rồi hoãn sự kiện vào hàng đợi tĩnh bên trong lớp `DichVuKho` cho tới lần gọi tiếp theo.
- **B.** `DichVuKho` ném `NgoaiLeQuyTacNghiepVu` (`422`) ngay ở cuối `PhatBanChupTonKho` vì yêu cầu mọi bản cài `IDonViCongViec` đều phải thực thi `IDangKySauCommit`.
- **C.** Sự kiện `SuKienTonKhoThayDoi` bị hủy bỏ hoàn toàn và `ITrucSuKienNhaThuoc.PhatSuKien` không được gọi lần nào, làm test kiểm chứng phát sự kiện bị trượt giả.
- **D.** Phép kiểm `donViCongViec is IDangKySauCommit` trả `false` nên `DichVuKho` rơi vào nhánh `else`, phát `SuKienTonKhoThayDoi` ngay dù giao dịch SQL chưa Commit.

---

## Phần 5: Phản biện Kiến trúc, `InternalsVisibleTo`, 3-Layer, Snapshot Giá & Anti-pattern (Câu 33–40)

### Câu 33
Đọc tệp `src/NhaThuoc.KhoThuoc/NhaThuoc.KhoThuoc.csproj`:

```xml
<ItemGroup>
  <AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleToAttribute">
    <_Parameter1>NhaThuoc.HaTang</_Parameter1>
  </AssemblyAttribute>
</ItemGroup>
```

Nhận định nào phản biện **đúng cả hai mặt** về việc mở `InternalsVisibleTo("NhaThuoc.HaTang")` (cho phép gọi `ChiTietPhieuNhap.GanIdPhieuNhap`, `ChiTietPhieuXuatHuy.GanIdPhieuXuatHuy`, `LoThuoc.DanhDauHuyDoPhieuNhap`)?

- **A.** Attribute này cho phép `NhaThuoc.KhoThuoc` gọi trực tiếp `SqlCommand` trong `NhaThuoc.HaTang` mà không cần khai báo `ProjectReference` giữa hai project.
- **B.** Giữ sạch public API trước TV1/`WebApi`, nhưng tạo gắn kết ngầm giữa tầng `HaTang` với thành viên `internal` (dễ vỡ biên dịch khi đổi tên nội bộ).
- **C.** Attribute này khiến `NhaThuoc.BanHang` cũng nhìn thấy toàn bộ phương thức `internal` của `LoThuoc`, tạo thành phụ thuộc vòng tròn giữa hai phân hệ TV1 và TV2.
- **D.** `InternalsVisibleTo` chỉ áp dụng cho lớp `static` và record DTO, không có tác dụng với phương thức thực thể như `LoThuoc.DanhDauHuyDoPhieuNhap`.

### Câu 34
Theo kịch bản phản biện đánh đổi `W` trong `docs/huongdanchamdiem.md` (Phần V), lập luận nào bảo vệ **thuyết phục nhất** việc tách 3-Layer + DTO thay vì viết SQL thẳng trong Form/Controller?

- **A.** Tách 3-Layer làm giảm tổng số tệp `.cs` và loại bỏ toàn bộ chi phí ánh xạ dữ liệu giữa Domain và tầng trình diễn, nhờ vậy tốc độ phát triển màn CRUD nhanh hơn SQL trong Form.
- **B.** Tách tầng giúp bỏ hoàn toàn nhu cầu dùng `IDonViCongViec` và giao dịch ACID ở SQL Server vì mỗi lớp DTO đã tự bảo đảm toàn vẹn dữ liệu giữa các bảng liên phân hệ.
- **C.** Tách 3-Layer + DTO khiến mọi truy vấn SQL tự động chạy nhanh hơn 5 lần nhờ cơ chế bộ nhớ đệm dựng sẵn của các lớp Service trong ASP.NET Core Web API.
- **D.** Chấp nhận tốn thêm lớp ánh xạ DTO và số tệp code để đổi lấy Unit Test cô lập không cần DB (`68/68` test), chống nhân bản BR01–BR15 khi đổi UI và khóa chặt DIP/RBAC ở BLL.

### Câu 35
Đọc cấu trúc `ChiTietHoaDon` (`src/NhaThuoc.BanHang/MienNghiepVu/ChiTietHoaDon.cs`):

```csharp
public int IdHoaDon { get; private set; }
public int IdThuoc { get; private set; }
public int IdLoThuoc { get; private set; }
public int SoLuong { get; private set; }
public decimal DonGiaBanLichSu { get; private set; }
public decimal GiaVonLichSu { get; private set; }
public decimal TinhLoiNhuanGop() => (DonGiaBanLichSu - GiaVonLichSu) * SoLuong;
```

Tại sao `PharmCare Pro` chấp nhận lưu lặp snapshot `DonGiaBanLichSu` và `GiaVonLichSu` thay vì chuẩn hóa tuyệt đối bằng cách `JOIN` lấy `Thuoc.GiaNiemYet` hiện hành?

- **A.** Nếu chỉ `JOIN` về `Thuoc.GiaNiemYet`, mỗi lần đổi giá niêm yết hoặc giá nhập lô mới sẽ làm sai lệch doanh thu và lợi nhuận hóa đơn cũ (BR08).
- **B.** Vì SQL Server không hỗ trợ khóa ngoại nối `ChiTietHoaDon` với bảng `dbo.Thuoc` nên bắt buộc phải sao chép toàn bộ thông tin giá để phục vụ truy vấn báo cáo.
- **C.** Vì `ChiTietHoaDon` không lưu `IdLoThuoc` nên không có cách nào truy vết lại lô hàng FEFO đã xuất bán khi tính giá vốn hàng bán trong báo cáo tổng hợp `BC01`.
- **D.** Vì lưu hai cột `decimal` này giúp giảm dung lượng bảng `dbo.ChiTietHoaDon` xuống nhỏ hơn so với chỉ lưu khóa ngoại `IdThuoc` kiểu số nguyên `INT`.

### Câu 36
Đọc đoạn tự động sinh mã phiếu xuất hủy hàng lỗi từ đổi trả trong `DichVuKho.GhiNhanHangLoiChoXuatHuy`:

```csharp
string maChuan = maPhieuDoiTra.Trim();
string maTho = $"PXH-RT-{maChuan}";
string maXuatHuy = maTho.Length <= 30 ? maTho : $"PXH-RT-{maChuan[^23..]}";
var phieuXuatHuy = new PhieuXuatHuy(
    maPhieuXuatHuy: maXuatHuy, ..., trangThai: TrangThaiChungTu.Nhap, ...);
```

Đối chiếu `01_TaoLuocDo_3NF.sql` (`MaPhieuXuatHuy NVARCHAR(30)` kèm `CONSTRAINT UQ_PhieuXuatHuy_MaPhieuXuatHuy UNIQUE`), hạn chế tinh vi nào cần phản biện ở đoạn mã trên?

- **A.** Khi `maTho.Length <= 30`, phiếu tạo ra ở trạng thái `Nhap` sẽ tự động trừ tồn kho bán lẻ lần thứ hai ngay lúc ghi nhận phiếu đổi trả hàng lỗi.
- **B.** Phép cắt lấy 23 ký tự cuối tránh lỗi tràn cột `NVARCHAR(30)` nhưng gây rủi ro va chạm ràng buộc `UNIQUE` nếu hai mã phiếu đổi trả khác tiền tố nhưng trùng 23 ký tự cuối.
- **C.** Biểu thức `maChuan[^23..]` luôn dài 24 ký tự nên cộng thêm tiền tố `"PXH-RT-"` (7 ký tự) thành 31 ký tự, chắc chắn gây lỗi cắt chuỗi trên SQL Server.
- **D.** `DichVuKho` không kiểm tra `_khoPhieuXuatHuy is null` trước khi thêm phiếu, nên luôn ném `NullReferenceException` thay vì `InvalidOperationException` khi thiếu phụ thuộc.

### Câu 37
Khi vấn đáp phản biện `W` theo Khóa 5 của `huongdanchamdiem.md`, phát biểu nào phân biệt **đúng nhất** lý do `Repository`, `MVC/Web API Controller` và `AddSingleton` **không** thay thế được 5 mẫu GoF của `PharmCare Pro`?

- **A.** Vì `Repository` và `MVC` không được phép viết bằng ngôn ngữ C#, còn `AddSingleton` chỉ hoạt động trên cơ sở dữ liệu phi quan hệ nên không áp dụng cho SQL Server.
- **B.** Đây là các mẫu kiến trúc/vòng đời DI xử lý lưu trữ, định tuyến HTTP và tuổi thọ object; chúng không thay thế đa hình của Strategy, Factory Method hay Observer.
- **C.** Vì `IKhoHoaDon` không phải interface và không hỗ trợ thay thế bằng mock trong Unit Test, trong khi `ThanhToanFacade` là lớp trừu tượng duy nhất hỗ trợ đa hình lúc chạy.
- **D.** Vì GoF chỉ gồm các mẫu làm việc với `SqlTransaction` liên bảng, nên `NhaMayXuatBaoCaoFactory` và `BoTaoChuoiVietQrBuilder` chỉ được xếp vào nhóm mẫu hạ tầng giống `Repository`.

### Câu 38
Khi hội đồng hỏi về **chi phí tổng thể** của việc áp dụng cùng lúc `Factory Method`, `Strategy`, `Observer`, `Facade` và `Builder` trong `PharmCare Pro`, câu trả lời nào thể hiện tư duy đánh đổi trưởng thành nhất?

- **A.** Áp đủ 5 mẫu không phát sinh bất kỳ chi phí nào về độ phức tạp vì ASP.NET Core DI tự động gộp tất cả interface thành một lớp thực thi duy nhất lúc biên dịch.
- **B.** Mỗi mẫu chỉ có tác dụng rút ngắn Call Stack khi debug xuống còn tối đa 2 tầng (Controller → Repository), bất kể hệ thống có phát sự kiện miền hay không.
- **C.** Tăng số lớp/interface và làm sâu Call Stack xuyên qua Facade, `DichVuKho`, `BoPhanBoFefo`, Bus tới Observer; chỉ đáng dùng tại các điểm biến thiên thật như BR14.
- **D.** Trong mọi dự án nhà thuốc kể cả quy mô nhỏ 1 file CSV không có đa vai trò hay báo cáo, việc cài đủ cả 5 mẫu GoF luôn bắt buộc để tránh vi phạm cú pháp kiểm tra của C#.

### Câu 39
Đọc đoạn khởi tạo trong `src/NhaThuoc.WebApi/Program.cs` (ngay sau `boTaoUngDung.Build()`):

```csharp
// Khởi tạo sớm 3 Observers & SSE Broadcaster để luôn lắng nghe ITrucSuKienNhaThuoc
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatTonThapObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatCanHanObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.BanHang.MauThietKe.QuanSatDashboardObserver>();
ungDung.Services.GetRequiredService<BoPhatSuKienThoiGianThuc>();
```

Vì sao `Program.cs` buộc phải gọi thủ công `GetRequiredService<...>()` dù cả 3 observer đã đăng ký `AddSingleton(... tuDongDangKy: true)` trong `CauHinhPhuThuoc.cs`, và chi phí đánh đổi của nó là gì?

- **A.** ASP.NET Core DI tạo `Singleton` kiểu lazy nên thiếu 4 dòng này sẽ lỡ sự kiện đầu tiên; đổi lại `Program.cs` phải liệt kê cứng từng observer mới khi mở rộng.
- **B.** `AddSingleton` trong ASP.NET Core không hỗ trợ tham số boolean `tuDongDangKy: true`, nên 4 dòng trên thực chất gọi lại phương thức `DangKy` lần thứ hai để kích hoạt ghi log console.
- **C.** Nếu không resolve ở `Program.cs`, `ITrucSuKienNhaThuoc` sẽ tự động chuyển vòng đời từ `Singleton` sang `Transient` khiến mỗi HTTP request tạo một bus sự kiện riêng biệt.
- **D.** 4 dòng trên nhằm mục đích hủy đăng ký các observer khỏi `ITrucSuKienNhaThuoc` ngay sau khi khởi động xong để giải phóng bộ nhớ trước khi máy chủ nhận request đầu tiên.

### Câu 40
Đọc cách `ThanhToanFacade.PhanBoVaThemDongHoaDon` xử lý nhiều dòng cùng `idThuoc` nhưng khác đơn vị quy đổi (ví dụ 1 `Hộp` + 1 `Viên`):

```csharp
int soLuongCoSo = checked(dong.SoLuong * heSo);
tongSoLuong = checked(tongSoLuong + soLuongCoSo);
if (donGiaChuan.HasValue) { coDonGiaTuyChinh = true; tongDoanhThu += dong.SoLuong * donGiaChuan.Value; }
else tongDoanhThu += soLuongCoSo * thuoc.GiaNiemYet;
// ...
decimal donGiaCoSoHieuLuc = coDonGiaTuyChinh
    ? Math.Round(tongDoanhThu / tongSoLuong, 2, MidpointRounding.AwayFromZero)
    : thuoc.GiaNiemYet;
```

Đánh đổi nghiệp vụ & kế toán **có thật** của phép gom nhóm tính đơn giá bình quân gia quyền này là gì?

- **A.** Gom gọn dòng `ChiTietHoaDon` và trừ kho FEFO 1 lần/thuốc, đổi lại mất dấu đơn vị bán gốc (`Hộp`/`Viên`) và có thể lệch làm tròn lẻ vài đồng so với tổng ban đầu.
- **B.** Làm mất hoàn toàn khả năng phát hiện tràn số nguyên `int` vì từ khóa `checked` chỉ có tác dụng trong phương thức `public`, không kiểm tra bên trong hàm `private`.
- **C.** Bắt buộc `BoPhanBoFefo` phải xuất riêng từng lô khác nhau cho mỗi dòng quy đổi, dẫn tới nhân đôi số lần gọi `_dichVuKho.PhanBoVaTruKhoFefo` khi khách mua 1 `Hộp` và 1 `Viên`.
- **D.** Dùng `MidpointRounding.AwayFromZero` khiến `donGiaCoSoHieuLuc` luôn bị cắt cụt phần thập phân về số nguyên đồng trước khi truyền vào `hoaDon.ThemDongChiTiet`.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | Constructor 11 tham số của `ThanhToanFacade` gom toàn bộ luồng bán/hủy vào 1 cửa giao dịch ACID nhưng tạo mùi God-coordinator (nhiều phụ thuộc, dựng test fixture cồng kềnh). A sai vì vẫn cần `IDonViCongViec`; C sai vì `BanHang` và `KhoThuoc` chỉ nối qua `DungChung` (0 phụ thuộc vòng); D sai vì `ThanhToanFacade` được đăng ký `Scoped` trong `CauHinhPhuThuoc.cs`. |
| 2 | **D** | `BoChonChienLuocGiamGia` là `public sealed class` không có interface và các hàm không `virtual`, nên Moq không mock trực tiếp được mà phải khởi tạo thật với danh sách `IChienLuocGiamGiaStrategy`. A sai vì DI đăng ký class cụ thể bình thường; B sai vì `IKhoKhuyenMai?` cho phép `null`; C sai vì OCP vẫn mở qua danh sách Strategy. |
| 3 | **A** | Để optional `= null` giúp tương thích ngược khi test truyền 8 tham số, nhưng nếu nơi lắp ráp bỏ sót `IKhoPhieuDoiTra`, hàm `DamBaoKhongCoPhieuDoiTraHieuLuc` return sớm và âm thầm bỏ qua chặn BR09/BR15. B sai vì không ném `409`; C sai vì tham số nullable hợp lệ với `<Nullable>enable</Nullable>`; D sai vì chỉ thoát khỏi helper chứ vẫn đi tới `XacNhanGiaoDich()`. |
| 4 | **C** | `BoChonChienLuocGiamGia` dùng `TryAdd` và ném `NgoaiLeDuLieuKhongHopLe` (`400`) khi trùng mã, còn `NhaMayXuatBaoCaoFactory` dùng indexer `_soDangKy[maChuanHoa] = ...` nên tiện thay thế nhưng có rủi ro âm thầm ghi đè. A, B, D đảo ngược hành vi giữa hai lớp hoặc gán sai mã lỗi/cơ chế khóa. |
| 5 | **A** | Nạp lại `KhuyenMai` trong cùng `_donViCongViec` và khởi tạo lại `GiamGiaKhuyenMaiStrategy` giúp tránh dữ liệu cũ (TOCTOU) giữa lúc chọn ngoài giao dịch và lúc tăng lượt trong giao dịch ACID. B sai vì `BoChonChienLuocGiamGia` tách `KM:` bình thường; C sai vì đây là class, không phải struct; D sai vì ngay dòng sau vẫn gọi `KiemTraDieuKienKhuyenMaiTrongGiaoDich`. |
| 6 | **D** | Nếu ai quên đăng ký `KhongGiamGiaStrategy`, mọi hóa đơn bỏ trống mã sẽ âm thầm lấy `_danhSachChienLuoc[0]` (ví dụ `GiamGiaDonLonStrategy` hoặc `GiamGiaHangThanhVienStrategy`) thay vì báo lỗi cấu hình. A sai vì constructor đã chặn `sapXep.Count == 0`; B sai vì luôn tìm `KhongGiamGiaStrategy` trước; C sai vì từ điển dùng `StringComparer.OrdinalIgnoreCase`. |
| 7 | **C** | `ThanhToanFacade` tự sở hữu vòng đời giao dịch nên phát sự kiện sau `XacNhanGiaoDich()` là đủ; `DichVuKho` được gọi bên trong giao dịch của caller nên phải dùng `IDangKySauCommit` để trì hoãn tới sau Commit. B sai vì `HoanTacGiaoDich` gọi `_cacHanhDongSauCommit.Clear()`; A sai vì không giữ tham chiếu `IDonViCongViec`; D sai vì mock không cài `IDangKySauCommit` khiến `DichVuKho` phát ngay trước Commit. |
| 8 | **D** | Facade chỉ đáng giá khi điều phối nhiều bước trong 1 giao dịch ACID chung DB; với truy vấn đọc đơn giản hoặc khi tách Bán hàng và Kho thành 2 CSDL riêng không chia sẻ `SqlTransaction` thì không nên ép qua `ThanhToanFacade`. A sai vì Facade vẫn dùng `BoChonChienLuocGiamGia` mở OCP; C sai vì gọi rời từ Controller phá tính nguyên tử; B sai vì `ThanhToanFacade` không quản lý `NhaMayXuatBaoCaoFactory`. |
| 9 | **D** | Dù có `IChienLuocGiamGiaStrategy`, các nhánh `POINTS:`, `MANUAL` và `DonGiaGhiDe` vẫn xử lý bằng `if/else` ngay trong `BoApDungGiamGiaThanhToan`, làm khó mở rộng chế độ giảm giá đặc thù mới mà không sửa lớp này. A sai vì `NgoaiLeQuyTacNghiepVu` ánh xạ `422`; B sai vì `ApDungGiamGiaThuCong` vẫn kiểm tra vai trò và ném `403`; C sai vì `coChienLuocGiamGia` loại trừ `HoaDon.MaChienLuocGiamGiaMacDinh`. |
| 10 | **A** | Default interface members bảo toàn OCP cho các strategy cũ không cần biết tới chi tiết thuốc/CTKM, nhưng kéo kiểu thực thể `KhuyenMai` (đặc thù BR14) vào interface Strategy dùng chung. B sai vì `Ma` và `TenHienThi` không có body mặc định; C sai vì lớp mới vẫn override được; D sai vì `GiamGiaDonLonStrategy` không cần nhận từ điển thuốc trong constructor. |
| 11 | **C** | Trong C#, default interface member không thể truy cập qua biến kiểu class cụ thể nếu class đó chưa khai báo lại member; phải dùng biến kiểu `IChienLuocGiamGiaStrategy`. A sai vì lỗi ngay lúc biên dịch chứ không phải runtime; B sai vì giá trị mặc định là `false`; D sai vì không liên quan tới `InternalsVisibleTo`. |
| 12 | **C** | Khi gọi `TinhGiamGia` trên hóa đơn đã có dòng hàng, `GiamGiaKhuyenMaiStrategy` bỏ qua lọc theo `banDoThuoc` và tính trên toàn bộ `hoaDon.TamTinh` (kể cả thuốc kê đơn Rx hoặc thuốc ngoài phạm vi `TheoThuoc`). A, B sai theo đúng đoạn code; D sai vì lớp không truy cập `IKhoThuoc`. |
| 13 | **B** | `BoTaoChuoiVietQrBuilder` chỉ có các phương thức `static` nhận 7 tham số và trả thẳng `KetQuaChuoiVietQr`, thiếu đối tượng builder tích lũy trạng thái, fluent API hay `Director` đa hình như GoF Builder cổ điển. A sai vì `partial` chỉ phục vụ `[GeneratedRegex]`; C, D đều nêu sai bản chất mẫu Builder. |
| 14 | **D** | Năm tham số `string`/`string?` đứng cạnh nhau dễ bị đảo vị trí lúc gọi (nhất là `tenNganHang`, `tenChuTaiKhoan`, `tienToNoiDung`, `maHoaDon`) mà trình biên dịch không phát hiện lỗi kiểu. B sai vì `[GeneratedRegex]` biên dịch tốt; C sai vì `soTien` vẫn là `decimal`; A sai vì lớp `static` không cần đăng ký `AddScoped`. |
| 15 | **C** | Code kiểm tra không rỗng cho `tenNganHang` và `tenChuTaiKhoan` nhưng không ghi hai giá trị này vào chuỗi TLV `chuoiQr` (chỉ đưa vào record trả về); `Math.Round(10000.4m, 0, AwayFromZero)` làm tròn thành `10000`. A sai vì không có thẻ TLV `59`/`60`; B sai vì `maBinNganHang` có trong thẻ `38` và thẻ `54` là số nguyên; D sai vì `if (soTienLamTron <= 0)` chặn cả `0.4m`. |
| 16 | **B** | Chuẩn hóa ASCII không dấu và giới hạn 50 ký tự giúp tương thích ngân hàng và tính CRC-16 ổn định, nhưng đánh đổi bằng việc làm mất ký tự đặc biệt (`/`, `#`), dấu tiếng Việt và có nguy cơ cắt cụt cuối mã hóa đơn dài. A sai vì bỏ dấu và CRC-16 luôn 4 hex; C sai vì chỉ thay `đ`/`Đ`; D sai vì đã có `if (chuanHoa.Length > DoDaiNoiDungToiDa)` trước khi cắt. |
| 17 | **A** | Sinh mã VietQR offline loại bỏ phụ thuộc mạng/bên thứ ba, nhưng giới hạn thực tế là hệ thống không có webhook tự xác nhận tiền về nên thu ngân vẫn phải đối soát giao dịch thủ công. B sai vì cấu hình nằm trong `appsettings.json`; C sai vì `[GeneratedRegex]` sinh lúc compile; D sai vì `TaoQrDong` không tạo hóa đơn trong DB. |
| 18 | **C** | `DangKy(Func<IBoXuatBaoCao>)` phải gọi `boTao()` ngay để lấy metadata (`MaDinhDang`, `TenHienThi`, `PhanMoRongTep`), dẫn tới tạo dư 1 thực thể bỏ đi và rủi ro side-effect sớm nếu constructor nặng. A sai vì `TaoBoXuat` gọi lại `boTao()`; B sai vì không xuất tệp lúc đăng ký; D sai vì hoàn toàn đồng bộ. |
| 19 | **A** | Factory chuẩn hóa mã bằng `Trim().ToUpperInvariant()` rồi gán qua indexer `_soDangKy[maChuanHoa] = ...`, nên đăng ký `"excel"` sẽ âm thầm ghi đè `"EXCEL"` mà không báo lỗi trùng. B sai vì đã chuyển chữ hoa và dùng `OrdinalIgnoreCase`; C sai vì không ném `422`; D sai vì `lock` không hoàn tác phép ghi đè. |
| 20 | **C** | `DangKy(IBoXuatBaoCao)` bọc closure `() => boXuat` bên trong factory `Singleton`, nên mọi bộ xuất như `BoXuatCsv` được dùng lại xuyên suốt giữa các luồng và bắt buộc stateless/thread-safe. B sai vì truyền trực tiếp instance; A sai vì `MemoryStream` dùng chung sẽ hỏng dữ liệu giữa 2 request; D sai vì xuất báo cáo nhận DTO, không giữ `IDonViCongViec`. |
| 21 | **D** | `boTao()` trả về `null` là lỗi cấu hình/lập trình nội bộ phía server, nhưng factory lại ném `NgoaiLeDuLieuKhongHopLe` nên `BoXuLyNgoaiLeNghiepVuMiddleware` trả `400 Bad Request` gây hiểu nhầm lỗi client. A sai vì middleware phân tách `400/403/409/422/500`; C sai vì `NgoaiLeQuyTacNghiepVu` là `422`, không phải `403`; B sai vì `string.IsNullOrWhiteSpace` an toàn với `null`. |
| 22 | **B** | Lấy delegate `boTao` ra khỏi `lock` trước khi thực thi giúp tránh nghẽn luồng và tránh deadlock nếu `boTao` truy ngược `HoTro`/`DangKy`, nhưng đánh đổi là nếu luồng khác ghi đè key ngay sau khi nhả khóa thì request này vẫn gọi delegate cũ vừa lấy. A sai vì giúp chạy song song tốt hơn; C sai vì không xóa `_soDangKy`; D sai vì dùng bản `boTao` chụp lúc giữ khóa. |
| 23 | **A** | Không `sealed` + `virtual TaoBoXuat` hỗ trợ kế thừa/mocking riêng hàm tạo, nhưng `HoTro` và `LayCacDinhDangHoTro` không `virtual` khiến không thể mock trọn vẹn factory như khi tách interface `INhaMayXuatBaoCaoFactory`. B sai vì `virtual` dùng `override`; C sai vì vẫn nạp qua constructor; D sai vì không cản trở đăng ký `Singleton`. |
| 24 | **B** | `BoChonChienLuocGiamGia` đăng ký `Scoped` dù 2 phụ thuộc hiện tại là `Singleton` — cái giá là dựng lại `Dictionary` mỗi request, nhưng lợi thế là sẵn sàng mở rộng Strategy phụ thuộc dịch vụ `Scoped` sau này mà không vướng captive dependency. A sai vì `Scoped` phụ thuộc `Singleton` hoàn toàn hợp lệ; C sai vì Strategy không giữ `SqlConnection`; D sai vì không có `static List` gây xung đột. |
| 25 | **D** | Forward cả `IDichVuKho` và `IDichVuTruyVanKho` về cùng `DichVuKho` đã đăng ký giúp giữ chuẩn ISP (chỉ lộ đúng quyền đọc/ghi) mà vẫn đảm bảo 1 instance duy nhất mỗi request; nếu viết riêng `AddScoped<I..., DichVuKho>()` sẽ sinh 2 instance khác nhau. A sai vì `ThanhToanFacade` có gọi `IDichVuKho.PhanBoVaTruKhoFefo`; B sai vì lambda trỏ tới kiểu cụ thể `DichVuKho`; C sai vì đó là hiểu sai phổ biến về DI container. |
| 26 | **A** | Vì duyệt `banChup` ngoài `lock`, một observer vừa bị luồng khác gọi `HuyDangKy` vẫn có thể bị gọi `XuLy` thêm một lần nữa (stale snapshot). B sai vì đó chính là lý do chụp `ToArray()` để tránh lỗi sửa đổi `List` khi đang duyệt; C sai vì nhả `lock` trước `foreach` cho phép chạy song song; D sai vì `ToArray()` không xóa đăng ký. |
| 27 | **C** | `_danhSachDangKy` là `Dictionary<Type, List<object>>` giữ strong reference, nên trên bus `Singleton`, mọi consumer ngắn hạn quên `HuyDangKy`/`Dispose` sẽ bị rò rỉ bộ nhớ và vẫn nhận sự kiện. A sai vì không dùng `WeakReference`; B sai vì DI không theo dõi đối tượng đăng ký thủ công; D sai vì không có giới hạn 50 phần tử. |
| 28 | **B** | Cô lập lỗi trong `catch` bảo vệ luồng chính đã Commit và các observer còn lại, nhưng chỉ ghi `Trace.TraceError` không kèm giám sát/alerting/retry có nguy cơ nuốt lỗi âm thầm (silent failure). A sai vì sự kiện phát sau Commit và lỗi bị bắt lại; C sai vì middleware không bắt lỗi đã bị nuốt trong `catch`; D sai vì `foreach` vẫn tiếp tục chạy các observer sau. |
| 29 | **D** | Cập nhật state đã nằm trong `lock`, nhưng việc gọi `ChiSoThayDoi?.Invoke(banChup)` sau khi thoát `lock` tạo race về thứ tự phát thông báo: luồng 2 có thể gọi `Invoke` xong trước luồng 1, làm UI thấy snapshot cũ đè snapshot mới. A sai vì state được bảo vệ trong `lock`; C sai vì `?.Invoke` chạy đồng bộ; B sai vì `TaoBanChupKhongKhoa()` đã gọi `Reverse().ToList().AsReadOnly()`. |
| 30 | **B** | Ở thời điểm `if (daXacNhan)`, `_giaoDich.Commit()` đã hoàn tất vĩnh viễn; một ngoại lệ không bắt trong `hanhDong()` đầu sẽ cắt ngang vòng lặp làm action sau không chạy và đẩy lỗi lên caller dù dữ liệu đã lưu. A sai vì đã Commit và Dispose `_giaoDich`; C sai vì ngoài khối `try/catch`; D sai vì middleware không tự động retry request. |
| 31 | **C** | `Dictionary<Type, List<object>>` chỉ tra cứu đúng kiểu `typeof(TSuKien)` (không dispatch đa hình theo lớp/interface cha), phải chạy `OfType` mỗi lần phát và sẽ boxing nếu có sự kiện là `struct`. A sai vì `QuanSatDashboardObserver` đang lắng nghe 4 kiểu sự kiện khác nhau bình thường; B sai vì `Contains` so sánh `object` bình thường; D sai vì khi `danhSach.Count == 0` code gọi `_danhSachDangKy.Remove(loaiSuKien)`. |
| 32 | **D** | Nếu mock `IDonViCongViec` không cài thêm `IDangKySauCommit`, phép kiểm tra `is IDangKySauCommit` trả `false` và `DichVuKho` rơi vào nhánh `else`, phát sự kiện ngay lập tức dù `DangCoGiaoDich == true`. A, B, C không đúng với cấu trúc 8 dòng đã trích. |
| 33 | **B** | `InternalsVisibleTo("NhaThuoc.HaTang")` giúp giấu 3 hàm `internal` (`GanIdPhieuNhap`, `GanIdPhieuXuatHuy`, `DanhDauHuyDoPhieuNhap`) khỏi TV1/`WebApi`, nhưng đánh đổi bằng việc gắn kết ngầm tầng `HaTang` với chi tiết nội bộ của `KhoThuoc`. A sai vì chỉ mở chiều `KhoThuoc` → `HaTang`; C sai vì không cấp cho `BanHang`; D sai vì áp dụng cho cả method instance như `LoThuoc.DanhDauHuyDoPhieuNhap`. |
| 34 | **D** | Theo Rubric `huongdanchamdiem.md` (Phần V — Đánh đổi W), tách 3-Layer + DTO chấp nhận thêm tệp/mapping để đổi lấy test cô lập không cần DB, không nhân bản quy tắc BR01–BR15 khi đổi UI và cưỡng chế RBAC/DIP ở tầng BLL. A, B, C đều nêu các nhận định sai thực tế (số tệp tăng chứ không giảm; vẫn cần `IDonViCongViec`; không nhanh hơn 5 lần nhờ cache). |
| 35 | **A** | Lưu cứng snapshot `DonGiaBanLichSu` và `GiaVonLichSu` là chủ ý bảo toàn lịch sử tài chính (BR08); nếu chuẩn hóa tuyệt đối bằng `JOIN` tới giá hiện hành sẽ làm sai lệch báo cáo hóa đơn cũ mỗi khi đổi giá bán hoặc giá nhập lô mới. B sai vì vẫn có FK; C sai vì `ChiTietHoaDon` có `IdLoThuoc`; D sai vì thêm 2 cột `decimal` làm bản ghi lớn hơn. |
| 36 | **B** | Cách cắt `maChuan[^23..]` giữ độ dài `7 + 23 = 30` vừa khít `NVARCHAR(30)` nhưng đánh đổi nguy cơ đụng độ ràng buộc `UQ_PhieuXuatHuy_MaPhieuXuatHuy` nếu hai mã phiếu đổi trả khác tiền tố nhưng trùng 23 ký tự cuối. A sai vì trạng thái `Nhap` của `PXH-RT-` không trừ tồn lần 2; C sai vì `7 + 23 = 30` (không phải 31); D sai vì trong `DichVuKho.cs` có `if (_khoPhieuXuatHuy is null) throw new InvalidOperationException(...)`. |
| 37 | **B** | `Repository` tách truy cập dữ liệu, `MVC`/Web API tách điều phối HTTP, `AddSingleton` là vòng đời DI; chúng không thay thế các mẫu GoF giải quyết biến thiên hành vi/tạo lập/thông báo (`Strategy`, `Factory Method`, `Observer`, `Facade`, `Builder`). A, C, D đều nêu sai về C#, `IKhoHoaDon` hay bản chất GoF. |
| 38 | **C** | Đánh đổi trung thực nhất của việc áp đủ 5 mẫu GoF là số tệp/interface tăng và Call Stack sâu hơn khi debug (từ Controller xuyên qua Facade, `DichVuKho`, `BoPhanBoFefo`, Bus tới Observer), nên chỉ xứng đáng ở các điểm biến thiên thật như BR14, báo cáo và cảnh báo. A, B, D đều là phát biểu cực đoan/sai lệch so với kiến trúc thật. |
| 39 | **A** | ASP.NET Core DI khởi tạo `Singleton` theo cơ chế lazy (lúc được resolve lần đầu), nên `Program.cs` phải chủ động gọi `GetRequiredService` cho 3 observer + `BoPhatSuKienThoiGianThuc` để không bỏ lỡ sự kiện đầu; đánh đổi là phải cập nhật thủ công mỗi khi thêm observer mới. B, C, D đều mô tả sai cơ chế DI. |
| 40 | **A** | Gom nhiều dòng cùng `idThuoc` (khác đơn vị `Hộp`/`Viên`) rồi tính `donGiaCoSoHieuLuc` bình quân gia quyền giúp gọn dòng `ChiTietHoaDon` và chỉ phân bổ FEFO 1 lần cho mỗi thuốc, nhưng đánh đổi bằng việc mất dấu đơn vị bán gốc và có thể lệch làm tròn lẻ vài đồng so với `tongDoanhThu`. B sai vì `checked` hoạt động cả trong hàm `private`; C sai vì chỉ gọi `PhanBoVaTruKhoFefo` 1 lần/thuốc; D sai vì làm tròn `2` chữ số thập phân chứ không cắt về số nguyên. |

</details>
