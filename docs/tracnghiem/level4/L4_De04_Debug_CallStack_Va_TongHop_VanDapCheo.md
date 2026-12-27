# Đề 04 (Level 4) — Debug Call Stack Xuyên Phân Hệ & Tổng Hợp Vấn Đáp Chéo `TV1 ↔ TV2`

> **Ánh xạ Checklist:** `Tiêu chí 4.2, 5.3, 2 Cổng chặn & 5 Khóa chặn`
> **Phạm vi kiểm tra:** Đọc Call Stack xuyên phân hệ (`SEQ-01`–`SEQ-04`), đặt Breakpoint/Conditional Breakpoint/Watch, `BoXuLyNgoaiLeNghiepVuMiddleware`, `State Guards`, vấn đáp chéo `TV1 (NhaThuoc.BanHang) ↔ TV2 (NhaThuoc.KhoThuoc)`, đối chiếu sự thật mã nguồn vs tài liệu cũ, và tính điểm theo 2 Cổng chặn / 5 Khóa chặn / Hệ số cá nhân.
> **Số câu:** 40 câu trắc nghiệm chuyên sâu (không có đáp án lộ liễu; bám sát mã nguồn `b:\OOP`).

---

## Phần 1 — Đọc Chuỗi Call Stack Xuyên Phân Hệ (`SEQ-01` & `SEQ-02`)

### Câu 1

Khi đặt Breakpoint tại `LoThuoc.TruTonKho` trong luồng bán thuốc POS (`SEQ-01`), đâu là thứ tự **đúng từ khung ngoài (Caller) vào khung trong (Callee)** trên cửa sổ Call Stack của Debugger?

```text
// Tham chiếu: ThanhToanFacade.cs, DichVuKho.cs, BoPhanBoFefo.cs, LoThuoc.cs
// Nhánh: BanHangController -> ... -> LoThuoc.TruTonKho(...)
```

- **A.** `BanHangController -> ThanhToanFacade.ThucThiGiaoDichBanHang -> BoPhanBoFefo.PhanBo -> DichVuKho.PhanBoVaTruKhoFefo -> LoThuoc.TruTonKho`
- **B.** `BanHangController -> DichVuKho.PhanBoVaTruKhoFefo -> ThanhToanFacade.PhanBoVaThemDongHoaDon -> BoPhanBoFefo.PhanBo -> LoThuoc.TruTonKho`
- **C.** `BanHangController -> ThanhToanFacade.PhanBoVaThemDongHoaDon -> DichVuKho.PhanBoVaTruKhoFefo -> BoPhanBoFefo.PhanBo -> LoThuoc.TruTonKho`
- **D.** `BanHangController -> ThanhToanFacade.HoanTatBanHang -> BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon -> DichVuKho.PhanBoVaTruKhoFefo -> LoThuoc.TruTonKho`

### Câu 2

Đọc đoạn cuối của `ThanhToanFacade.HoanTatBanHang` dưới đây. Nếu Breakpoint đặt tại dòng `PhatSuKien` và Debugger đang dừng ở đó, điều nào **chắc chắn đúng** về trạng thái `DonViCongViecSql`?

```csharp
HoaDon hoaDon = ThucThiGiaoDichBanHang(
    yeuCau, idNguoiThucHien, ngayBan, nhomMatHang, danhSachIdThuoc,
    chienLuocGiamGia, khuyenMaiApDung, banDoThuoc,
    out KhachHang? khachHang, out HangKhachHang? hangTruocDo, out int diemTichLuyNhanDuoc);

_trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(
    hoaDon.Id, hoaDon.MaHoaDon, hoaDon.IdKhachHang, hoaDon.TongThanhToan, ngayBan));
```

- **A.** `_donViCongViec.DangCoGiaoDich` đã là `false` và mọi hành động trong `_cacHanhDongSauCommit` đã chạy xong
- **B.** `_donViCongViec.DangCoGiaoDich` vẫn là `true` để các Observer đọc cùng snapshot giao dịch trước khi Commit
- **C.** `_donViCongViec.DangCoGiaoDich` đã là `false` nhưng `SuKienTonKhoThayDoi` vẫn đang chờ trong hàng đợi
- **D.** `_donViCongViec.GiaoDichHienTai` đã bị hủy bởi `HoanTacGiaoDich` ngay sau khi trả về biến `hoaDon`

### Câu 3

Trong luồng đổi trả thuốc `DichVuDoiTra.TaoVaHoanTatDoiTra` (`SEQ-02`), một khách hàng trả 2 hộp thuốc **lỗi/hư hỏng** (`HoanTonVeKho = false`). Khi Step Into trong `ThucThiCapNhatDoiTraTrongGiaoDich`, phương thức nào của `IDichVuKho` (TV2) được gọi?

```csharp
if (danhSachHoanTon.Count > 0) _dichVuKho.HoanTonLoThuoc(danhSachHoanTon.AsReadOnly(), _donViCongViec);
if (danhSachHangLoi.Count > 0)
{
    _dichVuKho.GhiNhanHangLoiChoXuatHuy(
        phieuDoiTra.MaPhieuDoiTra, danhSachHangLoi.AsReadOnly(), idNguoiThucHien, ngayDoiTra, _donViCongViec);
}
```

- **A.** `HoanTonLoThuoc` để cộng tồn rồi gọi `TruTonLoCuThe` nhằm tách riêng bản ghi đối chiếu kho tồn
- **B.** `PhanBoVaTruKhoFefo` với cờ `boQuaKhoaCanHan: true` để xuất thẳng lô lỗi ra khỏi kho bán lẻ
- **C.** `DichVuXuatHuy.DuyetPhieuXuatHuy` để chuyển phiếu `PXH-RT-` thẳng sang trạng thái `HoanTat`
- **D.** `GhiNhanHangLoiChoXuatHuy` để tạo `PhieuXuatHuy` nháp tiền tố `PXH-RT-` không cộng lại tồn

### Câu 4

Quan sát dòng gọi `DamBaoKhongCoPhieuDoiTraHieuLuc` trong `ThanhToanFacade.HuyHoaDon`. Nếu hóa đơn đã `HoanTat` và có 1 phiếu đổi trả ở trạng thái `Nhap`, Breakpoint ném ngoại lệ nào và middleware trả HTTP status bao nhiêu?

```csharp
hoaDon.Huy(_nguoiDungHienTai.VaiTro!.Value, idNguoiThucHien, thoiDiemHuyHieuLuc, lyDo, _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
DamBaoKhongCoPhieuDoiTraHieuLuc(idHoaDon);
ThucThiCapNhatHuyTrongGiaoDich(hoaDon, daHoanTatTruocDo, thoiDiemHuyHieuLuc);
_donViCongViec.XacNhanGiaoDich();
```

- **A.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe`, trả HTTP `409` và giữ hóa đơn ở trạng thái `HoanTat`
- **B.** Ném `NgoaiLeQuyTacNghiepVu`, trả HTTP `422` và `catch` gọi `_donViCongViec.HoanTacGiaoDich()`
- **C.** Ném `NgoaiLeKhongCoQuyenTruyCap`, trả HTTP `403` nhưng vẫn chạy `HoanTonLoThuoc` trước khi ném
- **D.** Ném `NgoaiLeDuLieuKhongHopLe`, trả HTTP `400` và ghi trạng thái `DaHuy` cho bản ghi trong bộ nhớ

### Câu 5

Trong `ThanhToanFacade.PhanBoVaThemDongHoaDon`, biến `boQuaKhoaCanHan` được truyền xuống `DichVuKho.PhanBoVaTruKhoFefo`. Nếu cấu hình `ChoPhepQuanTriMoKhoaCanHan` là `false` nhưng yêu cầu đặt `boQuaKhoaCanHan = true`, dòng code nào chặn lại và ném ngoại lệ gì?

```csharp
CauHinhNghiepVuHeThong? cauHinh = _cungCapCauHinh?.HienTai;
string chienLuoc = cauHinh?.ChienLuocXuatKhoMacDinh ?? CauHinhNghiepVuHeThong.MacDinhChienLuocXuatKho;
if (boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true)
{
    throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống không cho phép mở khóa bán lô cận hạn.");
}
```

- **A.** Chặn tại `BoPhanBoFefo.PhanBo`, ném `NgoaiLeKhongDuTonKho` (HTTP `409`) sau khi lọc lô cận hạn
- **B.** Chặn tại `DichVuKho.PhanBoVaTruKhoFefo`, ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) trước khi lấy lô
- **C.** Chặn tại `BoKiemTraHopLeThanhToan`, ném `NgoaiLeKhongCoQuyenTruyCap` (HTTP `403`) nếu thiếu quyền
- **D.** Chặn tại `LoThuoc.TruTonKho`, ném `NgoaiLeChuyenTrangThaiKhongHopLe` (HTTP `422`) khi kiểm tra hạn

### Câu 6

So sánh thứ tự phát sự kiện `SuKienTonKhoThayDoi` giữa `DichVuKho.PhanBoVaTruKhoFefo` và `DichVuXuatHuy.DuyetPhieuXuatHuy`. Phát biểu nào dưới đây **đúng**?

```csharp
// DichVuKho.cs
if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
{
    dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
}
```

- **A.** `DichVuKho` hoãn phát qua `DangKySauCommit`, còn `DichVuXuatHuy` gọi phát sau `XacNhanGiaoDich()`
- **B.** Cả hai dịch vụ đều phát ngay trong `foreach` trước `Commit` để Observer cập nhật tồn kho sớm nhất
- **C.** `DichVuXuatHuy` đăng ký qua `IDangKySauCommit`, còn `DichVuKho` gọi trực tiếp sau `CapNhat(lo)`
- **D.** `DichVuKho` phát trực tiếp trong `BoPhanBoFefo.PhanBo`, còn `DichVuXuatHuy` bỏ qua `TrucSuKienNhaThuoc`

### Câu 7

Trong `DichVuDoiTra.HuyPhieuDoiTra`, khi Admin hủy một phiếu đổi trả đã `HoanTat` (có `HoanTonVeKho = true` và `TongTienHoan > 0m`), Call Stack thực thi bên trong giao dịch `DonViCongViecSql` đi theo đúng trình tự nào?

```csharp
_khoPhieuDoiTra.CapNhatTrangThai(phieuDoiTra, _donViCongViec);
if (danhSachTruTon.Count > 0)
{
    _dichVuKho.TruTonLoCuThe(danhSachTruTon.AsReadOnly(), thoiDiemHuyHieuLuc, _donViCongViec);
}
```

- **A.** `HoanTonLoThuoc` → `CapNhatTrangThai` → `TruDiem` → `CapNhatDiemVaHang` → `XacNhanGiaoDich`
- **B.** `PhanBoVaTruKhoFefo` → `CapNhatTrangThai` → `HoanDiem` → `CapNhatDiemVaHang` → `XacNhanGiaoDich`
- **C.** `CapNhatTrangThai` → `GhiNhanHangLoiChoXuatHuy` → `TruDiem` → `CapNhatDiemVaHang` → `XacNhanGiaoDich`
- **D.** `CapNhatTrangThai` → `TruTonLoCuThe` → `TichDiem` → `CapNhatDiemVaHang` → `XacNhanGiaoDich`

---

## Phần 2 — Breakpoint, Conditional Breakpoint, Watch & Middleware Lỗi

### Câu 8

Trong `ThanhToanFacade.HoanTatBanHang`, một đơn hàng có 5 dòng thuốc và chỉ dòng **thứ 4** bị báo hết tồn cận hạn khi gọi `DichVuKho.PhanBoVaTruKhoFefo`. Để Debugger dừng **ngay ở vòng lặp của thuốc lỗi** thay vì bấm F5 bốn lần, Conditional Breakpoint hợp lý nhất đặt tại `BoPhanBoFefo.PhanBo` là gì?

```csharp
int tongKhaDung = loHopLe.Sum(lo => lo.SoLuongTon);
if (tongKhaDung < soLuongYeuCau)
{
    if (soNgayKhoaCanHan > 0 && tongTruocKhiKhoa >= soLuongYeuCau)
        throw new NgoaiLeQuyTacNghiepVu(...);
    throw new NgoaiLeKhongDuTonKho(idThuoc, soLuongYeuCau, tongKhaDung);
}
```

- **A.** `soLuongYeuCau <= 0 && tongKhaDung == 0` tại đầu phương thức `BoPhanBoFefo.PhanBo` trước khi lọc
- **B.** `loDuocPhepBan.Count == 0 || soNgayKhoaCanHan == 0` ngay trước lệnh `OrderBy` của `BoPhanBoFefo`
- **C.** `tongKhaDung < soLuongYeuCau && tongTruocKhiKhoa >= soLuongYeuCau` ngay sau `tongKhaDung`
- **D.** `conLai == soLuongYeuCau && lo.SoLuongTon == 0` bên trong vòng lặp `foreach (var lo in loHopLe)`

### Câu 9

Giả sử trong `DonViCongViecSql.XacNhanGiaoDich()`, câu lệnh `_giaoDich.Commit()` ném `SqlException` (mất kết nối giữa chừng). Khi soi biến trong khối `finally` bằng Watch, trạng thái nào **đúng**?

```csharp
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
```

- **A.** `daXacNhan` là `false`, `_cacHanhDongSauCommit` bị xóa sạch, và không Observer nào được chạy
- **B.** `daXacNhan` là `true`, danh sách `danhSachCanChay` vẫn chạy bù rồi mới ném `NgoaiLeTruyCapDuLieu`
- **C.** `_giaoDich` giữ nguyên khác `null` để caller gọi tiếp `HoanTacGiaoDich` nhằm rollback trên SQL Server
- **D.** Middleware bắt trực tiếp `SqlException` gốc và trả JSON chứa `maLoi = "INTERNAL_SERVER_ERROR"`

### Câu 10

Quan sát `BoXuLyNgoaiLeNghiepVuMiddleware.GhiPhanHoiLoiAsync`. Nếu `DichVuKho.GhiNhanHangLoiChoXuatHuy` được gọi trong cấu hình test bị thiếu `IKhoPhieuXuatHuy` (`null`), ngoại lệ nào bị ném và client nhận HTTP status cùng `maLoi` nào?

```csharp
if (_khoPhieuXuatHuy is null)
{
    throw new InvalidOperationException("IKhoPhieuXuatHuy chưa được cấu hình cho DichVuKho.");
}
```

- **A.** `NgoaiLeQuyTacNghiepVu` → HTTP `422` với `thongBao` giữ nguyên chuỗi lỗi gốc từ `DichVuKho`
- **B.** `NgoaiLeTruyCapDuLieu` → HTTP `500` kèm `thongBao` "Lỗi truy cập cơ sở dữ liệu..." chung
- **C.** `NgoaiLeDuLieuKhongHopLe` → HTTP `400` với `chiTiet` gồm hai trường `idLoThuoc` và `maPhieuDoiTra`
- **D.** `InvalidOperationException` → nhánh `default` HTTP `500` với `maLoi = "INTERNAL_SERVER_ERROR"`

### Câu 11

Trong `BoXuLyNgoaiLeNghiepVuMiddleware.cs`, khi phát sinh `NgoaiLeKhongDuTonKho` vs `NgoaiLeChuyenTrangThaiKhongHopLe`, cặp HTTP status và cấu trúc `chiTiet` tương ứng nào **đúng**?

```csharp
case NgoaiLeKhongDuTonKho ngoaiLeTonKho:
    maTrangThai = StatusCodes.Status409Conflict; ...
case NgoaiLeChuyenTrangThaiKhongHopLe ngoaiLeTrangThai:
    maTrangThai = StatusCodes.Status422UnprocessableEntity; ...
```

- **A.** Cả hai trả HTTP `409`; `chiTiet` của cả hai đều trả `{ idThuoc, trangThaiHienTai, soLuongKhaDung }`
- **B.** `409` trả `{ idThuoc, soLuongYeuCau, soLuongKhaDung }`; `422` trả `{ trangThaiHienTai, trangThaiMucTieu }`
- **C.** `422` trả `{ idThuoc, soLuongYeuCau, soLuongKhaDung }`; `409` trả `{ trangThaiHienTai, trangThaiMucTieu }`
- **D.** `400` trả `{ idThuoc, soLuongYeuCau, soLuongKhaDung }`; `403` trả `{ cacVaiTroYeuCau, vaiTroThucTe }`

### Câu 12

Một kỹ sư nghi ngờ `DonViCongViecSql` bị gọi `BatDauGiaoDich()` **lồng nhau** trong cùng 1 request (ví dụ `DichVuDoiTra` gọi nhầm hàm khác tự mở transaction). Khung code nào sẽ ném ngoại lệ, tên ngoại lệ và HTTP status là gì?

```csharp
if (_giaoDich is not null)
{
    throw new NgoaiLeQuyTacNghiepVu("Đã tồn tại một giao dịch CSDL đang mở trong phiên làm việc.");
}
```

- **A.** `DonViCongViecSql.DamBaoMoKetNoi()` ném `NgoaiLeTruyCapDuLieu` và Middleware trả HTTP `500`
- **B.** `DonViCongViecSql.BatDauGiaoDich()` ném `InvalidOperationException` và Middleware trả HTTP `500`
- **C.** `DonViCongViecSql.BatDauGiaoDich()` ném `NgoaiLeQuyTacNghiepVu` và Middleware trả HTTP `422`
- **D.** `DonViCongViecSql.TaoLenh()` ném `NgoaiLeChuyenTrangThaiKhongHopLe` và Middleware trả HTTP `409`

### Câu 13

Xem `DichVuDoiTra.TaoCacDongDoiTra` dưới đây. Tại sao khi Debug một hóa đơn **có giảm giá** trả làm 2 lần liên tiếp (tổng mua 3, lần 1 trả 2, lần 2 trả 1), Debugger có thể hạ `donGiaHoan` ở dòng cuối xuống bằng `Math.Floor(hanMucChoDongNay / matHang.SoLuongTra)`?

```csharp
if (matHang.SoLuongTra * donGiaHoan > hanMucChoDongNay)
{
    decimal donGiaGioiHan = Math.Floor(hanMucChoDongNay / matHang.SoLuongTra);
    if (donGiaGioiHan <= 0m) throw new NgoaiLeQuyTacNghiepVu(...);
    donGiaHoan = donGiaGioiHan;
}
```

- **A.** Do `HoaDon.DonGiaBanLichSu` thay đổi theo `GiaNiemYet` hiện tại nên cần hạ giá về mức tồn thấp nhất
- **B.** Do `PhieuDoiTra` bắt buộc trừ thêm phí hủy 5% của `hoaDonGoc.SoTienGiam` vào lần hoàn tiền cuối cùng
- **C.** Do `MidpointRounding.AwayFromZero` có thể làm tròn xuống thấp hơn giá thực trả ở lần đổi trả đầu tiên
- **D.** Do làm tròn từng lần trả có thể làm tổng hoàn vượt `hoaDonGoc.TongThanhToan` (vi phạm quy tắc BR15)

### Câu 14

Nếu một sinh viên sửa lỗi `DonViCongViecSql` bằng cách đặt `catch` bên trong `ThanhToanFacade.ThucThiGiaoDichBanHang` nhưng **quên dòng `throw;`**, chuyện gì xảy ra khi `DichVuKho.PhanBoVaTruKhoFefo` ném `NgoaiLeKhongDuTonKho`?

```csharp
catch
{
    _donViCongViec.HoanTacGiaoDich();
    throw; // Giả sử dòng này bị xóa khi tiêm lỗi
}
```

- **A.** Lỗi biên dịch CS0161 (không phải mọi nhánh đều trả `HoaDon`) vì phương thức có kiểu trả về `HoaDon`
- **B.** Code biên dịch bình thường, `HoanTacGiaoDich()` vẫn chạy nhưng API trả HTTP `200` với `hoaDon = null`
- **C.** Middleware tự phát hiện `_donViCongViec` vừa rollback và chuyển thành HTTP `409 Conflict`
- **D.** `HoanTatBanHang` vẫn chạy `_trucSuKien.PhatSuKien(SuKienHoaDonHoanTat)` với mã hóa đơn rỗng

---

## Phần 3 — State Guards, Điều Kiện Biên & Quy Tắc Nghiệp Vụ Cốt Lõi

### Câu 15

Xét `LoThuoc.HoanTonKho` dưới đây. Giả sử một lô có `SoLuongNhapBanDau = 20`, đã bán sạch (`SoLuongTon = 0`, `TrangThai = HetTon`), và đến hôm nay `HanSuDung == ngayThamChieu`. Khi gọi `lo.HoanTonKho(5, ngayThamChieu)`, Watch biến `lo.TrangThai` hiển thị giá trị nào?

```csharp
SoLuongTon += soLuong;
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0)
{
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan
        : TrangThaiLoThuoc.DangBan;
}
```

- **A.** `DangBan` vì `DaHetHanTai` dùng dấu `<` nên ngày đúng hạn vẫn được phép hoàn về bán tiếp
- **B.** `HetTon` vì phương thức chỉ đổi trạng thái khi `SoLuongTon` khôi phục đủ bằng `SoLuongNhapBanDau`
- **C.** `HetHan` vì `DaHetHanTai` dùng dấu `<=`, nên lô quá/đúng hạn được chuyển `HetTon -> HetHan`
- **D.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` vì không được phép hoàn tồn vào lô đã hết hạn sử dụng

### Câu 16

Đặt Breakpoint vào `BoPhanBoFefo.PhanBo`. Một lô thuốc còn hạn dùng (`HanSuDung = 10/12`, `ngayBan = 01/12`, tức còn **9 ngày**), cấu hình kho đặt `soNgayKhoaCanHan = 9`. Lô này có lọt vào `loMoKhoa` hay bị khóa?

```csharp
IEnumerable<LoThuoc> loMoKhoa = soNgayKhoaCanHan > 0
    ? loDuocPhepBan.Where(lo => (lo.HanSuDung.Date - ngayBan.Date).Days > soNgayKhoaCanHan)
    : loDuocPhepBan;
```

- **A.** Lọt vào `loMoKhoa` vì điều kiện kiểm tra cận hạn trong `BoPhanBoFefo` dùng toán tử `>=` thay cho `>`
- **B.** Bị khóa vì `9 > 9` là `false`; chỉ mở bán khi số ngày còn lại lớn hơn `soNgayKhoaCanHan`
- **C.** Lọt vào `loMoKhoa` vì `CanHanTai` trên `LoThuoc` đã lọc trước với biên `HanSuDung.Date >= ngayBan`
- **D.** Bị ném `NgoaiLeChuyenTrangThaiKhongHopLe` và tự chuyển `LoThuoc.TrangThai` sang `HetHan` ngay lập tức

### Câu 17

Đọc `HoaDon.Huy` dưới đây. Một hóa đơn `HoanTat` lập lúc `08:00` ngày `01/12`. Quản trị viên gửi yêu cầu hủy đúng lúc **`08:00` ngày `02/12`** (tròn `24.0` giờ) với `soGioHuyToiDa = 24`. Điều gì xảy ra?

```csharp
int gioiHanGio = soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa;
TimeSpan khoangThoiGian = thoiDiemHuy - NgayLap;
if (khoangThoiGian > TimeSpan.FromHours(gioiHanGio))
    throw new NgoaiLeQuyTacNghiepVu(...);
```

- **A.** Hủy thành công (nếu không còn phiếu đổi trả) vì `24h > 24h` là `false`, biên cho phép là `<= 24h`
- **B.** Ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) vì `HoaDon.Huy` dùng toán tử `>=` chặn mốc tròn `24h`
- **C.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` vì chỉ được phép hủy hóa đơn `HoanTat` trong cùng một ngày lịch
- **D.** Hủy thành công chỉ khi vai trò là `DuocSi`, còn `QuanTriVien` vẫn bị giới hạn bởi `SoGioHuyToiDa`

### Câu 18

Khi `DichVuXuatHuy.DuyetPhieuXuatHuy` duyệt một phiếu xuất hủy tự động sinh từ luồng đổi trả hàng lỗi (`MaPhieuXuatHuy = "PXH-RT-PDT001"`), tại sao tồn kho lô thuốc **không bị trừ lần thứ 2**?

```csharp
// PhieuXuatHuy.cs
public const string TienToTuPhieuDoiTra = "PXH-RT-";
public bool TuPhieuDoiTraHangLoi =>
    MaPhieuXuatHuy.StartsWith(TienToTuPhieuDoiTra, StringComparison.OrdinalIgnoreCase);

// DichVuXuatHuyKho.cs
if (!phieu.TuPhieuDoiTraHangLoi)
{
    lo.XuatHuyTonKho(dong.SoLuongXuatHuy, thoiDiemHieuLuc);
    _khoLoThuoc.CapNhat(lo, _donViCongViec);
    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
}
```

- **A.** Vì `GhiNhanHangLoiChoXuatHuy` đã gọi `lo.XuatHuyTonKho` ngay khi lập phiếu đổi trả bên trong `DichVuDoiTra`
- **B.** Vì `PhieuXuatHuy.DuyetPhieu` tự động bỏ qua danh sách chi tiết mỗi khi `TrangThai` ban đầu đang là `Nhap`
- **C.** Vì lúc đổi trả hàng lỗi không cộng lại tồn, và nhánh `if (!phieu.TuPhieuDoiTraHangLoi)` bỏ qua trừ tồn
- **D.** Vì `BoKiemToanChungTu` lọc bỏ mọi phiếu có mã `PXH-RT-` khỏi tổng thiệt hại xuất hủy trên báo cáo `BC05`

### Câu 19

Phát hiện **phát biểu SAI duy nhất** về `KiemTraVaiTro.YeuCauVaiTro` khi kết hợp ma trận phân quyền động `AsyncLocal` (`BatDauPhamViChucNangDong`):

```csharp
bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
bool duocPhep = chiQuanTriVien
    ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien
    : (vaiTroDong is not null
        ? vaiTroDong.Contains(nguCanh.VaiTro!.Value)
        : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value));
```

- **A.** Khi `cacVaiTroDuocPhep` chỉ chứa `QuanTriVien`, phạm vi `AsyncLocal` động bị bỏ qua hoàn toàn
- **B.** Khi `cacVaiTroDuocPhep` gồm `{QuanTriVien, DuocSi}` và `vaiTroDong` khác `null`, hệ thống dùng `vaiTroDong`
- **C.** Khi `TayCamPhamViDong.Dispose()` chạy, `CacVaiTroChucNangDong.Value` được trả lại giá trị `_truocDo`
- **D.** Quản trị viên có thể cấu hình ma trận động để cho `DuocSi` gọi được `DichVuXuatHuy.DuyetPhieuXuatHuy`

### Câu 20

Trong `DichVuKho.PhanBoVaTruKhoFefo`, giả sử lập trình viên cố tình tiêm lỗi xóa câu lệnh `if (!donViCongViec.DangCoGiaoDich)` và gọi trực tiếp hàm này khi chưa mở transaction. Hậu quả thật sự khi chạy xuống `DonViCongViecSql` là gì?

```csharp
if (!donViCongViec.DangCoGiaoDich)
{
    throw new NgoaiLeQuyTacNghiepVu("Phân bổ trừ kho FEFO phải chạy bên trong một giao dịch IDonViCongViec đang mở.");
}
```

- **A.** `DonViCongViecSql.TaoLenh` tự động mở một transaction mới bao quanh từng câu lệnh `UPDATE LoThuoc`
- **B.** Mỗi lệnh SQL chạy auto-commit rời rạc; nếu lưu `HoaDon` lỗi thì tồn kho đã trừ không thể rollback
- **C.** `DichVuKho.PhatBanChupTonKho` vẫn gom mọi sự kiện vào `_cacHanhDongSauCommit` chờ `Commit` cuối cùng
- **D.** `KhoLoThuocSql` sẽ ném `NgoaiLeTruyCapDuLieu` vì `SqlCommand.Transaction` không được phép nhận `null`

### Câu 21

Đọc `DichVuKho.GhiNhanHangLoiChoXuatHuy` dưới đây. Nếu `maPhieuDoiTra` dài **28 ký tự** (ví dụ `"PDT-20261226-HOADON-SO-00012"`), độ dài và giá trị tiền tố của `maXuatHuy` là gì?

```csharp
string maChuan = maPhieuDoiTra.Trim();
string maTho = $"PXH-RT-{maChuan}";
string maXuatHuy = maTho.Length <= 30 ? maTho : $"PXH-RT-{maChuan[^23..]}";
```

- **A.** Dài `35` ký tự (`PXH-RT-` + 28 ký tự gốc) vì điều kiện cắt chỉ chạy khi `maChuan` vượt 30 ký tự
- **B.** Dài `23` ký tự do lấy `maChuan[^23..]` và bỏ tiền tố `PXH-RT-` để giữ vừa cột SQL `VARCHAR(30)`
- **C.** Dài `30` ký tự gồm `PXH-RT-` + 23 ký tự đầu (`maChuan[..23]`) nhằm giữ nguyên tiền tố ngày lập
- **D.** Dài `30` ký tự gồm `PXH-RT-` + 23 ký tự cuối (`maChuan[^23..]`), giữ `TuPhieuDoiTraHangLoi == true`

---

## Phần 4 — Vấn Đáp Chéo `TV1 ↔ TV2` (DI, GoF, LSP & Thread-Safety)

### Câu 22

Khi TV1 và TV2 kiểm tra `CauHinhPhuThuoc.cs` trong vòng vấn đáp chéo, **cặp vòng đời DI** nào khớp chính xác mã nguồn?

```csharp
services.AddSingleton<ITrucSuKienNhaThuoc, TrucSuKienNhaThuoc>();
services.AddSingleton<BoPhanBoFefo>();
services.AddScoped<INguoiDungHienTai, NguCanhNguoiDungHienTai>();
services.AddScoped<IDonViCongViec, DonViCongViecSql>();
services.AddScoped<DichVuKho>();
services.AddScoped<ThanhToanFacade>();
```

- **A.** `TrucSuKienNhaThuoc`, `Kho*Sql`: `Singleton`; `NguCanhNguoiDungHienTai`, `DonViCongViecSql`: `Scoped`
- **B.** `DonViCongViecSql` là `Singleton` dùng chung connection; `TrucSuKienNhaThuoc` & `Kho*Sql` là `Transient`
- **C.** `BoPhanBoFefo` & `BoKiemToanChungTu` là `Scoped`; `DichVuKho` & `DichVuDoiTra` là `Singleton` xuyên request
- **D.** `INguoiDungHienTai` là `Singleton` để giữ phiên toàn cục; `BoChonChienLuocGiamGia` là `Transient` riêng lẻ

### Câu 23

Giả sử trong buổi kiểm định sống (Δ), có người đổi `services.AddScoped<INguoiDungHienTai, NguCanhNguoiDungHienTai>()` sang `AddSingleton`. Hậu quả kỹ thuật **nghiêm trọng nhất** trên ASP.NET Core Web API là gì?

- **A.** `KiemTraVaiTro` không biên dịch được vì `AsyncLocal` cấm đọc dữ liệu từ thể hiện `Singleton`
- **B.** Các request đồng thời ghi đè `_idNguoiDung`/`_vaiTro` trên cùng 1 instance, gây lẫn quyền giữa người dùng
- **C.** `DonViCongViecSql` không thể tham gia cùng transaction với `KhoHoaDonSql` khi bán thuốc qua `ThanhToanFacade`
- **D.** `DichVuKho` ném `ObjectDisposedException` ngay khi request đầu tiên kết thúc vòng đời `Scoped`

### Câu 24

Xét `BoKiemToanChungTu.TaoTomTatKiemToan` (minh chứng Cross-Module LSP — Tiêu chí `4.4`). Đọc đoạn code dưới đây và chọn phát biểu **đúng**:

```csharp
foreach (ChungTuCoSo chungTu in cacChungTu)
{
    ArgumentNullException.ThrowIfNull(chungTu);
    if (chungTu.TrangThai == TrangThaiChungTu.HoanTat)
        chungTu.KiemTraBatBienNghiepVu();
    TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
    decimal soTien = chungTu.TinhTongTien();
    ...
}
```

- **A.** Dùng `is`/`as` kiểm tra riêng `HoaDon` và `PhieuNhap` trước khi cộng `tongTienHoanTat`
- **B.** Gọi `KiemTraBatBienNghiepVu()` cho cả chứng từ `Nhap`, `HoanTat` và `DaHuy` trước khi lập tổng kết
- **C.** Xử lý đa hình cả chứng từ `BanHang` lẫn `KhoThuoc` qua `ChungTuCoSo` mà không dùng bất kỳ cast nào
- **D.** Cộng `soTien` vào `tongTienHoanTat` cho cả chứng từ `HoanTat` và `Nhap`, chỉ loại trừ `DaHuy`

### Câu 25

Khi TV2 hỏi chéo TV1 về `BoChonChienLuocGiamGia`, nếu vô tình đăng ký **2 lớp Strategy có cùng mã `Ma`** (không phân biệt hoa/thường), mã nguồn sẽ xử lý ra sao?

```csharp
string maChuanHoa = chienLuoc.Ma.Trim();
if (!traCuu.TryAdd(maChuanHoa, chienLuoc))
{
    throw new NgoaiLeDuLieuKhongHopLe(...);
}
```

- **A.** `TryAdd` trả `false` và constructor ném ngay `NgoaiLeDuLieuKhongHopLe`, ngăn ghi đè âm thầm
- **B.** Indexer `traCuu[maChuanHoa] = chienLuoc` ghi đè chiến lược cũ bằng chiến lược khai báo sau cùng
- **C.** Bỏ qua phần tử trùng lặp và giữ chiến lược đầu tiên mà không ghi log hay ném ngoại lệ
- **D.** Gộp cả hai chiến lược thành một chuỗi giảm giá cộng dồn theo thứ tự trong `_danhSachChienLuoc`

### Câu 26

Đọc `TrucSuKienNhaThuoc.PhatSuKien`. Giả sử **Observer #1** ném ngoại lệ khi xử lý `SuKienHoaDonHoanTat`, còn **Observer #2** có đăng ký `HuyDangKy` ngay bên trong `XuLy`. Hành vi thực tế của `TrucSuKienNhaThuoc` là gì?

```csharp
banChup = danhSach.OfType<IBoQuanSatSuKien<TSuKien>>().ToArray();
...
foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup)
{
    try { boQuanSat.XuLy(suKienMien); }
    catch (Exception ngoaiLe) { Trace.TraceError(...); }
}
```

- **A.** Ném `InvalidOperationException` do sửa collection khi duyệt, và rollback luôn `HoaDon` vừa lưu trong CSDL
- **B.** Dừng ngay tại Observer #1, bỏ qua Observer #2 và khiến middleware trả HTTP `500` về phía React client
- **C.** Không ném lỗi nhưng vẫn hủy giao dịch CSDL qua `_donViCongViec.HoanTacGiaoDich()` ở phía caller gọi
- **D.** Duyệt hết `banChup` an toàn, ghi lỗi Observer #1 bằng `Trace.TraceError`, không ảnh hưởng DB đã Commit

### Câu 27

Trong phần vấn đáp chéo về `BoTaoChuoiVietQrBuilder` (GoF Builder), phát biểu nào dưới đây **đúng 100%** với mã nguồn thật?

```csharp
public sealed partial class BoTaoChuoiVietQrBuilder
{
    public static KetQuaChuoiVietQr TaoChuoi(
        string maBinNganHang, string tenNganHang, string soTaiKhoan,
        string tenChuTaiKhoan, string? tienToNoiDung, string maHoaDon, decimal soTien)
    ...
    public static ushort TinhCrc16CcittFalse(string dauVao)
```

- **A.** Cài đặt Fluent Builder gồm `.DatSoTien(...).DatMaHoaDon(...).Build()` và gọi API VietQR trực tuyến
- **B.** Cung cấp phương thức `static TaoChuoi(...)` offline theo chuẩn EMVCo/NAPAS kèm CRC-16/CCITT-FALSE
- **C.** Dùng mẫu Abstract Factory tạo 3 lớp QR động cho từng ngân hàng và lưu ảnh PNG xuống SQL Server
- **D.** Tính checksum bằng SHA-256 cắt 4 ký tự hex cuối và chỉ hỗ trợ mã hóa đơn có độ dài tối đa 20 ký tự

### Câu 28

Quan sát `DichVuKho` trong `CauHinhPhuThuoc.cs`. Vì sao `IDichVuKho` và `IDichVuTruyVanKho` lại được đăng ký trỏ tới **cùng một instance** `DichVuKho` theo vòng đời `Scoped` thay vì `AddScoped<IDichVuKho, DichVuKho>()` riêng lẻ?

```csharp
services.AddScoped<DichVuKho>();
services.AddScoped<IDichVuKho>(sp => sp.GetRequiredService<DichVuKho>());
services.AddScoped<IDichVuTruyVanKho>(sp => sp.GetRequiredService<DichVuKho>());
```

- **A.** Vì đăng ký `AddScoped<IDichVuKho, DichVuKho>()` rồi `AddScoped<IDichVuTruyVanKho, DichVuKho>()` tạo hai instance khác nhau
- **B.** Để tách `DichVuKho` thành `Singleton` ẩn bên trong nhằm tránh khởi tạo lại `BoPhanBoFefo` mỗi request
- **C.** Để đảm bảo hai hợp đồng ISP dùng chung đúng một thể hiện `DichVuKho` trong cùng phạm vi `Scoped`
- **D.** Vì `IDichVuTruyVanKho` kế thừa `IDichVuKho` nên ASP.NET Core DI báo lỗi nếu đăng ký tách hai dòng

---

## Phần 5 — Sự Thật Mã Nguồn vs Tài Liệu Cũ & XML-Doc Lệch

### Câu 29

Khi GV chấm đối chiếu trực tiếp `Database/01_TaoLuocDo_3NF.sql` + `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql` so với con số ghi trong `Checklist_BTL_HTTTQL_v2026.md`, kết quả **chính xác** trên mã nguồn thật là gì?

- **A.** Checklist ghi `28 FK / 35 index`, nhưng đếm thực tế trong `01_` + `03_` chỉ có `27 FK / 34 index`
- **B.** Checklist ghi `27 FK / 34 index`, nhưng đếm thực tế trong `01_` + `03_` là **`28 FK / 35 index`**
- **C.** Cả Checklist và file SQL đều khớp chính xác `27 FK / 34 index` vì `03_` không thêm index mới nào
- **D.** Checklist ghi `25 FK / 30 index`, nhưng đếm thực tế trong `01_` + `03_` chỉ có `27 FK / 34 index`

### Câu 30

Trong `Database/01_TaoLuocDo_3NF.sql`, ràng buộc kiểm tra giá nhập của bảng `ChiTietPhieuNhap` và cột cờ chặn đổi trả trên bảng/thực thể `Thuoc` thực tế là gì?

```sql
CONSTRAINT CK_ChiTietPhieuNhap_DonGiaNhap CHECK (DonGiaNhap > 0),
```

- **A.** `ChiTietPhieuNhap.DonGiaNhap > 0` (nghiêm ngặt `>`) và `Thuoc.DuocPhepDoiTra` là cờ chặn đổi trả (BR15)
- **B.** `ChiTietPhieuNhap.DonGiaNhap >= 0` (cho phép hàng tặng 0đ) và `Thuoc.DuocPhepDoiTra` nằm ở bảng `LoThuoc`
- **C.** `ChiTietPhieuNhap.DonGiaNhap > 0` và `DichVuDoiTra` chặn đổi trả bằng cách dò tên chuỗi `"Lạnh"` cứng
- **D.** `ChiTietPhieuNhap.DonGiaNhap >= 1000` và cờ `Thuoc.ChoPhepBanLe` dùng thay thế cho quy tắc đổi trả

### Câu 31

Trong buổi vấn đáp chéo, GV mở một vài file trong `src/NhaThuoc.KhoThuoc/DichVu/` và phát hiện tên file **khác với tên class C# bên trong**. Bộ **3 cặp lệch tên file ↔ tên class** đúng của TV2 là bộ nào?

- **A.** `DichVuKho.cs` → `DichVuTonKho`; `DichVuLoThuoc.cs` → `DichVuHanDung`; `DichVuDanhMuc.cs` → `DichVuThuocKho`
- **B.** `DichVuNhapHang.cs` → `DichVuNhapHang`; `DichVuXuatHuyKho.cs` → `DichVuHuyLo`; `DichVuDanhMuc.cs` → `BoXuatKho`
- **C.** `DichVuBanHang.cs` → `DichVuPosBan`; `DichVuDoiTra.cs` → `DichVuHoanTra`; `DichVuBaoCaoKho.cs` → `DichVuThongKe`
- **D.** `DichVuNhapHang.cs` → `DichVuNhapKho`; `DichVuXuatHuyKho.cs` → `DichVuXuatHuy`; `DichVuThanhToanCongNo.cs` → `DichVuCongNoNcc`

### Câu 32

Khi đọc `XML-doc comment` ở một số tệp trong `src/` (ví dụ `DichVuBanHang.cs`, `BoKiemToanChungTu.cs`, `Thuoc.cs`, `IDichVuKho.cs`), nhóm phát hiện điểm bất nhất nào so với **phân công chính thức** trong `Checklist_BTL_HTTTQL_v2026.md`?

```csharp
// Trong BoKiemToanChungTu.cs (XML-doc cũ):
/// Nhận cả PhieuNhap/PhieuXuatHuy/PhieuThanhToanCongNo (TV1) và HoaDon/PhieuDoiTra (TV2) qua ChungTuCoSo với 0 cast.
// Trong DichVuDoiTra.cs (comment đã sửa đúng):
// Đổi/trả thuốc xuyên phân hệ TV1 (BanHang) ↔ TV2 (KhoThuoc) trong 1 ACID Transaction (BR15)
```

- **A.** Checklist chính thức đảo sai: thực tế Lâm Quý Đô phụ trách `KhoThuoc`, còn Hoàng Vũ Tùng phụ trách `BanHang`
- **B.** Cả mã nguồn lẫn Checklist đều thống nhất tuyệt đối 100% rằng `TV1 = KhoThuoc` và `TV2 = BanHang` ở mọi nơi
- **C.** Một số XML-doc cũ còn nhãn đảo (`TV1 = Kho`); phân công chuẩn là **TV1 = `BanHang`, TV2 = `KhoThuoc`**
- **D.** `NhaThuoc.BanHang` không do thành viên nào phụ trách mà nằm trọn bên trong project lõi `NhaThuoc.DungChung`

### Câu 33

Trong `CauHinhPhuThuoc.cs` (dòng 52 & 93) có ghi chú 2 điểm Live OCP (`Factory Method` và `Strategy`), còn `DichVuBaoCaoTongHop.cs` in nhãn `"Thiệt hại xuất hủy (HoanTat TV1)"`. Nếu GV hỏi đâu là **bằng chứng đáng tin cậy nhất** để xác định ai sở hữu phân hệ nào (Khóa 3), câu trả lời đúng nhất là gì?

- **A.** Chỉ dựa vào dòng XML-doc đầu mỗi tệp `.cs` vì trình biên dịch tự động đồng bộ comment khi đổi tên nhánh
- **B.** Đối chiếu `Checklist_BTL_HTTTQL_v2026.md` cùng `git shortlog`/`git blame` trên mã logic từng thư mục project
- **C.** Chỉ đếm số lượng tệp `.Designer.cs` và tài liệu Markdown trong thư mục `docs/` của từng thành viên nhóm
- **D.** Căn cứ duy nhất vào số lần chỉnh sửa `README.md` và `appsettings.json` trong 48 giờ cuối trước buổi chấm

### Câu 34

Khi GV kiểm tra tệp `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql`, vì sao tệp này lại là nguồn phát sinh `+1 FK` và `+1 INDEX` (nâng từ `27 FK / 34 index` lên `28 FK / 35 index`) — thực chất `03_` bổ sung những ràng buộc nào?

```sql
CONSTRAINT FK_QuyDoiDonViThuoc_Thuoc
    FOREIGN KEY (IdThuoc) REFERENCES dbo.Thuoc(IdThuoc) ON DELETE CASCADE,
CREATE INDEX IX_QuyDoiDonViThuoc_IdThuoc ON dbo.QuyDoiDonViThuoc(IdThuoc);
CREATE UNIQUE NONCLUSTERED INDEX UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo ...
```

- **A.** Thêm bảng `LichSuGia` có FK tới `HoaDon` và 1 chỉ mục tổng hợp duy nhất trên bảng `PhieuDoiTra`
- **B.** Thêm 2 FK nối `KhachHang` sang `PhieuXuatHuy` và xóa 1 chỉ mục trùng lặp trên bảng `LoThuoc`
- **C.** Thêm 1 FK nối `NguoiDung` sang `NhaCungCap` và 1 chỉ mục mới trên cột `LyDoHuy` của bảng `HoaDon`
- **D.** Thêm bảng `QuyDoiDonViThuoc` (FK cascade về `Thuoc`) kèm 2 chỉ mục (`IX_` và unique `UX_`)

---

## Phần 6 — Tính Điểm 2 Cổng Chặn, 5 Khóa Chặn & Hệ Số Cá Nhân

### Câu 35

Theo `huongdanchamdiem.md`, giả sử Nhóm A có Trục I đạt **`4.00 / 4.00`**, Trục II đạt **`2.40 / 6.00`** (`F28 = 6.40`), `G_Product = PASS`. Hãy tính chính xác `G_Epistemic`, điểm thực tính nhóm `F31` và điểm chốt làm tròn bước `0.5` (`F32`)?

```text
// huongdanchamdiem.md:
// F31 = MIN(F28, F29, F30)
// F32 = ROUND(F31 * 2, 0) / 2
```

- **A.** `G_Epistemic = WARN_DEEP` (trần `6.5`), `F31 = 6.40`, `F32 = 6.5`
- **B.** `G_Epistemic = PASS` (trần `10.0`), `F31 = 6.40`, `F32 = 6.5`
- **C.** `G_Epistemic = FAIL_DEEP` (trần `3.5`), `F31 = 3.50`, `F32 = 3.5`
- **D.** `G_Epistemic = WARN_DEEP` (trần `6.5`), `F31 = 6.50`, `F32 = 6.5`

### Câu 36

Một nhóm khác có sản phẩm rất đẹp (`Trục I = 3.75 / 4.00`, `G_Product = PASS`), nhưng khi vấn đáp cả hai thành viên đều không giải thích được code lõi nên `Trục II = 1.50 / 6.00` (`F28 = 5.25`). Điểm thực tính nhóm `F31` và điểm chốt `F32` bằng bao nhiêu?

- **A.** `F31 = 5.25`, `F32 = 5.5` vì tổng điểm 2 trục vẫn vượt ngưỡng trung bình `5.0` khi cộng trực tiếp
- **B.** `F31 = 4.50`, `F32 = 4.5` vì hệ thống tính theo trung bình điều hòa giữa `Trục I` và `Trục II`
- **C.** `F31 = 3.50`, `F32 = 3.5` [F HUST] vì `Trục II < 1.80` kích hoạt `FAIL_DEEP` (trần `3.5`)
- **D.** `F31 = 5.25`, `F32 = 5.0` vì `G_Epistemic` chỉ khóa trần tối đa ở `6.5` chứ không hạ dưới `5.25`

### Câu 37

Giả sử một nhóm đạt `F31 = 9.00` (`G_Product = PASS`, `G_Epistemic = PASS`). TV1 làm chuẩn (`E33 = 1.00`), còn TV2 chỉ đóng góp `24%` Git và trượt câu hỏi chéo nên bị áp `E34 = 0.70`. Theo đúng công thức `F33 / F34` (bước `0.5`) trong `huongdanchamdiem.md`, điểm cá nhân của TV1 và TV2 là bao nhiêu?

```text
// F33 = ROUND(F31 * E33 * 2, 0) / 2
// F34 = ROUND(F31 * E34 * 2, 0) / 2
```

- **A.** TV1 = `9.0`, TV2 = `6.0` (vì `9.00 * 0.70 = 6.30` làm tròn xuống `6.0`)
- **B.** TV1 = `9.0`, TV2 = `7.0` (vì `9.00 * 0.70 = 6.30` làm tròn lên mốc nguyên `7.0`)
- **C.** TV1 = `7.5`, TV2 = `7.5` (vì hệ thống lấy trung bình điều hòa `2*9.0*6.3/(9.0+6.3)` cho cả nhóm)
- **D.** TV1 = `9.0`, TV2 = `6.5` (vì `9.00 * 0.70 = 6.30`, `ROUND(12.6, 0) / 2 = 6.5`)

### Câu 38

Theo quy tắc **KHÔNG PHẠT KÉP** và **5 Khóa chặn** trong `huongdanchamdiem.md`, nếu sản phẩm nhóm hoàn chỉnh, Trục II cao (`F31 = 8.50`), nhưng phát hiện TV2 **rửa commit giả** và không hiểu chính code đứng tên mình, cách xử lý đúng là gì?

- **A.** Kích hoạt `WARN_SCOPE` hạ điểm chung của cả TV1 lẫn TV2 xuống trần `6.0` rồi nhân thêm hệ số `0.50`
- **B.** Giữ nguyên `F31 = 8.50` cho TV1 (`E33 = 1.00 → 8.5`) và áp `E34 = 0.00` (điểm `0.0` [F riêng]) cho TV2
- **C.** Giữ nguyên điểm TV1 và TV2 bằng `ROUND(8.5 * 0.50 * 2, 0) / 2 = 4.5` vì phải chia đôi trách nhiệm nhóm
- **D.** Kích hoạt `FAIL_DEEP` cho cả nhóm xuống trần `3.5` để bảo đảm tính đồng nhất trên bảng điểm lớp

### Câu 39

Kiểm tra **5 Khóa chặn** đối với **Khóa 4 (Unit Test / Mutation)** và **Khóa 1 (Class Bloat / Anemic Model)**: trường hợp nào dưới đây mô tả **đúng** cách phát hiện và chế tài trong `huongdanchamdiem.md`?

- **A.** Khóa 4 sửa 1 toán tử/biên lõi rồi chạy test; nếu vẫn PASS hết thì hạ tiêu chí 5.1–5.3 xuống D/F
- **B.** Khóa 1 tính cả `*.Designer.cs`, `Program.cs` và Enum 2 giá trị vào tổng lớp để tăng quy mô UML
- **C.** Khóa 2 yêu cầu tối thiểu 60% số bảng CSDL là bảng danh mục đơn (lookup) để giảm tải truy vấn JOIN
- **D.** Khóa 5 công nhận `Repository` và `Singleton` đơn giản là mẫu GoF đa hình miễn đặt tên rõ trong UML

### Câu 40

Trong quy đổi điểm **Nhóm 6 (`PharmCare Pro`)** theo `Checklist_BTL_HTTTQL_v2026.md`, giả sử trước bảo vệ nhóm muốn **kiểm chứng toán học** giữa `F31 = MIN(F28, F29, F30)` và **trung bình điều hòa** `H = 2*x*y/(x+y)` của 2 trục (quy đổi về thang 10: `x = TrụcI / 4 * 10`, `y = TrụcII / 6 * 10`). Với `Trục I = 4.00/4.00` (`x = 10`) và `Trục II = 1.50/6.00` (`y = 2.5`), nhận xét nào **đúng**?

- **A.** `H = 4.00` và `F31 = 5.50`, chứng tỏ cổng chặn `G_Epistemic` cho điểm cao hơn trung bình điều hòa
- **B.** `H = 6.25` và `F31 = 5.50`, chứng tỏ `huongdanchamdiem.md` đang dùng công thức trung bình điều hòa để chấm
- **C.** `H = 4.00` trong khi `F31 = MIN(5.50, 10.0, 3.5) = 3.50`, vì rubric dùng cổng chặn chứ không dùng `H`
- **D.** `H = 3.50` trùng khít với `F31 = 3.50`, nên `FAIL_DEEP` thực chất được suy ra từ công thức `H`

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **C** | Đúng thứ tự gọi thực tế: `BanHangController` → `ThanhToanFacade.PhanBoVaThemDongHoaDon` → `DichVuKho.PhanBoVaTruKhoFefo` → `BoPhanBoFefo.PhanBo` → `LoThuoc.TruTonKho`. Nhiễu A đảo `BoPhanBoFefo` trước `DichVuKho`; nhiễu B gọi `DichVuKho` trước `ThanhToanFacade`; nhiễu D sai nhánh sang `BoApDungGiamGiaThanhToan`. |
| 2 | **A** | `ThucThiGiaoDichBanHang` đã gọi `_donViCongViec.XacNhanGiaoDich()`, nên `_giaoDich` đã `null` (`DangCoGiaoDich == false`) và `_cacHanhDongSauCommit` đã chạy xong trong `XacNhanGiaoDich` trước khi `HoanTatBanHang` phát `SuKienHoaDonHoanTat`. Nhiễu B/C/D hiểu sai thời điểm Commit. |
| 3 | **D** | Với `HoanTonVeKho = false`, dòng thuốc được đưa vào `danhSachHangLoi` và gọi `_dichVuKho.GhiNhanHangLoiChoXuatHuy(...)` để sinh phiếu xuất hủy nháp tiền tố `PXH-RT-` mà không cộng lại tồn kho bán lẻ. Nhiễu A/B/C mô tả sai hợp đồng `IDichVuKho`. |
| 4 | **B** | `DamBaoKhongCoPhieuDoiTraHieuLuc` kiểm tra `TrangThai == HoanTat \|\| TrangThai == Nhap` rồi ném `NgoaiLeQuyTacNghiepVu` (middleware ánh xạ HTTP `422`); khối `catch` gọi `_donViCongViec.HoanTacGiaoDich()` trước khi `throw`. |
| 5 | **B** | Kiểm tra `boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true` nằm ngay trong `DichVuKho.PhanBoVaTruKhoFefo`, ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`) trước khi gọi `_khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc`. |
| 6 | **A** | `DichVuKho.PhatBanChupTonKho` đăng ký callback vào `IDangKySauCommit.DangKySauCommit` khi đang trong transaction; còn `DichVuXuatHuy.DuyetPhieuXuatHuy` gọi `PhatSuKienTonKhoThayDoi(...)` trực tiếp sau khi `_donViCongViec.XacNhanGiaoDich()` hoàn tất. |
| 7 | **D** | Đúng thứ tự trong `DichVuDoiTra.HuyPhieuDoiTra`: `_khoPhieuDoiTra.CapNhatTrangThai` → `_dichVuKho.TruTonLoCuThe` → `khachHang.TichDiem` (hoàn lại điểm đã trừ lúc đổi trả) → `_khoKhachHang.CapNhatDiemVaHang` → `_donViCongViec.XacNhanGiaoDich`. |
| 8 | **C** | Khi `tongKhaDung < soLuongYeuCau && tongTruocKhiKhoa >= soLuongYeuCau`, Debugger dừng đúng dòng thuốc bị khóa do cận hạn (trước khi ném `NgoaiLeQuyTacNghiepVu`). Nhiễu A/B/D không bắt đúng tình huống thiếu do khóa cận hạn. |
| 9 | **A** | Trong `XacNhanGiaoDich()`, nếu `_giaoDich.Commit()` ném `SqlException`, biến `daXacNhan` vẫn là `false`, `finally` xóa `_cacHanhDongSauCommit` và gán `_giaoDich = null`, nên không action sau commit nào được chạy. |
| 10 | **D** | `InvalidOperationException` không thuộc cây `NgoaiLeNghiepVuNhaThuoc`, nên rơi vào nhánh `default` của `BoXuLyNgoaiLeNghiepVuMiddleware`, trả HTTP `500`, `maLoi = "INTERNAL_SERVER_ERROR"` và thông báo chung không lộ stack trace. |
| 11 | **B** | Khớp nguyên văn `switch (ngoaiLe)` trong `BoXuLyNgoaiLeNghiepVuMiddleware.cs`: `NgoaiLeKhongDuTonKho` → `409 Conflict` kèm `{ idThuoc, soLuongYeuCau, soLuongKhaDung }`; `NgoaiLeChuyenTrangThaiKhongHopLe` → `422 UnprocessableEntity` kèm `{ trangThaiHienTai, trangThaiMucTieu }`. |
| 12 | **C** | `DonViCongViecSql.BatDauGiaoDich()` kiểm tra `if (_giaoDich is not null)` và ném `NgoaiLeQuyTacNghiepVu`, được middleware ánh xạ thành HTTP `422`. |
| 13 | **D** | Do mỗi lần đổi trả có giảm giá đều làm tròn đơn giá hoàn (`AwayFromZero`), tích lũy nhiều lần có thể vượt `hoaDonGoc.TongThanhToan`; đoạn code giới hạn lại bằng `Math.Floor(hanMucChoDongNay / matHang.SoLuongTra)` để giữ bất biến BR15. |
| 14 | **A** | `ThucThiGiaoDichBanHang` khai báo kiểu trả về `HoaDon` (không nullable), nên nếu xóa `throw;` trong `catch`, trình biên dịch C# báo lỗi CS0161 (không phải mọi đường dẫn mã đều trả giá trị). |
| 15 | **C** | `LoThuoc.DaHetHanTai(ngayThamChieu)` dùng `HanSuDung.Date <= ngayThamChieu.Date`. Do đó khi `HanSuDung == ngayThamChieu`, lô đang `HetTon` khi hoàn tồn (`SoLuongTon > 0`) sẽ chuyển sang `HetHan` thay vì `DangBan`. |
| 16 | **B** | Biểu thức là `(lo.HanSuDung.Date - ngayBan.Date).Days > soNgayKhoaCanHan`. Với `9 > 9` cho `false`, lô bị khóa xuất bán. |
| 17 | **A** | `HoaDon.Huy` kiểm tra `khoangThoiGian > TimeSpan.FromHours(gioiHanGio)`. Tại mốc đúng tròn `24h`, điều kiện là `false` nên Quản trị viên vẫn hủy được (nếu không còn phiếu đổi trả hiệu lực). |
| 18 | **C** | Ở luồng đổi trả hàng lỗi (`HoanTonVeKho = false`), tồn kho không hề được cộng lại; đến khi Admin duyệt `PhieuXuatHuy`, điều kiện `if (!phieu.TuPhieuDoiTraHangLoi)` (tiền tố `PXH-RT-`) bỏ qua `lo.XuatHuyTonKho(...)` để tránh trừ tồn lần 2. |
| 19 | **D** | Phát biểu D **SAI** vì comment và logic trong `KiemTraVaiTro.cs` chặn cứng: khi `chiQuanTriVien == true`, hệ thống bỏ qua `CacVaiTroChucNangDong.Value` (`AsyncLocal`), nên ma trận động không bao giờ nâng quyền `DuocSi` vào chốt chỉ dành cho `QuanTriVien`. |
| 20 | **B** | Không có guard `DangCoGiaoDich`, `TaoLenh` vẫn chạy với `lenhSql.Transaction = null` (auto-commit từng câu lệnh). Nếu bước lưu `HoaDon` hoặc `CapNhatDiemVaHang` lỗi sau đó, lệnh trừ tồn đã commit không thể rollback. |
| 21 | **D** | `maTho` = `"PXH-RT-" + maChuan` có độ dài `7 + 28 = 35 > 30`, nên nhánh false lấy `$"PXH-RT-{maChuan[^23..]}"`: tổng đúng `30` ký tự và giữ nguyên tiền tố `PXH-RT-` để `TuPhieuDoiTraHangLoi` vẫn trả `true`. |
| 22 | **A** | Khớp `CauHinhPhuThuoc.cs`: `TrucSuKienNhaThuoc`, `BoPhanBoFefo`, `BoKiemToanChungTu`, các `Kho*Sql` là `Singleton`; `NguCanhNguoiDungHienTai`, `DonViCongViecSql`, `BoChonChienLuocGiamGia`, `DichVuKho`, `ThanhToanFacade` là `Scoped`. |
| 23 | **B** | `NguCanhNguoiDungHienTai` lưu trạng thái phiên người dùng trên field `_idNguoiDung`/`_vaiTro` (có `lock` chỉ đảm bảo atomic, không cô lập giữa request). Đổi sang `Singleton` khiến mọi người dùng dùng chung 1 phiên và lẫn quyền. |
| 24 | **C** | `BoKiemToanChungTu.TaoTomTatKiemToan` duyệt `IEnumerable<ChungTuCoSo>` không dùng `is`/`as`/cast, gọi phương thức ảo `KiemTraBatBienNghiepVu()` (chỉ khi `HoanTat`), `LayTomTatSoCai()` và `TinhTongTien()`. |
| 25 | **A** | `BoChonChienLuocGiamGia` dùng `traCuu.TryAdd(maChuanHoa, chienLuoc)` và ném `NgoaiLeDuLieuKhongHopLe` nếu trùng mã thay vì ghi đè bằng indexer. |
| 26 | **D** | `TrucSuKienNhaThuoc.PhatSuKien` chụp `banChup = ...ToArray()` bên trong `lock` rồi duyệt ngoài `lock` kèm `try/catch` ghi `Trace.TraceError`, nên Observer #1 ném lỗi hay Observer #2 gọi `HuyDangKy` đều không làm sập luồng hay ảnh hưởng DB đã Commit. |
| 27 | **B** | Khác với ví dụ Fluent Builder lý thuyết, `BoTaoChuoiVietQrBuilder` trong repo là `public sealed partial class` cung cấp hàm `static TaoChuoi(...)` sinh chuỗi EMVCo/NAPAS offline kèm CRC-16/CCITT-FALSE. |
| 28 | **C** | Đăng ký `DichVuKho` trước rồi ánh xạ `IDichVuKho` và `IDichVuTruyVanKho` về `sp.GetRequiredService<DichVuKho>()` giúp 2 hợp đồng ISP dùng chung cùng 1 thể hiện `Scoped` trong mỗi request HTTP. |
| 29 | **B** | Tài liệu `Checklist_BTL_HTTTQL_v2026.md` ghi `27 FK / 34 index`, nhưng đếm thực tế trên cả `01_TaoLuocDo_3NF.sql` + `03_BoSungQuyDoiDonViVaDinhMuc.sql` cho kết quả **`28 FK / 35 index`** (chênh lệch +1 FK và +1 index do bảng `QuyDoiDonViThuoc` ở file `03_`). |
| 30 | **A** | `01_TaoLuocDo_3NF.sql` có `CONSTRAINT CK_ChiTietPhieuNhap_DonGiaNhap CHECK (DonGiaNhap > 0)` và `Thuoc.DuocPhepDoiTra` là cờ chặn đổi trả được `DichVuDoiTra` kiểm tra theo BR15. |
| 31 | **D** | Đúng 3 cặp tên file lệch tên class ở TV2: `DichVuNhapHang.cs` → `DichVuNhapKho`, `DichVuXuatHuyKho.cs` → `DichVuXuatHuy`, `DichVuThanhToanCongNo.cs` → `DichVuCongNoNcc`. |
| 32 | **C** | Một số XML-doc cũ (như `BoKiemToanChungTu.cs`, `Thuoc.cs`, `IDichVuKho.cs`) còn nhãn đảo ngược, nhưng phân công chính thức trong Checklist và `CauHinhPhuThuoc.cs` là **TV1 = `NhaThuoc.BanHang` (Lâm Quý Đô), TV2 = `NhaThuoc.KhoThuoc` (Hoàng Vũ Tùng)**. |
| 33 | **B** | Để kiểm toán phân công dọc và chống nhãn comment lỗi thời (Khóa 3), phải đối chiếu `Checklist_BTL_HTTTQL_v2026.md` kết hợp `git shortlog`/`git blame` trên mã logic thực chất của từng thư mục project. |
| 34 | **D** | `03_BoSungQuyDoiDonViVaDinhMuc.sql` tạo bảng `QuyDoiDonViThuoc` có 1 FK (`FK_QuyDoiDonViThuoc_Thuoc`) và 2 index (`IX_QuyDoiDonViThuoc_IdThuoc`, `UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo`), giải thích chính xác sự chênh lệch đếm FK/Index. |
| 35 | **A** | `Trục II = 2.40` nằm trong `[1.80, 3.00)` nên `G_Epistemic = WARN_DEEP` (trần `6.5`). `F31 = MIN(6.40, 10.0, 6.5) = 6.40`. Làm tròn bước `0.5`: `ROUND(6.40 * 2, 0) / 2 = ROUND(12.8, 0) / 2 = 13 / 2 = 6.5`. |
| 36 | **C** | `Trục II = 1.50 < 1.80` tự động kích hoạt `G_Epistemic = FAIL_DEEP` (trần `3.5`). Do đó `F31 = MIN(5.25, 10.0, 3.5) = 3.50` và `F32 = 3.5` [F HUST], dù sản phẩm chạy đẹp. |
| 37 | **D** | TV1: `ROUND(9.00 * 1.00 * 2, 0) / 2 = 9.0`. TV2: `9.00 * 0.70 = 6.30` → `ROUND(6.30 * 2, 0) / 2 = ROUND(12.6, 0) / 2 = 13 / 2 = 6.5`. |
| 38 | **B** | Nguyên tắc **không phạt kép** và **Khóa 3**: chấm `F31` theo chất lượng thực tế của nhóm/sản phẩm, sau đó giữ `E33 = 1.00` cho thành viên làm thật và áp `E34 = 0.00` (điểm `0.0` [F riêng]) cho thành viên rửa commit giả/không hiểu code đứng tên mình. |
| 39 | **A** | Khóa 4 kiểm chứng bằng Mutation Check (sửa sai 1 toán tử/biên/hệ số trong code lõi); nếu toàn bộ test vẫn PASS (mutant sống sót) thì hạ 5.1–5.3 xuống D/F. Nhiễu B/C/D đều ngược với `huongdanchamdiem.md`. |
| 40 | **C** | Tính tay: `H = 2 * 10 * 2.5 / (10 + 2.5) = 50 / 12.5 = 4.00`, còn theo `huongdanchamdiem.md`: `F28 = 4.00 + 1.50 = 5.50`, `G_Epistemic = FAIL_DEEP` (`F30 = 3.5`), nên `F31 = MIN(5.50, 10.0, 3.5) = 3.50` — rubric dùng cổng chặn `MIN`, không dùng trung bình điều hòa. |

</details>
