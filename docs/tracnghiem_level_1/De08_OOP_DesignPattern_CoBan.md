# Đề 08 — OOP Design Pattern Cơ Bản & Nhận Diện Trong PharmCare Pro

> **Mức độ:** Cơ bản / Nhập môn (MI4090 – TS. Trần Ngọc Thăng, Nhóm 6 – PharmCare Pro)  
> **Ánh xạ Checklist:** [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md) — **Tiêu chí 4.6** (5 mẫu GoF đủ 3 nhóm, cầu nối TV1↔TV2, Live OCP & **Khóa 5** loại `Repository`/`MVC`).  
> **Phạm vi:** 50 câu trắc nghiệm (50/50 gắn trực tiếp với `PharmCare Pro`, gồm 20 câu trích đoạn code C# ngắn 2–4 dòng).  
> **Tệp tham chiếu:** `IChienLuocGiamGiaStrategy.cs`, `BoChonChienLuocGiamGia.cs`, `TrucSuKienNhaThuoc.cs`, `ThanhToanFacade.cs`, `NhaMayXuatBaoCaoFactory.cs`, `BoTaoChuoiVietQrBuilder.cs`, `CauHinhPhuThuoc.cs`.

---

## Phần 1: Tổng quan 3 nhóm GoF trong `PharmCare Pro` *(Tiêu chí 4.6)*

### Câu 1
Trong dự án `PharmCare Pro`, Design Pattern (mẫu thiết kế) được dùng để làm gì?
- **A.** Là thư viện kết nối SQL Server cài sẵn trong framework .NET
- **B.** Là giải pháp mẫu cho bài toán thiết kế OOP quen thuộc
- **C.** Là công cụ tự động vẽ giao diện màn hình React không cần viết mã
- **D.** Là quy tắc bắt buộc của trình biên dịch C# khi khai báo lớp mới

### Câu 2
Nhóm **GoF (Gang of Four)** là tên gọi bốn tác giả của 23 mẫu thiết kế nào được áp dụng trong `PharmCare Pro`?
- **A.** Bộ bốn ngôn ngữ lập trình dùng để viết máy chủ Web API và SQL
- **B.** Bộ bốn tầng kiến trúc gồm Giao diện, Điều khiển, Nghiệp vụ, Kho
- **C.** Bộ bốn từ khóa phạm vi truy cập gồm `public`, `private`, `protected`
- **D.** Bộ bốn tác giả sách kinh điển về 23 mẫu thiết kế GoF

### Câu 3
5 mẫu thiết kế GoF thật trong `PharmCare Pro` phủ đủ ba nhóm chính nào?
- **A.** Khởi tạo (Creational), Cấu trúc (Structural), Hành vi (Behavioral)
- **B.** Giao diện (Frontend), Nghiệp vụ (Backend), Cơ sở dữ liệu (Database)
- **C.** Đóng gói (Encapsulation), Kế thừa (Inheritance), Đa hình (Polymorphism)
- **D.** Nhập kho (TV2), Bán hàng tại quầy (TV1), Báo cáo tổng hợp (Web API)

### Câu 4
Trong `PharmCare Pro`, hai mẫu nào thuộc nhóm **Khởi tạo (Creational)**?
- **A.** `ThanhToanFacade` và `TrucSuKienNhaThuoc` ở phân hệ `NhaThuoc.BanHang`
- **B.** `IChienLuocGiamGiaStrategy` và `QuanSatCanHanObserver` ở hai phân hệ
- **C.** `NhaMayXuatBaoCaoFactory` và `BoTaoChuoiVietQrBuilder` của hai phân hệ
- **D.** `BoXuatExcel` và `BoXuatPdf` nằm trong tầng hạ tầng `NhaThuoc.HaTang`

### Câu 5
Trong `PharmCare Pro`, mẫu nào thuộc nhóm **Cấu trúc (Structural)** giúp ghép nhiều dịch vụ con lại?
- **A.** `NhaMayXuatBaoCaoFactory` vì trả về giao diện `IBoXuatBaoCao` đa hình
- **B.** `ThanhToanFacade` vì gom nhiều bước bán thuốc sau một cổng gọi gọn
- **C.** `BoTaoChuoiVietQrBuilder` vì tạo chuỗi thanh toán EMVCo từng phần rõ
- **D.** `IChienLuocGiamGiaStrategy` vì hoán đổi công thức tính tiền giảm giá

### Câu 6
Trong `PharmCare Pro`, hai mẫu nào thuộc nhóm **Hành vi (Behavioral)**?
- **A.** Factory Method (`NhaMayXuatBaoCaoFactory`) và Builder (`VietQr`)
- **B.** Facade (`ThanhToanFacade`) và Builder (`BoTaoChuoiVietQrBuilder`)
- **C.** Repository (`IKhoHoaDon`) và Facade (`ThanhToanFacade`) ở Web API
- **D.** Strategy (`IChienLuocGiamGiaStrategy`) và Observer (`TrucSuKienNhaThuoc`)

### Câu 7
Theo phân công chính thức trong `PharmCare Pro`, mẫu GoF nào nằm trong phân hệ **TV2 (`NhaThuoc.KhoThuoc`)**?
- **A.** `ThanhToanFacade` và `BoTaoChuoiVietQrBuilder` xử lý bán hàng tại quầy
- **B.** `IChienLuocGiamGiaStrategy` và bốn chiến lược giảm giá hóa đơn bán
- **C.** `NhaMayXuatBaoCaoFactory`, `QuanSatCanHanObserver` và `QuanSatTonThapObserver`
- **D.** `TrucSuKienNhaThuoc` và `QuanSatDashboardObserver` theo dõi doanh thu

### Câu 8
Vì sao nhóm GoF trong `PharmCare Pro` đạt điểm tối đa **Tiêu chí 4.6** trên Checklist?
- **A.** Đủ 5 mẫu GoF thuộc cả 3 nhóm, có cầu nối TV1↔TV2 và Live OCP
- **B.** Dùng đủ 23 mẫu GoF trong cùng một lớp dịch vụ `DichVuBanHang`
- **C.** Tính luôn mô hình MVC và 14 lớp Repository vào tổng số mẫu GoF
- **D.** Viết toàn bộ logic của cả hai phân hệ vào duy nhất một lớp Facade

---

## Phần 2: Mẫu Strategy — `IChienLuocGiamGiaStrategy` & Live OCP #2 *(Tiêu chí 4.6)*

### Câu 9
Ý tưởng chính của mẫu **Strategy** khi áp dụng cho tính giảm giá trong `PharmCare Pro` là gì?
- **A.** Che giấu toàn bộ quy trình trừ kho FEFO và lưu SQL sau một hàm duy nhất
- **B.** Phát thông báo đồng loạt tới các bộ quan sát ngay khi hoàn tất hóa đơn
- **C.** Tạo nhiều bản sao độc lập của đối tượng `HoaDon` để lưu vào cơ sở dữ liệu
- **D.** Đóng gói từng cách giảm giá thành lớp riêng dùng chung một interface

### Câu 10
Đoạn code sau định nghĩa hợp đồng nào của mẫu **Strategy** trong `NhaThuoc.BanHang`?
```csharp
public interface IChienLuocGiamGiaStrategy
{
    string Ma { get; }
    decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang);
}
```
- **A.** `ITrucSuKienNhaThuoc` để phát các sự kiện miền giữa TV1 và TV2
- **B.** `IChienLuocGiamGiaStrategy` để đổi chính sách giảm giá bán
- **C.** `IBoXuatBaoCao` để xuất báo cáo ra định dạng tệp Excel hoặc PDF
- **D.** `IBoQuanSatSuKien<TSuKien>` để nhận cảnh báo tồn thấp ở kho thuốc

### Câu 11
Vì sao `PharmCare Pro` dùng `IChienLuocGiamGiaStrategy` thay cho chuỗi `if / else if` dài?
- **A.** Vì ngôn ngữ C# không cho phép viết quá hai nhánh `if` trong một hàm
- **B.** Vì mọi hóa đơn bán thuốc đều bắt buộc giảm đúng một tỷ lệ cố định
- **C.** Dễ thêm cách giảm mới mà không sửa luồng bán cũ (OCP)
- **D.** Vì `if / else if` không tính được số tiền kiểu `decimal` chính xác

### Câu 12
Thuộc tính `Ma` trong `IChienLuocGiamGiaStrategy` của `PharmCare Pro` dùng để làm gì?
- **A.** Định danh chiến lược để `BoChonChienLuocGiamGia` tra cứu
- **B.** Lưu mật khẩu đã băm bằng thuật toán PBKDF2 của nhân viên thu ngân
- **C.** Lưu đường dẫn vật lý tới tệp báo cáo Excel đã xuất ở thư mục tạm
- **D.** Đếm tổng số lượt bán hàng trong ca trực của nhân viên tại quầy POS

### Câu 13
Tập hợp nào liệt kê **đúng đủ 4 Concrete Strategy** thật đang có trong `NhaThuoc.BanHang`?
- **A.** `BoXuatExcel`, `BoXuatPdf`, `QuanSatCanHanObserver` và `ThanhToanFacade`
- **B.** `KhongGiamGiaStrategy`, `GiamGiaSinhNhatStrategy` và `GiamGiaLeTetStrategy`
- **C.** `QuanSatDashboardObserver`, `QuanSatCanHanObserver`, `QuanSatTonThapObserver`
- **D.** `KhongGiamGia`, `GiamGiaHangThanhVien`, `GiamGiaDonLon`, `GiamGiaKhuyenMai`

### Câu 14
Quan sát đoạn code của `GiamGiaHangThanhVienStrategy` trong `PharmCare Pro`:
```csharp
public const string MaChienLuoc = "MEMBER_TIER";
public const decimal TyLeHangBac = 0.03m;
public const decimal TyLeHangVang = 0.05m;
public const decimal TyLeHangVip = 0.08m;
```
- **A.** Mã chiến lược là `"BULK_ORDER"`, giảm 5% cho mọi khách hàng vãng lai
- **B.** Mã là `"MEMBER_TIER"`, giảm Bạc 3%, Vàng 5%, VIP 8%
- **C.** Mã chiến lược là `"NONE"`, luôn trả về mức giảm bằng 0 đồng mọi lúc
- **D.** Mã chiến lược là `"KM:"`, lấy tỷ lệ giảm trực tiếp từ bảng `KhuyenMai`

### Câu 15
Với cấu hình mặc định của `GiamGiaDonLonStrategy` (`"BULK_ORDER"`), khi nào đơn hàng được giảm giá?
- **A.** Khi tạm tính đạt từ 1.000.000đ trở lên, giảm 5% và tối đa 200.000đ
- **B.** Khi khách hàng là hạng thành viên VIP, giảm cố định đúng 8% tổng đơn
- **C.** Khi hóa đơn có ít nhất một loại thuốc hết hạn sử dụng cần xuất hủy
- **D.** Khi người bán chọn hình thức thanh toán bằng chuỗi mã QR ngân hàng

### Câu 16
Điểm khác nhau dễ thấy của `GiamGiaKhuyenMaiStrategy` so với `KhongGiamGiaStrategy` là gì?
```csharp
public const string TienToMa = "KM:";
public bool CanChiTietThuoc => true;
public KhuyenMai? KhuyenMaiLienKet => KhuyenMai;
```
- **A.** Không cần bất kỳ tham số đầu vào nào khi gọi `new` để khởi tạo lớp
- **B.** Chỉ dùng để xuất báo cáo kho thuốc định dạng PDF theo quý trong năm
- **C.** Nối tới bảng `dbo.KhuyenMai` và cần chi tiết từng thuốc
- **D.** Luôn trả về giá trị cố định 0 đồng bất kể giá trị hóa đơn bao nhiêu

### Câu 17
Quan sát phương thức mặc định này trong `IChienLuocGiamGiaStrategy`:
```csharp
decimal TinhGiamGiaChoThuoc(
    HoaDon hoaDon, KhachHang? khachHang,
    IReadOnlyDictionary<int, ThongTinTomTatThuocDto> banDoThuoc)
    => TinhGiamGia(hoaDon, khachHang);
```
- **A.** Ép mọi lớp con bắt buộc tự viết lại hoàn toàn hàm `TinhGiamGiaChoThuoc`
- **B.** Khóa cứng toàn bộ lớp chiến lược không cho gọi hàm `TinhGiamGia` cũ nữa
- **C.** Chuyển đổi hóa đơn bán thuốc thành đối tượng JSON gửi lên Web API ngay
- **D.** Chiến lược không xét từng thuốc sẽ tự động dùng lại hàm `TinhGiamGia`

### Câu 18
Trong buổi bảo vệ **Live OCP #2** của TV1, muốn thêm chính sách giảm giá mới mà **0 sửa lớp cũ**, bạn làm gì?
- **A.** Mở `ThanhToanFacade.cs` rồi chèn thêm các nhánh `if` tính tiền giảm mới
- **B.** Tạo lớp cài `IChienLuocGiamGiaStrategy`, đăng ký tại `CauHinhPhuThuoc`
- **C.** Sửa trực tiếp `GiamGiaDonLonStrategy.cs` để đổi hằng số `MaChienLuoc`
- **D.** Thêm một hàm tĩnh mới vào `BoTaoChuoiVietQrBuilder` để trừ tiền đơn

---

## Phần 3: Mẫu Observer — `TrucSuKienNhaThuoc` cầu nối TV1↔TV2 *(Tiêu chí 4.6)*

### Câu 19
Vai trò của lớp `BoChonChienLuocGiamGia` trong `PharmCare Pro` là gì?
```csharp
public BoChonChienLuocGiamGia(
    IEnumerable<IChienLuocGiamGiaStrategy> danhSachChienLuoc,
    IKhoKhuyenMai? khoKhuyenMai = null)
```
- **A.** Tự thực hiện toàn bộ thao tác trừ kho theo thứ tự FEFO và hủy hóa đơn
- **B.** Thay thế `NhaMayXuatBaoCaoFactory` để xuất các tệp báo cáo dạng CSV
- **C.** Nhận danh sách chiến lược qua DI để tra cứu đúng chiến lược theo mã
- **D.** Quản lý danh sách các bộ quan sát lắng nghe sự kiện `SuKienTonKhoThayDoi`

### Câu 20
Trong `PharmCare Pro`, mẫu **Observer** giải quyết trực tiếp bài toán liên phân hệ nào?
- **A.** TV1 phát sự kiện hóa đơn mà không dính cứng vào các lớp cảnh báo TV2
- **B.** TV1 gọi trực tiếp câu lệnh SQL `UPDATE LoThuoc` vào bảng nội bộ của TV2
- **C.** Ép mọi bộ quan sát phải kế thừa chung một lớp trừu tượng `ChungTuCoSo`
- **D.** Lưu trữ toàn bộ danh sách khách hàng thân thiết vào bộ nhớ tạm của web

### Câu 21
Trong `PharmCare Pro`, lớp nào đóng vai trò **Subject / Event Bus** trung tâm của mẫu **Observer**?
```csharp
public sealed class TrucSuKienNhaThuoc : ITrucSuKienNhaThuoc
{
    public void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat) { ... }
    public void PhatSuKien<TSuKien>(TSuKien suKienMien) { ... }
}
```
- **A.** `NhaMayXuatBaoCaoFactory` nằm trong phân hệ `NhaThuoc.KhoThuoc`
- **B.** `ThanhToanFacade` nằm trong phân hệ `NhaThuoc.BanHang`
- **C.** `BoTaoChuoiVietQrBuilder` tạo chuỗi thanh toán QR chuẩn EMVCo
- **D.** `TrucSuKienNhaThuoc` quản lý đăng ký và phát sự kiện miền

### Câu 22
Trong hợp đồng `IBoQuanSatSuKien<in TSuKien>` của `PharmCare Pro`, hàm nào được gọi khi có sự kiện?
```csharp
public interface IBoQuanSatSuKien<in TSuKien>
{
    void XuLy(TSuKien suKienMien);
}
```
- **A.** `TaoBoXuat(string maDinhDang)`
- **B.** `XuLy(TSuKien suKienMien)`
- **C.** `HoanTatBanHang(YeuCauHoanTatBanHang yeuCau)`
- **D.** `TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)`

### Câu 23
Ba lớp nào đóng vai trò **Observer** thật được đăng ký singleton trong `CauHinhPhuThuoc.cs`?
- **A.** `BoXuatExcel`, `BoXuatPdf`, `NhaMayXuatBaoCaoFactory` của phân hệ kho
- **B.** `KhongGiamGiaStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`
- **C.** `QuanSatDashboardObserver`, `QuanSatCanHanObserver`, `QuanSatTonThapObserver`
- **D.** `ThanhToanFacade`, `BoTaoChuoiVietQrBuilder`, `BoChonChienLuocGiamGia`

### Câu 24
Sự kiện miền nào **không** nằm trong 4 sự kiện mà `QuanSatDashboardObserver` lắng nghe?
- **A.** `SuKienTonKhoThayDoi` phát khi tồn kho thay đổi ở phân hệ kho
- **B.** `SuKienHoaDonHoanTat` phát khi thu ngân hoàn tất một hóa đơn bán
- **C.** `SuKienHoaDonDaHuy` phát khi hủy một hóa đơn bán hàng đã lập
- **D.** `SuKienPhieuDoiTraHoanTat` phát khi hoàn tất một phiếu đổi trả

### Câu 25
Đoạn code sau trong `QuanSatCanHanObserver.cs` cho thấy vai trò cầu nối TV1↔TV2 nào?
```csharp
public sealed class QuanSatCanHanObserver :
    IBoQuanSatSuKien<SuKienTonKhoThayDoi>,
    IBoQuanSatSuKien<SuKienHoaDonHoanTat>, IDisposable
```
- **A.** Lớp thuộc `NhaThuoc.BanHang`, chỉ tính lại tiền giảm giá cho khách VIP
- **B.** Lớp phía TV2 vẫn lắng nghe được sự kiện hoàn tất hóa đơn từ phía TV1
- **C.** Lớp này gọi thẳng hàm `TaoChuoi` để gửi mã QR thanh toán tới ngân hàng
- **D.** Lớp này xóa toàn bộ lô thuốc hết hạn trong cơ sở dữ liệu ngay lập tức

### Câu 26
Trong `TrucSuKienNhaThuoc.PhatSuKien`, vì sao code chép `banChup = ...ToArray()` bên trong `lock`?
```csharp
lock (_khoaDongBo)
{
    banChup = danhSach.OfType<IBoQuanSatSuKien<TSuKien>>().ToArray();
}
```
- **A.** Để xóa toàn bộ danh sách observer ngay sau khi phát xong một sự kiện
- **B.** Để ép các luồng giao diện React chạy chậm lại khi có nhiều hóa đơn bán
- **C.** Để chuyển đổi sự kiện miền thành tệp Excel trước khi lưu xuống ổ cứng
- **D.** Duyệt an toàn đa luồng, tránh lỗi khi danh sách thay đổi

### Câu 27
Vì sao `TrucSuKienNhaThuoc` bọc lời gọi `boQuanSat.XuLy(suKienMien)` trong khối `try / catch`?
```csharp
try { boQuanSat.XuLy(suKienMien); }
catch (Exception ngoaiLe) { Trace.TraceError(...); }
```
- **A.** Cô lập lỗi, tránh một observer hỏng làm hỏng các bên khác
- **B.** Để tự động hoàn tác (Rollback) toàn bộ hóa đơn bán hàng đã commit vào SQL
- **C.** Để giấu toàn bộ thông tin lỗi khi người dùng nhập sai mật khẩu đăng nhập
- **D.** Để bỏ qua lỗi biên dịch C# khi thiếu phương thức trong lớp con observer

### Câu 28
Phương thức nào trên `ITrucSuKienNhaThuoc` được gọi trong `Dispose()` để tránh giữ tham chiếu thừa?
```csharp
void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat);
void HuyDangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat);
void PhatSuKien<TSuKien>(TSuKien suKienMien);
```
- **A.** `PhatSuKien<TSuKien>(suKienMien)`
- **B.** `DangKy<TSuKien>(boQuanSat)`
- **C.** `HuyDangKy<TSuKien>(boQuanSat)`
- **D.** `TaoBoXuat(string maDinhDang)`

---

## Phần 4: Mẫu Facade — `ThanhToanFacade` cầu nối TV1→TV2 *(Tiêu chí 4.6)*

### Câu 29
Ý tưởng đơn giản nhất của mẫu **Facade** qua lớp `ThanhToanFacade` trong `PharmCare Pro` là gì?
- **A.** Biến mọi lớp dịch vụ trong dự án thành phương thức tĩnh để gọi không cần `new`
- **B.** Nhân bản một hóa đơn bán hàng thành nhiều bản ghi giống hệt nhau trong SQL
- **C.** Cho phép đổi công thức giảm giá bằng cách sửa trực tiếp giao diện React
- **D.** Cung cấp cổng gọi gọn che giấu nhiều bước phối hợp phức tạp bên trong

### Câu 30
Hai nghiệp vụ công khai chính mà `ThanhToanFacade` đóng gói cho quầy POS của `PharmCare Pro` là gì?
- **A.** `TaoBoXuat` xuất báo cáo Excel/PDF và `TaoChuoi` sinh mã thanh toán VietQR
- **B.** `HoanTatBanHang` (UC07) và `HuyHoaDon` (UC08) trong một giao dịch ACID
- **C.** `NhapKhoThuoc` tạo phiếu nhập kho và `ThanhToanCongNo` cho nhà cung cấp
- **D.** `DangKyNguoiDung` mới và băm mật khẩu người dùng bằng thuật toán PBKDF2

### Câu 31
Đoạn code constructor sau chứng tỏ `ThanhToanFacade` điều phối những thành phần nào?
```csharp
public ThanhToanFacade(
    IDichVuKho dichVuKho, IDichVuTruyVanKho dichVuTruyVanKho,
    IKhoHoaDon khoHoaDon, IKhoKhachHang khoKhachHang,
    BoChonChienLuocGiamGia boChonChienLuoc, IDonViCongViec donViCongViec,
    ITrucSuKienNhaThuoc trucSuKien, INguoiDungHienTai nguoiDungHienTai, ...)
```
- **A.** Phối hợp dịch vụ kho TV2, Strategy giảm giá, Unit of Work và Event Bus
- **B.** Tự mở kết nối SQL Server thô bằng chuỗi kết nối ghi cứng trong lớp này
- **C.** Chỉ nhận đúng một tham số là chuỗi mã định dạng xuất báo cáo `"EXCEL"`
- **D.** Tạo giao diện HTML cho trang bán hàng mà không qua tầng Web API nào cả

### Câu 32
Đọc đoạn code cuối hàm `HoanTatBanHang` trong `ThanhToanFacade.cs`:
```csharp
HoaDon hoaDon = ThucThiGiaoDichBanHang(...);
_trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(
    hoaDon.Id, hoaDon.MaHoaDon, hoaDon.IdKhachHang, hoaDon.TongThanhToan, ngayBan));
```
- **A.** Phát sự kiện `SuKienHoaDonHoanTat` trước rồi mới bắt đầu kiểm tra tồn kho
- **B.** Gọi `NhaMayXuatBaoCaoFactory` để lưu hóa đơn dưới dạng tệp Excel trên đĩa
- **C.** Chỉ phát sự kiện Observer sau khi giao dịch bán đã commit thành công
- **D.** Chặn toàn bộ bộ quan sát `QuanSatCanHanObserver` không cho nhận thông báo

### Câu 33
Trong `ThanhToanFacade.HuyHoaDon`, chuyện gì xảy ra nếu bước cập nhật bên trong `try` ném ngoại lệ?
```csharp
_donViCongViec.BatDauGiaoDich();
try { ... _donViCongViec.XacNhanGiaoDich(); }
catch { _donViCongViec.HoanTacGiaoDich(); throw; }
```
- **A.** Sự kiện `SuKienHoaDonDaHuy` vẫn được phát ra để cộng lại doanh thu phiên
- **B.** Toàn bộ thay đổi được hoàn tác qua `HoanTacGiaoDich()` rồi ném lại lỗi
- **C.** Chương trình nuốt luôn ngoại lệ để màn hình POS không báo bất kỳ lỗi nào
- **D.** Hóa đơn vẫn chuyển sang trạng thái đã hủy dù tồn kho chưa được hoàn lại

### Câu 34
Câu nào phân biệt **đúng** giữa `ThanhToanFacade` (Facade) và `IChienLuocGiamGiaStrategy` (Strategy)?
- **A.** `ThanhToanFacade` đổi thuật toán giảm; Strategy gom giao dịch bán và hủy
- **B.** Cả hai đều thuộc nhóm Khởi tạo (Creational) vì chuyên sinh mã kiểm tra QR
- **C.** Cả hai đều chỉ chạy phía trình duyệt React mà không có trong dự án C#
- **D.** `ThanhToanFacade` đơn giản hóa luồng nhiều bước; Strategy hoán đổi cách tính

---

## Phần 5: Mẫu Factory Method — `NhaMayXuatBaoCaoFactory` & Live OCP #1 *(Tiêu chí 4.6)*

### Câu 35
Ý tưởng chính của mẫu **Factory Method** trong `NhaMayXuatBaoCaoFactory` (`NhaThuoc.KhoThuoc`) là gì?
- **A.** Gọi `new BoXuatExcel()` và `new BoXuatPdf()` rải rác ở khắp mọi Controller
- **B.** Gửi sự kiện tồn kho thấp cho màn hình Dashboard mỗi khi có hóa đơn mới
- **C.** Tách việc chọn và tạo `IBoXuatBaoCao` ra khỏi nơi sử dụng báo cáo
- **D.** Chuyển đổi số tiền giảm giá thành chuỗi mã thanh toán QR chuẩn ngân hàng

### Câu 36
Vì sao hàm `TaoBoXuat(string maDinhDang)` trong `NhaMayXuatBaoCaoFactory` trả về kiểu `IBoXuatBaoCao`?
```csharp
public virtual IBoXuatBaoCao TaoBoXuat(string maDinhDang)
{
    ...
    return boTao() ?? throw new NgoaiLeDuLieuKhongHopLe(...);
}
```
- **A.** Để người gọi làm việc đa hình với mọi định dạng mà không phụ thuộc lớp cụ thể
- **B.** Để ép `BaoCaoController` phải tự dùng `switch` kiểm tra từng lớp `BoXuat*`
- **C.** Để trả về kiểu `object` rồi bắt buộc ép kiểu lại thành chuỗi văn bản thô
- **D.** Để vô hiệu hóa toàn bộ khả năng đăng ký thêm định dạng báo cáo mới lúc chạy

### Câu 37
Hai lớp cụ thể nào đang được `NhaMayXuatBaoCaoFactory` tạo ra trong `CauHinhPhuThuoc.cs`?
```csharp
services.AddSingleton(sp => new NhaMayXuatBaoCaoFactory([
    new BoXuatExcel(sp.GetRequiredService<ICungCapCauHinhHeThong>()),
    new BoXuatPdf()
]));
```
- **A.** `HoaDon` và `LoThuoc` nằm trong lớp miền nghiệp vụ dùng chung của nhóm
- **B.** `BoXuatExcel` (`.xlsx`) và `BoXuatPdf` (`.pdf`) ở tầng `NhaThuoc.HaTang`
- **C.** `KhongGiamGiaStrategy` và `GiamGiaDonLonStrategy` ở tầng bán hàng POS
- **D.** `QuanSatCanHanObserver` và `QuanSatTonThapObserver` ở tầng kho thuốc

### Câu 38
Vì sao `NhaMayXuatBaoCaoFactory.TaoBoXuat` chuẩn hóa mã bằng `Trim().ToUpperInvariant()`?
```csharp
string maChuanHoa = maDinhDang.Trim().ToUpperInvariant();
```
- **A.** Để mã hóa tên tệp báo cáo giúp ngăn người dùng mở đọc trên máy tính
- **B.** Để đổi toàn bộ nội dung chữ trong bảng báo cáo Excel sang chữ in hoa
- **C.** Để chuyển đổi chuỗi `"PDF"` thành số nguyên trước khi đem tra cứu kho
- **D.** Để nhập `"excel"`, `" EXCEL "` hay `"Excel"` đều khớp cùng một mã

### Câu 39
Trong buổi bảo vệ **Live OCP #1** của TV2, muốn thêm xuất báo cáo CSV mà **0 sửa lớp cũ**, bạn làm gì?
- **A.** Tạo `BoXuatCsv : IBoXuatBaoCao` rồi thêm 1 dòng vào `CauHinhPhuThuoc.cs`
- **B.** Sửa mã nguồn bên trong `ThanhToanFacade.cs` để xử lý thêm nhánh `"CSV"`
- **C.** Xóa bỏ `BoXuatPdf` rồi đổi tên phương thức trong giao diện `IBoXuatBaoCao`
- **D.** Viết lại toàn bộ `TrucSuKienNhaThuoc` để phát sự kiện mỗi khi mở báo cáo

### Câu 40
Phương thức `DangKy(...)` trong `NhaMayXuatBaoCaoFactory` giúp mở rộng hệ thống như thế nào?
```csharp
public void DangKy(string maDinhDang, string tenHienThi,
    string phanMoRongTep, Func<IBoXuatBaoCao> boTao)
```
- **A.** Bắt buộc biên dịch lại `ThanhToanFacade` mỗi khi có thêm một định dạng
- **B.** Chặn không cho phép bất kỳ lớp nào cài đặt giao diện `IBoXuatBaoCao`
- **C.** Cho phép đăng ký thêm định dạng mới vào từ điển mà không sửa hàm tạo cũ
- **D.** Tự động xóa sạch các định dạng cũ như `EXCEL` và `PDF` ngay lúc khởi động

### Câu 41
Nếu truyền một mã định dạng chưa đăng ký (như `"XML"`) vào `NhaMayXuatBaoCaoFactory.TaoBoXuat`, điều gì xảy ra?
- **A.** Factory tự động trả về `null` và không ghi bất kỳ thông báo lỗi nào ra
- **B.** Factory ném `NgoaiLeQuyTacNghiepVu` báo định dạng này chưa được hỗ trợ
- **C.** Factory tự động xuất báo cáo dưới dạng tệp Excel mặc định không hỏi trước
- **D.** Factory gọi thẳng `BoTaoChuoiVietQrBuilder` để tạo mã QR thay thế báo cáo

---

## Phần 6: Mẫu Builder — `BoTaoChuoiVietQrBuilder` *(Tiêu chí 4.6)*

### Câu 42
Vì sao lớp `BoTaoChuoiVietQrBuilder` trong `PharmCare Pro` đại diện cho nhóm mẫu **Builder**?
- **A.** Vì nó lắng nghe sự kiện `SuKienHoaDonHoanTat` rồi cập nhật lên Dashboard
- **B.** Vì nó hoán đổi nhiều công thức giảm giá cho cùng một hóa đơn bán thuốc
- **C.** Vì nó gói gọn toàn bộ giao dịch trừ kho FEFO và hoàn trả hàng vào một hàm
- **D.** Dựng chuỗi chuẩn EMVCo / VietQR gồm các trường TLV và CRC-16

### Câu 43
Đoạn code sau cho thấy đặc điểm cài đặt **thật** nào của `BoTaoChuoiVietQrBuilder` trong repo?
```csharp
public static KetQuaChuoiVietQr TaoChuoi(
    string maBinNganHang, string tenNganHang, string soTaiKhoan,
    string tenChuTaiKhoan, string? tienToNoiDung,
    string maHoaDon, decimal soTien)
```
- **A.** Là hàm tiện ích `static TaoChuoi(...)`, không viết theo kiểu *fluent*
- **B.** Dùng chuỗi gọi nối kiểu `.SetTien().SetMa().Build()` qua nhiều hàm con
- **C.** Là lớp trừu tượng bắt buộc kế thừa để ghi đè phương thức sinh mã VietQR
- **D.** Lưu tạm thông tin hóa đơn trong danh sách `private` nội bộ giữa các lượt

### Câu 44
Vì sao `BoTaoChuoiVietQrBuilder` hoạt động được ngay cả khi máy tính mất kết nối Internet?
- **A.** Vì nó gọi bộ nhớ đệm của trình duyệt web cũ đã tải từ hôm trước
- **B.** Vì nó bỏ qua toàn bộ mã kiểm tra cuối chuỗi và chỉ ghép số tiền thô
- **C.** Tự ghép chuỗi TLV, tính CRC-16 cục bộ 100% không gọi API ngoài
- **D.** Vì nó nhờ `NhaMayXuatBaoCaoFactory` xuất tạm ảnh QR dưới dạng tệp PDF

### Câu 45
Phương thức `TinhCrc16CcittFalse` ở cuối `BoTaoChuoiVietQrBuilder.TaoChuoi` dùng để làm gì?
```csharp
string chuoiChuaCrc = boGhepChuoi.ToString();
ushort crc = TinhCrc16CcittFalse(chuoiChuaCrc);
string chuoiDayDu = chuoiChuaCrc + crc.ToString("X4", CultureInfo.InvariantCulture);
```
- **A.** Đổi số tiền thanh toán từ đơn vị VNĐ sang USD trước khi hiển thị mã QR
- **B.** Gửi mã BIN ngân hàng lên cổng thanh toán để lấy ảnh QR từ xa về máy
- **C.** Nén toàn bộ nội dung hóa đơn bán thuốc xuống còn đúng bốn ký tự duy nhất
- **D.** Tính mã kiểm tra CRC-16 (4 ký tự hex) gắn cuối để chuỗi VietQR hợp lệ

---

## Phần 7: Khóa 5 — Phân biệt GoF vs `Repository`/`MVC` & Chống đối phó *(Tiêu chí 4.6)*

### Câu 46
Theo **Khóa 5** của Checklist `PharmCare Pro`, các lớp `IKhoHoaDon`, `IKhoKhachHang` thuộc loại nào?
- **A.** Là mẫu GoF nhóm Hành vi dùng để thay thế cho `IChienLuocGiamGiaStrategy`
- **B.** Là mẫu truy cập dữ liệu Repository (PoEAA), không tính vào mẫu GoF
- **C.** Là mẫu GoF nhóm Khởi tạo dùng để thay thế cho `NhaMayXuatBaoCaoFactory`
- **D.** Là mẫu GoF nhóm Cấu trúc dùng để phát sự kiện thay `TrucSuKienNhaThuoc`

### Câu 47
Theo **Khóa 5**, mô hình **MVC** (như `BanHangController`, `BaoCaoController`) được phân loại đúng ra sao?
- **A.** Là mẫu GoF nhóm Hành vi chuyên dùng thay thế cho `QuanSat*Observer`
- **B.** Là mẫu GoF nhóm Khởi tạo giúp tạo đối tượng từng bước như Builder
- **C.** Là mẫu kiến trúc phân tầng giao diện/API, không thuộc 23 mẫu GoF
- **D.** Là mẫu GoF nhóm Cấu trúc thay thế hoàn toàn cho `ThanhToanFacade`

### Câu 48
Điểm khác nhau cốt lõi giữa `IKhoHoaDon` (Repository) và `IChienLuocGiamGiaStrategy` (Strategy) là gì?
- **A.** `IKhoHoaDon` lo đọc/ghi dữ liệu; Strategy lo hoán đổi thuật toán tính
- **B.** `IKhoHoaDon` lo tính giảm giá VIP; Strategy lo chạy câu lệnh SQL JOIN
- **C.** Cả hai đều là hai tên gọi khác nhau của cùng một mẫu GoF Observer
- **D.** `IKhoHoaDon` chỉ là hàm tĩnh; Strategy không được nhận tham số đầu vào

### Câu 49
Trong `PharmCare Pro`, vì sao `BanHangController` (MVC) không thể thay thế cho `QuanSat*Observer`?
- **A.** Vì `BanHangController` chỉ được phép chạy khi ứng dụng mất kết nối SQL
- **B.** Vì `BanHangController` tự động biến mọi hàm nghiệp vụ thành hàm giảm giá
- **C.** Vì `QuanSat*Observer` chỉ được phép dùng để xuất báo cáo ra định dạng PDF
- **D.** Vì Controller xử lý yêu cầu HTTP, còn Observer lắng nghe sự kiện miền

### Câu 50
Theo **Khóa 5** của Tiêu chí 4.6, phát biểu nào **đúng** về yêu cầu bảo vệ **Live OCP** của nhóm 2 TV?
- **A.** Cả TV1 và TV2 đều tự thêm 1 lớp mới (0 sửa cũ), không làm thay
- **B.** Chỉ cần một thành viên viết Live OCP thay cho cả nhóm là đạt điểm tối đa
- **C.** Nhóm có thể khai 14 lớp Repository và MVC thay cho các mẫu thiết kế GoF
- **D.** Live OCP bắt buộc phải sửa lại toàn bộ code bên trong `ThanhToanFacade`

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Design Pattern là giải pháp thiết kế mẫu đã kiểm chứng cho các bài toán OOP lặp lại trong `PharmCare Pro`. |
| 2 | **D** | Gang of Four (GoF) là nhóm 4 tác giả của cuốn sách kinh điển về 23 mẫu thiết kế hướng đối tượng. |
| 3 | **A** | 5 mẫu GoF trong `PharmCare Pro` phủ đủ 3 nhóm: Khởi tạo, Cấu trúc và Hành vi. |
| 4 | **C** | `NhaMayXuatBaoCaoFactory` (Factory Method) và `BoTaoChuoiVietQrBuilder` (Builder) đều tạo ra đối tượng/kết quả nên thuộc nhóm Khởi tạo. |
| 5 | **B** | `ThanhToanFacade` ghép nhiều dịch vụ con thành một cổng gọi đơn giản nên thuộc nhóm Cấu trúc. |
| 6 | **D** | Strategy (`IChienLuocGiamGiaStrategy`) và Observer (`TrucSuKienNhaThuoc`) giải quyết cách đối tượng giao tiếp và hoán đổi hành vi. |
| 7 | **C** | Theo phân công chính thức, TV2 (`NhaThuoc.KhoThuoc`) sở hữu `NhaMayXuatBaoCaoFactory` cùng `QuanSatCanHanObserver` và `QuanSatTonThapObserver`. |
| 8 | **A** | Dự án có 5 mẫu GoF phủ đủ 3 nhóm, cầu nối TV1↔TV2 (Observer/Facade) và 2 điểm Live OCP không tính Repository/MVC. |
| 9 | **D** | Strategy gom các công thức giảm giá thành những lớp riêng dùng chung `IChienLuocGiamGiaStrategy`. |
| 10 | **B** | `IChienLuocGiamGiaStrategy` là hợp đồng Strategy cho các chính sách giảm giá trong `NhaThuoc.BanHang`. |
| 11 | **C** | Dùng Strategy giúp thêm chính sách giảm giá mới dễ dàng mà không phải sửa luồng thanh toán cũ (đúng OCP). |
| 12 | **A** | Thuộc tính `Ma` (như `"NONE"`, `"BULK_ORDER"`) giúp `BoChonChienLuocGiamGia` nhận diện và tra cứu đúng chiến lược. |
| 13 | **D** | 4 lớp cài `IChienLuocGiamGiaStrategy` thật là `KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy` và `GiamGiaKhuyenMaiStrategy`. |
| 14 | **B** | `GiamGiaHangThanhVienStrategy` có mã `"MEMBER_TIER"`, giảm Bạc 3%, Vàng 5% và VIP 8%. |
| 15 | **A** | Mặc định `GiamGiaDonLonStrategy` giảm 5% (tối đa 200.000đ) cho hóa đơn có tạm tính từ 1.000.000đ trở lên. |
| 16 | **C** | `GiamGiaKhuyenMaiStrategy` nối tới bảng `dbo.KhuyenMai` (tiền tố `"KM:"`) và đặt `CanChiTietThuoc => true` để xét theo từng thuốc. |
| 17 | **D** | Đây là default interface method: chiến lược không cần danh mục từng thuốc sẽ tự động ủy quyền về `TinhGiamGia`. |
| 18 | **B** | Live OCP #2 của TV1 chỉ cần thêm lớp mới cài `IChienLuocGiamGiaStrategy` và đăng ký 1 dòng tại `CauHinhPhuThuoc.cs`. |
| 19 | **C** | `BoChonChienLuocGiamGia` nhận danh sách chiến lược qua DI để tra cứu và kết hợp thêm CTKM động khi cần. |
| 20 | **A** | Observer giúp bên bán hàng (TV1) chỉ phát sự kiện, không cần biết trực tiếp các lớp cảnh báo phía kho (TV2). |
| 21 | **D** | `TrucSuKienNhaThuoc` là Event Bus trung tâm hỗ trợ `DangKy`, `HuyDangKy` và `PhatSuKien`. |
| 22 | **B** | `IBoQuanSatSuKien<in TSuKien>` định nghĩa đúng một hàm là `XuLy(TSuKien suKienMien)` để xử lý sự kiện. |
| 23 | **C** | Ba lớp `QuanSatDashboardObserver`, `QuanSatCanHanObserver` và `QuanSatTonThapObserver` đều được đăng ký singleton trong `CauHinhPhuThuoc.cs`. |
| 24 | **A** | `QuanSatDashboardObserver` lắng nghe 4 sự kiện hóa đơn và đổi trả, không lắng nghe `SuKienTonKhoThayDoi`. |
| 25 | **B** | `QuanSatCanHanObserver` nằm ở `NhaThuoc.KhoThuoc` (TV2) nhưng lắng nghe cả `SuKienHoaDonHoanTat` phát từ TV1. |
| 26 | **D** | Chụp mảng `ToArray()` trong `lock` giúp tránh xung đột khi danh sách observer thay đổi lúc đang duyệt phát sự kiện. |
| 27 | **A** | Bọc `try/catch` từng observer giúp cô lập lỗi, tránh một observer hỏng làm gián đoạn các bên khác hay giao dịch đã commit. |
| 28 | **C** | `HuyDangKy<TSuKien>(boQuanSat)` gỡ bộ quan sát khỏi trục sự kiện khi gọi `Dispose()`. |
| 29 | **D** | `ThanhToanFacade` đóng vai trò "mặt tiền" đơn giản hóa quy trình thanh toán nhiều bước bên dưới. |
| 30 | **B** | Hai phương thức nghiệp vụ chính trên `ThanhToanFacade` là `HoanTatBanHang` (UC07) và `HuyHoaDon` (UC08). |
| 31 | **A** | Constructor của `ThanhToanFacade` nhận các hợp đồng kho TV2, Strategy giảm giá, Unit of Work và Event Bus qua DI. |
| 32 | **C** | Sự kiện `SuKienHoaDonHoanTat` chỉ được phát sau khi `ThucThiGiaoDichBanHang` đã hoàn tất thành công. |
| 33 | **B** | Khối `catch` gọi `HoanTacGiaoDich()` để Rollback sạch dữ liệu rồi `throw` lại lỗi cho tầng trên xử lý. |
| 34 | **D** | Facade đơn giản hóa luồng nhiều bước (Cấu trúc), còn Strategy hoán đổi thuật toán tính giảm giá (Hành vi). |
| 35 | **C** | `NhaMayXuatBaoCaoFactory` tập trung việc chọn và tạo `IBoXuatBaoCao` để nơi gọi không dính cứng `new BoXuat*`. |
| 36 | **A** | Trả về `IBoXuatBaoCao` giúp người gọi sử dụng đa hình mọi định dạng báo cáo mới mà không sửa code tiêu thụ. |
| 37 | **B** | Trong `CauHinhPhuThuoc.cs`, factory được đăng ký hai lớp cụ thể là `BoXuatExcel` và `BoXuatPdf` từ `NhaThuoc.HaTang`. |
| 38 | **D** | Cắt khoảng trắng và đổi sang chữ hoa giúp tra cứu mã định dạng không phân biệt hoa thường hay dấu cách thừa. |
| 39 | **A** | Live OCP #1 của TV2 chỉ cần tạo lớp `BoXuatCsv : IBoXuatBaoCao` rồi thêm 1 dòng đăng ký ở `CauHinhPhuThuoc.cs`. |
| 40 | **C** | `DangKy(...)` nạp bộ tạo định dạng mới vào từ điển `_soDangKy` mà không cần sửa hàm `TaoBoXuat`. |
| 41 | **B** | Khi mã định dạng chưa có trong `_soDangKy`, `TaoBoXuat` ném `NgoaiLeQuyTacNghiepVu` báo chưa hỗ trợ. |
| 42 | **D** | `BoTaoChuoiVietQrBuilder` dựng chuỗi thanh toán EMVCo / VietQR gồm nhiều thẻ TLV và CRC-16 theo từng bước rõ ràng. |
| 43 | **A** | Mã nguồn thật dùng hàm `static TaoChuoi(...)` nhận đủ tham số, không viết theo kiểu *fluent* gọi nối `.Set().Build()`. |
| 44 | **C** | `BoTaoChuoiVietQrBuilder` tự ghép chuỗi TLV và tính CRC-16 ngay trong code, chạy 100% offline không gọi API ngoài. |
| 45 | **D** | `TinhCrc16CcittFalse` sinh mã kiểm tra CRC-16 dạng 4 ký tự hex gắn cuối chuỗi theo chuẩn VietQR/EMVCo. |
| 46 | **B** | Repository là mẫu truy cập dữ liệu (PoEAA) tách SQL khỏi nghiệp vụ, Khóa 5 không cho tính vào số mẫu GoF. |
| 47 | **C** | MVC là mẫu kiến trúc web/giao diện, không nằm trong 23 mẫu thiết kế GoF kinh điển. |
| 48 | **A** | `IKhoHoaDon` chịu trách nhiệm lưu/đọc dữ liệu, còn `IChienLuocGiamGiaStrategy` chịu trách nhiệm hoán đổi thuật toán giảm giá. |
| 49 | **D** | Controller tiếp nhận yêu cầu HTTP từ người dùng, còn Observer phản ứng tự động với sự kiện miền trong hệ thống. |
| 50 | **A** | Khóa 5 yêu cầu cả TV1 và TV2 đều tự code Live OCP (0 sửa cũ), cấm làm thay nhau hoặc khai Repository/MVC làm GoF. |

</details>
