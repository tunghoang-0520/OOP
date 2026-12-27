# Đề 03 (Level 3) — Nhiễu loạn `Δ`, RBAC, ACID & Middleware (`PharmCare Pro`)

> **Ánh xạ Checklist:** `Tiêu chí 2.2, 3.1, 3.2, 3.3, 4.1, 4.2, 4.5`
>
> **Học phần:** MI4090 — Lập trình hướng đối tượng (Nhóm 6 — `PharmCare Pro`) · **Phạm vi:** kiểm tra năng lực suy luận biến đổi nhiễu loạn `Δ`, RBAC động (`KiemTraVaiTro`, `BoLocMaTranPhanQuyenFilter`, `DichVuMaTranPhanQuyen`, `BoCungCapMaTranPhanQuyen`), băm mật khẩu `BoBamMatKhauPbkdf2`, giao dịch ACID (`DonViCongViecSql`, `TroGiupKhoSql`, `IDangKySauCommit`), lược đồ 3NF (`01_TaoLuocDo_3NF.sql`, `03_BoSungQuyDoiDonViVaDinhMuc.sql`) và ánh xạ JSON/HTTP (`BoXuLyNgoaiLeNghiepVuMiddleware`, `Program.cs`).
>
> **Quy ước phân công chính thức:** TV1 = `NhaThuoc.BanHang` (Lâm Quý Đô), TV2 = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng).

---

## Phần 1 — Nhiễu loạn `Δ` RBAC động, `KiemTraVaiTro` & `BoLocMaTranPhanQuyenFilter` (Câu 1–8)

### Câu 1

Giả sử Quản trị viên cập nhật ma trận phân quyền động cấp `"Toàn quyền"` chức năng `"disposals"` cho `ThuKho`, sau đó `ThuKho` gửi `POST /api/xuat-huy/5/duyet` gọi `DichVuXuatHuy.DuyetPhieuXuatHuy(5)`. Dựa vào đoạn mã `KiemTraVaiTro.YeuCauVaiTro` dưới đây, kết quả chính xác là gì?

```csharp
bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
bool duocPhep = chiQuanTriVien
    ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien
    : (vaiTroDong is not null
        ? vaiTroDong.Contains(nguCanh.VaiTro!.Value)
        : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value));
```

- **A.** `BoLocMaTranPhanQuyenFilter` cho qua, `DuyetPhieuXuatHuy` duyệt thành công vì `CacVaiTroChucNangDong.Value` đã chứa vai trò `ThuKho`.
- **B.** `BoLocMaTranPhanQuyenFilter` cho qua, `DuyetPhieuXuatHuy` ném `NgoaiLeKhongCoQuyenTruyCap` (`403`) yêu cầu `QuanTriVien`.
- **C.** `BoLocMaTranPhanQuyenFilter` chặn trước với `NgoaiLeKhongCoQuyenTruyCap` (`403`) vì `XuatHuyController.Duyet` bật `ChiDoc = true`.
- **D.** `DuyetPhieuXuatHuy` ném `NgoaiLeQuyTacNghiepVu` (`422`) do `PhieuXuatHuy.DuyetPhieu` kiểm tra `IdNguoiDuyet` trước khi qua `KiemTraVaiTro`.

### Câu 2

Nếu một bài kiểm thử hoặc tầng tích hợp vượt qua lớp UI và `BoLocMaTranPhanQuyenFilter` để gọi thẳng `DichVuXuatHuy.TaoPhieuXuatHuyTam(phieu)` bằng ngữ cảnh `INguoiDungHienTai` mang vai trò `DuocSi`, hành vi thực tế của `KiemTraVaiTro.YeuCauVaiTro` là gì?

- **A.** Ném `NgoaiLeDuLieuKhongHopLe` (`400`) do luồng hiện tại chưa gọi `BatDauPhamViChucNangDong` để nạp danh sách vai trò động.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` (`422`) vì `CacVaiTroChucNangDong.Value` đang là `null` nên dịch vụ từ chối thao tác ghi.
- **C.** Bỏ qua kiểm tra vai trò và chỉ kiểm tra `YeuCauDaDangNhap` vì không có `ChucNangPhanQuyenAttribute` ở tầng WebApi.
- **D.** Dùng danh sách tĩnh `{ QuanTriVien, ThuKho }` do `vaiTroDong` là `null` và ném `NgoaiLeKhongCoQuyenTruyCap` (`403`).

### Câu 3

Xét phương thức `KiemTraVaiTro.YeuCauDaDangNhap` dưới đây. Trong tình huống nhiễu loạn `Δ` một stub kiểm thử gán `DaDangNhap = true`, `IdNguoiDung = 0`, `VaiTro = VaiTroNguoiDung.ThuKho`, điều gì xảy ra?

```csharp
if (!nguCanh.DaDangNhap
    || nguCanh.IdNguoiDung is null or <= 0
    || nguCanh.VaiTro is null
    || !Enum.IsDefined(typeof(VaiTroNguoiDung), nguCanh.VaiTro.Value))
{
    throw new NgoaiLeKhongCoQuyenTruyCap(
        Array.Empty<VaiTroNguoiDung>(),
        null,
        "Phiên làm việc chưa đăng nhập. Vui lòng đăng nhập trước khi thao tác.");
}
```

- **A.** Ném `NgoaiLeKhongCoQuyenTruyCap` với `CacVaiTroYeuCau` rỗng và `VaiTroThucTe = null`, ánh xạ sang HTTP `403`.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` với mã `VALIDATION_ERROR`, ánh xạ sang HTTP `400` vì `IdNguoiDung <= 0`.
- **C.** Ném `NgoaiLeKhongCoQuyenTruyCap` với `VaiTroThucTe = ThuKho`, ánh xạ sang HTTP `401` qua `BoXuLyNgoaiLeNghiepVuMiddleware`.
- **D.** Vượt qua `YeuCauDaDangNhap` nhưng thất bại tại `YeuCauIdNguoiDungHienTai` với `ArgumentOutOfRangeException` (`500`).

### Câu 4

Quan sát cách quản lý phạm vi `AsyncLocal` trong `KiemTraVaiTro.TayCamPhamViDong`. Giả sử phạm vi ngoài `S1` mở cho `{ DuocSi }`, bên trong mở tiếp phạm vi `S2` cho `{ ThuKho }`, rồi gọi `s2.Dispose()` hai lần trước khi thoát `S1`. Trạng thái `CacVaiTroChucNangDong.Value` sẽ ra sao?

```csharp
public void Dispose()
{
    if (_daGiaiPhong) return;
    _daGiaiPhong = true;
    CacVaiTroChucNangDong.Value = _truocDo;
}
```

- **A.** Lần gọi `s2.Dispose()` thứ hai ghi đè ngược `CacVaiTroChucNangDong.Value` về `null`, vô hiệu hóa luôn phạm vi `S1`.
- **B.** Lần gọi `s2.Dispose()` thứ nhất đặt thẳng `Value = null` thay vì khôi phục `_truocDo`, làm rơi quyền `{ DuocSi }`.
- **C.** Lần gọi thứ nhất khôi phục `_truocDo` là `{ DuocSi }`, còn lần gọi thứ hai thoát sớm nhờ cờ `_daGiaiPhong`.
- **D.** Lần gọi thứ hai ném `ObjectDisposedException` nên luồng xử lý bên trong `BoLocMaTranPhanQuyenFilter` trả HTTP `500`.

### Câu 5

Trong `XuatHuyController.cs`, lớp được gắn `[ChucNangPhanQuyen("disposals")]`, riêng action `POST api/xuat-huy/kiem-ke/danh-gia` được gắn `[ChucNangPhanQuyen("disposals", ChiDoc = true)]`. Nếu Quản trị viên hạ quyền `ThuKho` ở chức năng `"disposals"` xuống `"Xem"`, kết quả khi `ThuKho` gọi endpoint đánh giá kiểm kê này là gì?

```csharp
private IReadOnlyList<VaiTroNguoiDung> XacDinhVaiTroChoYeuCau(string maChucNang, string phuongThucHttp, bool chiDoc)
{
    if (chiDoc || !LaPhuongThucGhi(phuongThucHttp))
    {
        return _cungCapMaTranPhanQuyen.LayCacVaiTroDuocPhep(maChucNang);
    }
    ...
}
```

- **A.** Được phép qua `BoLocMaTranPhanQuyenFilter` vì `.LastOrDefault()` chọn thuộc tính `ChiDoc = true` nên chỉ cần quyền khác rỗng.
- **B.** Bị chặn với HTTP `403` vì `POST` nằm trong `LaPhuongThucGhi`, buộc hàm phải lọc các vai trò có chuỗi `"Toàn quyền"`.
- **C.** Bị chặn với HTTP `403` vì `.FirstOrDefault()` ưu tiên thuộc tính `[ChucNangPhanQuyen("disposals")]` ở mức lớp trước mức phương thức.
- **D.** Bị chặn với HTTP `405` do `ChiDoc = true` chỉ tương thích với phương thức `GET`, còn `POST` bị từ chối ở bước định tuyến.

### Câu 6

Xét đoạn mã đầu phương thức `BoLocMaTranPhanQuyenFilter.OnActionExecutionAsync` dưới đây. Vì sao khi `!_nguoiDungHienTai.DaDangNhap`, bộ lọc gọi `await tiepTheo()` thay vì tự ném `NgoaiLeKhongCoQuyenTruyCap`?

```csharp
if (!_nguoiDungHienTai.DaDangNhap || _nguoiDungHienTai.VaiTro is null)
{
    await tiepTheo();
    return;
}
```

- **A.** Để `BoLocMaTranPhanQuyenFilter` ghi cookie đăng nhập tạm thời với vai trò `DuocSi` cho các request `GET` không mang phiên.
- **B.** Để chuyển request sang `BoXuLyNgoaiLeNghiepVuMiddleware` nhằm trả mã `401 UNAUTHENTICATED` từ nhánh `switch` riêng.
- **C.** Để `DichVuMaTranPhanQuyen` tự đồng bộ lại `ClaimsPrincipal` từ `ICungCapMaTranPhanQuyen` trước khi chạy action controller.
- **D.** Để bỏ qua endpoint công khai hoặc nhường `[Authorize]` trả `401` / tầng Service tự gọi `YeuCauDaDangNhap`.

### Câu 7

Kịch bản nhiễu loạn `Δ` phân tách nhiệm vụ: Quản trị viên (`IdNguoiDung = 1`) tự lập một phiếu xuất hủy nháp (`IdNguoiLap = 1`) ở trạng thái `Nhap`, sau đó tự gọi `POST /api/xuat-huy/9/duyet`. Dựa trên `DichVuXuatHuy.DuyetPhieuXuatHuy` và `PhieuXuatHuy.DuyetPhieu`, mã HTTP và ngoại lệ trả về là gì?

```csharp
// Kiem tra trong PhieuXuatHuy.DuyetPhieu
if (idNguoiDuyet == IdNguoiLap)
{
    throw new NgoaiLeQuyTacNghiepVu("Người lập phiếu xuất hủy không được tự duyệt phiếu của chính mình (BR04).");
}
```

- **A.** HTTP `403`, `NgoaiLeKhongCoQuyenTruyCap` (`UNAUTHORIZED_ACCESS`) vì `KiemTraVaiTro` phát hiện trùng `IdNguoiLap`.
- **B.** HTTP `422`, `NgoaiLeQuyTacNghiepVu` (`BUSINESS_RULE_VIOLATION`) sau khi qua chốt `chiQuanTriVien` ở `KiemTraVaiTro`.
- **C.** HTTP `400`, `NgoaiLeDuLieuKhongHopLe` (`VALIDATION_ERROR`) vì `idNguoiDuyet` trùng với giá trị mặc định của phiếu.
- **D.** HTTP `409`, `NgoaiLeChuyenTrangThaiKhongHopLe` (`INVALID_STATE_TRANSITION`) do phiếu vẫn đang ở trạng thái `Nhap`.

### Câu 8

Phát biểu nào sau đây là **SAI duy nhất** về luồng phối hợp giữa `BoLocMaTranPhanQuyenFilter` và `KiemTraVaiTro` trong `PharmCare Pro`?

- **A.** `BoLocMaTranPhanQuyenFilter` bọc `await tiepTheo()` trong khối `using (KiemTraVaiTro.BatDauPhamViChucNangDong(...))` để tự dọn `AsyncLocal`.
- **B.** Với phương thức ghi (`POST`/`PUT`/`PATCH`/`DELETE`) không gắn `ChiDoc = true`, bộ lọc chỉ chấp nhận vai trò có quyền `"Toàn quyền"`.
- **C.** Khi một hàm Service truyền `params VaiTroNguoiDung[]` gồm `{ QuanTriVien, ThuKho }`, nhánh `chiQuanTriVien` vẫn bỏ qua `AsyncLocal`.
- **D.** Nếu `maChucNang` không tìm thấy trong `_cungCapMaTranPhanQuyen.HienTai`, bộ lọc rơi về `LayCacVaiTroDuocPhep(maChucNang)` rồi trả mảng rỗng.

---

## Phần 2 — `DichVuMaTranPhanQuyen`, `KhoaQuanTriVien` & `BoCungCapMaTranPhanQuyen` (Câu 9–14)

### Câu 9

Trong `DichVuMaTranPhanQuyen.DanhSachMacDinh`, đúng những chức năng nào có `KhoaQuanTriVien: true`? Và nếu Quản trị viên gửi `PUT /api/phan-quyen` hạ quyền `QuanTriVien` của một chức năng đó xuống `"Xem"`, phản hồi nhận được là gì?

```csharp
if (macDinh.KhoaQuanTriVien && !string.Equals(quyenQuanTri, "Toàn quyền", StringComparison.Ordinal))
{
    throw new NgoaiLeDuLieuKhongHopLe(
        $"Không thể thu hồi hoặc hạ quyền Quản trị viên (Admin) đối với chức năng '{macDinh.TenChucNang}'. Bắt buộc giữ 'Toàn quyền'.");
}
```

- **A.** `users`, `permissions`, `disposals`; ném `NgoaiLeKhongCoQuyenTruyCap` trả HTTP `403`.
- **B.** `users`, `permissions`, `profile`; ném `NgoaiLeQuyTacNghiepVu` trả HTTP `422`.
- **C.** `permissions` và `reports-profit`; ném `NgoaiLeChuyenTrangThaiKhongHopLe` trả HTTP `422`.
- **D.** `users` và `permissions`; ném `NgoaiLeDuLieuKhongHopLe` trả HTTP `400`.

### Câu 10

Quan sát `BoCungCapMaTranPhanQuyen.TaoDanhSachBanDau` khi khởi động lại API sau một nhiễu loạn `Δ` sửa trực tiếp bảng `dbo.MaTranPhanQuyen` bằng SQL. Nếu dòng `users` (`KhoaQuanTriVien = true`) bị sửa thành `QuyenQuanTriVien = NULL` ở trường hợp 1, và bị sửa thành `QuyenQuanTriVien = N'Xem'` ở trường hợp 2, điều gì xảy ra?

```csharp
string? quyenQuanTri = macDinh.KhoaQuanTriVien && string.IsNullOrWhiteSpace(daLuu.QuyenQuanTriVien)
    ? macDinh.QuyenQuanTriVien
    : daLuu.QuyenQuanTriVien;
```

- **A.** Trường hợp 1 tự khôi phục `"Toàn quyền"`, còn trường hợp 2 giữ nguyên `"Xem"` vì chuỗi này không rỗng hoặc khoảng trắng.
- **B.** Cả hai trường hợp đều tự khôi phục `"Toàn quyền"` vì `TaoDanhSachBanDau` dùng cùng điều kiện so sánh với `CapNhatMaTran`.
- **C.** Trường hợp 1 ném `NgoaiLeDuLieuKhongHopLe` lúc khởi động WebApi, còn trường hợp 2 khôi phục lại giá trị từ `DanhSachMacDinh`.
- **D.** Cả hai trường hợp đều giữ nguyên dữ liệu từ SQL vì cờ `KhoaQuanTriVien` chỉ được kiểm tra tại `DichVuMaTranPhanQuyen`.

### Câu 11

Nếu client gửi `PUT /api/phan-quyen` chứa 2 mục: mục `drugs` hợp lệ và mục `suppliers` có `QuyenDuocSi = "Ghi"` (không hợp lệ), kết quả đối với kho lưu trữ `_kho` và snapshot bộ nhớ `_boCungCap` là gì?

```csharp
private static string? ChuanHoaQuyen(string? giaTri)
{
    if (string.IsNullOrWhiteSpace(giaTri)) return null;
    string daCat = giaTri.Trim();
    if (string.Equals(daCat, "Xem", StringComparison.OrdinalIgnoreCase)) return "Xem";
    if (string.Equals(daCat, "Toàn quyền", StringComparison.OrdinalIgnoreCase)) return "Toàn quyền";
    throw new NgoaiLeDuLieuKhongHopLe($"Giá trị quyền '{daCat}' không hợp lệ. Chỉ chấp nhận: để trống (không cấp quyền), 'Xem' hoặc 'Toàn quyền'.");
}
```

- **A.** Mục `drugs` được lưu xuống SQL trước khi duyệt đến `suppliers`, sau đó mới ném `NgoaiLeDuLieuKhongHopLe` (`400`) tại `ChuanHoaQuyen`.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` (`400`) trước khi ghi nên cả `_kho.LuuTatCa` lẫn `_boCungCap.CapNhat` đều chưa thực thi.
- **C.** Chuẩn hóa `"Ghi"` thành `null` để giữ an toàn quyền hạn, đồng thời lưu thành công cả `drugs` và `suppliers` vào SQL.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (`422`) tại `ChuanHoaQuyen` nhưng vẫn cập nhật `_boCungCap` cho các mục hợp lệ đứng trước.

### Câu 12

Trong `DichVuMaTranPhanQuyen.CapNhatMaTran`, nếu payload `yeuCau.CacMuc` gửi 2 phần tử trùng `MaChucNang = "batches"` (phần tử đầu đặt `QuyenDuocSi = "Toàn quyền"`, phần tử sau đặt `QuyenDuocSi = "Xem"`) và bỏ qua không gửi `"pos"`, trạng thái sau khi lưu sẽ là gì?

```csharp
banDoCapNhat[mucCapNhat.MaChucNang.Trim()] = mucCapNhat;
...
else
{
    danhSachMoi.Add(hienTai);
}
```

- **A.** Ném `NgoaiLeDuLieuKhongHopLe` do phát hiện trùng khóa `"batches"`, đồng thời đặt lại `"pos"` về `DanhSachMacDinh`.
- **B.** Giữ giá trị đầu tiên `"Toàn quyền"` cho `"batches"` vì dùng mẫu `TryAdd`, và giữ giá trị `hienTai` cho `"pos"`.
- **C.** Ghi đè theo phần tử sau cùng nên `"batches"` nhận `"Xem"`, còn `"pos"` giữ nguyên quyền hiện tại `hienTai`.
- **D.** Ghi đè theo phần tử sau cùng nên `"batches"` nhận `"Xem"`, còn `"pos"` bị xóa quyền về `null` trên cả ba vai trò.

### Câu 13

Quan sát `MaTranPhanQuyenController.cs` kết hợp với `DichVuMaTranPhanQuyen.cs`. Khi một người dùng vai trò `ThuKho` đã đăng nhập gọi `GET /api/phan-quyen` và `POST /api/phan-quyen/khoi-phuc`, kết quả lần lượt là gì?

- **A.** `GET` trả `200` (qua `YeuCauDaDangNhap`), còn `POST khoi-phuc` trả `403` do `YeuCauVaiTro(QuanTriVien)`.
- **B.** Cả `GET` lẫn `POST khoi-phuc` đều trả `403` vì lớp `MaTranPhanQuyenController` gắn `[ChucNangPhanQuyen("permissions")]` ở mức controller.
- **C.** `GET` trả `401` vì thiếu thuộc tính `[ChucNangPhanQuyen]`, còn `POST khoi-phuc` trả `403` do vi phạm vai trò `QuanTriVien`.
- **D.** `GET` trả `200` và `POST khoi-phuc` trả `422` vì `KhoiPhucMacDinh` kiểm tra `KhoaQuanTriVien` trước khi gọi `KiemTraVaiTro`.

### Câu 14

Trong `Program.cs`, sự kiện `OnValidatePrincipal` của cookie xác thực `PharmCare.Session` (`ExpireTimeSpan = 12h`) kiểm tra lại người dùng từ `IKhoNguoiDung`. Khi Quản trị viên hạ vai trò một nhân viên từ `ThuKho` xuống `DuocSi` (hoặc khóa `DangHoatDong = false`) trong khi cookie cũ vẫn còn hạn, điều gì diễn ra ở request API kế tiếp?

```csharp
IKhoNguoiDung khoNguoiDung = nguCanh.HttpContext.RequestServices.GetRequiredService<IKhoNguoiDung>();
NguoiDung? nguoiDung = khoNguoiDung.LayTheoId(idNguoiDung);
if (nguoiDung is null || !nguoiDung.DangHoatDong || nguoiDung.VaiTro != vaiTroClaim)
{
    nguCanh.RejectPrincipal();
    await nguCanh.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
```

- **A.** Cookie cũ tiếp tục có hiệu lực hết 12 giờ cho tới khi hết hạn, vì `OnValidatePrincipal` chỉ chạy lại tại endpoint đăng nhập.
- **B.** `BoNapNguoiDungHienTaiMiddleware` tự sửa claim `ClaimTypes.Role` sang `DuocSi` và tiếp tục cho request chạy qua controller.
- **C.** Hệ thống ném `NgoaiLeKhongCoQuyenTruyCap` (`403`) nhưng không xóa cookie `PharmCare.Session` của trình duyệt client.
- **D.** Principal bị từ chối, cookie bị thu hồi qua `SignOutAsync`, và nhánh `OnRedirectToLogin` trả HTTP `401 UNAUTHENTICATED`.

---

## Phần 3 — Bảo mật mật khẩu `BoBamMatKhauPbkdf2` (Câu 15–19)

### Câu 15

Dựa trên các hằng số cấu hình trong `BoBamMatKhauPbkdf2.cs`, định dạng chuỗi băm hợp lệ do `BamMatKhau(matKhauThuan)` sinh ra tuân theo quy tắc nào?

```csharp
private const string DinhDanhThuatToan = "PBKDF2-SHA256";
private const char KyTuPhanCach = '$';
private const int KichThuocMuoiByte = 16;
private const int KichThuocKhoaByte = 32;
private const int SoVongLapMacDinh = 100_000;
```

- **A.** `PBKDF2-SHA512$100000$<muoi_32_byte_base64>$<khoa_16_byte_base64>` gồm đúng 4 phần phân cách bởi dấu `$`.
- **B.** `PBKDF2-SHA256$10000$<muoi_16_byte_base64>$<khoa_32_byte_base64>` với vòng lặp lấy từ `SoVongLapToiThieu`.
- **C.** `PBKDF2-SHA256$100000$<muoi_16_byte_base64>$<khoa_32_byte_base64>` với muối ngẫu nhiên mới mỗi lần gọi.
- **D.** `PBKDF2-SHA256$1000000$<muoi_16_byte_base64>$<khoa_32_byte_base64>` với chuỗi muối dùng chung theo `MaNguoiDung`.

### Câu 16

So sánh hai tình huống liên quan đến biên số vòng lặp trong `BoBamMatKhauPbkdf2`: (1) khởi tạo `new BoBamMatKhauPbkdf2(5_000)` và (2) gọi `XacThucMatKhau` với chuỗi băm lưu trữ có phần vòng lặp là `5000` hoặc `2000000`. Hành vi chính xác là gì?

```csharp
if (!int.TryParse(cacPhan[1], System.Globalization.NumberStyles.None,
        System.Globalization.CultureInfo.InvariantCulture, out int soVongLap)
    || soVongLap < SoVongLapToiThieu
    || soVongLap > SoVongLapToiDa)
{
    return false;
}
```

- **A.** Cả (1) và (2) đều ném `NgoaiLeDuLieuKhongHopLe` để cảnh báo cấu hình vòng lặp nằm ngoài khoảng `[10_000, 1_000_000]`.
- **B.** Tình huống (1) ném `NgoaiLeDuLieuKhongHopLe` (`400`), còn tình huống (2) không ném ngoại lệ mà trả `false`.
- **C.** Tình huống (1) tự nâng `soVongLap` lên `10_000`, còn tình huống (2) ném `NgoaiLeQuyTacNghiepVu` (`422`).
- **D.** Tình huống (1) ném `ArgumentOutOfRangeException` (`500`), còn tình huống (2) vẫn băm thử khi `soVongLap = 2_000_000`.

### Câu 17

Trong `BoBamMatKhauPbkdf2.XacThucMatKhau`, nếu một nhiễu loạn `Δ` truyền vào chuỗi băm hợp lệ về mặt cấu trúc nhưng `muoi` giải mã Base64 chỉ dài `12 byte` (thay vì `16`), hoặc `khoaMongDoi` dài `24 byte`, logic thực tế diễn ra như thế nào?

```csharp
if (!ThuGiaiMaBase64(cacPhan[2], out byte[] muoi) || muoi.Length < KichThuocMuoiByte)
    return false;
if (!ThuGiaiMaBase64(cacPhan[3], out byte[] khoaMongDoi) || khoaMongDoi.Length == 0)
    return false;
byte[] khoaThucTe = Rfc2898DeriveBytes.Pbkdf2(matKhauThuan, muoi, soVongLap, HashAlgorithmName.SHA256, khoaMongDoi.Length);
return CryptographicOperations.FixedTimeEquals(khoaThucTe, khoaMongDoi);
```

- **A.** Chấp nhận muối `12 byte` vì có cơ chế đệm số `0` lên `16 byte`, nhưng từ chối `khoaMongDoi` khác `32 byte`.
- **B.** Từ chối cả muối `< 16 byte` lẫn `khoaMongDoi != 32 byte` bằng cách ném `NgoaiLeDuLieuKhongHopLe`.
- **C.** Chỉ từ chối khi `muoi.Length != 16` và ném `FormatException` nếu `cacPhan[2]` không phải Base64 chuẩn.
- **D.** Trả `false` khi `muoi.Length < 16`, nhưng dẫn xuất `khoaThucTe` theo `khoaMongDoi.Length` nếu lớn hơn `0`.

### Câu 18

Nếu một bản vá nhiễu loạn `Δ` trong `BoBamMatKhauPbkdf2` thay dòng `CryptographicOperations.FixedTimeEquals(khoaThucTe, khoaMongDoi)` bằng `Convert.ToBase64String(khoaThucTe) == cacPhan[3]`, rủi ro bảo mật trọng yếu phát sinh là gì?

- **A.** Phép so sánh chuỗi dừng sớm ở ký tự khác biệt đầu tiên, mở đường cho tấn công đo thời gian (Timing Attack).
- **B.** Phép so sánh chuỗi không phân biệt chữ hoa chữ thường của Base64, khiến xác suất va chạm tăng theo cấp số nhân.
- **C.** Mật khẩu thuần không còn được kết hợp với `muoi` ngẫu nhiên trước khi chạy `Rfc2898DeriveBytes.Pbkdf2`.
- **D.** Thuật toán dẫn xuất tự hạ từ `SHA256` xuống `SHA1` nên không tương thích với dữ liệu trong bảng `dbo.NguoiDung`.

### Câu 19

Xét hành vi biên khi truyền chuỗi toàn khoảng trắng `"   "` vào hai phương thức `BamMatKhau` và `XacThucMatKhau` của `BoBamMatKhauPbkdf2`. Phát biểu nào đúng?

- **A.** Cả `BamMatKhau("   ")` và `XacThucMatKhau("   ", hash)` đều ném `NgoaiLeDuLieuKhongHopLe` vì cùng kiểm tra `IsNullOrWhiteSpace`.
- **B.** Cả hai phương thức đều coi chuỗi `"   "` là hợp lệ vì cùng chỉ kiểm tra `string.IsNullOrEmpty(matKhauThuan)`.
- **C.** `BamMatKhau` ném `NgoaiLeDuLieuKhongHopLe` (`IsNullOrWhiteSpace`), còn `XacThucMatKhau` kiểm tra `IsNullOrEmpty`.
- **D.** `BamMatKhau("   ")` tự cắt khoảng trắng bằng `.Trim()`, còn `XacThucMatKhau("   ", hash)` trả `false` ngay dòng đầu.

---

## Phần 4 — ACID, `DonViCongViecSql`, `TroGiupKhoSql` & Hook `IDangKySauCommit` (Câu 20–27)

### Câu 20

Giả sử trong một giao dịch bán thuốc, `DichVuKho` đã đăng ký 2 callback vào `_cacHanhDongSauCommit`. Tại thời điểm gọi `DonViCongViecSql.XacNhanGiaoDich()`, lệnh `_giaoDich.Commit()` ném `SqlException` (ví dụ đứt kết nối SQL Server). Dựa trên mã nguồn dưới đây, trạng thái nào xảy ra chính xác?

```csharp
try
{
    _giaoDich.Commit();
    daXacNhan = true;
    if (_cacHanhDongSauCommit.Count > 0) danhSachCanChay.AddRange(_cacHanhDongSauCommit);
}
catch (SqlException ngoaiLe)
{
    throw new NgoaiLeTruyCapDuLieu($"Lỗi khi xác nhận (Commit) giao dịch CSDL: {ngoaiLe.Message}", ngoaiLe);
}
finally
{
    _cacHanhDongSauCommit.Clear();
    _giaoDich.Dispose();
    _giaoDich = null;
}
if (daXacNhan) { foreach (Action hanhDong in danhSachCanChay) hanhDong(); }
```

- **A.** Một callback đầu tiên vẫn chạy vì đã `AddRange`, sau đó mới ném `NgoaiLeTruyCapDuLieu` và giữ nguyên `_giaoDich`.
- **B.** `daXacNhan` là `false`, xóa `_cacHanhDongSauCommit`, `Dispose` và gán `_giaoDich = null`, ném `NgoaiLeTruyCapDuLieu`.
- **C.** Khối `catch` tự gọi `HoanTacGiaoDich()` trước khi ném lại `SqlException` gốc để `BoXuLyNgoaiLeNghiepVuMiddleware` bắt.
- **D.** `finally` giữ lại `_cacHanhDongSauCommit` để lần gọi `XacNhanGiaoDich()` kế tiếp có thể phát bù sự kiện tồn kho.

### Câu 21

Xét đoạn mã phát sự kiện `SuKienTonKhoThayDoi` trong `DichVuKho.PhatBanChupTonKho` (`L370–L377`). Trong một nhiễu loạn `Δ`, nhóm thay `DonViCongViecSql` bằng một lớp giả lập `GiaoDichTuyChinh` chỉ cài đặt `IDonViCongViec` mà không cài `IDangKySauCommit`. Hệ quả là gì khi bước sau trong cùng giao dịch bị Rollback?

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

- **A.** Rơi vào nhánh `else`, phát sớm `SuKienTonKhoThayDoi` trước Commit khiến Observer nhận tồn kho giả sau Rollback.
- **B.** Ném `InvalidCastException` tại `DichVuKho.PhatBanChupTonKho` vì ép kiểu bắt buộc `donViCongViec` sang `IDangKySauCommit`.
- **C.** Nuốt hoàn toàn `SuKienTonKhoThayDoi` vì `dangKySauCommit` trả `null`, làm Dashboard và cảnh báo tồn thấp ngừng nhận bản chụp mới.
- **D.** Tự động tạo một `DonViCongViecSql` tạm thời để trì hoãn phát sự kiện cho tới khi `ThanhToanFacade` đóng scope request.

### Câu 22

So sánh cơ chế phát sự kiện miền sau Commit giữa `DichVuKho.PhatBanChupTonKho` và `ThanhToanFacade.HoanTatBanHang` / `DichVuXuatHuy.DuyetPhieuXuatHuy`. Phát biểu nào mô tả đúng?

- **A.** Cả ba lớp đều dùng `IDangKySauCommit.DangKySauCommit` bên trong `try` trước khi gọi `_donViCongViec.XacNhanGiaoDich()`.
- **B.** `ThanhToanFacade` và `DichVuXuatHuy` dùng `IDangKySauCommit`, còn `DichVuKho` gọi trực tiếp `_trucSuKien.PhatSuKien` sau khi hàm return.
- **C.** Cả ba lớp đều phát sự kiện qua `BoPhatSuKienThoiGianThuc` bên trong khối `finally` của giao dịch để đảm bảo đồng bộ SSE.
- **D.** `DichVuKho` dùng `IDangKySauCommit` trong giao dịch; `ThanhToanFacade` và `DichVuXuatHuy` gọi `PhatSuKien` sau Commit.

### Câu 23

Chuyện gì xảy ra trong `DonViCongViecSql.HoanTacGiaoDich()` nếu ở câu 20 `_giaoDich.Commit()` đã ném `SqlException`, khối `finally` đã gán `_giaoDich = null`, và khối `catch` bên ngoài của `ThanhToanFacade` tiếp tục gọi `_donViCongViec.HoanTacGiaoDich()`?

```csharp
if (_giaoDich is null)
{
    _cacHanhDongSauCommit.Clear();
    return;
}
```

- **A.** Ném `NgoaiLeQuyTacNghiepVu` với thông báo không có giao dịch đang mở, che khuất hoàn toàn ngoại lệ `NgoaiLeTruyCapDuLieu` gốc.
- **B.** Ném `NullReferenceException` tại `_giaoDich.Rollback()`, buộc `BoXuLyNgoaiLeNghiepVuMiddleware` rơi vào nhánh `default`.
- **C.** Xóa `_cacHanhDongSauCommit` và thoát êm (`return`), giữ nguyên `NgoaiLeTruyCapDuLieu` gốc bay ra ngoài middleware.
- **D.** Thử mở lại một `SqlTransaction` mới trên `_ketNoi` để thực hiện hoàn tác bù trước khi ném lại ngoại lệ ban đầu.

### Câu 24

Dựa vào `TroGiupKhoSql.ThucThiVoiKetNoi`, khi một hàm repository nhận tham số `donViCongViec` là một bản cài đặt `IDonViCongViec` giả (không phải `DonViCongViecSql`), hành vi nào xảy ra?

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

- **A.** Tự động mở `using var ketNoiDocLap = nhaMayKetNoi.TaoKetNoi()` để đọc dữ liệu ngoài giao dịch và không ném lỗi.
- **B.** Ném `ArgumentException` và lỗi này không bị bọc thành `NgoaiLeTruyCapDuLieu` (lên HTTP `500 INTERNAL_SERVER_ERROR`).
- **C.** Ném `NgoaiLeTruyCapDuLieu` (`DATA_ACCESS_ERROR`) vì `SqlException` được bắt bao quanh toàn bộ phương thức `ThucThiVoiKetNoi`.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` (`422`) để yêu cầu tầng dịch vụ đăng ký lại `DonViCongViecSql` ở vòng đời `Scoped`.

### Câu 25

Một nhiễu loạn `Δ` gọi lồng hai hàm cùng tự gọi `_donViCongViec.BatDauGiaoDich()` trên cùng một `DonViCongViecSql` trong cùng request HTTP. Ngoại lệ và mã HTTP tương ứng là gì?

```csharp
public void BatDauGiaoDich()
{
    KiemTraDaGiaiPhong();
    if (_giaoDich is not null)
    {
        throw new NgoaiLeQuyTacNghiepVu(...); // Đã tồn tại giao dịch CSDL đang mở
    }
    ...
}
```

- **A.** `NgoaiLeQuyTacNghiepVu` (`BUSINESS_RULE_VIOLATION`), ánh xạ sang HTTP `422`.
- **B.** `NgoaiLeTruyCapDuLieu` (`DATA_ACCESS_ERROR`), ánh xạ sang HTTP `500`.
- **C.** `NgoaiLeChuyenTrangThaiKhongHopLe` (`INVALID_STATE_TRANSITION`), ánh xạ sang HTTP `422`.
- **D.** `NgoaiLeDuLieuKhongHopLe` (`VALIDATION_ERROR`), ánh xạ sang HTTP `400`.

### Câu 26

Chạy tay luồng `ThanhToanFacade.HoanTatBanHang` khi có mã khuyến mãi: (1) `PhanBoVaTruKhoFefo` trừ lô thành công và gọi `PhatBanChupTonKho`; (2) `hoaDon.HoanTat` và `_khoHoaDon.ThemMoi` thành công; (3) `_khoKhuyenMai.TangLuotSuDung` ném `SqlException` do vi phạm `CK_KhuyenMai_SoLuotKhongVuotGioiHan`. Kết quả cuối cùng về dữ liệu và sự kiện là gì?

- **A.** Tồn kho lô đã trừ vẫn giữ nguyên trong SQL, hóa đơn bị Rollback, `SuKienTonKhoThayDoi` đã phát còn `SuKienHoaDonHoanTat` không phát.
- **B.** Cả tồn kho, hóa đơn và lượt khuyến mãi đều Rollback, nhưng `SuKienTonKhoThayDoi` đã phát ngay ở bước (1).
- **C.** Lượt khuyến mãi không tăng nhưng hóa đơn vẫn được xác nhận Commit, còn `SuKienHoaDonHoanTat` bị hoãn sang request sau.
- **D.** Tồn kho và hóa đơn đều Rollback; cả `SuKienTonKhoThayDoi` lẫn `SuKienHoaDonHoanTat` đều không được phát.

### Câu 27

Trong luồng đổi trả hàng lỗi, `DichVuKho.GhiNhanHangLoiChoXuatHuy` tự tạo phiếu xuất hủy nháp có tiền tố `PXH-RT-` (nếu `maChuan.Length > 23` thì cắt còn `PXH-RT-{maChuan[^23..]}` để vừa `NVARCHAR(30)`). Khi `QuanTriVien` gọi `DichVuXuatHuy.DuyetPhieuXuatHuy` cho phiếu này, điều gì xảy ra với `LoThuoc.SoLuongTon`?

```csharp
if (!phieu.TuPhieuDoiTraHangLoi)
{
    lo.XuatHuyTonKho(dong.SoLuongXuatHuy, thoiDiemHieuLuc);
    _khoLoThuoc.CapNhat(lo, _donViCongViec);
    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
}
```

- **A.** Trừ tồn kho lô thêm một lần nữa rồi mới phát `SuKienTonKhoThayDoi`, làm lệch số lượng với phiếu đổi trả gốc.
- **B.** Không gọi `lo.XuatHuyTonKho` để tránh trừ lần hai; vẫn chốt `HoanTat` và bỏ qua `SuKienTonKhoThayDoi`.
- **C.** Chặn duyệt với `NgoaiLeDuLieuKhongHopLe` (`400`) giống như `TaoPhieuXuatHuyTam` chặn mã bắt đầu bằng `PXH-RT-`.
- **D.** Gọi `lo.HoanTonKho` để cộng lại hàng lỗi vào kho bán lẻ trước khi đánh dấu phiếu xuất hủy `HoanTat`.

---

## Phần 5 — Nhiễu loạn `Δ` SQL 3NF, `NO ACTION` vs `CASCADE`, đổi `1–n → n–n` & bước `ChoDuyet` (Câu 28–34)

### Câu 28

Tổng hợp cả hai tệp `Database/01_TaoLuocDo_3NF.sql` và `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql`, số lượng ràng buộc `FOREIGN KEY`, số câu lệnh tạo `INDEX` và ràng buộc FK **duy nhất** dùng `ON DELETE CASCADE` là cặp thông tin nào?

- **A.** `27 FK`, `34 index`, duy nhất `FK_ChiTietHoaDon_HoaDon` dùng `ON DELETE CASCADE`.
- **B.** `28 FK`, `36 index`, duy nhất `FK_LoThuoc_PhieuNhap` dùng `ON DELETE CASCADE`.
- **C.** `28 FK`, `35 index`, duy nhất `FK_QuyDoiDonViThuoc_Thuoc` dùng `ON DELETE CASCADE`.
- **D.** `27 FK`, `35 index`, toàn bộ các khóa ngoại trên cả hai tệp đều dùng `ON DELETE NO ACTION`.

### Câu 29

Một nhiễu loạn `Δ` yêu cầu chạy `DELETE FROM dbo.Thuoc WHERE IdThuoc = 1` trong khi thuốc `#1` đã có dòng trong `QuyDoiDonViThuoc`, `LoThuoc` và `ChiTietHoaDon` (phân hệ TV1 trỏ sang TV2). Điều gì xảy ra trên SQL Server?

```sql
-- Trong 03_BoSungQuyDoiDonViVaDinhMuc.sql
CONSTRAINT FK_QuyDoiDonViThuoc_Thuoc
    FOREIGN KEY (IdThuoc) REFERENCES dbo.Thuoc(IdThuoc) ON DELETE CASCADE
-- Trong 01_TaoLuocDo_3NF.sql
CONSTRAINT FK_ChiTietHoaDon_Thuoc
    FOREIGN KEY (IdThuoc) REFERENCES dbo.Thuoc(IdThuoc) ON DELETE NO ACTION
```

- **A.** Toàn bộ `DELETE` thất bại do FK `ON DELETE NO ACTION` chặn; các dòng `QuyDoiDonViThuoc` cũng được rollback nguyên vẹn.
- **B.** Các dòng `QuyDoiDonViThuoc` bị xóa trước rồi giao dịch mới dừng ở `FK_ChiTietHoaDon_Thuoc`, để lại thuốc `#1` mất đơn vị quy đổi.
- **C.** SQL Server tự xóa liên hoàn qua `LoThuoc` rồi `ChiTietHoaDon` vì bảng `QuyDoiDonViThuoc` đã kích hoạt chế độ cascade.
- **D.** Tầng `TroGiupKhoSql` bắt lỗi xung đột khóa ngoại và ánh xạ sang `NgoaiLeQuyTacNghiepVu` với mã HTTP `422`.

### Câu 30

Quan sát `ChiTietHoaDon` và `ThanhToanFacade.PhanBoVaThemDongHoaDon`. Hiện tại một dòng bán lẻ cho cùng thuốc được gộp theo `IdThuoc` rồi tách theo từng lô FEFO (`UQ_ChiTietHoaDon_HoaDon_LoThuoc`). Nếu yêu cầu nhiễu loạn `Δ` cho phép bán cùng một lô thuốc `#L1` ở 2 đơn vị quy đổi khác nhau (ví dụ: 1 vỉ và 1 hộp) với đơn giá gốc tách riêng trên cùng hóa đơn, điểm nào sẽ gãy trước tiên?

- **A.** Chỉ cần bỏ ràng buộc `CK_ChiTietHoaDon_GiaVonLichSu` ở SQL là hỗ trợ ngay, không ảnh hưởng logic `ThanhToanFacade`.
- **B.** Chỉ gãy `IX_LoThuoc_FEFO` do chỉ mục không có cột `HeSoQuyDoi`, còn `ChiTietHoaDon` đã cho phép trùng `(IdHoaDon, IdLoThuoc)`.
- **C.** Gãy `FK_ChiTietHoaDon_LoThuoc` vì `IdLoThuoc` được khai báo là khóa chính duy nhất của bảng `dbo.ChiTietHoaDon`.
- **D.** Gãy `UQ_ChiTietHoaDon_HoaDon_LoThuoc` và phép tính `donGiaCoSoHieuLuc` trung bình gộp theo `idThuoc`.

### Câu 31

Xét nhiễu loạn `Δ` chuyển quan hệ `1–n` giữa `NhaCungCap` và `PhieuNhap` (hiện là cột `PhieuNhap.IdNhaCungCap` có `FK_PhieuNhap_NhaCungCap`) thành `n–n` (một phiếu nhập gom hàng từ nhiều nhà cung cấp). Hạng mục thay đổi nào đúng với cấu trúc repo?

- **A.** Giữ nguyên `PhieuNhap.IdNhaCungCap` và chỉ cần thêm `ON DELETE CASCADE` vào `FK_PhieuNhap_NhaCungCap`.
- **B.** Gộp chung `PhieuNhap` vào `PhieuThanhToanCongNo` để loại bỏ hoàn toàn khóa ngoại `IdNhaCungCap` trong lược đồ.
- **C.** Tách bảng trung gian mới, cập nhật `IX_PhieuNhap_IdNhaCungCap`, `PhieuNhap` và đối soát `PhieuThanhToanCongNo`.
- **D.** Chuyển `PhieuNhap.IdNhaCungCap` sang kiểu `NVARCHAR(200)` lưu chuỗi JSON rồi vẫn giữ ràng buộc `FK_PhieuNhap_NhaCungCap`.

### Câu 32

Giả sử đề tài bổ sung yêu cầu nhiễu loạn `Δ` thêm trạng thái duyệt trung gian `TrangThaiChungTu.ChoDuyet = 4` vào vòng đời `PhieuXuatHuy` (`Nhap → ChoDuyet → HoanTat`). Dựa trên `01_TaoLuocDo_3NF.sql` và `PhieuXuatHuy.cs`, vị trí nào sau đây **CHẮC CHẮN** từ chối trạng thái mới nếu không được cập nhật?

```sql
CONSTRAINT CK_PhieuXuatHuy_TrangThai CHECK (TrangThai IN (1, 2, 3))
```

```csharp
public void DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai = null)
{
    DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt xuất hủy");
    ...
}
```

- **A.** Chỉ cần thêm `ChoDuyet = 4` vào `enum TrangThaiChungTu`, còn `CK_PhieuXuatHuy_TrangThai` và `DuyetPhieu` đều tự chấp nhận giá trị lớn hơn `1`.
- **B.** Cả `CK_PhieuXuatHuy_TrangThai` (`1, 2, 3`) lẫn `DamBaoTrangThai(TrangThaiChungTu.Nhap, ...)` ở `PhieuXuatHuy` và `DichVuXuatHuy`.
- **C.** Chỉ có `CK_PhieuXuatHuy_TrangThai` chặn ở SQL, còn `PhieuXuatHuy.DuyetPhieu` cho phép duyệt từ mọi trạng thái khác `DaHuy`.
- **D.** Chỉ có `DichVuXuatHuy.DuyetPhieuXuatHuy` chặn qua `KiemTraVaiTro`, còn SQL và `PhieuXuatHuy` không ràng buộc trạng thái.

### Câu 33

So sánh chính xác các ràng buộc `CHECK` trong `Database/01_TaoLuocDo_3NF.sql` giữa `ChiTietPhieuNhap` (TV2) và `ChiTietHoaDon` (TV1) để phát hiện nhiễu loạn `Δ` hàng khuyến mãi giá nhập/vốn `0đ`. Cặp ràng buộc nào khớp mã SQL thật?

- **A.** Cả `ChiTietPhieuNhap.DonGiaNhap >= 0` lẫn `ChiTietHoaDon.GiaVonLichSu >= 0` đều cho phép nhập hàng giá `0đ`.
- **B.** `ChiTietPhieuNhap.DonGiaNhap > 0` và `ChiTietHoaDon.GiaVonLichSu > 0`, còn `ChiTietHoaDon.DonGiaBanLichSu >= 0`.
- **C.** `ChiTietPhieuNhap.DonGiaNhap >= 0` nhưng `LoThuoc.GiaVonLichSu > 0` và `ChiTietHoaDon.DonGiaBanLichSu > 0`.
- **D.** `ChiTietPhieuNhap.DonGiaNhap > 0`, `LoThuoc.GiaVonLichSu > 0`, nhưng `ChiTietHoaDon.GiaVonLichSu >= 0`.

### Câu 34

Trong `CauHinhPhuThuoc.cs`, `IDonViCongViec` (`DonViCongViecSql`) và `INguoiDungHienTai` (`NguCanhNguoiDungHienTai`) được đăng ký là `Scoped`, còn các service TV2 (`DichVuNhapKho` trong `DichVuNhapHang.cs`, `DichVuXuatHuy` trong `DichVuXuatHuyKho.cs`, `DichVuCongNoNcc` trong `DichVuThanhToanCongNo.cs`) cũng là `Scoped`. Nếu một nhiễu loạn `Δ` đổi `IDonViCongViec` thành `Singleton`, lỗi nghiêm trọng nào xảy ra dưới tải 2 request đồng thời?

- **A.** Dùng chung `SqlConnection`/`_giaoDich`, gây đụng độ `BatDauGiaoDich()` (`422`) hoặc `ObjectDisposedException`.
- **B.** ASP.NET Core tự tạo bản sao `DonViCongViecSql` riêng theo từng `AsyncLocal` nên không ảnh hưởng giao dịch xuyên bảng.
- **C.** Chỉ làm chậm tốc độ mở kết nối vì `Singleton` buộc `TroGiupKhoSql` phải mở thêm `ketNoiDocLap` cho mỗi câu lệnh SQL.
- **D.** Làm `BoLocMaTranPhanQuyenFilter` mất khả năng đọc `ICungCapMaTranPhanQuyen` vì không được gọi `Singleton` bên trong `Scoped`.

---

## Phần 6 — `BoXuLyNgoaiLeNghiepVuMiddleware`, JSON & Pipeline HTTP `400/403/409/422/500` (Câu 35–40)

### Câu 35

Dựa vào nhánh `switch` trong `BoXuLyNgoaiLeNghiepVuMiddleware.GhiPhanHoiLoiAsync`, bảng ánh xạ **chính xác** giữa ngoại lệ và mã HTTP status là phương án nào?

- **A.** `NgoaiLeDuLieuKhongHopLe`→`422`, `NgoaiLeKhongCoQuyenTruyCap`→`401`, `NgoaiLeKhongDuTonKho`→`409`, `NgoaiLeTruyCapDuLieu`→`500`.
- **B.** `NgoaiLeDuLieuKhongHopLe`→`400`, `NgoaiLeKhongCoQuyenTruyCap`→`403`, `NgoaiLeKhongDuTonKho`→`409`, `NgoaiLeQuyTacNghiepVu`→`422`.
- **C.** `NgoaiLeDuLieuKhongHopLe`→`400`, `NgoaiLeQuyTacNghiepVu`→`409`, `NgoaiLeKhongDuTonKho`→`422`, `NgoaiLeTruyCapDuLieu`→`503`.
- **D.** `NgoaiLeKhongCoQuyenTruyCap`→`403`, `NgoaiLeKhongDuTonKho`→`400`, `NgoaiLeChuyenTrangThaiKhongHopLe`→`409`, `default`→`500`.

### Câu 36

Quan sát JSON trả về bởi `BoXuLyNgoaiLeNghiepVuMiddleware` có cấu trúc `{ maLoi, thongBao, chiTiet }`. Khi `NgoaiLeChuyenTrangThaiKhongHopLe` được ném ra từ `ChungTuCoSo.DamBaoTrangThai`, nội dung chính xác của `maLoi` và `chiTiet` là gì?

```csharp
case NgoaiLeChuyenTrangThaiKhongHopLe ngoaiLeTrangThai:
    maTrangThai = StatusCodes.Status422UnprocessableEntity;
    maLoi = ngoaiLeTrangThai.MaLoi;
    chiTiet = new
    {
        trangThaiHienTai = ngoaiLeTrangThai.TrangThaiHienTai,
        trangThaiMucTieu = ngoaiLeTrangThai.TrangThaiMucTieu
    };
    break;
```

- **A.** `maLoi = "BUSINESS_RULE_VIOLATION"`, `chiTiet = { maChungTu, trangThai }`.
- **B.** `maLoi = "INVALID_STATE_TRANSITION"`, `chiTiet = null` như lỗi nghiệp vụ.
- **C.** `maLoi = "INVALID_STATE_TRANSITION"`, `{ trangThaiHienTai, trangThaiMucTieu }`.
- **D.** `maLoi = "VALIDATION_ERROR"`, `chiTiet = { cacVaiTroYeuCau, vaiTroThucTe }`.

### Câu 37

Trong `BoXuLyNgoaiLeNghiepVuMiddleware.InvokeAsync`, điều kiện `catch (Exception ngoaiLe) when (!nguCanh.Response.HasStarted)` kết hợp với việc thay thế `thongBao` ở hai nhánh `NgoaiLeTruyCapDuLieu` và `default` nhằm mục đích gì?

```csharp
catch (Exception ngoaiLe) when (!nguCanh.Response.HasStarted)
{
    await GhiPhanHoiLoiAsync(nguCanh, ngoaiLe);
}
```

- **A.** Cho phép ghi đè mã HTTP thành `500` ngay cả khi luồng SSE `BoPhatSuKienThoiGianThuc` đã gửi header và dữ liệu đầu tiên.
- **B.** Chỉ che giấu stack trace đối với `NgoaiLeQuyTacNghiepVu`, còn `SqlException` giữ nguyên `ngoaiLe.Message` trả về cho client.
- **C.** Tự động khởi tạo lại pipeline ASP.NET Core từ `UseRouting()` nếu lỗi xảy ra trước khi controller bắt đầu thực thi.
- **D.** Tránh ghi đè `StatusCode`/`ContentType` khi response đã gửi, đồng thời ẩn thông điệp CSDL/hệ thống nội bộ.

### Câu 38

Xem lại thứ tự đăng ký middleware trong `Program.cs`: `UseMiddleware<BoXuLyNgoaiLeNghiepVuMiddleware>()` → Security Headers → Static Files → `UseRouting()` → CSRF → `UseRateLimiter()` → `UseAuthentication()` → `UseMiddleware<BoNapNguoiDungHienTaiMiddleware>()` → `UseAuthorization()` → `MapControllers()`. Nếu một nhiễu loạn `Δ` đảo `BoNapNguoiDungHienTaiMiddleware` lên **TRƯỚC** `UseAuthentication()`, hiện tượng gì xảy ra trên mọi API có đăng nhập?

- **A.** `IsAuthenticated` vẫn là `false` nên `XoaPhien()` luôn chạy; mọi `KiemTraVaiTro` báo chưa đăng nhập (`403`).
- **B.** Cookie `PharmCare.Session` không được trình duyệt gửi lên nữa vì `BoNapNguoiDungHienTaiMiddleware` xóa mất header `Set-Cookie`.
- **C.** Mọi request đều bị middleware CSRF chặn với mã `403 CSRF_BLOCKED` do chưa đối chiếu được `ClaimTypes.Role`.
- **D.** `BoXuLyNgoaiLeNghiepVuMiddleware` ngừng bắt ngoại lệ từ controller vì nằm trước `UseAuthentication()` trong chuỗi pipeline.

### Câu 39

Giả sử một trang web độc hại từ nguồn khác (`Sec-Fetch-Site: cross-site`) gửi hai yêu cầu `POST` kèm cookie `PharmCare.Session`: (1) `POST /api/xuat-huy` và (2) `POST /api/xac-thuc/dang-nhap` (31 lần trong 1 phút từ cùng IP). Dựa vào `Program.cs`, phản hồi đúng lần lượt là gì?

```csharp
bool laEndpointDangNhap =
    HttpMethods.IsPost(phuongThuc) &&
    nguCanh.Request.Path.Equals("/api/xac-thuc/dang-nhap", StringComparison.OrdinalIgnoreCase);
if (laThayDoiTrangThai && !laEndpointDangNhap && nguCanh.Request.Path.StartsWithSegments("/api", ...) && nguCanh.Request.Cookies.ContainsKey(TenCookiePhien))
```

- **A.** Cả yêu cầu (1) và (2) đều bị chặn ở tầng CSRF với HTTP `403` và `maLoi = "CSRF_BLOCKED"` trước khi chạm `UseRateLimiter()`.
- **B.** Yêu cầu (1) trả `401 UNAUTHENTICATED`, còn yêu cầu (2) lần thứ 31 trả `403 CSRF_BLOCKED` do vượt hạn mức cookie.
- **C.** Yêu cầu (1) trả `403 CSRF_BLOCKED`; (2) miễn CSRF nên tới `UseRateLimiter()` và lần thứ 31 trả `429`.
- **D.** Yêu cầu (1) trả `422` từ `BoXuLyNgoaiLeNghiepVuMiddleware`, còn yêu cầu (2) lần thứ 31 trả `500 INTERNAL_SERVER_ERROR`.

### Câu 40

Truy vết toàn bộ chuỗi xử lý khi `ThanhToanFacade.PhanBoVaThemDongHoaDon` nhận `phanBoLo.Count == 0` từ `_dichVuKho.PhanBoVaTruKhoFefo` (so sánh với trường hợp gọi `DichVuKho.PhanBoVaTruKhoFefo` khi chưa gọi `BatDauGiaoDich()`). Cặp mã HTTP, `maLoi` và `chiTiet` nào chính xác?

```csharp
if (phanBoLo is null || phanBoLo.Count == 0)
{
    throw new NgoaiLeKhongDuTonKho(idThuoc, tongSoLuong, 0);
}
```

- **A.** `422 BUSINESS_RULE_VIOLATION` cho cả hai trường hợp, kèm `chiTiet = { idThuoc, soLuongYeuCau, soLuongKhaDung: 0 }`.
- **B.** `409 INSUFFICIENT_STOCK` (sau Rollback) với `soLuongKhaDung: 0`; thiếu giao dịch trả `422 BUSINESS_RULE_VIOLATION`.
- **C.** `409 INSUFFICIENT_STOCK` nhưng không gọi `HoanTacGiaoDich()`, còn thiếu giao dịch trả `500 DATA_ACCESS_ERROR` từ `DonViCongViecSql`.
- **D.** `400 VALIDATION_ERROR` kèm `chiTiet: null` khi `phanBoLo.Count == 0`, còn thiếu giao dịch trả `403 UNAUTHORIZED_ACCESS`.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **B** | `BoLocMaTranPhanQuyenFilter` kiểm tra ma trận `"disposals"` nên cho `ThuKho` qua `POST /api/xuat-huy/5/duyet` và mở phạm vi động `{ QuanTriVien, ThuKho }`. Tuy nhiên `DichVuXuatHuy.DuyetPhieuXuatHuy` gọi `YeuCauVaiTro(..., VaiTroNguoiDung.QuanTriVien)` nên `chiQuanTriVien == true`, bỏ qua `CacVaiTroChucNangDong.Value` và ném `NgoaiLeKhongCoQuyenTruyCap` (`403`) với `cacVaiTroYeuCau = ["QuanTriVien"]`. A sai vì không nhận ra chốt `chiQuanTriVien`; C sai vì action `Duyet` không có `ChiDoc = true`; D sai vì `KiemTraVaiTro` chạy dòng đầu trước `PhieuXuatHuy.DuyetPhieu`. |
| 2 | **D** | Khi gọi thẳng Service không qua WebApi filter, `AsyncLocal` `CacVaiTroChucNangDong.Value` là `null`, nên `KiemTraVaiTro.YeuCauVaiTro` rơi về `cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value)` (`{ QuanTriVien, ThuKho }`) và ném `NgoaiLeKhongCoQuyenTruyCap` (`403`). A/B sai về loại ngoại lệ; C sai vì Service luôn tự bảo vệ (Defense in Depth). |
| 3 | **A** | Điều kiện `nguCanh.IdNguoiDung is null or <= 0` bắt đúng `IdNguoiDung = 0`, ném `NgoaiLeKhongCoQuyenTruyCap(Array.Empty<VaiTroNguoiDung>(), null, ...)` và `BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ nó sang `403`. B sai vì không ném `400`; C sai vì middleware không ánh xạ `NgoaiLeKhongCoQuyenTruyCap` sang `401` và `VaiTroThucTe` được truyền `null`; D sai vì `YeuCauDaDangNhap` đã chặn ngay trước đó. |
| 4 | **C** | `TayCamPhamViDong` lưu `_truocDo` (`{ DuocSi }`) và có cờ `_daGiaiPhong` nên lần `Dispose()` đầu khôi phục `{ DuocSi }`, lần hai `return` ngay. A/B/D đều mô tả sai cơ chế idempotent + stack khôi phục `_truocDo`. |
| 5 | **A** | `BoLocMaTranPhanQuyenFilter` lấy `.LastOrDefault()` nên ưu tiên thuộc tính action `[ChucNangPhanQuyen("disposals", ChiDoc = true)]`. Vì `chiDoc == true`, nhánh `if (chiDoc || !LaPhuongThucGhi(phuongThucHttp))` trả `LayCacVaiTroDuocPhep("disposals")` nên quyền `"Xem"` của `ThuKho` vẫn hợp lệ. B/C/D hiểu sai `chiDoc`, `.LastOrDefault()` và HTTP routing. |
| 6 | **D** | Với request chưa đăng nhập, bộ lọc chủ đích bỏ qua để không chặn endpoint ẩn danh và nhường quyền trả `401` cho `[Authorize]` (qua `OnRedirectToLogin`) hoặc để tầng Service ném `NgoaiLeKhongCoQuyenTruyCap` từ `YeuCauDaDangNhap`. A/B/C không tồn tại trong code thật. |
| 7 | **B** | `QuanTriVien` vượt qua cổng `KiemTraVaiTro.YeuCauVaiTro(..., QuanTriVien)`, sau đó `PhieuXuatHuy.DuyetPhieu` kiểm tra tách bạch nhiệm vụ `if (idNguoiDuyet == IdNguoiLap)` và ném `NgoaiLeQuyTacNghiepVu` (`422 BUSINESS_RULE_VIOLATION`). A nhầm lỗi nghiệp vụ BR04 sang `403`; C/D sai loại ngoại lệ. |
| 8 | **C** | Phát biểu C sai duy nhất: `bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);` chỉ bằng `true` khi mọi vai trò truyền vào đều là `QuanTriVien`. Với `{ QuanTriVien, ThuKho }`, `chiQuanTriVien == false` nên hàm vẫn đọc `AsyncLocal`. A, B, D đều đúng theo `BoLocMaTranPhanQuyenFilter.cs`. |
| 9 | **D** | Chỉ có hai mục `users` và `permissions` có `KhoaQuanTriVien: true` trong `DichVuMaTranPhanQuyen.DanhSachMacDinh`. Khi hạ quyền khác `"Toàn quyền"`, `CapNhatMaTran` ném `NgoaiLeDuLieuKhongHopLe` (`400 VALIDATION_ERROR`). A/B thêm sai mục và sai ngoại lệ; C sai cả danh sách mục lẫn ngoại lệ. |
| 10 | **A** | `BoCungCapMaTranPhanQuyen.TaoDanhSachBanDau` chỉ khôi phục `macDinh.QuyenQuanTriVien` khi `string.IsNullOrWhiteSpace(daLuu.QuyenQuanTriVien)`. Do đó `NULL` được tự khôi phục `"Toàn quyền"`, còn chuỗi `"Xem"` không rỗng nên bị giữ nguyên (khác với check `!string.Equals(..., "Toàn quyền")` chặt hơn ở `CapNhatMaTran`). B/C/D sai logic điều kiện. |
| 11 | **B** | `ChuanHoaQuyen` chạy trong vòng lặp tạo `danhSachMoi` trước khi gọi `_kho.LuuTatCa` và `_boCungCap.CapNhat`, nên gặp `"Ghi"` sẽ ném `NgoaiLeDuLieuKhongHopLe` (`400`) nguyên tử — chưa ghi gì xuống SQL hay bộ nhớ. A/C/D mô tả sai thứ tự và ngoại lệ. |
| 12 | **C** | Dòng `banDoCapNhat[mucCapNhat.MaChucNang.Trim()] = mucCapNhat;` dùng indexer ghi đè nên giữ phần tử sau cùng (`"Xem"`), không phải `TryAdd`. Mục không có trong payload (`"pos"`) đi vào nhánh `else { danhSachMoi.Add(hienTai); }` nên giữ nguyên quyền hiện tại. A/B/D sai hành vi dictionary/else. |
| 13 | **A** | `GET /api/phan-quyen` không có `[ChucNangPhanQuyen]` và `DichVuMaTranPhanQuyen.LayMaTran()` chỉ gọi `KiemTraVaiTro.YeuCauDaDangNhap`, nên `ThuKho` nhận `200`. Ngược lại `POST /api/phan-quyen/khoi-phuc` gắn `[ChucNangPhanQuyen("permissions")]` và gọi `YeuCauVaiTro(QuanTriVien)` nên trả `403`. B/C/D sai thuộc tính hoặc mã lỗi. |
| 14 | **D** | `OnValidatePrincipal` truy vấn lại `IKhoNguoiDung.LayTheoId(idNguoiDung)`. Khi `!nguoiDung.DangHoatDong || nguoiDung.VaiTro != vaiTroClaim`, nó gọi `RejectPrincipal()` và `SignOutAsync(...)`, khiến authentication middleware từ chối phiên và kích hoạt `OnRedirectToLogin` trả `401 UNAUTHENTICATED`. A/B/C sai hành vi thực tế. |
| 15 | **C** | Các hằng số trong `BoBamMatKhauPbkdf2.cs`: `DinhDanhThuatToan = "PBKDF2-SHA256"`, `SoVongLapMacDinh = 100_000`, `KichThuocMuoiByte = 16`, `KichThuocKhoaByte = 32`, ghép bằng `'$'` và `RandomNumberGenerator.GetBytes(16)` mới mỗi lần. A sai SHA512 và đảo độ dài; B sai vòng lặp; D sai vòng lặp và salt cố định. |
| 16 | **B** | Constructor `BoBamMatKhauPbkdf2` ném `NgoaiLeDuLieuKhongHopLe` (`400`) nếu `soVongLap < 10_000`. Ngược lại `XacThucMatKhau` kiểm tra khoảng `[10_000, 1_000_000]` và trả `false` an toàn nếu sai định dạng/ngưỡng. A/C/D sai hành vi một trong hai hàm. |
| 17 | **D** | Code kiểm tra `muoi.Length < KichThuocMuoiByte` (`< 16`) thì trả `false`, và kiểm tra `khoaMongDoi.Length == 0` rồi truyền chính `khoaMongDoi.Length` vào `Rfc2898DeriveBytes.Pbkdf2` để so khớp bằng `FixedTimeEquals`. A/B/C sai điều kiện biên thực tế. |
| 18 | **A** | So sánh chuỗi thường bằng `==` dừng sớm tại vị trí byte/ký tự khác đầu tiên, lộ thông tin qua chênh lệch thời gian phản hồi (Timing Attack). `CryptographicOperations.FixedTimeEquals` luôn duyệt hằng thời gian. B/C/D không đúng về Base64 hay PBKDF2. |
| 19 | **C** | `BamMatKhau` gọi `string.IsNullOrWhiteSpace(matKhauThuan)` và ném `NgoaiLeDuLieuKhongHopLe`, còn `XacThucMatKhau` chỉ gọi `string.IsNullOrEmpty(matKhauThuan)` nên `"   "` vẫn đi tiếp tới bước kiểm tra chuỗi băm và dẫn xuất. A/B/D nhầm `IsNullOrWhiteSpace` với `IsNullOrEmpty`/`Trim`. |
| 20 | **B** | Khi `_giaoDich.Commit()` ném `SqlException`, `daXacNhan` vẫn là `false`, `catch` ném `NgoaiLeTruyCapDuLieu` (`500`), `finally` gọi `_cacHanhDongSauCommit.Clear()`, `Dispose()`, gán `_giaoDich = null`, nên vòng lặp `if (daXacNhan)` không chạy callback nào. A/C/D sai thứ tự `try/catch/finally`. |
| 21 | **A** | Điều kiện `donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich` sẽ `false` nếu thiếu giao diện `IDangKySauCommit`, khiến code rơi vào nhánh `else` phát ngay `_trucSuKien.PhatSuKien(suKienTonKho)` trước khi giao dịch Commit (phát sự kiện ma khi Rollback). B/C/D sai hoàn toàn cú pháp pattern matching `is`. |
| 22 | **D** | `DichVuKho.PhatBanChupTonKho` dùng hook `IDangKySauCommit.DangKySauCommit` khi đang trong giao dịch, còn `ThanhToanFacade` (`HoanTatBanHang`, `HuyHoaDon`) và `DichVuXuatHuy.DuyetPhieuXuatHuy` tự gọi `_trucSuKien.PhatSuKien(...)` sau khi `_donViCongViec.XacNhanGiaoDich()` hoàn tất. A/B/C sai thực tế code. |
| 23 | **C** | Đầu `HoanTacGiaoDich()` kiểm tra `if (_giaoDich is null) { _cacHanhDongSauCommit.Clear(); return; }` nên an toàn tuyệt đối (idempotent) và không che khuất ngoại lệ `NgoaiLeTruyCapDuLieu` gốc từ `XacNhanGiaoDich()`. A/B/D mô tả sai luồng xử lý null. |
| 24 | **B** | `TroGiupKhoSql.ThucThiVoiKetNoi` ném `ArgumentException` khi `donViCongViec is not DonViCongViecSql`, nằm ngoài khối `try/catch (SqlException)` nên không bị bọc sang `NgoaiLeTruyCapDuLieu` và rơi vào nhánh `default` (`500 INTERNAL_SERVER_ERROR`). A/C/D sai loại ngoại lệ. |
| 25 | **A** | `DonViCongViecSql.BatDauGiaoDich()` kiểm tra `if (_giaoDich is not null)` và ném `NgoaiLeQuyTacNghiepVu` (`BUSINESS_RULE_VIOLATION`), được middleware ánh xạ sang HTTP `422`. B/C/D sai loại ngoại lệ và HTTP status. |
| 26 | **D** | Nhờ cùng một `DonViCongViecSql` xuyên TV1↔TV2, lỗi `SqlException` tại `TangLuotSuDung` kích hoạt `HoanTacGiaoDich()` hoàn tác cả trừ tồn lô và lưu hóa đơn, đồng thời xóa `_cacHanhDongSauCommit` nên `SuKienTonKhoThayDoi` không phát; `SuKienHoaDonHoanTat` nằm sau `ThucThiGiaoDichBanHang` cũng không phát. A/B/C sai tính chất ACID hoặc hook sau commit. |
| 27 | **B** | `PhieuXuatHuy.TuPhieuDoiTraHangLoi` kiểm tra tiền tố `"PXH-RT-"`. Trong `DuyetPhieuXuatHuy`, điều kiện `if (!phieu.TuPhieuDoiTraHangLoi)` ngăn gọi `lo.XuatHuyTonKho` (tránh trừ tồn lần hai vì đổi trả hàng lỗi không hoàn kho bán lẻ), không thêm vào `cacIdThuocBiAnhHuong` nên không phát `SuKienTonKhoThayDoi`, nhưng vẫn cập nhật phiếu sang `HoanTat`. A/C/D sai code thật. |
| 28 | **C** | Đếm trực tiếp trong `01_TaoLuocDo_3NF.sql` + `03_BoSungQuyDoiDonViVaDinhMuc.sql` được đúng `28` `FOREIGN KEY` và `35` `CREATE INDEX`; duy nhất `FK_QuyDoiDonViThuoc_Thuoc` dùng `ON DELETE CASCADE`, 27 FK còn lại ở `01_` đều `ON DELETE NO ACTION`. A/B/D sai số đếm hoặc sai tên FK. |
| 29 | **A** | Câu lệnh `DELETE` trên SQL Server mang tính nguyên tử: dù `FK_QuyDoiDonViThuoc_Thuoc` có `CASCADE`, các FK `ON DELETE NO ACTION` từ `LoThuoc`, `ChiTietHoaDon`, `ChiTietPhieuDoiTra`, `KhuyenMai` làm cả câu lệnh thất bại và tự rollback toàn bộ (kể cả `QuyDoiDonViThuoc`). B/C sai ngữ nghĩa transaction SQL; D sai mã ánh xạ của `TroGiupKhoSql` (luôn bọc `SqlException` thành `NgoaiLeTruyCapDuLieu` `500`). |
| 30 | **D** | Bảng `ChiTietHoaDon` có `UQ_ChiTietHoaDon_HoaDon_LoThuoc UNIQUE (IdHoaDon, IdLoThuoc)` nên chặn 2 dòng trùng hóa đơn + lô; đồng thời `ThanhToanFacade.PhanBoVaThemDongHoaDon` đang gom theo `idThuoc` và tính bình quân `donGiaCoSoHieuLuc = Math.Round(tongDoanhThu / tongSoLuong, 2, ...)`. A/B/C sai ràng buộc thật. |
| 31 | **C** | Đổi `1–n` `PhieuNhap`↔`NhaCungCap` sang `n–n` buộc tách bảng trung gian mới, xử lý `FK_PhieuNhap_NhaCungCap` / `IX_PhieuNhap_IdNhaCungCap`, cập nhật thực thể miền `PhieuNhap` và logic đối soát công nợ NCC (`PhieuThanhToanCongNo`). A/B/D làm hỏng 3NF và toàn vẹn tham chiếu. |
| 32 | **B** | SQL có `CK_PhieuXuatHuy_TrangThai CHECK (TrangThai IN (1, 2, 3))` nên từ chối giá trị `4`; tầng miền có `DamBaoTrangThai(TrangThaiChungTu.Nhap, ...)` trong `DuyetPhieu`/`HuyPhieu` và `DichVuXuatHuy` cũng chỉ kiểm tra `Nhap`. A/C/D bỏ sót một trong hai chốt. |
| 33 | **D** | Theo đúng `01_TaoLuocDo_3NF.sql`: `CK_ChiTietPhieuNhap_DonGiaNhap CHECK (DonGiaNhap > 0)`, `CK_LoThuoc_GiaVonLichSu CHECK (GiaVonLichSu > 0)`, nhưng `CK_ChiTietHoaDon_GiaVonLichSu CHECK (GiaVonLichSu >= 0)` (còn `DonGiaBanLichSu > 0`). A/B/C sai dấu `>` vs `>=`. |
| 34 | **A** | `DonViCongViecSql` giữ trạng thái mutable (`_ketNoi`, `_giaoDich`, `_cacHanhDongSauCommit`) và được `Dispose()` cuối HTTP scope. Nếu đăng ký `Singleton`, các request đồng thời dùng chung kết nối/giao dịch dẫn đến xung đột `BatDauGiaoDich()` (`422`), trộn rollback hoặc `ObjectDisposedException`. B/C/D sai cơ chế DI của ASP.NET Core. |
| 35 | **B** | Đúng `switch` trong `BoXuLyNgoaiLeNghiepVuMiddleware.cs`: `NgoaiLeDuLieuKhongHopLe`→`400`, `NgoaiLeKhongCoQuyenTruyCap`→`403`, `NgoaiLeKhongDuTonKho`→`409`, `NgoaiLeChuyenTrangThaiKhongHopLe` & `NgoaiLeQuyTacNghiepVu`→`422`, `NgoaiLeTruyCapDuLieu` & `default`→`500`. A/C/D tráo mã HTTP. |
| 36 | **C** | `NgoaiLeChuyenTrangThaiKhongHopLe` có `MaLoi = "INVALID_STATE_TRANSITION"` và middleware đóng gói `chiTiet = { trangThaiHienTai, trangThaiMucTieu }`. A sai `maLoi`/`chiTiet`; B nhầm với `NgoaiLeQuyTacNghiepVu`; D nhầm với `NgoaiLeKhongCoQuyenTruyCap`. |
| 37 | **D** | Bộ lọc `when (!nguCanh.Response.HasStarted)` ngăn lỗi thứ cấp khi cố sửa `StatusCode`/`ContentType` của response đang stream (ví dụ SSE `BoPhatSuKienThoiGianThuc`), còn hai nhánh `NgoaiLeTruyCapDuLieu`/`default` ghi log nội bộ và trả thông điệp chung để không lộ chi tiết CSDL/stack trace. A/B/C trái với code thật. |
| 38 | **A** | `BoNapNguoiDungHienTaiMiddleware` đọc `nguCanh.User.Identity?.IsAuthenticated`. Đặt trước `UseAuthentication()` khiến `User` luôn ẩn danh, dẫn tới `nguoiDungHienTai.XoaPhien()` luôn chạy và mọi lệnh `KiemTraVaiTro` báo chưa đăng nhập (`403`). B/C/D suy luận sai thứ tự pipeline. |
| 39 | **C** | Middleware CSRF kiểm tra `laThayDoiTrangThai && !laEndpointDangNhap` trên `/api/*` có cookie phiên nên chặn `POST /api/xuat-huy` với `403 CSRF_BLOCKED`. Riêng `POST /api/xac-thuc/dang-nhap` được miễn CSRF, đi vào `UseRateLimiter()` chính sách `"auth-login"` (`PermitLimit = 30`/phút) và lần thứ 31 trả `429`. A/B/D sai luồng. |
| 40 | **B** | Khi `phanBoLo.Count == 0`, `ThanhToanFacade` ném `NgoaiLeKhongDuTonKho(idThuoc, tongSoLuong, 0)` → `catch` gọi `HoanTacGiaoDich()` → middleware trả `409 INSUFFICIENT_STOCK` kèm `{ idThuoc, soLuongYeuCau, soLuongKhaDung: 0 }`. Riêng `DichVuKho.PhanBoVaTruKhoFefo` khi `!donViCongViec.DangCoGiaoDich` ném `NgoaiLeQuyTacNghiepVu` (`422 BUSINESS_RULE_VIOLATION`). A/C/D sai mã lỗi hoặc thiếu rollback. |

</details>
