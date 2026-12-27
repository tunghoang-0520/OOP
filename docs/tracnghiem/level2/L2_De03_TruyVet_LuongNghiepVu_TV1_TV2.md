# Level 2 — Đề 03: Truy vết Luồng nghiệp vụ TV1 ↔ TV2 & Lược đồ 3NF (`PharmCare Pro`)

> **Ánh xạ Checklist:** `Tiêu chí 1.1, 1.2, 3.1, 3.2, 3.3 & Khóa 2`  
> **Phạm vi mã nguồn & tài liệu:** `DichVuBanHang.cs`, `DichVuDoiTra.cs`, `DichVuBaoCaoTongHop.cs`, `ThanhToanFacade.cs`, `DichVuKho.cs`, `DichVuNhapHang.cs`, `DichVuXuatHuyKho.cs`, `DichVuThanhToanCongNo.cs`, `DichVuBaoCaoKho.cs`, `LoThuoc.cs`, `KhoBaoCaoTongHopSql.cs`, `01_TaoLuocDo_3NF.sql`, `03_BoSungQuyDoiDonViVaDinhMuc.sql`, `01_BFD_Diagram.md`, `02_UseCase_Diagram.md`  
> **Số câu:** 40 câu trắc nghiệm chuyên sâu (Level 2 — Vận dụng & Truy vết Code `A ↔ B`).  
> **Lưu ý phân công chính thức:** **TV1 = `NhaThuoc.BanHang`** (Lâm Quý Đô), **TV2 = `NhaThuoc.KhoThuoc`** (Hoàng Vũ Tùng).

---

## Phần 1: Sơ đồ BFD, Use Case & Ranh giới sở hữu `TV1 ↔ TV2` (`UC04–UC12`, `F1–F6`)

### Câu 1
Dựa vào bảng phân định sở hữu trong `docs/Diagrams/02_UseCase_Diagram.md`, tập hợp các Use Case nào **có** giao dịch, truy vấn JOIN hoặc sự kiện liên phân hệ `TV1 ↔ TV2`?

- **A.** `UC03, UC04, UC05, UC06, UC10` vì đều đọc hoặc ghi trực tiếp vào bảng `dbo.Thuoc` dùng chung của hệ thống.
- **B.** `UC04, UC07, UC08, UC09, UC11` vì `UC04` duyệt nhập kho làm thay đổi số tồn khả dụng cho quầy bán lẻ POS.
- **C.** `UC07, UC08, UC09, UC11, UC12` thông qua `IDichVuKho`, `HoanTonLoThuoc`, truy vấn JOIN và `ITrucSuKienNhaThuoc`.
- **D.** `UC05, UC07, UC08, UC09, UC12` vì `UC05` duyệt phiếu xuất hủy có thể bắt nguồn từ chứng từ đổi trả hàng lỗi.

### Câu 2
Trong phân hệ **TV2 (`NhaThuoc.KhoThuoc/DichVu/`)**, một số tệp `.cs` có tên tệp khác với tên lớp cài đặt bên trong. Phát biểu nào dưới đây **SAI** khi ánh xạ tệp nguồn, lớp dịch vụ và Use Case?

- **A.** Tệp `DichVuThanhToanCongNo.cs` khai báo lớp `DichVuThanhToanCongNoNcc` phục vụ `UC06` và `F3.4`.
- **B.** Tệp `DichVuNhapHang.cs` khai báo lớp `DichVuNhapKho` phục vụ nghiệp vụ nhập kho tại `UC04` và `F3.1`.
- **C.** Tệp `DichVuXuatHuyKho.cs` khai báo lớp `DichVuXuatHuy` phục vụ kiểm kê và xuất hủy tại `UC05` và `F3.3`.
- **D.** Tệp `DichVuKho.cs` khai báo lớp `DichVuKho` cài đặt đồng thời hai hợp đồng `IDichVuKho` và `IDichVuTruyVanKho`.

### Câu 3
Đối chiếu bảng ánh xạ `BFD ↔ Giao diện React ↔ Controller ↔ Service` trong `docs/Diagrams/01_BFD_Diagram.md`:

```text
| F3.3 | Kiểm kê & Xuất hủy | TV2 | TrangXuatHuyKho.tsx     | XuatHuyController   | DichVuXuatHuy      |
| F4.3 | Đổi / Trả hàng     | TV1 | TrangDoiTraHang.tsx     | DoiTraController    | DichVuDoiTra       |
| F5.2 | BC02 Nhập & CN     | TV2 | TrangBaoCaoNhapHang...  | BaoCaoController    | DichVuBaoCaoKho    |
| F6.3 | BC05 Lợi nhuận gộp | LPH | TrangBaoCaoLoiNhuan.tsx | BaoCaoController    | DichVuBaoCaoTongHop|
```

Khi thực hiện **F4.3 (đổi/trả hàng có dòng không hoàn tồn về kho)**, chuỗi gọi xuyên tầng nào khớp đúng với mã nguồn hiện tại?

- **A.** `DoiTraController` gọi `DichVuXuatHuy.TaoPhieuXuatHuyTam` rồi tự cộng điểm khách hàng sau khi commit thành công.
- **B.** `DoiTraController` gọi `ThanhToanFacade.HuyHoaDon` để hoàn toàn bộ hóa đơn gốc trước khi tạo chứng từ mới.
- **C.** `DoiTraController` gọi `DichVuNhapKho.DuyetPhieuNhap` nhằm tạo một lô hàng lỗi mới tách biệt khỏi lô gốc.
- **D.** `DoiTraController` gọi `DichVuDoiTra.TaoVaHoanTatDoiTra`, rồi ủy quyền `IDichVuKho.GhiNhanHangLoiChoXuatHuy`.

### Câu 4
Xét ma trận quyền mặc định của hai tác nhân `ThuKho` và `DuocSi` trong `docs/Diagrams/02_UseCase_Diagram.md`. Phát biểu nào dưới đây là **ĐÚNG**?

- **A.** `DuocSi` được thực hiện `UC08` (hủy hóa đơn) và `UC09` (đổi trả) trong vòng 24 giờ kể từ lúc lập chứng từ.
- **B.** `ThuKho` được lập phiếu tại `UC05` và truy cập `UC10` (xem), nhưng bị chặn duyệt xuất hủy theo `BR04`.
- **C.** `DuocSi` được duyệt `UC05` đối với lô hàng lỗi do `PXH-RT-` sinh ra từ chính ca bán hàng của mình.
- **D.** `ThuKho` được gọi `UC11` bao gồm cả báo cáo lợi nhuận gộp `BC05` khi không truyền tham số nhân viên lập.

### Câu 5
Xem đoạn mã trong `DichVuBaoCaoTongHop.cs` (`TaoYeuCauXuatBc05`):

```csharp
var tongHop = new Dictionary<string, string>
{
    ["Số hóa đơn hoàn tất / Đã hủy"] = $"{tomTat.SoHoaDonHoanTat:#,##0} / {tomTat.SoHoaDonDaHuy:#,##0}",
    ["Tổng giá trị nhập kho (TV1)"] = $"{tomTat.TongGiaTriNhap:#,##0} VNĐ",
    ["Tiền hoàn đổi trả (HoanTat — BR15)"] = $"{tomTat.TongTienHoanDoiTra:#,##0} VNĐ",
    ["Thiệt hại xuất hủy (HoanTat TV1)"] = $"{tomTat.TongThietHaiXuatHuy:#,##0} VNĐ",
    ["Lợi nhuận gộp liên phân hệ"] = $"{tomTat.LoiNhuanGop:#,##0} VNĐ ({tomTat.BienLoiNhuanGopPhanTram:0.##}%)"
};
```

Nhận định nào giải thích **chính xác** nhãn `(TV1)` xuất hiện ở hai khóa `Tổng giá trị nhập kho` và `Thiệt hại xuất hủy`?

- **A.** Nhãn cũ bị đảo; thực tế `PhieuNhap` và `PhieuXuatHuy` đều thuộc phân hệ TV2 (`NhaThuoc.KhoThuoc`).
- **B.** Khi xuất PDF/Excel cho `BC05`, `DichVuBaoCaoTongHop` tự động chuyển quyền sở hữu hai bảng kho sang phân hệ TV1.
- **C.** Dữ liệu nhập kho và xuất hủy được tính từ `dbo.HoaDon` và `dbo.PhieuDoiTra` nên gắn nhãn `(TV1)` là hoàn toàn khớp.
- **D.** Phân hệ TV1 lưu bản sao `TongGiaTriNhap` trong `NhaThuoc.BanHang` để tránh tham chiếu chéo sang tầng `KhoThuoc`.

### Câu 6
Trong sơ đồ Use Case `docs/Diagrams/02_UseCase_Diagram.md`:

```mermaid
UC07 -.->|"<<include>>"| UC07a
UC07b -.->|"<<extend>>"| UC07
UC07c -.->|"<<extend>>"| UC07
UC11a -.->|"<<extend>>"| UC11
```

Mối quan hệ nào phản ánh **chính xác** hành vi bắt buộc so với tùy chọn của `UC07` và `UC11`?

- **A.** Áp dụng khuyến mãi (`UC07b`) là `<<include>>` bắt buộc, còn phân bổ FEFO (`UC07a`) là `<<extend>>` khi khách mua kê đơn.
- **B.** Tạo mã VietQR (`UC07c`) là `<<include>>` bắt buộc với mọi hóa đơn, kể cả khi khách chọn thanh toán tiền mặt.
- **C.** FEFO (`UC07a`) bắt buộc trong `UC07`, còn Strategy (`UC07b`), VietQR (`UC07c`), xuất tệp (`UC11a`) là tùy chọn.
- **D.** Xuất Excel/PDF (`UC11a`) là `<<include>>` của `BC05`, nên mọi lần xem báo cáo lợi nhuận đều ghi tệp ra đĩa máy chủ.

---

## Phần 2: Luồng Kho thuốc TV2 (`DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc`, `DichVuKho`)

### Câu 7
Xét đoạn mã duyệt phiếu nhập trong `DichVuNhapHang.cs` (`DichVuNhapKho.DuyetPhieuNhap`):

```csharp
cacLoMoiTao = phieuNhap.DuyetPhieu(thoiDiemHieuLuc);
_khoPhieuNhap.CapNhat(phieuNhap, _donViCongViec);
foreach (var lo in cacLoMoiTao)
    _khoLoThuoc.Them(lo, _donViCongViec);
if (phieuNhap.SoTienTangCongNo > 0m) {
    nhaCungCap.TangCongNo(phieuNhap.SoTienTangCongNo, thoiDiemHieuLuc);
    _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
}
_donViCongViec.XacNhanGiaoDich();
```

Nếu `nhaCungCap.TangCongNo(...)` ném ngoại lệ ngay trước `_khoNhaCungCap.CapNhat(...)`, trạng thái CSDL và sự kiện `SuKienTonKhoThayDoi` sẽ ra sao?

- **A.** Các lô thuốc mới đã được lưu vào `dbo.LoThuoc`, nhưng công nợ NCC không tăng và không phát sự kiện tồn kho.
- **B.** Giao dịch hoàn tác toàn bộ `PhieuNhap` và `LoThuoc`, nhưng `PhatSuKienTonKho` vẫn chạy trong khối `finally`.
- **C.** `PhieuNhap` giữ trạng thái `HoanTat` để thủ kho cập nhật nợ bù, còn toàn bộ `LoThuoc` mới tạo bị rollback sạch.
- **D.** Khối `catch` gọi `HoanTacGiaoDich()` hủy toàn bộ phiếu, lô, công nợ mới và không phát `SuKienTonKhoThayDoi`.

### Câu 8
Xem đoạn mã hủy phiếu nhập đã duyệt trong `DichVuNhapHang.cs` (`DichVuNhapKho.HuyPhieuNhap`):

```csharp
IReadOnlyList<LoThuoc> cacLo = _khoLoThuoc.LayTheoIdPhieuNhap(idPhieuNhap, _donViCongViec);
bool coLoDaSuDung = cacLo.Any(lo => !lo.CoTheHuyPhieuNhap());
phieuNhap.HuyPhieu(coLoDaSuDung, lyDo, thoiDiemHieuLuc);
foreach (var lo in cacLo)
{
    lo.DanhDauHuyDoPhieuNhap(thoiDiemHieuLuc);
    _khoLoThuoc.CapNhat(lo, _donViCongViec);
    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
}
```

Giả sử phiếu nhập `PN-01` có 2 lô: Lô A còn nguyên `SoLuongTon == SoLuongNhapBanDau`, Lô B đã bán 1 đơn vị (`SoLuongTon == SoLuongNhapBanDau - 1`). Chuyện gì xảy ra khi gọi `HuyPhieuNhap(idPN01)`?

- **A.** Lô A bị đánh dấu `DaHuy`, Lô B được bỏ qua an toàn và công nợ NCC chỉ giảm phần giá trị của Lô A.
- **B.** `coLoDaSuDung` là `true`, `phieuNhap.HuyPhieu` chặn hủy toàn bộ phiếu và rollback giữ nguyên cả hai lô.
- **C.** `HuyPhieuNhap` chỉ chặn khi `TrangThai` của phiếu là `Nhap`, còn với `HoanTat` sẽ tự động sinh phiếu xuất hủy bù.
- **D.** `CoTheHuyPhieuNhap()` chỉ kiểm tra `SoLuongTon > 0`, nên Lô B vẫn bị hủy nếu trong kho còn ít nhất 1 đơn vị.

### Câu 9
Quan sát đoạn mã tạo phiếu xuất hủy tạm trong `DichVuXuatHuyKho.cs`:

```csharp
phieuXuatHuy.KiemTraBatBienNghiepVu();
if (phieuXuatHuy.TuPhieuDoiTraHangLoi)
{
    throw new NgoaiLeDuLieuKhongHopLe(
        $"Mã phiếu xuất hủy không được bắt đầu bằng tiền tố hệ thống '{PhieuXuatHuy.TienToTuPhieuDoiTra}'.");
}
```

Nếu thủ kho gửi yêu cầu tạo mới phiếu xuất hủy có mã `PXH-RT-20260501`, kết quả qua `BoXuLyNgoaiLeNghiepVuMiddleware` là gì?

- **A.** Hệ thống ném `NgoaiLeQuyTacNghiepVu` và trả về HTTP `422 Unprocessable Entity` để báo trùng quy ước mã hệ thống.
- **B.** Hệ thống ném `NgoaiLeKhongCoQuyenTruyCap` và trả về HTTP `403 Forbidden` vì tiền tố này chỉ dành cho quản trị viên.
- **C.** Hệ thống tự động cắt bỏ tiền tố `PXH-RT-` ở tầng dịch vụ rồi vẫn lưu phiếu tạm với trạng thái `TrangThaiChungTu.Nhap`.
- **D.** Hệ thống ném `NgoaiLeDuLieuKhongHopLe` và trả về HTTP `400 Bad Request` do chạm tiền tố dành riêng `PXH-RT-`.

### Câu 10
Xem đoạn mã duyệt phiếu xuất hủy trong `DichVuXuatHuyKho.cs` (`DichVuXuatHuy.DuyetPhieuXuatHuy`):

```csharp
foreach (var dong in phieu.DanhSachChiTiet)
{
    LoThuoc lo = _khoLoThuoc.LayTheoId(dong.IdLoThuoc, _donViCongViec)
        ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{dong.IdLoThuoc}.");

    if (!phieu.TuPhieuDoiTraHangLoi)
    {
        lo.XuatHuyTonKho(dong.SoLuongXuatHuy, thoiDiemHieuLuc);
        _khoLoThuoc.CapNhat(lo, _donViCongViec);
        cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
    }
}
```

Vì sao khi duyệt một phiếu có mã bắt đầu bằng `PXH-RT-`, hệ thống **không** gọi `lo.XuatHuyTonKho(...)` và **không** thêm `lo.IdThuoc` vào `cacIdThuocBiAnhHuong`?

- **A.** Vì phiếu `PXH-RT-` luôn lưu ở trạng thái `DaHuy` nên không được tính vào báo cáo thiệt hại `BC05` của quản trị viên.
- **B.** Vì hàng lỗi từ đổi trả đã được chuyển sang bảng `dbo.LoThuocLoi` riêng biệt ngay khi `DichVuDoiTra` hoàn tất.
- **C.** Vì số lượng hàng lỗi đã bị trừ khỏi tồn bán lẻ từ lúc bán gốc và không hề cộng hoàn vào lô khi khách trả lại.
- **D.** Vì `XuatHuyTonKho` chỉ áp dụng cho lô quá hạn sử dụng (`HetHan`), không hỗ trợ lý do hư hỏng vật lý.

### Câu 11
Trong `DichVuXuatHuyKho.cs`, dòng đầu tiên của hàm `DuyetPhieuXuatHuy` là:

```csharp
public void DuyetPhieuXuatHuy(int idPhieuXuatHuy, DateTime? thoiDiemHienTai = null)
{
    KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
    if (idPhieuXuatHuy <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy cần duyệt phải lớn hơn 0.");
```

Nếu một `ThuKho` tự lập phiếu tạm bằng `TaoPhieuXuatHuyTam` rồi gọi `DuyetPhieuXuatHuy(0)`, hệ thống trả về ngoại lệ và mã HTTP nào?

- **A.** `NgoaiLeKhongCoQuyenTruyCap` → HTTP `403 Forbidden`, do kiểm tra vai trò chạy trước `idPhieuXuatHuy <= 0`.
- **B.** `NgoaiLeDuLieuKhongHopLe` → HTTP `400 Bad Request`, vì tham số `idPhieuXuatHuy = 0` sai miền giá trị đầu vào.
- **C.** `NgoaiLeQuyTacNghiepVu` → HTTP `422 Unprocessable Entity`, vì `ThuKho` vi phạm quy tắc `BR04` trong giao dịch.
- **D.** `NgoaiLeChuyenTrangThaiKhongHopLe` → HTTP `422 Unprocessable Entity`, vì phiếu không tồn tại ở trạng thái `Nhap`.

### Câu 12
Xét trình tự 4 dòng lệnh trong `DichVuThanhToanCongNo.cs` (`DichVuCongNoNcc.ThanhToanCongNoNcc`):

```csharp
phieu.HoanTat(nhaCungCap.CongNoHienTai, ngayHieuLuc);
_khoThanhToanCongNo.Them(phieu, _donViCongViec);

nhaCungCap.GiamCongNo(soTienThanhToan, ngayHieuLuc);
_khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
```

Giả sử nhà cung cấp đang nợ `10.000.000 VNĐ`, và lập trình viên vô tình **đảo** `nhaCungCap.GiamCongNo(6.000.000)` lên **trước** `phieu.HoanTat(nhaCungCap.CongNoHienTai, ...)`. Điều gì sẽ xảy ra khi thanh toán `6.000.000 VNĐ`?

- **A.** Phiếu vẫn hoàn tất bình thường vì `phieu.HoanTat` chỉ đối chiếu `soTienThanhToan > 0` chứ không đọc dư nợ hiện tại.
- **B.** Dư nợ còn `4.000.000` sau khi giảm trước, nên `phieu.HoanTat` báo chi vượt nợ và ném lỗi rollback.
- **C.** `GiamCongNo` tự động ghi tăng `CongNoHienTai` thêm `6.000.000` để bù lại nên tổng dư nợ cuối cùng thành `16.000.000`.
- **D.** SQL Server tự phát hiện lệch số dư thông qua ràng buộc `CK_PhieuThanhToanCongNo_SoTienThanhToan` trước khi commit.

### Câu 13
Xem đoạn mã hủy phiếu chi công nợ trong `DichVuThanhToanCongNo.cs` (`DichVuCongNoNcc.HuyPhieuThanhToan`):

```csharp
bool daHoanTatTruocDo = phieu.TrangThai == TrangThaiChungTu.HoanTat;
phieu.HuyPhieu(
    _nguoiDungHienTai.VaiTro!.Value, idNguoiThucHien, thoiDiemHieuLuc,
    lyDo, _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
_khoThanhToanCongNo.CapNhat(phieu, _donViCongViec);
if (daHoanTatTruocDo) {
    NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(phieu.IdNhaCungCap, _donViCongViec)
        ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{phieu.IdNhaCungCap}.");
    nhaCungCap.TangCongNo(phieu.SoTienThanhToan, thoiDiemHieuLuc);
    _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
}
```

Chi tiết nào sau đây phản ánh **đúng** hành vi khi `QuanTriVien` hủy một phiếu chi công nợ đang ở trạng thái `HoanTat`?

- **A.** Hạn giờ cho phép hủy đọc một khóa cấu hình riêng là `SoGioChoPhepHuyCongNo`, độc lập với thời hạn hủy hóa đơn bán lẻ.
- **B.** Nếu hủy phiếu đang ở trạng thái `Nhap`, hệ thống vẫn cộng ngược `SoTienThanhToan` vào `nhaCungCap.CongNoHienTai`.
- **C.** Dùng chung `SoGioChoPhepHuyHoaDon`, và chỉ gọi `nhaCungCap.TangCongNo` khi trạng thái cũ là `HoanTat`.
- **D.** Cả `QuanTriVien` và `ThuKho` đều được phép gọi `HuyPhieuThanhToan` miễn là chứng từ chưa quá 24 giờ kể từ lúc chi.

### Câu 14
Quan sát các kiểm tra bảo vệ ở đầu hàm `DichVuKho.PhanBoVaTruKhoFefo`:

```csharp
if (!donViCongViec.DangCoGiaoDich)
    throw new NgoaiLeQuyTacNghiepVu("Phân bổ trừ kho FEFO phải chạy bên trong một giao dịch IDonViCongViec đang mở.");

CauHinhNghiepVuHeThong? cauHinh = _cungCapCauHinh?.HienTai;
string chienLuoc = cauHinh?.ChienLuocXuatKhoMacDinh ?? CauHinhNghiepVuHeThong.MacDinhChienLuocXuatKho;
if (boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true)
    throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống không cho phép mở khóa bán lô cận hạn.");
int soNgayKhoa = boQuaKhoaCanHan ? 0 : (cauHinh?.SoNgayKhoaCanHan ?? 0);
```

So sánh hai tình huống đều truyền `boQuaKhoaCanHan: true`: (1) `_cungCapCauHinh` bị `null` (như trong unit test tối giản) và (2) `_cungCapCauHinh` khác `null` nhưng `ChoPhepQuanTriMoKhoaCanHan == false`. Kết quả là gì?

- **A.** Cả hai tình huống đều bị chặn bằng `NgoaiLeQuyTacNghiepVu` vì điều kiện dùng toán tử `||` với `cauHinh?.ChoPhepQuanTriMoKhoaCanHan`.
- **B.** Tình huống (1) vẫn dùng `SoNgayKhoaCanHan` mặc định từ hằng số, còn tình huống (2) bỏ qua khóa và xuất bình thường.
- **C.** Tình huống (1) ném `NullReferenceException` khi đọc `cauHinh`, còn tình huống (2) trả về HTTP `403 Forbidden`.
- **D.** Tình huống (1) được đi tiếp với `soNgayKhoa = 0`, còn tình huống (2) ném `NgoaiLeQuyTacNghiepVu` (HTTP `422`).

### Câu 15
So sánh cơ chế phát sự kiện tồn kho trong `DichVuKho.PhatBanChupTonKho` và `DichVuNhapKho.PhatSuKienTonKho`:

```csharp
// DichVuKho.cs
if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
{
    dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
}
else
{
    _trucSuKien.PhatSuKien(suKienTonKho);
}
```

Vì sao `DichVuKho` phải kiểm tra `IDangKySauCommit`, trong khi `DichVuNhapKho.DuyetPhieuNhap` lại gọi trực tiếp `_trucSuKien.PhatSuKien(...)` không qua giao diện đó?

- **A.** Vì `DichVuNhapKho` chạy trong giao dịch `Serializable` nên sự kiện Observer tự động bị giữ lại tới lúc kết nối đóng.
- **B.** Vì `DichVuKho` chạy trong giao dịch do `ThanhToanFacade`/`DichVuDoiTra` mở, còn `DichVuNhapKho` tự commit xong mới phát.
- **C.** Vì `DichVuKho` phát sự kiện trước khi gọi `_khoLoThuoc.CapNhat` nên nếu rollback thì `SuKienTonKhoThayDoi` đã bị hủy.
- **D.** Vì `DichVuNhapKho` chỉ đăng ký `IDangKySauCommit` khi `PhieuNhap` được duyệt bởi `QuanTriVien` thay vì `ThuKho`.

---

## Phần 3: Luồng Bán hàng & Đổi trả xuyên phân hệ `TV1 ↔ TV2` (`DichVuBanHang`, `ThanhToanFacade`, `DichVuDoiTra`)

### Câu 16
Xét đoạn mã trong `DichVuBanHang.cs` (`DichVuBanHang.XemTruocGiamGia`):

```csharp
if (danhSachMatHang is { Count: > 0 }
    && _dichVuTruyVanKho is not null
    && chienLuoc.CanChiTietThuoc)
{
    ...
    soTienGiam = hoaDonXemTruoc.ChiTiet.Count > 0
        ? chienLuoc.TinhGiamGiaChoThuoc(hoaDonXemTruoc, khachHang, banDoThuoc)
        : chienLuoc.TinhGiamGia(hoaDonXemTruoc, khachHang);
}
decimal tamTinhHieuLuc = hoaDonXemTruoc.ChiTiet.Count > 0 ? hoaDonXemTruoc.TamTinh : tamTinh;
```

Giả sử người dùng truyền `tamTinh = 500_000m`, `danhSachMatHang` gồm 2 hộp thuốc có tổng tiền tính từ giá niêm yết là `320_000m`, và chiến lược giảm giá có `CanChiTietThuoc == true`. Giá trị `TamTinh` trong `KetQuaXemTruocGiamGia` trả về là bao nhiêu?

- **A.** `320_000m`, vì khi có dòng hợp lệ, `tamTinhHieuLuc` ưu tiên dùng `hoaDonXemTruoc.TamTinh`.
- **B.** `500_000m`, vì tham số `tamTinh` truyền từ giao diện POS được ưu tiên để đồng bộ với số tiền hiển thị tạm thời.
- **C.** `820_000m`, vì `ThemDongChiTiet` cộng dồn trực tiếp giá từng dòng vào giá trị `tamTinh` khởi tạo ban đầu.
- **D.** `0m`, vì `hoaDonXemTruoc` đang ở mã `"PREVIEW"` và chưa gọi `hoaDonXemTruoc.HoanTat(...)` để chốt tài chính.

### Câu 17
Xem hai đoạn mã phối hợp hủy hóa đơn trong `DichVuBanHang.cs` và `ThanhToanFacade.cs`:

```csharp
// DichVuBanHang.cs
public HoaDon HuyHoaDon(int idHoaDon, string lyDo, DateTime? thoiDiemHuy = null)
{
    KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
    return _thanhToanFacade.HuyHoaDon(idHoaDon, lyDo, thoiDiemHuy);
}
// ThanhToanFacade.cs
IReadOnlyList<PhieuDoiTra> phieuHienCo = _khoPhieuDoiTra.LayTheoIdHoaDonGoc(idHoaDon, _donViCongViec);
if (phieuHienCo.Any(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat || phieu.TrangThai == TrangThaiChungTu.Nhap))
    throw new NgoaiLeQuyTacNghiepVu("Không thể hủy hóa đơn đã phát sinh phiếu đổi trả hàng (BR09/BR15).");
```

Trường hợp nào sau đây **vẫn được phép** hủy hóa đơn gốc (giả sử do `QuanTriVien` gọi và còn trong hạn 24 giờ)?

- **A.** Hóa đơn đang có một `PhieuDoiTra` ở trạng thái `Nhap` nhưng chưa trừ tồn hoặc hoàn tiền khách hàng.
- **B.** Hóa đơn chỉ có một `PhieuDoiTra` đã ở trạng thái `DaHuy`, không còn phiếu `HoanTat` hay `Nhap` nào.
- **C.** Hóa đơn có một `PhieuDoiTra` đã `HoanTat` với toàn bộ dòng là hàng lỗi (`HoanTonVeKho == false`).
- **D.** Hóa đơn do `DuocSi` gọi `DichVuBanHang.HuyHoaDon` trong vòng 1 giờ sau khi xuất bán khi chưa đổi trả.

### Câu 18
Truy vết phép quy đổi đơn vị trong `ThanhToanFacade.PhanBoVaThemDongHoaDon`:

```csharp
int soLuongCoSo = checked(dong.SoLuong * heSo);
tongSoLuong = checked(tongSoLuong + soLuongCoSo);
if (donGiaChuan.HasValue)
{
    coDonGiaTuyChinh = true;
    tongDoanhThu += dong.SoLuong * donGiaChuan.Value;
}
...
decimal donGiaCoSoHieuLuc = coDonGiaTuyChinh
    ? Math.Round(tongDoanhThu / tongSoLuong, 2, MidpointRounding.AwayFromZero)
    : thuoc.GiaNiemYet;
```

Một hóa đơn có 2 dòng cùng thuốc Paracetamol (`GiaNiemYet = 2_000m`/viên):
- Dòng 1: `1` Hộp (`HeSoQuyDoi = 10`, `GiaBan = 18_000m`)
- Dòng 2: `5` Viên (`IdQuyDoiDonVi = null`, không ghi đè giá)

Giá trị `tongSoLuong` truyền vào `PhanBoVaTruKhoFefo` và `donGiaCoSoHieuLuc` là bao nhiêu?

- **A.** `tongSoLuong = 6`, `donGiaCoSoHieuLuc = 2_000.00m` vì chỉ có 1 dòng dùng đơn vị quy đổi khác viên.
- **B.** `tongSoLuong = 15`, `donGiaCoSoHieuLuc = 1_800.00m` vì lấy giá bình quân của riêng hộp chia cho hệ số 10.
- **C.** `tongSoLuong = 15`, `donGiaCoSoHieuLuc = 2_000.00m` vì dòng 2 không tùy chỉnh giá nên quay về giá niêm yết.
- **D.** `tongSoLuong = 15`, `donGiaCoSoHieuLuc = 1_866.67m` vì `(18_000 + 5 * 2_000) / 15 = 28_000 / 15`.

### Câu 19
Xem đoạn mã xử lý điểm tích lũy và khuyến mãi khi hủy hóa đơn trong `ThanhToanFacade.ThucThiCapNhatHuyTrongGiaoDich`:

```csharp
int diemCanTru = hoaDon.DiemTichLuyNhanDuoc;
int diemCanHoan = BoApDungGiamGiaThanhToan.ThuTachSoDiemQuyDoi(hoaDon.MaChienLuocGiamGia, out int diemDaDoi)
    ? diemDaDoi : 0;
if (diemCanHoan > 0) khachHang.HoanDiem(diemCanHoan, thoiDiemHuyHieuLuc);
if (diemCanTru > 0)  khachHang.TruDiem(diemCanTru, thoiDiemHuyHieuLuc);
...
if (daHoanTatTruocDo && _khoKhuyenMai is not null && BoApDungGiamGiaThanhToan.ThuTachMaKhuyenMai(hoaDon.MaChienLuocGiamGia, out string maKhuyenMai))
    _khoKhuyenMai.GiamLuotSuDung(khuyenMai.Id, thoiDiemHuyHieuLuc, _donViCongViec);
```

Khách hàng ban đầu có `120` điểm (hạng Bạc). Khi mua đơn hàng `H1`, khách đổi `30` điểm giảm giá và sau khi thanh toán được cộng `15` điểm (`DiemTichLuyNhanDuoc = 15`). Nếu hóa đơn `H1` bị hủy trong hạn, số điểm khách hàng sau hủy là bao nhiêu?

- **A.** `120` điểm: hoàn lại `30` điểm đã đổi (`105 + 30 = 135`), rồi trừ lại `15` điểm đã nhận (`135 - 15 = 120`).
- **B.** `105` điểm: giữ nguyên điểm sau khi mua và chỉ giảm lượt dùng mã khuyến mãi nếu `H1` có áp dụng CTKM.
- **C.** `135` điểm: chỉ hoàn lại `30` điểm đã đổi, không trừ ngược `15` điểm thưởng vì khách đã đạt ngưỡng hạng Bạc.
- **D.** `90` điểm: trừ `15` điểm thưởng trước khi lưu, đồng thời thu hồi thêm `15` điểm phí hủy hóa đơn theo `BR09`.

### Câu 20
Xem đoạn mã điều phối xuyên phân hệ trong `DichVuDoiTra.cs` (`ThucThiCapNhatDoiTraTrongGiaoDich`):

```csharp
phieuDoiTra.HoanTat(ngayDoiTra);
_khoPhieuDoiTra.ThemMoi(phieuDoiTra, _donViCongViec);

if (danhSachHoanTon.Count > 0) _dichVuKho.HoanTonLoThuoc(danhSachHoanTon.AsReadOnly(), _donViCongViec);
if (danhSachHangLoi.Count > 0)
{
    _dichVuKho.GhiNhanHangLoiChoXuatHuy(phieuDoiTra.MaPhieuDoiTra, danhSachHangLoi.AsReadOnly(), idNguoiThucHien, ngayDoiTra, _donViCongViec);
}
```

Giả sử phiếu đổi trả có 1 dòng hoàn tồn kho và 1 dòng hàng lỗi. Nếu `_dichVuKho.GhiNhanHangLoiChoXuatHuy` ném `InvalidOperationException` do chưa cấu hình `IKhoPhieuXuatHuy`, trạng thái cuối cùng của CSDL là gì?

- **A.** `PhieuDoiTra` vẫn được lưu ở trạng thái `HoanTat` và dòng hoàn tồn đã cộng vào `LoThuoc`, chỉ thiếu phiếu `PXH-RT-`.
- **B.** `PhieuDoiTra` tự hạ từ `HoanTat` xuống `Nhap` trong khối `catch`, còn dòng hoàn tồn được giữ lại để đối soát.
- **C.** Toàn bộ `PhieuDoiTra`, `HoanTonLoThuoc` và cập nhật điểm khách hàng đều bị `HoanTacGiaoDich()` rollback sạch.
- **D.** Sự kiện `SuKienPhieuDoiTraHoanTat` vẫn được phát kèm cờ `coHoanTon = true` trước khi ngoại lệ truyền lên middleware.

### Câu 21
Truy vết phép tính giới hạn tiền hoàn cho hóa đơn có giảm giá trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
decimal donGiaHoan = coGiamGia
    ? Math.Round((dongGoc.DonGiaBanLichSu * hoaDonGoc.TongThanhToan) / hoaDonGoc.TamTinh, 0, MidpointRounding.AwayFromZero)
    : dongGoc.DonGiaBanLichSu;
if (matHang.SoLuongTra * donGiaHoan > hanMucChoDongNay)
{
    decimal donGiaGioiHan = Math.Floor(hanMucChoDongNay / matHang.SoLuongTra);
    if (donGiaGioiHan <= 0m) throw new NgoaiLeQuyTacNghiepVu(...);
    donGiaHoan = donGiaGioiHan;
}
```

Một hóa đơn có `TamTinh = 90_000m`, `SoTienGiam = 1_000m`, `TongThanhToan = 89_000m`, gồm 1 dòng có `SoLuong = 3`, `DonGiaBanLichSu = 30_000m`. Khách trả **lần 1** số lượng `2`, sau đó trả **lần 2** số lượng `1`. Giá trị `donGiaHoan` ở lần 1 và lần 2 lần lượt là bao nhiêu?

- **A.** Lần 1: `30_000m`/đv (tổng `60_000m`); lần 2: `29_000m`/đv (tổng `29_000m`) vì trừ phần giảm giá ở lần trả cuối.
- **B.** Lần 1: `29_666m`/đv (tổng `59_332m`); lần 2: `29_666m`/đv (tổng `29_666m`) để giữ đơn giá đồng nhất giữa hai lần.
- **C.** Lần 1: `29_667m`/đv (tổng `59_334m`); lần 2: `29_667m`/đv (tổng `29_667m`) vì vượt `TongThanhToan` chỉ `1 VNĐ` nên được bỏ qua.
- **D.** Lần 1: `29_667m`/đv (tổng `59_334m`); lần 2: `29_666m`/đv (`Math.Floor(29_666 / 1)`) để tổng hoàn bằng đúng `89_000m`.

### Câu 22
Xem đoạn kiểm tra thuộc tính `Thuoc.DuocPhepDoiTra` trong `DichVuDoiTra.TaoCacDongDoiTra`:

```csharp
ThongTinTomTatThuocDto? thongTinThuoc = _dichVuTruyVanKho?.LayThongTinThuoc(dongGoc.IdThuoc);
if (thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra)
{
    throw new NgoaiLeQuyTacNghiepVu(
        $"Thuốc '{thongTinThuoc.TenThuoc}' ({thongTinThuoc.DieuKienBaoQuan}) thuộc danh mục không được phép đổi trả (BR15).");
}
```

Khi dược sĩ gửi yêu cầu đổi trả thuốc vắc-xin bảo quản lạnh có `Thuoc.DuocPhepDoiTra = false`, kết quả trả về qua API là gì (giả sử `_dichVuTruyVanKho` đã được tiêm)?

- **A.** `NgoaiLeQuyTacNghiepVu` ánh xạ HTTP `422 Unprocessable Entity`, đồng thời rollback toàn bộ giao dịch đang mở.
- **B.** Ném `NgoaiLeDuLieuKhongHopLe` và ánh xạ thành HTTP `400 Bad Request` vì thuốc lạnh là dữ liệu đầu vào sai.
- **C.** Vẫn cho phép hoàn tiền nhưng tự động ép `HoanTonVeKho = false` để chuyển thẳng sang phiếu xuất hủy `PXH-RT-`.
- **D.** Ném `NgoaiLeKhongCoQuyenTruyCap` và ánh xạ thành HTTP `403 Forbidden`, yêu cầu `QuanTriVien` xác nhận đổi trả.

### Câu 23
Xét đoạn mã hủy phiếu đổi trả trong `DichVuDoiTra.cs` (`DichVuDoiTra.HuyPhieuDoiTra`):

```csharp
List<YeuCauTruTonLo> danhSachTruTon = daHoanTatTruocDo
    ? phieuDoiTra.ChiTiet.Where(dong => dong.HoanTonVeKho)
        .Select(dong => new YeuCauTruTonLo(dong.IdLoThuoc, dong.SoLuongTra)).ToList()
    : [];
...
if (danhSachTruTon.Count > 0)
    _dichVuKho.TruTonLoCuThe(danhSachTruTon.AsReadOnly(), thoiDiemHuyHieuLuc, _donViCongViec);
if (daHoanTatTruocDo && phieuDoiTra.IdKhachHang.HasValue && phieuDoiTra.TongTienHoan > 0m)
    khachHang.TichDiem(phieuDoiTra.TongTienHoan, thoiDiemHuyHieuLuc, ...);
```

Vì sao khi hủy phiếu đổi trả đã `HoanTat`, `DichVuDoiTra` lại gọi `_dichVuKho.TruTonLoCuThe(...)` thay vì `PhanBoVaTruKhoFefo(...)`?

- **A.** Vì `PhanBoVaTruKhoFefo` không chấp nhận chạy bên trong giao dịch `IDonViCongViec` do phân hệ TV1 mở ra.
- **B.** Vì `TruTonLoCuThe` cho phép trừ tồn cả các lô đã ở trạng thái `DaHuy` mà không ném ngoại lệ trạng thái.
- **C.** Phải trừ ngược đúng `IdLoThuoc` từng hoàn kho (và bỏ qua dòng hàng lỗi không hoàn kho).
- **D.** Vì `PhanBoVaTruKhoFefo` luôn tự động gọi `khachHang.TichDiem` khiến khách bị cộng điểm hai lần liên tiếp.

### Câu 24
Xem đoạn mã sinh mã phiếu xuất hủy hàng lỗi trong `DichVuKho.cs` (`DichVuKho.GhiNhanHangLoiChoXuatHuy`):

```csharp
string maChuan = maPhieuDoiTra.Trim();
string maTho = $"PXH-RT-{maChuan}";
string maXuatHuy = maTho.Length <= 30 ? maTho : $"PXH-RT-{maChuan[^23..]}";
var phieuXuatHuy = new PhieuXuatHuy(
    maPhieuXuatHuy: maXuatHuy, ngayLap: ngayDoiTra, idNguoiLap: idNguoiThucHien,
    lyDoXuatHuy: $"Hàng lỗi/hư hỏng từ phiếu đổi trả {maChuan}",
    trangThai: TrangThaiChungTu.Nhap, ...);
```

Nếu `maPhieuDoiTra` dài `26` ký tự (nên `maTho` dài `33` ký tự, vượt cột `NVARCHAR(30)` của `dbo.PhieuXuatHuy.MaPhieuXuatHuy`), đoạn mã xử lý thế nào?

- **A.** Ném `NgoaiLeDuLieuKhongHopLe` yêu cầu người dùng nhập lại mã phiếu đổi trả tối đa 23 ký tự trước khi hoàn tất.
- **B.** Ghép `"PXH-RT-"` (7 ký tự) với 23 ký tự **cuối** của `maChuan`, tạo phiếu `Nhap` dài đúng 30 ký tự.
- **C.** Giữ tiền tố `"PXH-RT-"` ghép với 23 ký tự **đầu** của `maChuan`, tạo phiếu trạng thái `HoanTat` để không trừ tồn lần hai.
- **D.** Cắt ngắn trực tiếp `maTho[..30]` rồi dùng `lo.GiaVonLichSu` mặc định bằng `0m` khi thêm dòng chi tiết xuất hủy.

### Câu 25
Truy vết trạng thái trong `LoThuoc.HoanTonKho` (`src/NhaThuoc.KhoThuoc/MienNghiepVu/LoThuoc.cs`):

```csharp
SoLuongTon += soLuong;
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0)
{
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan
        : TrangThaiLoThuoc.DangBan;
}
```

Lô `L01` có `SoLuongNhapBanDau = 20`, `SoLuongTon = 0`, `TrangThai = TrangThaiLoThuoc.HetTon`, `HanSuDung = 2026-05-01`. Ngày `2026-05-01`, quản trị viên hủy hóa đơn làm hoàn `5` đơn vị về `L01`. Kết quả `SoLuongTon` và `TrangThai` của `L01` là gì?

- **A.** `SoLuongTon = 5`, `TrangThai = HetHan` do `DaHetHanTai` dùng phép so sánh `<=` (`HanSuDung.Date <= ngayThamChieu.Date`).
- **B.** `SoLuongTon = 5`, `TrangThai = TrangThaiLoThuoc.DangBan` vì ngày `2026-05-01` vẫn còn hạn đến hết 23:59 trong ngày.
- **C.** `SoLuongTon = 0`, `TrangThai = TrangThaiLoThuoc.HetTon` vì hệ thống chặn hoàn kho khi hạn sử dụng trùng ngày hiện tại.
- **D.** `SoLuongTon = 5`, `TrangThai = TrangThaiLoThuoc.DaHuy` vì hàng hết hạn sau khi hoàn trả sẽ tự động chuyển sang hủy.

---

## Phần 4: Truy vấn Báo cáo `BC01–BC05` & Loại trừ `TrangThai IN (1,3)`

### Câu 26
Xem đoạn mã tính cờ hết hạn và cận hạn trong `DichVuBaoCaoKho.cs` (`LayBaoCaoTonKhoVaCanHan`):

```csharp
int soNgayConLai = (dong.HanSuDung.Date - ngayGoc).Days;
bool daHetHan = dong.TrangThai != TrangThaiLoThuoc.DaHuy && dong.HanSuDung.Date <= ngayGoc;
bool canHan = dong.TrangThai == TrangThaiLoThuoc.DangBan
    && dong.SoLuongTon > 0
    && !daHetHan
    && soNgayConLai <= soNgayCanhBao;
```

Xét lô thuốc đang ở trạng thái `DangBan`, `SoLuongTon = 12`, `HanSuDung = 2026-06-10`. Gọi hàm với `ngayThamChieu = 2026-06-10` và `soNgayCanhBao = 30`. Giá trị hai biến `daHetHan`, `canHan` và có cộng vào `tongGiaTri` hay không?

- **A.** `daHetHan = false`, `canHan = true`, và được cộng vào `tongGiaTri` vì `soNgayConLai = 0 <= 30`.
- **B.** `daHetHan = true`, `canHan = true`, và không được cộng vào `tongGiaTri` vì đã chạm ngưỡng ngày hết hạn.
- **C.** `daHetHan = true`, `canHan = false`, nhưng vẫn cộng `tongGiaTri` vì `TrangThai != DaHuy && SoLuongTon > 0`.
- **D.** `daHetHan = false`, `canHan = false`, và bị bỏ qua hoàn toàn vì `HanSuDung.Date == ngayGoc` là biên loại trừ.

### Câu 27
Xem cách tính `tongDaTraTrongKy` trong `DichVuBaoCaoKho.cs` (`LayBaoCaoNhapHangVaCongNo`):

```csharp
var nhomHoanTat = cacDong
    .Where(dong => dong.TrangThai == TrangThaiChungTu.HoanTat)
    .GroupBy(dong => dong.IdNhaCungCap)
    .ToDictionary(nhom => nhom.Key,
        nhom => (SoLuong: nhom.Count(), TongTien: nhom.Sum(d => d.TongTienNhap), TraTruoc: nhom.Sum(d => d.SoTienDaThanhToan)));
IReadOnlyDictionary<int, decimal>? daTraTheoNcc = _khoThanhToanCongNo?.LayTongTienDaThanhToanHoanTatTheoNcc(tuNgay, denNgay, idNhaCungCap);
decimal tongDaTraTrongKy = tienChiNo + thongKe.TraTruoc;
```

Một nhà cung cấp trong kỳ có: 1 phiếu nhập `HoanTat` (`TongTienNhap = 50tr`, trả trước `10tr`), 1 phiếu nhập `Nhap` (trả trước `5tr`), 1 phiếu nhập `DaHuy` (trả trước `2tr`), và 1 phiếu chi công nợ `HoanTat` (`15tr`). Giá trị `TongDaThanhToanTrongKy` là bao nhiêu?

- **A.** `32tr` vì cộng mọi khoản tiền đã trả của cả phiếu nhập nháp, đã hủy và phiếu chi hoàn tất.
- **B.** `25tr` vì chỉ cộng `15tr` (phiếu chi nợ `HoanTat`) với `10tr` (`SoTienDaThanhToan` của phiếu nhập `HoanTat`).
- **C.** `15tr` vì `LayTongTienDaThanhToanHoanTatTheoNcc` đã bao gồm sẵn toàn bộ tiền trả trước lúc duyệt nhập kho.
- **D.** `30tr` vì cộng cả `5tr` trả trước của phiếu nhập `Nhap` vào dòng tiền đã chi cho nhà cung cấp trong kỳ.

### Câu 28
Kiểm tra logic phân quyền và lọc trong `DichVuBaoCaoTongHop.cs`:

```csharp
string boLocChuanHoa = string.IsNullOrWhiteSpace(boLocRx) ? "RX" : boLocRx.Trim().ToUpperInvariant();
if (boLocChuanHoa is not ("RX" or "OTC" or "ALL"))
    throw new NgoaiLeDuLieuKhongHopLe($"Bộ lọc loại đơn thuốc '{boLocRx}' không hợp lệ. Chỉ chấp nhận: RX, OTC hoặc ALL.");
```

Phát biểu nào dưới đây **ĐÚNG** về quyền truy cập và tham số của ba báo cáo `BC03`, `BC04`, `BC05`?

- **A.** `DuocSi` gọi `LayBaoCaoDonThuoc(..., boLocRx: null)` bị lỗi `400`, còn gọi `LayBaoCaoLoiNhuanGop` được xem riêng phần mình.
- **B.** `ThuKho` được phép gọi `LayBaoCaoDoanhThu` (`BC03`) và `LayBaoCaoDonThuoc` (`BC04`), nhưng bị chặn tại `BC05`.
- **C.** `LayBaoCaoDonThuoc(..., boLocRx: "  ")` tự chuyển sang `"ALL"` để hiển thị đầy đủ hóa đơn cả kê đơn lẫn OTC.
- **D.** `QuanTriVien` và `DuocSi` được dùng `BC03`/`BC04` (truyền rỗng tự mặc định `"RX"`), còn `BC05` chỉ dành cho `QuanTriVien`.

### Câu 29
Xem đoạn SQL trong `KhoBaoCaoTongHopSql.cs` (`LayBaoCaoDoanhThu` — BC03):

```sql
UNION ALL
SELECT
    CAST(rr.NgayLap AS DATE) AS ReportDate,
    origInv.IdNguoiLap,
    0 AS InvoiceCount,
    CAST(0 AS DECIMAL(18,2)) AS TotalSubtotal,
    CAST(0 AS DECIMAL(18,2)) AS TotalDiscount,
    rr.TongTienHoan AS ReturnRefundAmount,
    -rr.TongTienHoan AS NetRevenue,
    -ISNULL(rc.RestoredCogs, 0) AS TotalCogs
FROM dbo.PhieuDoiTra rr
INNER JOIN dbo.HoaDon origInv ON origInv.IdHoaDon = rr.IdHoaDonGoc
LEFT JOIN RestoredCogsByReturn rc ON rc.IdPhieuDoiTra = rr.IdPhieuDoiTra
WHERE rr.TrangThai = 2 AND rr.NgayLap >= @TuNgay AND rr.NgayLap < @DenNgayLoaiTru
```

Dược sĩ A lập hóa đơn ngày `01/05`. Ngày `02/05`, dược sĩ B lập `PhieuDoiTra` hoàn tất cho hóa đơn đó với 1 dòng hàng lỗi (`HoanTonVeKho = 0`). Báo cáo `BC03` ngày `02/05` ghi nhận khoản hoàn này như thế nào?

- **A.** Ghi nhận `InvoiceCount = -1` cho dược sĩ B, trừ cả `NetRevenue` lẫn `TotalCogs` theo đúng giá vốn lô gốc.
- **B.** `InvoiceCount = 0` cho dược sĩ A, trừ `NetRevenue`, **không** trừ `TotalCogs` do `HoanTonVeKho = 0`.
- **C.** Ghi nhận `InvoiceCount = 0` cho dược sĩ B, trừ `NetRevenue` và hoàn ngược toàn bộ `TotalCogs` vào ngày `01/05`.
- **D.** Loại bỏ hoàn toàn dòng đổi trả khỏi `BC03` do `HoanTonVeKho = 0` đã được hạch toán thiệt hại tại `BC05`.

### Câu 30
Xem đoạn tính `BC05` trong `KhoBaoCaoTongHopSql.cs` (`LayBaoCaoLoiNhuanTongHop`):

```sql
inv.GrossRevenue - ret.TotalReturnRefund AS NetRevenueAfterReturns,
cogs.TotalCogs - rc.TotalRestoredCogs AS NetCogs,
disp.TotalDisposalLoss,
imp.TotalImportValue,
ret.TotalReturnRefund
```
```csharp
decimal loiNhuanGop = doanhThuThuan - tongGiaVon - tongThietHaiXuatHuy;
```

Trong kỳ có dữ liệu sau:
- 1 `HoaDon` `HoanTat` (`TrangThai = 2`): `TongThanhToan = 500_000`, `GiaVon = 300_000`
- 1 `HoaDon` `DaHuy` (`TrangThai = 3`): `TongThanhToan = 200_000`, `GiaVon = 120_000`
- 1 `HoaDon` `Nhap` (`TrangThai = 1`): `TongThanhToan = 100_000`, `GiaVon = 60_000`
- 1 `PhieuDoiTra` `HoanTat` (hàng lỗi, `HoanTonVeKho = 0`): `TongTienHoan = 50_000`, `GiaVon = 30_000`
- 1 `PhieuXuatHuy` `HoanTat`: `TongGiaTriThietHai = 40_000`

Giá trị `doanhThuThuan`, `tongGiaVon` và `loiNhuanGop` trả về lần lượt là bao nhiêu?

- **A.** `450_000`, `270_000` và `140_000` (trừ giá vốn của cả dòng đổi trả hàng lỗi không hoàn kho).
- **B.** `650_000`, `420_000` và `190_000` (cộng nhầm cả hóa đơn `DaHuy` nhưng vẫn loại hóa đơn `Nhap`).
- **C.** `450_000`, `300_000` và `150_000` (chỉ trừ thiệt hại xuất hủy ở cấp chi tiết từng thuốc).
- **D.** `450_000`, `300_000` và `110_000` (`500k - 50k`, `NetCogs = 300k - 0`, trừ `40k` xuất hủy).

### Câu 31
Xem đoạn SQL tổng hợp báo cáo đơn thuốc `BC04` trong `KhoBaoCaoTongHopSql.cs`:

```sql
WITH InvoiceRxFlag AS (
    SELECT inv.IdHoaDon,
           MAX(CASE WHEN d.LaThuocKeDon = 1 THEN 1 ELSE 0 END) AS HasRx
    FROM dbo.HoaDon inv
    INNER JOIN dbo.ChiTietHoaDon ii ON ii.IdHoaDon = inv.IdHoaDon
    INNER JOIN dbo.Thuoc d ON d.IdThuoc = ii.IdThuoc
    WHERE inv.TrangThai = 2 AND inv.NgayLap >= @TuNgay AND inv.NgayLap < @DenNgayLoaiTru
    GROUP BY inv.IdHoaDon
)
```

Một hóa đơn `HoanTat` mua 2 dòng thuốc kê đơn (Rx) và 1 dòng thuốc không kê đơn (OTC). Hóa đơn đó đóng góp thế nào vào `SoHoaDonKeDon` và `DoanhThuThuocOtc`?

- **A.** Cộng `1` vào `SoHoaDonKeDon` (nhờ `MAX`), tiền dòng OTC vẫn cộng vào `DoanhThuThuocOtc`.
- **B.** Cộng `2` vào `SoHoaDonKeDon` (mỗi dòng Rx một lần), còn tiền dòng OTC vẫn cộng vào `DoanhThuThuocOtc`.
- **C.** Cộng `1` vào `SoHoaDonKeDon`, và toàn bộ giá trị hóa đơn kể cả dòng OTC bị gộp sang `DoanhThuThuocKeDon`.
- **D.** Cộng `1` vào `SoHoaDonChiOtc` vì hóa đơn chứa hỗn hợp cả thuốc kê đơn lẫn không kê đơn không thuần túy Rx.

### Câu 32
Xét hàm chuẩn hóa mốc ngày kết thúc dùng chung cho `BC03`, `BC04`, `BC05` trong `KhoBaoCaoTongHopSql.cs`:

```csharp
private static DateTime ChuanHoaNgayKetThucLoaiTru(DateTime denNgay)
{
    return denNgay.TimeOfDay == TimeSpan.Zero
        ? denNgay.Date.AddDays(1)
        : denNgay.AddSeconds(1);
}
```

Kết hợp với điều kiện SQL `inv.NgayLap >= @TuNgay AND inv.NgayLap < @DenNgayLoaiTru`, phát biểu nào **ĐÚNG**?

- **A.** Truyền `denNgay = 2026-05-10 00:00:00` sẽ loại trừ toàn bộ các hóa đơn phát sinh trong ngày `10/05/2026`.
- **B.** Truyền `denNgay = 2026-05-10 14:30:00` sẽ tự động làm tròn mốc loại trừ lên `2026-05-11 00:00:00`.
- **C.** `00:00:00` lấy trọn ngày `10/05`; `14:30:00` đặt cận trên `< 14:30:01` để gồm đúng giây đó.
- **D.** Điều kiện `inv.NgayLap < @DenNgayLoaiTru` chỉ áp dụng cho `HoaDon`, không áp dụng cho `PhieuDoiTra` và `PhieuNhap`.

---

## Phần 5: Lược đồ CSDL 3NF, Ràng buộc FK/CHECK/Index & Snapshot giá lịch sử

### Câu 33
Tổng hợp chính xác từ cả hai tệp `Database/01_TaoLuocDo_3NF.sql` và `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql`, phát biểu nào sau đây **ĐÚNG**?

- **A.** Có `16` bảng 3NF, `27` khóa ngoại đều `ON DELETE NO ACTION` và `33` chỉ mục không phân cụm (index).
- **B.** Có `17` bảng 3NF, `28` khóa ngoại đều `ON DELETE NO ACTION` và `35` chỉ mục (gồm cả `01_` và `03_`).
- **C.** Có `17` bảng 3NF, `28` FK (`27 NO ACTION`, `1 CASCADE` ở `QuyDoiDonViThuoc`), `35` index và `4` bảng `n–n`.
- **D.** Có `17` bảng 3NF, `28` khóa ngoại (`26 NO ACTION` + `2 CASCADE` ở bảng quy đổi và chi tiết đổi trả), `35` index.

### Câu 34
Xem ghi chú kiến trúc liên phân hệ trong `Database/01_TaoLuocDo_3NF.sql`. Bộ **5 khóa ngoại trực tiếp liên phân hệ (`TV1 → TV2`)** gồm chính xác các cột nào?

- **A.** `HoaDon.IdNguoiLap`, `ChiTietHoaDon.IdThuoc`, `ChiTietHoaDon.IdLoThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`.
- **B.** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdThuoc`, `ChiTietHoaDon.IdLoThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`.
- **C.** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdLoThuoc`, `PhieuDoiTra.IdHoaDonGoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`.
- **D.** `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdThuoc`, `ChiTietPhieuNhap.IdThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuXuatHuy.IdLoThuoc`.

### Câu 35
Xem hai filtered unique index trong `01_TaoLuocDo_3NF.sql` và `03_BoSungQuyDoiDonViVaDinhMuc.sql`:

```sql
CREATE UNIQUE NONCLUSTERED INDEX IX_Thuoc_MaVach_Unique
    ON dbo.Thuoc (MaVach) WHERE MaVach IS NOT NULL;

CREATE UNIQUE NONCLUSTERED INDEX UX_QuyDoiDonViThuoc_IdThuoc_DonViCoSo
    ON dbo.QuyDoiDonViThuoc (IdThuoc) WHERE LaDonViCoSo = 1;
```

Thao tác nào dưới đây **được SQL Server chấp nhận**?

- **A.** Chèn hai dòng thuốc khác nhau đều có cùng `MaVach = '89300001'` miễn là `MaThuoc` khác nhau.
- **B.** Chèn hai dòng quy đổi của cùng `IdThuoc = 5` đều có `LaDonViCoSo = 1` nếu khác `TenDonVi`.
- **C.** Chèn dòng quy đổi `IdThuoc = 5, TenDonVi = N'Hộp', HeSoQuyDoi = 10, LaDonViCoSo = 1`.
- **D.** Hai thuốc cùng `MaVach = NULL` và hai dòng quy đổi khác tên của `IdThuoc = 5` đều `LaDonViCoSo = 0`.

### Câu 36
Xem các ràng buộc trong `Database/03_BoSungQuyDoiDonViVaDinhMuc.sql`:

```sql
CONSTRAINT FK_QuyDoiDonViThuoc_Thuoc
    FOREIGN KEY (IdThuoc) REFERENCES dbo.Thuoc(IdThuoc) ON DELETE CASCADE,
CONSTRAINT CK_Thuoc_DinhMucTonToiDa
    CHECK (DinhMucTonToiDa IS NULL OR (DinhMucTonToiDa > 0 AND DinhMucTonToiDa >= DinhMucTonToiThieu)),
CONSTRAINT CK_QuyDoiDonViThuoc_DonViCoSoHeSo1
    CHECK (LaDonViCoSo = 0 OR HeSoQuyDoi = 1)
```

Phát biểu nào sau đây **SAI** khi thực thi lệnh SQL trên hai bảng này?

- **A.** Chèn dòng `Thuoc` có `DinhMucTonToiThieu = 10` và `DinhMucTonToiDa = 10` bị `CK_Thuoc_DinhMucTonToiDa` chặn lại.
- **B.** Xóa cứng một `Thuoc` chưa từng phát sinh nhập/bán/khuyến mãi sẽ tự động xóa các dòng `QuyDoiDonViThuoc` của nó.
- **C.** Chèn dòng `QuyDoiDonViThuoc` có `LaDonViCoSo = 0` và `HeSoQuyDoi = 1` vẫn hợp lệ với ràng buộc `CHECK`.
- **D.** Chèn dòng `QuyDoiDonViThuoc` có `LaDonViCoSo = 1` và `HeSoQuyDoi = 10` bị `CK_QuyDoiDonViThuoc_DonViCoSoHeSo1` chặn lại.

### Câu 37
So sánh ràng buộc `CHECK` của các cột **snapshot giá lịch sử** trong `Database/01_TaoLuocDo_3NF.sql`:

```sql
CONSTRAINT CK_ChiTietPhieuNhap_DonGiaNhap       CHECK (DonGiaNhap > 0)
CONSTRAINT CK_LoThuoc_GiaVonLichSu              CHECK (GiaVonLichSu > 0)
CONSTRAINT CK_ChiTietHoaDon_DonGiaBanLichSu     CHECK (DonGiaBanLichSu > 0)
CONSTRAINT CK_ChiTietHoaDon_GiaVonLichSu        CHECK (GiaVonLichSu >= 0)
CONSTRAINT CK_ChiTietPhieuDoiTra_DonGiaHoan...  CHECK (DonGiaHoanLichSu > 0)
```

Điểm khác biệt chính xác nhất giữa các ràng buộc trên là gì?

- **A.** `ChiTietPhieuNhap.DonGiaNhap` cho phép bằng `0` (hàng tặng kèm), còn `LoThuoc.GiaVonLichSu` bắt buộc `> 0`.
- **B.** `ChiTietPhieuDoiTra.DonGiaHoanLichSu` cho phép bằng `0`, còn bốn cột giá còn lại đều bắt buộc lớn hơn `0`.
- **C.** Chỉ `ChiTietHoaDon.GiaVonLichSu` cho phép `>= 0`; bốn cột giá lịch sử còn lại đều bắt buộc lớn hơn `0`.
- **D.** Cả `LoThuoc.GiaVonLichSu` lẫn `ChiTietHoaDon.GiaVonLichSu` đều cho phép `>= 0` để hỗ trợ khuyến mãi tặng thuốc.

### Câu 38
Xem hai ràng buộc kiểm toán tài chính & hạng thành viên trong `Database/01_TaoLuocDo_3NF.sql`:

```sql
CONSTRAINT CK_KhachHang_HangKhopDiem CHECK (
    (DiemTichLuy < 100 AND HangKhachHang = 1) OR
    (DiemTichLuy >= 100 AND DiemTichLuy < 500 AND HangKhachHang = 2) OR
    (DiemTichLuy >= 500 AND DiemTichLuy < 1000 AND HangKhachHang = 3) OR
    (DiemTichLuy >= 1000 AND HangKhachHang = 4)
)
CONSTRAINT CK_HoaDon_TongThanhToan CHECK (TongThanhToan >= 0 AND TongThanhToan = TamTinh - SoTienGiam)
```

Cặp dữ liệu nào sau đây **bị SQL Server từ chối** do vi phạm ràng buộc `CHECK`?

- **A.** `KhachHang(DiemTichLuy = 100, HangKhachHang = 2)` và `HoaDon(TamTinh = 50000, SoTienGiam = 50000, TongThanhToan = 0)`.
- **B.** `KhachHang(DiemTichLuy = 500, HangKhachHang = 2)` vì từ `500` điểm bắt buộc phải khớp `HangKhachHang = 3`.
- **C.** `KhachHang(DiemTichLuy = 999, HangKhachHang = 3)` và `HoaDon(TamTinh = 120000, SoTienGiam = 0, TongThanhToan = 120000)`.
- **D.** `KhachHang(DiemTichLuy = 1000, HangKhachHang = 4)` và `HoaDon(TamTinh = 0, SoTienGiam = 0, TongThanhToan = 0)`.

### Câu 39
Xem định nghĩa chỉ mục phục vụ phân bổ FEFO trong `Database/01_TaoLuocDo_3NF.sql`:

```sql
CREATE NONCLUSTERED INDEX IX_LoThuoc_FEFO
    ON dbo.LoThuoc (IdThuoc, TrangThai, HanSuDung ASC)
    INCLUDE (SoLo, SoLuongTon, GiaVonLichSu, SoLuongNhapBanDau);
```

Thiết kế key columns kết hợp `INCLUDE` này mang lại lợi ích cụ thể nào cho truy vấn `LayCacLoDuocPhepBanTheoThuoc`?

- **A.** Bắt buộc tính duy nhất cho bộ ba `(IdThuoc, TrangThai, HanSuDung)` để hai lô cùng thuốc không trùng hạn dùng.
- **B.** Cho phép SQL Server tự động xóa các lô quá hạn (`TrangThai = 3`) mà không cần chạy tác vụ kiểm kê định kỳ.
- **C.** Thay thế hoàn toàn khóa ngoại `FK_LoThuoc_Thuoc` nên giảm được một ràng buộc khi duyệt `PhieuNhap`.
- **D.** Cho phép `Index Seek` đúng thứ tự `HanSuDung ASC` và trả đủ cột đọc cho FEFO mà không cần `Key Lookup`.

### Câu 40
Xét các ràng buộc miền trong `dbo.KhuyenMai` và `dbo.PhieuThanhToanCongNo` ở `Database/01_TaoLuocDo_3NF.sql`:

```sql
CONSTRAINT CK_KhuyenMai_NhatQuanPhamVi CHECK (
    (PhamViApDung = 1 AND IdThuocApDung IS NULL) OR
    (PhamViApDung = 2 AND IdThuocApDung IS NOT NULL)
),
CONSTRAINT CK_KhuyenMai_SoLuotKhongVuotGioiHan CHECK (GioiHanLuotDung IS NULL OR SoLuotDaDung <= GioiHanLuotDung),
CONSTRAINT CK_PhieuThanhToanCongNo_ThoiDiemHuy CHECK (ThoiDiemHuy IS NULL OR ThoiDiemHuy >= NgayThanhToan)
```

Phát biểu nào sau đây **SAI** khi đối chiếu với định nghĩa SQL ở trên?

- **A.** Khuyến mãi toàn hóa đơn (`PhamViApDung = 1`) bắt buộc phải gán một `IdThuocApDung` đại diện khác `NULL`.
- **B.** Khuyến mãi theo thuốc (`PhamViApDung = 2`) bắt buộc có `IdThuocApDung IS NOT NULL`, tạo cross-FK #1 từ TV1 sang TV2.
- **C.** Khi `GioiHanLuotDung IS NULL`, chương trình khuyến mãi không bị chặn trần số lượt sử dụng ở tầng CSDL.
- **D.** Khi hủy phiếu chi công nợ, `ThoiDiemHuy` không được phép nhỏ hơn `NgayThanhToan` đã lưu trên phiếu.

---

<details>
<summary><b>Đáp án & Giải thích chuyên sâu (Câu 1–40)</b></summary>

| Câu | ĐA | Giải thích (vì sao đúng & vì sao nhiễu dễ nhầm lại sai) |
| :-: | :-: | :--- |
| 1 | **C** | Theo bảng sở hữu trong `02_UseCase_Diagram.md`, cột giao dịch liên PH đánh dấu **Có** tại `UC07` (`IDichVuKho`), `UC08` (`HoanTonLoThuoc`), `UC09` (`IDichVuKho`), `UC11` (JOIN TV1+TV2) và `UC12` (`ITrucSuKienNhaThuoc`). Các đáp án A/B/D đưa nhầm `UC03/UC04/UC05/UC06/UC10` vốn là nội bộ một phân hệ. |
| 2 | **A** | Sai ở tên lớp: `DichVuThanhToanCongNo.cs` khai báo lớp `DichVuCongNoNcc` (không phải `DichVuThanhToanCongNoNcc`). B, C, D đều đúng verbatim với mã nguồn `DichVuNhapHang.cs`, `DichVuXuatHuyKho.cs`, `DichVuKho.cs`. |
| 3 | **D** | `DoiTraController` gọi `DichVuDoiTra.TaoVaHoanTatDoiTra`; các dòng `HoanTonVeKho == false` được gom vào `danhSachHangLoi` rồi ủy quyền `_dichVuKho.GhiNhanHangLoiChoXuatHuy` trong cùng giao dịch. A/B/C đều mô tả sai luồng thực thi. |
| 4 | **B** | Theo `02_UseCase_Diagram.md`, `ThuKho` được lập phiếu tại `UC05` (duyệt thuộc `QuanTriVien` theo `BR04`) và xem `UC10`. A sai (`UC08` chỉ `QuanTriVien`), C sai (`DuocSi` không duyệt `UC05`), D sai (`BC05` chỉ `QuanTriVien`). |
| 5 | **A** | Nhãn `"Tổng giá trị nhập kho (TV1)"` và `"Thiệt hại xuất hủy (HoanTat TV1)"` trong `DichVuBaoCaoTongHop.cs` (dòng 198, 202) là comment/chuỗi cũ bị đảo; phân công chính thức là **TV1 = `NhaThuoc.BanHang`**, **TV2 = `NhaThuoc.KhoThuoc`**. B/C/D đều bịa cơ chế không tồn tại. |
| 6 | **C** | `<<include>>` là bước bắt buộc (`UC07a` FEFO), còn `<<extend>>` là mở rộng tùy chọn (`UC07b` khuyến mãi/Strategy, `UC07c` VietQR, `UC11a` xuất Excel/PDF). A/B/D đảo ngược `include` và `extend`. |
| 7 | **D** | Toàn bộ `DuyetPhieu` → `CapNhat(phieuNhap)` → `Them(lo)` → `TangCongNo` nằm trong `_donViCongViec.BatDauGiaoDich()` ... `try/catch { HoanTacGiaoDich(); throw; }`. `PhatSuKienTonKho` nằm sau `try/catch` (chỉ chạy sau commit). A/B/C đều sai cơ chế rollback. |
| 8 | **B** | `CoTheHuyPhieuNhap()` kiểm tra `TrangThai == DangBan && SoLuongTon == SoLuongNhapBanDau`. Lô B bán 1 đơn vị nên `coLoDaSuDung = true`, `phieuNhap.HuyPhieu` ném lỗi hủy toàn bộ phiếu và rollback. A/C/D mô tả sai hành vi miền. |
| 9 | **D** | `PhieuXuatHuy.TuPhieuDoiTraHangLoi` nhận diện tiền tố `"PXH-RT-"`; hàm ném `NgoaiLeDuLieuKhongHopLe`, được `BoXuLyNgoaiLeNghiepVuMiddleware` ánh xạ thành HTTP `400 Bad Request`. A (`422`), B (`403`) và C (tự cắt tiền tố) đều sai. |
| 10 | **C** | Hàng lỗi từ đổi trả đã bị trừ tồn từ lúc bán ở hóa đơn gốc, và khi đổi trả `HoanTonVeKho = false` không cộng hoàn lại lô. Do đó khi duyệt `PXH-RT-` không trừ tồn lần hai (`if (!phieu.TuPhieuDoiTraHangLoi)`). A/B/D đều sai bản chất nghiệp vụ. |
| 11 | **A** | Dòng đầu tiên của `DuyetPhieuXuatHuy` gọi `KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien)` trước mọi validate tham số, nên ném `NgoaiLeKhongCoQuyenTruyCap` (HTTP `403`). B/C/D sai thứ tự guard. |
| 12 | **B** | `phieu.HoanTat(nhaCungCap.CongNoHienTai, ngayHieuLuc)` kiểm tra số tiền chi không vượt dư nợ hiện tại. Nếu gọi `GiamCongNo(6tr)` trước, dư nợ còn `4tr < 6tr` khiến `phieu.HoanTat` từ chối và rollback. A/C/D đều sai. |
| 13 | **C** | `DichVuCongNoNcc.HuyPhieuThanhToan` dùng chung cấu hình `SoGioChoPhepHuyHoaDon`, chỉ cho phép `QuanTriVien`, và chỉ gọi `nhaCungCap.TangCongNo(...)` khi `daHoanTatTruocDo == true`. A/B/D đều sai chi tiết. |
| 14 | **D** | Điều kiện là `if (boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true)`. Khi `_cungCapCauHinh` là `null`, biểu thức sai nên bỏ qua throw và đặt `soNgayKhoa = 0`. Khi khác `null` và cờ `false` thì ném `NgoaiLeQuyTacNghiepVu` (422). |
| 15 | **B** | `DichVuKho` nhận `IDonViCongViec` do caller (`ThanhToanFacade`/`DichVuDoiTra`) mở nên phải dùng `IDangKySauCommit` để trì hoãn phát sự kiện tới sau commit; ngược lại `DichVuNhapKho` tự gọi `XacNhanGiaoDich()` xong mới gọi `PhatSuKienTonKho`. A/C/D đều sai. |
| 16 | **A** | Khi `hoaDonXemTruoc.ChiTiet.Count > 0`, dòng cuối lấy `tamTinhHieuLuc = hoaDonXemTruoc.TamTinh` (tổng các dòng thực tế `320_000m`), ghi đè lên tham số `tamTinh` truyền vào. B/C/D tính sai giá trị. |
| 17 | **B** | `DamBaoKhongCoPhieuDoiTraHieuLuc` chỉ chặn nếu tồn tại phiếu có `TrangThai == HoanTat || TrangThai == Nhap`. Do đó phiếu đã `DaHuy` không chặn hủy hóa đơn gốc. A/C bị chặn, D bị chặn RBAC `QuanTriVien`. |
| 18 | **D** | Dòng 1: `1 * 10 = 10` viên, tiền `18_000`; Dòng 2: `5` viên, tiền `5 * 2_000 = 10_000` (cộng vào `tongDoanhThu`). Tổng `15` viên, `28_000 / 15 = 1_866.666...` làm tròn `AwayFromZero` 2 chữ số = `1_866.67m`. A/B/C sai phép tính. |
| 19 | **A** | `120 - 30 + 15 = 105` điểm sau mua. Khi hủy: `HoanDiem(30)` → `135`, sau đó `TruDiem(15)` → `120` (khôi phục đúng số dư ban đầu). B/C/D tính sai thao tác điểm. |
| 20 | **C** | `ThemMoi(phieuDoiTra)`, `HoanTonLoThuoc`, `GhiNhanHangLoiChoXuatHuy` và trừ điểm khách hàng đều nằm trong cùng `IDonViCongViec`; lỗi `InvalidOperationException` đi vào `catch { _donViCongViec.HoanTacGiaoDich(); throw; }` nên rollback toàn bộ và không phát sự kiện. |
| 21 | **D** | `coGiamGia = true` (`89_000 / 90_000`): lần 1 `Math.Round(30_000 * 89_000 / 90_000, 0) = 29_667`, trả `2` đv = `59_334`. Hạn mức còn lại `89_000 - 59_334 = 29_666`. Lần 2 vượt hạn mức nên ép `Math.Floor(29_666 / 1) = 29_666`, tổng hoàn đúng `89_000`. |
| 22 | **A** | `!thongTinThuoc.DuocPhepDoiTra` ném `NgoaiLeQuyTacNghiepVu` (HTTP `422 Unprocessable Entity` trong `BoXuLyNgoaiLeNghiepVuMiddleware`), đi vào `catch` rollback giao dịch. B (`400`), C (ép xuất hủy) và D (`403`) đều sai. |
| 23 | **C** | Hủy đổi trả phải hoàn nguyên đúng `IdLoThuoc` từng được cộng tồn (lọc `dong.HoanTonVeKho == true`) nên gọi `TruTonLoCuThe`; `PhanBoVaTruKhoFefo` có thể trừ sang lô khác hạn dùng gần hơn làm sai lệch tồn từng lô. A/B/D đều sai. |
| 24 | **B** | Biểu thức `$"PXH-RT-{maChuan[^23..]}"` giữ tiền tố 7 ký tự `"PXH-RT-"` và lấy 23 ký tự cuối (range `^23..`) để vừa khít cột `NVARCHAR(30)`, ở trạng thái `Nhap`. A/C/D sai logic cắt chuỗi/trạng thái. |
| 25 | **A** | `LoThuoc.DaHetHanTai(ngay)` dùng `HanSuDung.Date <= ngayThamChieu.Date`. Khi `HanSuDung == 2026-05-01` và `thoiDiemHienTai == 2026-05-01`, `HoanTonKho` tăng `SoLuongTon = 5` và chuyển `HetTon → HetHan` (không mở lại `DangBan`). |
| 26 | **C** | `soNgayConLai = 0`; `daHetHan` là `true` (vì `<= ngayGoc`), kéo theo `canHan` là `false` (vì `!daHetHan`). Khối cộng `tongDonVi` / `tongGiaTri` chỉ kiểm tra `TrangThai != DaHuy && SoLuongTon > 0` nên vẫn cộng. A/B/D sai logic nhánh. |
| 27 | **B** | `nhomHoanTat` chỉ lọc `TrangThai == HoanTat` (`TraTruoc = 10tr`), bỏ qua `Nhap` (`5tr`) và `DaHuy` (`2tr`); `daTraTheoNcc` lấy phiếu chi nợ `HoanTat` (`15tr`). Tổng `15tr + 10tr = 25tr`. A/C/D cộng nhầm. |
| 28 | **D** | `BC03`/`BC04` kiểm tra `QuanTriVien, DuocSi` và `boLocRx` rỗng/whitespace mặc định `"RX"`, chỉ chấp nhận `"RX" | "OTC" | "ALL"`. `BC05` chỉ `QuanTriVien`. A/B/C đều sai RBAC hoặc default. |
| 29 | **B** | Nhánh đổi trả trong `BC03` đặt `0 AS InvoiceCount`, nhóm theo `origInv.IdNguoiLap` (dược sĩ A), đặt `-rr.TongTienHoan` cho `NetRevenue`, và `RestoredCogsByReturn` chỉ lấy dòng `rri.HoanTonVeKho = 1` nên `TotalCogs` không bị trừ khi hàng lỗi. |
| 30 | **D** | `BC05` chỉ lấy `TrangThai = 2` (loại `1` Nhập và `3` Đã hủy): `NetRevenue = 500k - 50k = 450k`; `NetCogs = 300k - 0 = 300k` (vì `HoanTonVeKho = 0`); `LoiNhuanGop = 450k - 300k - 40k = 110k`. A/B/C sai công thức hoặc lọc trạng thái. |
| 31 | **A** | `MAX(CASE WHEN d.LaThuocKeDon = 1 THEN 1 ELSE 0 END)` gộp về 1 cờ nhị phân mỗi `IdHoaDon`, nên dù có 2 dòng Rx chỉ cộng `1` vào `SoHoaDonKeDon`; còn `ItemAgg` tính riêng từng dòng nên dòng OTC vẫn cộng vào `DoanhThuThuocOtc`. |
| 32 | **C** | Nếu `TimeOfDay == Zero` (`00:00:00`), hàm cộng 1 ngày (`< 2026-05-11 00:00:00`) để lấy trọn ngày `10/05`. Nếu có giờ phút (`14:30:00`), hàm cộng đúng 1 giây (`< 14:30:01`) để bao gồm các bản ghi đúng giây `14:30:00`. |
| 33 | **C** | Tổng hợp thực tế từ `01_` và `03_`: **17 bảng 3NF**, **28 FK** (**27 `ON DELETE NO ACTION`** trong `01_` + **1 `ON DELETE CASCADE`** tại `FK_QuyDoiDonViThuoc_Thuoc` trong `03_`), **35 index** (33 + 2), **4 bảng `n–n`**. A/B/D sai số liệu. |
| 34 | **B** | Đúng 5 cross-FK từ TV1 sang TV2 ghi rõ trong `01_TaoLuocDo_3NF.sql`: `KhuyenMai.IdThuocApDung`, `ChiTietHoaDon.IdThuoc`, `ChiTietHoaDon.IdLoThuoc`, `ChiTietPhieuDoiTra.IdThuoc`, `ChiTietPhieuDoiTra.IdLoThuoc`. A/C/D chèn nhầm FK nội bộ hoặc `NguoiDung`. |
| 35 | **D** | Filtered unique index chỉ áp dụng ràng buộc duy nhất cho các hàng khớp mệnh đề `WHERE`: nhiều hàng `MaVach IS NULL` và nhiều hàng `LaDonViCoSo = 0` đều hợp lệ. A/B vi phạm unique filter, C vi phạm `CK_QuyDoiDonViThuoc_DonViCoSoHeSo1`. |
| 36 | **A** | `CK_Thuoc_DinhMucTonToiDa` dùng phép `>=` (`DinhMucTonToiDa >= DinhMucTonToiThieu`), nên `(10, 10)` **hợp lệ**, không bị chặn. B (`ON DELETE CASCADE`), C (`LaDonViCoSo = 0, HeSo = 1`), D (`LaDonViCoSo = 1, HeSo = 10` bị chặn) đều đúng. |
| 37 | **C** | Trong `01_TaoLuocDo_3NF.sql`, duy nhất `CK_ChiTietHoaDon_GiaVonLichSu` dùng `>= 0`; cả `DonGiaNhap`, `LoThuoc.GiaVonLichSu`, `DonGiaBanLichSu` và `DonGiaHoanLichSu` đều bắt buộc `> 0`. A/B/D nhầm dấu `>` vs `>=`. |
| 38 | **B** | Theo `CK_KhachHang_HangKhopDiem`, `DiemTichLuy >= 500 AND < 1000` bắt buộc `HangKhachHang = 3` (Vàng), nên `(500, 2)` bị từ chối. A, C, D đều khớp đúng các khoảng biên của cả hai `CHECK`. |
| 39 | **D** | Ba cột khóa `(IdThuoc, TrangThai, HanSuDung ASC)` giúp SQL Server `Index Seek` đúng thuốc đang bán theo thứ tự hạn dùng tăng dần; `INCLUDE` đưa sẵn `SoLo, SoLuongTon, GiaVonLichSu, SoLuongNhapBanDau` vào trang lá để tránh `Key Lookup`. |
| 40 | **A** | Ngược với phát biểu A, `CK_KhuyenMai_NhatQuanPhamVi` yêu cầu `PhamViApDung = 1` (toàn hóa đơn) **phải có** `IdThuocApDung IS NULL`. B, C, D đều khớp chính xác ba ràng buộc SQL tương ứng. |

</details>
