# Đề 09: Đọc code cơ bản — Bán hàng (TV1) & Kho thuốc (TV2)

- **Học phần:** Lập trình hướng đối tượng (MI4090 — TS. Trần Ngọc Thăng, Nhóm 6)
- **Dự án:** PharmCare Pro (`NhaThuoc.BanHang` & `NhaThuoc.KhoThuoc`)
- **Ánh xạ Checklist:** Tiêu chí `1.1`, `1.2`, `3.1`, `3.3`, `4.2` — `BR01–BR15`, `UC07–09`, `BC01–05`, phân công dọc TV1/TV2
- **Mức độ:** Nhập môn — ngắn gọn, dễ hiểu, bám sát code thật
- **Cấu trúc:** 50 câu (Câu 1–25: TV1 `NhaThuoc.BanHang` | Câu 26–50: TV2 `NhaThuoc.KhoThuoc`; ~25% OOP vận dụng, ~75% đọc hàm ngắn)

---

## Phần 1: TV1 `NhaThuoc.BanHang` — `HoaDon`, `ChiTietHoaDon` & State Guard *(Tiêu chí `1.2`, `3.3`, `4.2` — `BR08`, `BR09`, `UC07`, `UC08`, `BC03–05`)*

### Câu 1
Trong `HoaDon.cs`, dòng `public override string MaLoaiChungTu => "HD";` cho biết điều gì?
- **A.** Khởi tạo biến tĩnh dùng chung cho toàn bộ lớp con.
- **B.** Ghi đè thuộc tính lớp cha để trả về mã loại `"HD"`.
- **C.** Khai báo hàm tạo mặc định riêng cho hóa đơn nháp.
- **D.** Ẩn thuộc tính `MaChungTu` để ngăn đọc từ bên ngoài.

### Câu 2
Một `HoaDon` có `TamTinh = 200_000m` và `SoTienGiam = 30_000m`. Khi hợp lệ, `TongThanhToan` bằng bao nhiêu?
- **A.** `230_000m` vì cộng thêm tiền giảm giá vào tạm tính.
- **B.** `200_000m` vì giữ nguyên giá trị tạm tính ban đầu.
- **C.** `30_000m` vì chỉ lưu lại phần tiền đã chiết khấu.
- **D.** `170_000m` vì tính bằng `TamTinh - SoTienGiam`.

### Câu 3
Đọc đoạn code trong `ChiTietHoaDon.cs`:
```csharp
public int SoLuong { get; private set; }
public decimal DonGiaBanLichSu { get; private set; }
public decimal ThanhTien => SoLuong * DonGiaBanLichSu;
```
Nếu `SoLuong = 3` và `DonGiaBanLichSu = 25_000m`, giá trị `ThanhTien` là bao nhiêu?
- **A.** `75_000m`, tính tự động từ số lượng nhân đơn giá.
- **B.** `28_000m`, lấy tổng của đơn giá và số lượng bán.
- **C.** `25_000m`, giữ nguyên đơn giá không nhân số lượng.
- **D.** `0m`, do thiếu câu lệnh `return` trong thân thuộc tính.

### Câu 4
Đọc đoạn code trong `HoaDon.ApDungSoTienGiam`:
```csharp
if (soTienGiam > TamTinh)
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Nếu hóa đơn có `TamTinh = 100_000m` và gọi `ApDungSoTienGiam(120_000m)`, điều gì xảy ra?
- **A.** Tự động giảm `SoTienGiam` về `0m` rồi lưu hóa đơn.
- **B.** Chấp nhận và đặt `TongThanhToan` thành `-20_000m`.
- **C.** Ném ngoại lệ `NgoaiLeQuyTacNghiepVu` để chặn lại.
- **D.** Cắt bớt tiền giảm xuống đúng bằng `TamTinh` hiện có.

### Câu 5
Đọc đoạn code trong `HoaDon.cs`:
```csharp
public decimal TinhLoiNhuanGop()
{
    return TongThanhToan - TinhTongGiaVon();
}
```
Nếu `TongThanhToan = 150_000m` và `TinhTongGiaVon() = 110_000m`, hàm trả về gì?
- **A.** `260_000m` do cộng doanh thu với tổng giá vốn.
- **B.** `40_000m` do lấy doanh thu thực trừ giá vốn.
- **C.** `150_000m` do bỏ qua phần giá vốn của lô thuốc.
- **D.** `-40_000m` do lấy giá vốn trừ đi doanh thu thực.

### Câu 6
Đọc đoạn code trong `HoaDon.ThemDongChiTiet`:
```csharp
if (_danhSachChiTiet.Any(d => d.IdLoThuoc == idLoThuoc))
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Đoạn code trên dùng để ngăn lỗi nào khi thêm dòng thuốc?
- **A.** Thêm trùng cùng một `IdLoThuoc` vào một hóa đơn.
- **B.** Thêm số lượng thuốc lớn hơn tồn kho của lô đó.
- **C.** Thêm thuốc khi giá bán lịch sử nhỏ hơn giá vốn.
- **D.** Thêm hai loại thuốc khác nhau vào chung hóa đơn.

### Câu 7
Trong `HoaDon.HoanTat(int diemThuong = 0)`, điều kiện nào bị chặn bằng ngoại lệ?
- **A.** Hóa đơn có khách hàng nhưng `diemThuong` bằng đúng `0`.
- **B.** Hóa đơn đã có nhiều dòng thuốc cùng một mã thuốc.
- **C.** Hóa đơn có `TongThanhToan` lớn hơn không đồng chẵn.
- **D.** Khách vãng lai (`IdKhachHang == null`) có `diemThuong > 0`.

### Câu 8
Trong `HoaDon.cs`, hằng số `public const int SoGioHuyToiDa = 24;` quy định thời hạn hủy hóa đơn `HoanTat` là gì?
- **A.** Trong vòng `24` ngày kể từ ngày nhập lô thuốc về kho.
- **B.** Trong vòng `24` phút kể từ khi mở giỏ bán hàng.
- **C.** Trong vòng `24` giờ kể từ `NgayLap` của hóa đơn.
- **D.** Chỉ được hủy sau khi hóa đơn đã lập đủ `24` giờ.

### Câu 9
Khi hóa đơn đã ở trạng thái `HoanTat`, ai được phép gọi `HoaDon.Huy(...)`?
- **A.** Mọi vai trò miễn là có nhập lý do hủy đầy đủ.
- **B.** Chỉ `VaiTroNguoiDung.QuanTriVien` mới được hủy.
- **C.** Cả `DuocSi` lẫn `ThuKho` đều có quyền hủy ngay.
- **D.** Chỉ `VaiTroNguoiDung.DuocSi` đã lập hóa đơn đó.

### Câu 10
Theo `BR09` (`UC08`), nếu một `HoaDon` đã ở trạng thái `TrangThaiChungTu.DaHuy` mà vẫn gọi `HoaDon.Huy(...)` lần nữa, hàm xử lý thế nào?
- **A.** Bỏ qua âm thầm và giữ nguyên dữ liệu cũ của đơn.
- **B.** Ghi đè lý do hủy mới rồi đổi trạng thái về `Nhap`.
- **C.** Trả về giá trị `false` thay vì báo lỗi hệ thống.
- **D.** Ném `NgoaiLeChuyenTrangThaiKhongHopLe` để từ chối.

### Câu 11
Đọc dòng code trong `HoaDon.cs`:
```csharp
private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();
public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();
```
Lợi ích chính của cách viết này theo tính đóng gói OOP là gì?
- **A.** Bên ngoài chỉ đọc được danh sách, không tự thêm xóa.
- **B.** Giúp chương trình tạo bản sao toàn bộ cơ sở dữ liệu.
- **C.** Cho phép mọi lớp khác gọi `ChiTiet.Add(...)` tự do.
- **D.** Ép danh sách chi tiết chỉ được chứa tối đa một dòng.

### Câu 12
Đọc dòng khai báo lớp trong `HoaDon.cs`:
```csharp
public sealed class HoaDon : ChungTuCoSo
```
Từ khóa `sealed` trong C# có ý nghĩa gì đối với lớp `HoaDon`?
- **A.** Biến `HoaDon` thành lớp trừu tượng không thể tạo mới.
- **B.** Khóa mọi thuộc tính bên trong thành hằng số cố định.
- **C.** Ngăn không cho lớp khác kế thừa lại từ lớp `HoaDon`.
- **D.** Cho phép lớp `HoaDon` chỉ tồn tại một đối tượng duy nhất.

## Phần 2: TV1 `NhaThuoc.BanHang` — `KhachHang`, `KhuyenMai` & `DichVuDoiTra` *(Tiêu chí `1.1`, `3.1`, `3.3`, `4.2` — `BR10`, `BR14`, `BR15`, `UC07`, `UC09`, `UC10`)*

### Câu 13
Đọc đoạn code trong `KhachHang.cs`:
```csharp
public const decimal SoTienTrenMotDiem = 10_000m;
public static int TinhDiemTuSoTien(decimal soTienThanhToan, ...)
    => (int)decimal.Floor(soTienThanhToan / mucHieuLuc);
```
Nếu gọi `KhachHang.TinhDiemTuSoTien(59_000m)` với mức mặc định, kết quả là bao nhiêu?
- **A.** `6` điểm vì hàm tự làm tròn lên số nguyên gần nhất.
- **B.** `59` điểm vì chia cho một nghìn thay vì mười nghìn đồng.
- **C.** `0` điểm vì số tiền nhỏ hơn một trăm nghìn đồng chẵn.
- **D.** `5` điểm vì `decimal.Floor` làm tròn xuống phần nguyên.

### Câu 14
Theo `KhachHang.TinhHang(int diem)` (mốc `100 / 500 / 1000`), khách có `99` điểm thuộc hạng nào?
- **A.** `HangKhachHang.Bac` vì sát mốc một trăm điểm.
- **B.** `HangKhachHang.CoBan` vì chưa đủ `100` điểm.
- **C.** `HangKhachHang.Vang` vì đã tích lũy gần một trăm.
- **D.** `HangKhachHang.VIP` do mặc định ưu tiên khách mới.

### Câu 15
Khách hàng đạt đúng `100` điểm tích lũy sẽ nhận kết quả nào từ `KhachHang.TinhHang(100)`?
- **A.** `HangKhachHang.Bac` vì `100 >= DiemToiThieuHangBac`.
- **B.** `HangKhachHang.CoBan` vì cần phải lớn hơn `100` điểm.
- **C.** `HangKhachHang.Vang` vì đã chạm mốc hạng cao thứ ba.
- **D.** `HangKhachHang.VIP` vì đạt ngưỡng điểm tròn một trăm.

### Câu 16
Hàm `KhachHang.TinhHang(500)` trả về hạng thành viên nào?
- **A.** `HangKhachHang.Bac` vì chưa vượt quá mốc `500` điểm.
- **B.** `HangKhachHang.VIP` vì đủ điều kiện của hạng cao nhất.
- **C.** `HangKhachHang.Vang` vì `500 >= DiemToiThieuHangVang`.
- **D.** `HangKhachHang.CoBan` vì phải mua thêm mới được xét.

### Câu 17
Mốc điểm tối thiểu để đạt `HangKhachHang.VIP` trong `KhachHang.cs` là bao nhiêu?
- **A.** `500` điểm tích lũy trở lên.
- **B.** `1000` điểm tích lũy trở lên.
- **C.** `100` điểm tích lũy trở lên.
- **D.** `2000` điểm tích lũy trở lên.

### Câu 18
Đọc đoạn code trong `KhachHang.TruDiem(int diem)`:
```csharp
int diemThucTru = Math.Min(DiemTichLuy, diem);
DiemTichLuy -= diemThucTru;
HangKhachHang = TinhHang(DiemTichLuy);
```
Nếu khách có `120` điểm (hạng `Bac`) và gọi `TruDiem(150)`, trạng thái sau đó là gì?
- **A.** Báo lỗi ngoại lệ nghiệp vụ vì không đủ điểm để trừ hết.
- **B.** `DiemTichLuy = -30`, vẫn giữ nguyên hạng `Bac` như cũ.
- **C.** `DiemTichLuy = 30`, chuyển sang hạng `Vang` cao hơn.
- **D.** `DiemTichLuy = 0`, tự hạ về hạng `HangKhachHang.CoBan`.

### Câu 19
Trong `KhachHang.cs`, dòng `public override string LayHoSoHienThi()` thể hiện nguyên lý OOP nào khi kế thừa `DoiTuongNguoiCoSo`?
- **A.** Đa hình ghi đè phương thức từ lớp cha `DoiTuongNguoiCoSo`.
- **B.** Nạp chồng nhiều hàm cùng tên nhưng khác danh sách tham số.
- **C.** Chuyển đổi kiểu dữ liệu ngầm định sang kiểu số nguyên.
- **D.** Tự động giải phóng vùng nhớ khi đối tượng không còn dùng.

### Câu 20
Đọc đoạn code trong `KhuyenMai.cs`:
```csharp
public bool CoHieuLucNgay(DateTime ngayBan) {
    DateTime ngay = ngayBan.Date;
    return DangHoatDong && ngay >= NgayBatDau.Date && ngay <= NgayKetThuc.Date && ConLuotSuDung();
}
```
Trường hợp nào khiến `CoHieuLucNgay(ngayBan)` trả về `false`?
- **A.** `ngayBan` trùng đúng với `NgayBatDau` của chương trình.
- **B.** `ngayBan` trùng đúng với `NgayKetThuc` đã cấu hình.
- **C.** `DangHoatDong` là `false` hoặc đã hết lượt sử dụng.
- **D.** `DonHangToiThieu` lớn hơn tổng tạm tính của hóa đơn.

### Câu 21
Đọc đoạn code trong `KhuyenMai.cs`:
```csharp
public bool DuDieuKienTai(DateTime ngayBan, decimal tamTinh)
{
    return CoHieuLucNgay(ngayBan) && tamTinh >= DonHangToiThieu;
}
```
Nếu chương trình còn hiệu lực, `DonHangToiThieu = 100_000m`, khách mua `95_000m`, hàm trả về gì?
- **A.** `true` vì vẫn nằm trong khoảng ngày khuyến mãi.
- **B.** `true` vì hệ thống chỉ kiểm tra phần lượt dùng.
- **C.** Ném ngoại lệ vì đơn hàng chưa đạt mức tối thiểu.
- **D.** `false` vì `95_000m` nhỏ hơn `DonHangToiThieu`.

### Câu 22
Đọc đoạn code trong `KhuyenMai.TinhSoTienGiamChoDanhSachHang`:
```csharp
if (PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon) continue;
if (thuoc.LaThuocKeDon) continue;
```
Khi khuyến mãi có phạm vi `TheoThuoc`, gặp dòng thuốc kê đơn (Rx), đoạn code làm gì?
- **A.** Tự động tăng gấp đôi mức giảm giá cho riêng dòng thuốc đó.
- **B.** Bỏ qua dòng thuốc Rx, không cộng vào phần được giảm.
- **C.** Xóa luôn dòng thuốc kê đơn khỏi hóa đơn đang bán hàng.
- **D.** Dừng toàn bộ vòng lặp và ném ngay ngoại lệ hệ thống.

### Câu 23
Theo `BR14` (`UC07`), hàm `KhuyenMai.TinhSoTienGiam` áp mã giảm `10%`, `GiamToiDa = 15_000m` cho `HoaDon` hợp lệ `200_000m` thì trả về bao nhiêu?
- **A.** `20_000m` vì lấy đúng mười phần trăm của đơn hàng.
- **B.** `35_000m` vì cộng thêm cả phần giảm tối đa vào.
- **C.** `15_000m` vì bị chặn trần bởi mức `GiamToiDa`.
- **D.** `0m` vì tiền giảm vượt trần nên hủy toàn bộ ưu đãi.

### Câu 24
Trong `PhieuDoiTra.cs`, hằng số `SoNgayDoiTraToiDa = 7`. Hóa đơn gốc lập `01/10`, khách đổi trả `08/10` (`soNgayDaQua = 7`). Kết quả là gì?
- **A.** Hợp lệ vì điều kiện chặn là `soNgayDaQua > 7`.
- **B.** Bị từ chối vì đã chạm đúng mốc bảy ngày kể từ lúc mua.
- **C.** Bị từ chối vì bắt buộc đổi trả trong vòng hai tư giờ.
- **D.** Hợp lệ nhưng chỉ hoàn trả tối đa một nửa tổng tiền.

### Câu 25
Đọc đoạn code trong `DichVuDoiTra.cs`:
```csharp
if (thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra)
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Khi thuốc có `Thuoc.DuocPhepDoiTra == false`, hệ thống phản ứng thế nào lúc đổi trả?
- **A.** Vẫn cho đổi trả bình thường nhưng không hoàn tồn về kho.
- **B.** Ném `NgoaiLeQuyTacNghiepVu` và chặn đổi trả thuốc.
- **C.** Bỏ qua bước kiểm tra nếu hóa đơn gốc mới lập hôm nay.
- **D.** Tự động bật cờ `DuocPhepDoiTra` thành `true` trở lại.

## Phần 3: TV2 `NhaThuoc.KhoThuoc` — `BoPhanBoFefo` & `LoThuoc` *(Tiêu chí `3.1`, `3.3`, `4.2` — `BR03`, `BR05`, `BR15`, `UC07`, `UC08`, `BC01`)*

### Câu 26
Đọc đoạn code trong `BoPhanBoFefo.cs`:
```csharp
loMoKhoa
    .OrderBy(lo => lo.HanSuDung.Date)
    .ThenBy(lo => lo.Id)
```
Khi xuất kho theo mặc định (`FEFO`), lô thuốc nào được ưu tiên lấy trước?
- **A.** Lô có giá vốn lịch sử thấp nhất trong danh sách.
- **B.** Lô có số lượng tồn kho còn lại nhiều nhất hiện tại.
- **C.** Lô được nhập vào kho sau cùng theo mã phiếu nhập.
- **D.** Lô có `HanSuDung` gần nhất; trùng hạn thì `Id` nhỏ trước.

### Câu 27
Trong `BoPhanBoFefo.cs`, khi truyền `chienLuocXuatKho = "FIFO"`, tiêu chí sắp xếp ưu tiên đầu tiên là gì?
- **A.** `lo.NgayTao` cũ hơn sẽ được xuất ra kho trước.
- **B.** `lo.HanSuDung` xa nhất sẽ được xuất ra kho trước.
- **C.** `lo.SoLuongTon` nhỏ nhất sẽ được xuất ra trước.
- **D.** `lo.GiaVonLichSu` cao nhất sẽ được xuất ra trước.

### Câu 28
Theo `BR03` (`UC07`), `BoPhanBoFefo.PhanBo` gặp `LoThuoc` A (`HSD: 10/12`, tồn `4`) và `LoThuoc` B (`HSD: 20/12`, tồn `10`). Khi bán `6` hộp sẽ lấy thế nào?
- **A.** Lấy cả `6` hộp từ lô B để giữ nguyên lô A còn lại.
- **B.** Báo thiếu tồn vì lô A không đủ sáu hộp yêu cầu.
- **C.** Lấy `4` hộp từ lô A rồi lấy tiếp `2` hộp từ lô B.
- **D.** Chia đều mỗi lô đúng `3` hộp để cân bằng kho hàng.

### Câu 29
Đọc đoạn code trong `BoPhanBoFefo.cs`:
```csharp
IEnumerable<LoThuoc> loMoKhoa = soNgayKhoaCanHan > 0
    ? loDuocPhepBan.Where(lo => (lo.HanSuDung.Date - ngayBan.Date).Days > soNgayKhoaCanHan)
    : loDuocPhepBan;
```
Nếu `soNgayKhoaCanHan = 30`, lô thuốc còn đúng `30` ngày đến hạn có được chọn để bán không?
- **A.** Có, vì số ngày còn lại bằng đúng ba mươi ngày.
- **B.** Không, vì code yêu cầu số ngày còn lại phải `> 30`.
- **C.** Có, miễn là số lượng tồn của lô lớn hơn số cần bán.
- **D.** Không, vì hệ thống khóa tất cả lô còn hạn dưới năm.

### Câu 30
Trong `BoPhanBoFefo.PhanBo`, nếu tổng tồn khả dụng nhỏ hơn `soLuongYeuCau` (và không bị khóa cận hạn), hàm làm gì?
- **A.** Xuất hết số lượng đang có rồi trả về phần còn thiếu.
- **B.** Trả về danh sách rỗng để bên gọi tự bỏ qua dòng đó.
- **C.** Tự động lấy sang thuốc khác có cùng tên hoạt chất.
- **D.** Ném ngoại lệ `NgoaiLeKhongDuTonKho` để dừng phân bổ.

### Câu 31
Đọc dòng code trong `LoThuoc.cs`:
```csharp
public bool DaHetHanTai(DateTime ngayThamChieu)
    => HanSuDung.Date <= ngayThamChieu.Date;
```
Nếu lô có `HanSuDung = 15/10/2026`, gọi `DaHetHanTai(15/10/2026)` trả về gì?
- **A.** `false` vì vẫn còn nằm trong ngày hạn sử dụng cuối cùng.
- **B.** Ném ngoại lệ nghiệp vụ vì hai ngày hoàn toàn trùng khớp.
- **C.** `true` vì toán tử `<=` tính cả ngày bằng `HanSuDung`.
- **D.** `false` miễn là lô thuốc vẫn còn số lượng tồn dương.

### Câu 32
Trong `LoThuoc.CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao = 30)`, nếu không truyền đối số thứ hai thì mặc định cảnh báo bao nhiêu ngày?
- **A.** `30` ngày trước khi lô thuốc chạm hạn sử dụng.
- **B.** `7` ngày trước khi lô thuốc chạm hạn sử dụng.
- **C.** `60` ngày trước khi lô thuốc chạm hạn sử dụng.
- **D.** `90` ngày trước khi lô thuốc chạm hạn sử dụng.

### Câu 33
Đọc đoạn code trong `LoThuoc.cs`:
```csharp
public bool DuocPhepBanTai(DateTime ngayBan)
{
    return TrangThai == TrangThaiLoThuoc.DangBan && SoLuongTon > 0 && !DaHetHanTai(ngayBan);
}
```
Điều kiện nào dưới đây giúp `DuocPhepBanTai` trả về `true`?
- **A.** Lô ở trạng thái `HetTon` nhưng chưa tới ngày hết hạn.
- **B.** Lô đang `DangBan`, `SoLuongTon > 0` và chưa hết hạn.
- **C.** Lô đang `DangBan`, `SoLuongTon = 0` và chưa hết hạn.
- **D.** Lô đã `HetHan` nhưng vẫn còn tồn kho lớn hơn không.

### Câu 34
Đọc đoạn code cuối hàm `LoThuoc.TruTonKho`:
```csharp
SoLuongTon -= soLuong;
if (SoLuongTon == 0) {
    TrangThai = TrangThaiLoThuoc.HetTon;
}
```
Khi lô còn `5` hộp (`DangBan`, còn hạn) và gọi `TruTonKho(5, ngayBan)`, trạng thái mới là gì?
- **A.** Vẫn giữ nguyên `DangBan` cho đến khi người dùng sửa tay.
- **B.** Chuyển ngay sang `TrangThaiLoThuoc.DaHuy` lập tức.
- **C.** Chuyển sang `TrangThaiLoThuoc.HetHan` để khóa xuất bán.
- **D.** Chuyển sang `TrangThaiLoThuoc.HetTon` vì tồn bằng `0`.

### Câu 35
Đọc đoạn code trong `LoThuoc.TruTonKho`:
```csharp
if (DaHetHanTai(ngayBan)) {
    TrangThai = TrangThaiLoThuoc.HetHan;
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Nếu cố gọi `TruTonKho` trên lô đang `DangBan` nhưng đã quá hạn tại `ngayBan`, điều gì xảy ra?
- **A.** Vẫn trừ tồn kho nhưng kèm ghi chú cảnh báo quá hạn.
- **B.** Chuyển trạng thái sang `HetTon` và trả về bình thường.
- **C.** Đổi trạng thái thành `HetHan` và ném `NgoaiLeQuyTacNghiepVu`.
- **D.** Xóa luôn số lượng tồn về `0` rồi chuyển sang `DaHuy`.

### Câu 36
Nếu gọi `LoThuoc.TruTonKho` khi lô đang ở trạng thái `DaHuy` hoặc `HetHan`, hàm ném loại ngoại lệ nào?
- **A.** `NgoaiLeChuyenTrangThaiKhongHopLe` vì sai trạng thái.
- **B.** `NgoaiLeKhongDuTonKho` dù lô vẫn còn số lượng tồn.
- **C.** `ArgumentNullException` do thiếu thông tin ngày bán.
- **D.** `NgoaiLeKhongCoQuyenTruyCap` do sai vai trò người dùng.

### Câu 37
Đọc đoạn code trong `LoThuoc.HoanTonKho`:
```csharp
if (TrangThai == TrangThaiLoThuoc.DaHuy)
{
    throw new NgoaiLeChuyenTrangThaiKhongHopLe(...);
}
```
Mục đích của kiểm tra này trong `HoanTonKho` là gì?
- **A.** Chặn hoàn tồn vào lô đang còn nhiều hơn không hộp.
- **B.** Chặn hoàn tồn kho vào lô đã bị xuất hủy (`DaHuy`).
- **C.** Chỉ cho phép hoàn tồn khi lô đang ở trạng thái `DaHuy`.
- **D.** Tự động khôi phục lô `DaHuy` trở về lại `DangBan`.

### Câu 38
Đọc đoạn code trong `LoThuoc.HoanTonKho`:
```csharp
if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0) {
    TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
        ? TrangThaiLoThuoc.HetHan : TrangThaiLoThuoc.DangBan;
}
```
Nếu lô đang `HetTon` và đã quá hạn, khi gọi `HoanTonKho(5, ngayQuaHan)`, trạng thái mới là gì?
- **A.** `TrangThaiLoThuoc.HetTon` vì trước đó đã bán hết sạch.
- **B.** `TrangThaiLoThuoc.DangBan` vì số lượng tồn lại dương.
- **C.** `TrangThaiLoThuoc.HetHan` vì lô hiện đã quá hạn dùng.
- **D.** `TrangThaiLoThuoc.DaHuy` vì hệ thống hủy tự động ngay.

### Câu 39
Theo `BR05` (`UC08`), một `LoThuoc` có `SoLuongNhapBanDau = 10` và `SoLuongTon = 8`. Nếu gọi `LoThuoc.HoanTonKho(3)`, hàm xử lý ra sao?
- **A.** Tăng `SoLuongTon` lên `11` và nâng số nhập ban đầu.
- **B.** Chỉ hoàn `2` đơn vị rồi bỏ qua `1` đơn vị bị dư.
- **C.** Đổi trạng thái lô sang `DaHuy` do sai lệch số liệu.
- **D.** Ném `NgoaiLeQuyTacNghiepVu` vì vượt quá `SoLuongNhapBanDau`.

### Câu 40
Trong `LoThuoc.XuatHuyTonKho(int soLuongXuatHuy)`, khi trừ hết làm `SoLuongTon == 0`, `TrangThai` chuyển thành gì?
- **A.** `TrangThaiLoThuoc.DaHuy` vì toàn bộ lô đã xuất hủy.
- **B.** `TrangThaiLoThuoc.HetTon` giống như xuất bán thông thường.
- **C.** `TrangThaiLoThuoc.HetHan` dù lý do là bị hư hỏng.
- **D.** Vẫn giữ `DangBan` chờ quản trị viên xác nhận thêm.

### Câu 41
Đọc dòng code trong `LoThuoc.cs`:
```csharp
public bool CoTheHuyPhieuNhap()
    => TrangThai == TrangThaiLoThuoc.DangBan && SoLuongTon == SoLuongNhapBanDau;
```
Hàm `CoTheHuyPhieuNhap()` trả về `true` trong tình huống nào?
- **A.** Lô đã bán bớt một nửa nhưng chưa chạm ngày hết hạn dùng.
- **B.** Lô đang `DangBan` và chưa bị trừ hay hủy hộp nào.
- **C.** Lô đang `HetTon` và đã được hoàn đủ lại số lượng ban đầu.
- **D.** Lô đã chuyển sang `DaHuy` do phiếu xuất hủy sinh ra.

## Phần 4: TV2 `NhaThuoc.KhoThuoc` — `PhieuNhap`, `PhieuXuatHuy` & Dịch vụ kho *(Tiêu chí `1.1`, `1.2`, `3.3`, `4.2` — `BR01`, `BR02`, `BR04`, `BR13`, `UC04–06`, `BC02`)*

### Câu 42
Đọc đoạn code trong `ChiTietPhieuNhap.KiemTraHanDungKhiNhap`:
```csharp
if (HanSuDung.Date <= ngayNhap.Date.AddDays(SoNgayHanDungToiThieuKhiNhap))
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Biết `SoNgayHanDungToiThieuKhiNhap = 30`. Hạn dùng lô nhập phải thỏa điều kiện nào để hợp lệ?
- **A.** Lớn hơn hoặc bằng đúng `ngayNhap` khi tạo phiếu.
- **B.** Lớn hơn ngày nhập ít nhất `7` ngày sử dụng còn lại.
- **C.** Lớn hơn `ngayNhap` trên `30` ngày (không tính bằng `30`).
- **D.** Lớn hơn `ngayNhap` ít nhất `30` ngày (chấp nhận bằng `30`).

### Câu 43
Đọc đoạn code trong `ChiTietPhieuNhap.cs`:
```csharp
private static decimal KiemTraDonGia(decimal donGiaNhap) {
    if (donGiaNhap <= 0m) throw new NgoaiLeDuLieuKhongHopLe(...);
    return donGiaNhap;
}
```
Đoạn code trên bắt buộc giá trị `ChiTietPhieuNhap.DonGiaNhap` phải như thế nào?
- **A.** Cho phép bằng `0m` nếu đó là dòng hàng tặng khuyến mãi.
- **B.** Không được âm nhưng có thể nhập đúng giá trị `0m`.
- **C.** Phải lớn hơn hoặc bằng giá bán niêm yết của thuốc đó.
- **D.** Phải lớn hơn `0m`, nếu `<= 0m` sẽ ném ngoại lệ.

### Câu 44
Đọc đoạn code trong `PhieuNhap.DuyetPhieu`:
```csharp
danhSachLo.Add(new LoThuoc(
    ..., soLuongNhapBanDau: dong.SoLuong,
    soLuongTon: dong.SoLuong, giaVonLichSu: dong.DonGiaNhap,
    trangThai: TrangThaiLoThuoc.DangBan, ...));
```
Khi duyệt `PhieuNhap`, mỗi `LoThuoc` mới sinh ra có `GiaVonLichSu` lấy từ đâu?
- **A.** Lấy từ `Thuoc.GiaNiemYet` hiện hành trong danh mục.
- **B.** Lấy từ `dong.DonGiaNhap` trên dòng chi tiết phiếu nhập.
- **C.** Lấy mặc định bằng `0m` rồi cập nhật sau khi bán.
- **D.** Lấy trung bình cộng giá nhập của các lô đã tồn tại.

### Câu 45
Đọc dòng code trong `PhieuNhap.cs`:
```csharp
public decimal SoTienTangCongNo => Math.Max(0m, TinhTongTien() - SoTienDaThanhToan);
```
Nếu `TinhTongTien() = 500_000m` và `SoTienDaThanhToan = 200_000m`, công nợ tăng thêm bao nhiêu?
- **A.** `300_000m`, là phần tiền chưa thanh toán cho nhà cung cấp.
- **B.** `700_000m`, là tổng tiền phiếu nhập cộng tiền đã trả.
- **C.** `200_000m`, bằng đúng số tiền đã thanh toán trước đó.
- **D.** `0m`, vì phiếu nhập chỉ phát sinh nợ khi đã trả hết.

### Câu 46
Đọc đoạn code trong `PhieuXuatHuy.DuyetPhieu`:
```csharp
if (idNguoiDuyet == IdNguoiLap)
{
    throw new NgoaiLeQuyTacNghiepVu(...);
}
```
Quy tắc nghiệp vụ nào được đảm bảo bởi khối `if` này?
- **A.** Bắt buộc chỉ người lập mới được tự duyệt phiếu của mình.
- **B.** Chỉ cho phép duyệt phiếu xuất hủy khi đã hết hạn sử dụng.
- **C.** Chống tự lập tự duyệt: người duyệt phải khác người lập.
- **D.** Không cho phép lưu mã người duyệt trùng với mã lô thuốc.

### Câu 47
Đọc đoạn code trong `PhieuXuatHuy.cs`:
```csharp
public const string TienToTuPhieuDoiTra = "PXH-RT-";
public bool TuPhieuDoiTraHangLoi =>
    MaPhieuXuatHuy.StartsWith(TienToTuPhieuDoiTra, StringComparison.OrdinalIgnoreCase);
```
Mã phiếu xuất hủy nào khiến thuộc tính `TuPhieuDoiTraHangLoi` trả về `true`?
- **A.** `"PXH-001"` vì có tiền tố chuẩn của phiếu xuất hủy.
- **B.** `"RT-PXH-05"` vì chứa cả hai cụm từ `RT` và `PXH`.
- **C.** `"PN-RT-012"` vì bắt đầu bằng mã của phiếu nhập kho.
- **D.** `"pxh-rt-09"` vì không phân biệt chữ hoa chữ thường.

### Câu 48
Trong `NhaThuoc.KhoThuoc/DichVu/`, có 3 file tên khác tên class bên trong. Cặp nào dưới đây đúng với repo thật?
- **A.** `DichVuNhapHang.cs` chứa class `DichVuNhapHang`.
- **B.** `DichVuNhapHang.cs` chứa class `DichVuNhapKho`.
- **C.** `DichVuXuatHuyKho.cs` chứa class `DichVuHuyLo`.
- **D.** `DichVuThanhToanCongNo.cs` chứa class `DichVuCongNo`.

### Câu 49
Trong file `DichVuXuatHuyKho.cs` có khai báo `public sealed partial class DichVuXuatHuy`. Từ khóa `partial` nghĩa là gì?
- **A.** Lớp chỉ chạy được khi gọi từ phân hệ bán hàng.
- **B.** Lớp cho phép một phần thuộc tính bị ẩn khỏi mã nguồn.
- **C.** Cho phép tách định nghĩa một lớp ra nhiều tệp `.cs`.
- **D.** Đánh dấu lớp chưa hoàn thiện nên chưa thể biên dịch.

### Câu 50
Trong `DichVuThanhToanCongNo.cs`, lớp `DichVuCongNoNcc` nhận `IKhoNhaCungCap` (interface) qua constructor thay vì tự `new` lớp cụ thể. Lợi ích cơ bản là gì?
- **A.** Giảm phụ thuộc cứng, dễ thay thế kho dữ liệu khi test.
- **B.** Tự động tăng tốc độ đọc ổ cứng khi truy vấn dữ liệu.
- **C.** Bắt buộc mọi phương thức bên trong phải khai báo `static`.
- **D.** Giúp bỏ qua toàn bộ kiểm tra kiểu dữ liệu lúc biên dịch.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | `override` ghi đè thuộc tính trừu tượng/ảo từ lớp cha `ChungTuCoSo` để định danh hóa đơn là `"HD"`. |
| 2 | **D** | Công thức bất biến của `HoaDon` là `TongThanhToan = TamTinh - SoTienGiam`, nên `200_000 - 30_000 = 170_000`. |
| 3 | **A** | Thuộc tính expression-bodied `=>` trả trực tiếp kết quả `3 * 25_000 = 75_000m`, không cần viết `return`. |
| 4 | **C** | Tiền giảm không được vượt quá `TamTinh`, nếu lớn hơn thì `HoaDon` ném `NgoaiLeQuyTacNghiepVu`. |
| 5 | **B** | Lợi nhuận gộp bằng `TongThanhToan - TinhTongGiaVon()`, tức `150_000 - 110_000 = 40_000m`. |
| 6 | **A** | `.Any(d => d.IdLoThuoc == idLoThuoc)` kiểm tra xem lô đó đã có trong hóa đơn chưa để chống trùng dòng. |
| 7 | **D** | `HoanTat` kiểm tra `!IdKhachHang.HasValue && diemThuong > 0`: khách vãng lai không được ghi nhận điểm. |
| 8 | **C** | `SoGioHuyToiDa = 24` nghĩa là hóa đơn đã `HoanTat` chỉ được hủy trong vòng 24 giờ kể từ `NgayLap`. |
| 9 | **B** | Khi `TrangThai == HoanTat`, code chỉ cho `VaiTroNguoiDung.QuanTriVien` (Admin) hủy hóa đơn. |
| 10 | **D** | Hóa đơn đã `DaHuy` không được hủy lần thứ hai nên hàm ném `NgoaiLeChuyenTrangThaiKhongHopLe`. |
| 11 | **A** | `AsReadOnly()` trả về `IReadOnlyList`, giúp bên ngoài chỉ đọc được mà không phá vỡ danh sách nội bộ. |
| 12 | **C** | Từ khóa `sealed` khóa kế thừa: không lớp nào được viết `: HoaDon` nữa. |
| 13 | **D** | `59_000 / 10_000 = 5.9`, hàm `decimal.Floor` làm tròn xuống phần nguyên thành `5` điểm. |
| 14 | **B** | Mốc lên hạng `Bac` là `100` điểm, nên `99` điểm vẫn thuộc hạng `CoBan`. |
| 15 | **A** | Code dùng `if (diem >= DiemToiThieuHangBac)`, nên đúng `100` điểm đã đạt hạng `Bac`. |
| 16 | **C** | `DiemToiThieuHangVang = 500`, nên `TinhHang(500)` trả về `HangKhachHang.Vang`. |
| 17 | **B** | Hằng số `DiemToiThieuHangVip = 1000`, khách có từ 1000 điểm trở lên đạt hạng `VIP`. |
| 18 | **D** | `Math.Min(120, 150) = 120` nên điểm trừ tối đa về `0` (không âm) và hạng tự tính lại thành `CoBan`. |
| 19 | **A** | `override` ghi đè `LayHoSoHienThi()` của `DoiTuongNguoiCoSo` để in thông tin riêng của khách hàng. |
| 20 | **C** | `CoHieuLucNgay` nối bằng `&&`, nên chỉ cần `DangHoatDong == false` hoặc hết lượt dùng là trả `false`. |
| 21 | **D** | `DuDieuKienTai` đòi hỏi `tamTinh >= DonHangToiThieu`; `95_000 < 100_000` nên trả `false`. |
| 22 | **B** | Với phạm vi `TheoThuoc`, lệnh `if (thuoc.LaThuocKeDon) continue;` bỏ qua không áp khuyến mãi cho thuốc Rx. |
| 23 | **C** | Theo `BR14`, 10% của `200_000` là `20_000`, nhưng `KhuyenMai.TinhSoTienGiam` chặn trần theo `GiamToiDa` còn `15_000m`. |
| 24 | **A** | Điều kiện báo lỗi là `soNgayDaQua > 7`; `7` không lớn hơn `7` nên vẫn trong hạn đổi trả. |
| 25 | **B** | Khi `!thongTinThuoc.DuocPhepDoiTra`, `DichVuDoiTra` ném `NgoaiLeQuyTacNghiepVu` để chặn trả thuốc đó. |
| 26 | **D** | FEFO (First-Expired-First-Out) sắp xếp `HanSuDung.Date` tăng dần, trùng hạn thì chọn `Id` nhỏ hơn trước. |
| 27 | **A** | Khi `dungFifo` đúng, `BoPhanBoFefo` sắp theo `OrderBy(lo => lo.NgayTao)` để xuất lô tạo trước. |
| 28 | **C** | Theo `BR03`, `BoPhanBoFefo.PhanBo` rút hết `4` hộp lô A (hạn gần hơn) rồi rút thêm `2` hộp từ lô B cho đủ `6` hộp. |
| 29 | **B** | Biểu thức lọc dùng dấu `>` nên lô còn đúng `30` ngày không lớn hơn `30`, sẽ bị loại khi khóa cận hạn. |
| 30 | **D** | Khi tổng tồn khả dụng không đủ `soLuongYeuCau`, hàm ném `NgoaiLeKhongDuTonKho`. |
| 31 | **C** | Toán tử `<=` coi ngày trùng đúng `HanSuDung` là đã hết hạn, nên trả về `true`. |
| 32 | **A** | Tham số mặc định trong khai báo hàm là `int soNgayCanhBao = 30`. |
| 33 | **B** | Cả 3 điều kiện đều nối bằng `&&`: đang `DangBan`, `SoLuongTon > 0` và `!DaHetHanTai(ngayBan)`. |
| 34 | **D** | Khi `SoLuongTon` bị trừ xuống bằng `0`, `TruTonKho` tự đổi `TrangThai` sang `TrangThaiLoThuoc.HetTon`. |
| 35 | **C** | Gặp lô đã quá hạn, `TruTonKho` cập nhật `TrangThai = HetHan` rồi ném `NgoaiLeQuyTacNghiepVu`. |
| 36 | **A** | Ngay đầu hàm kiểm tra nếu `DaHuy` hoặc `HetHan` thì ném `NgoaiLeChuyenTrangThaiKhongHopLe`. |
| 37 | **B** | Lô đã `DaHuy` (đã xuất hủy) không được phép hoàn lại tồn kho nên hàm chặn ngay. |
| 38 | **C** | Lô từ `HetTon` có tồn dương trở lại nhưng `DaHetHanTai(...)` là `true`, nên chuyển sang `HetHan`. |
| 39 | **D** | Theo `BR05`, hoàn `3` vào tồn `8` sẽ vượt `SoLuongNhapBanDau = 10` (`3 > 10 - 8`), nên `LoThuoc.HoanTonKho` ném `NgoaiLeQuyTacNghiepVu`. |
| 40 | **A** | Khi xuất hủy hết số tồn (`SoLuongTon == 0`), `XuatHuyTonKho` đặt `TrangThai = TrangThaiLoThuoc.DaHuy`. |
| 41 | **B** | Chỉ hủy được phiếu nhập khi lô chưa bị đụng vào: vẫn `DangBan` và tồn bằng đúng số nhập ban đầu. |
| 42 | **C** | Dấu `<=` ném lỗi khi `HanSuDung <= ngayNhap + 30 ngày`, nên bắt buộc hạn dùng phải `> ngayNhap + 30 ngày`. |
| 43 | **D** | `if (donGiaNhap <= 0m)` ném `NgoaiLeDuLieuKhongHopLe`, nghĩa là đơn giá nhập phải lớn hơn hẳn `0m`. |
| 44 | **B** | `LoThuoc` mới tạo trong `DuyetPhieu` lưu cứng `giaVonLichSu: dong.DonGiaNhap` để bảo toàn giá vốn. |
| 45 | **A** | `500_000 - 200_000 = 300_000m`, chính là số tiền còn nợ nhà cung cấp của phiếu nhập này. |
| 46 | **C** | Kiểm tra `idNguoiDuyet == IdNguoiLap` để bảo đảm tách bạch nhiệm vụ: người lập không tự duyệt phiếu. |
| 47 | **D** | `StringComparison.OrdinalIgnoreCase` không phân biệt hoa thường nên `"pxh-rt-09"` khớp tiền tố `"PXH-RT-"`. |
| 48 | **B** | 3 cặp lệch tên class thật của TV2: `DichVuNhapHang.cs`→`DichVuNhapKho`, `DichVuXuatHuyKho.cs`→`DichVuXuatHuy`, `DichVuThanhToanCongNo.cs`→`DichVuCongNoNcc`. |
| 49 | **C** | `partial` trong C# cho phép chia mã nguồn của cùng một class sang nhiều tệp `.cs` cho gọn gàng. |
| 50 | **A** | Truyền `interface` qua constructor (DI) giúp tách rời lớp dịch vụ khỏi cài đặt cụ thể, dễ thay thế khi kiểm thử. |

</details>
