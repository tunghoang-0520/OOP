# Đề 06: Quan hệ giữa các lớp & Biểu đồ lớp UML cơ bản (`PharmCare Pro`)

> **Mức độ:** Nhập môn / Cơ bản nhất (MI4090 – TS. Trần Ngọc Thăng, Nhóm 6)  
> **Ánh xạ Checklist:** Tiêu chí `4.1` (UML 50 lớp & 6 quan hệ), `3.1`, `3.2` & Khóa 2 (bảng danh mục ≤ 40% — `6/17 = 35.3%`).  
> **Cấu trúc:** 50 câu trắc nghiệm (~55% khái niệm UML/OOP căn bản : ~45% trích đoạn code/UML ngắn 2–4 dòng)  
> **Tệp tham chiếu:** `Checklist_BTL_HTTTQL_v2026.md`, `04_UML_Class_Diagram.md`, `03_ERD_Diagram.md`, `HoaDon.cs`, `ChiTietHoaDon.cs`, `PhieuNhap.cs`, `DichVuKho.cs`, `BoChonChienLuocGiamGia.cs`, `TrucSuKienNhaThuoc.cs`, `NhaMayXuatBaoCaoFactory.cs`, `ChiTietPhieuNhap.cs`.

---

## Phần 1: Quan hệ `is-a` & `has-a` trong mô hình miền chung (Câu 1–8) — Tiêu chí `3.2`, `4.1`

### Câu 1
Trong biểu đồ lớp `04_UML_Class_Diagram.md` của `PharmCare Pro`, quan hệ **`is-a`** ("là một") mô tả mối quan hệ nào (ví dụ `HoaDon` với `ChungTuCoSo`)?

- **A.** Một lớp chứa danh sách đối tượng của lớp khác bên trong.
- **B.** Một lớp con kế thừa trực tiếp từ một lớp cha trừu tượng.
- **C.** Một lớp gọi tạm hàm tiện ích của một lớp khác khi cần.
- **D.** Một lớp lưu mã số khóa ngoại để tham chiếu sang bảng khác.

### Câu 2
Trong `PharmCare Pro`, quan hệ **`has-a`** ("có một") ở các lớp như `PhieuNhap` hay `HoaDon` thường được hiểu đơn giản là gì?

- **A.** Một lớp con kế thừa toàn bộ thuộc tính của lớp cha.
- **B.** Một lớp tự động chạy thay cho một lớp khác khi biên dịch.
- **C.** Một lớp dùng chung tên hàm với một lớp khác không liên quan.
- **D.** Một lớp giữ hoặc chứa đối tượng của lớp khác làm thành phần.

### Câu 3
Cho đoạn khai báo lớp sau trong tệp `HoaDon.cs`:
```csharp
public sealed class HoaDon : ChungTuCoSo
{
    public override string MaLoaiChungTu => "HD";
}
```
Dòng này thể hiện mối quan hệ nào giữa `HoaDon` và `ChungTuCoSo`?

- **A.** Quan hệ `is-a` (kế thừa từ lớp cha `ChungTuCoSo`).
- **B.** Quan hệ `has-a` (chứa đối tượng `ChungTuCoSo` bên trong).
- **C.** Quan hệ phụ thuộc tạm thời khi gọi hàm trong lớp.
- **D.** Quan hệ tập hợp nhiều đối tượng rời rạc trong danh sách.

### Câu 4
Cho đoạn khai báo sau trong tệp `ChiTietHoaDon.cs`:
```csharp
public sealed class ChiTietHoaDon : ThucTheCoSo
{
    public int IdHoaDon { get; private set; }
}
```
Phát biểu nào dưới đây mô tả đúng mối quan hệ của `ChiTietHoaDon`?

- **A.** `ChiTietHoaDon` chứa bên trong một bản sao của `ThucTheCoSo`.
- **B.** `ChiTietHoaDon` hiện thực một interface tên là `ThucTheCoSo`.
- **C.** `ChiTietHoaDon` là một loại thực thể kế thừa từ `ThucTheCoSo`.
- **D.** `ChiTietHoaDon` chỉ mượn tạm `ThucTheCoSo` trong lúc thanh toán.

### Câu 5
Trong lớp `PhieuNhap`, thuộc tính `_danhSachChiTiet` lưu danh sách các đối tượng `ChiTietPhieuNhap`. Đây là ví dụ của mối quan hệ nào?

- **A.** Quan hệ `has-a`, vì phiếu nhập chứa các dòng chi tiết.
- **B.** Quan hệ `is-a`, vì phiếu nhập là một dòng chi tiết.
- **C.** Quan hệ kế thừa, vì hai lớp dùng chung một hàm khởi tạo.
- **D.** Quan hệ hiện thực, vì `ChiTietPhieuNhap` là một interface.

### Câu 6
Trong `PharmCare Pro`, câu nào sau đây diễn đạt **ĐÚNG** về hai quan hệ `is-a` và `has-a`?

- **A.** `PhieuNhap` **là một** `NhaCungCap` nên thuộc quan hệ `is-a`.
- **B.** `KhachHang` **là một** `DoiTuongNguoiCoSo` nên thuộc `is-a`.
- **C.** `HoaDon` **là một** `ChiTietHoaDon` nên thuộc quan hệ `is-a`.
- **D.** `Thuoc` **có một** `ThucTheCoSo` nên thuộc quan hệ `has-a`.

### Câu 7
Cho đoạn mã sau trong tệp `DichVuKho.cs`:
```csharp
public sealed class DichVuKho : IDichVuKho, IDichVuTruyVanKho
{
}
```
Nhận xét nào đúng về mối quan hệ giữa `DichVuKho` và hai kiểu đứng sau dấu hai chấm?

- **A.** `DichVuKho` kế thừa mã nguồn từ cả hai lớp cha cụ thể.
- **B.** `DichVuKho` chứa hai thuộc tính kiểu `IDichVuKho` bên trong.
- **C.** `DichVuKho` chỉ gọi tạm hai lớp tiện ích khi chạy báo cáo.
- **D.** `DichVuKho` cam kết hiện thực hai interface hợp đồng này.

### Câu 8
Vì `NguoiDung`, `KhachHang` và `NhaCungCap` đều kế thừa từ `DoiTuongNguoiCoSo`, điều nào sau đây đúng?

- **A.** Cả ba lớp này không thể có thêm thuộc tính riêng khác nhau.
- **B.** Một biến kiểu `DoiTuongNguoiCoSo` có thể giữ `KhachHang`.
- **C.** Ba lớp này bắt buộc phải chứa lẫn nhau bên trong constructor.
- **D.** Chỉ có `NguoiDung` mới gọi được phương thức của lớp cha.

## Phần 2: Ký hiệu phạm vi truy cập `+ - # ~` trên UML (Câu 9–18) — Tiêu chí `4.1`

### Câu 9
Trên `04_UML_Class_Diagram.md`, ký hiệu dấu **`+`** đặt trước `TinhTongTien()` của lớp `HoaDon` tương ứng từ khóa C# nào?

- **A.** Từ khóa `public` (mọi nơi đều có thể truy cập được).
- **B.** Từ khóa `private` (chỉ truy cập bên trong cùng lớp).
- **C.** Từ khóa `protected` (dành cho lớp đó và các lớp con).
- **D.** Từ khóa `internal` (chỉ dùng trong cùng một project).

### Câu 10
Trên `04_UML_Class_Diagram.md`, ký hiệu dấu **`-`** đặt trước `_soVongLap` của `BoBamMatKhauPbkdf2` ứng với từ khóa C# nào?

- **A.** Từ khóa `public`, mở quyền truy cập cho mọi phân hệ.
- **B.** Từ khóa `private`, ẩn dữ liệu bên trong chính lớp đó.
- **C.** Từ khóa `protected`, chia sẻ cho mọi lớp con kế thừa.
- **D.** Từ khóa `internal`, giới hạn trong phạm vi một dự án.

### Câu 11
Trong hộp lớp `ThucTheCoSo` trên `04_UML_Class_Diagram.md`, dấu **`#`** đứng trước `#ThucTheCoSo(...)` ứng với phạm vi truy cập nào?

- **A.** Phạm vi `public` cho phép mọi lớp bên ngoài gọi tự do.
- **B.** Phạm vi `private` khóa kín ngay trong chính lớp khai báo.
- **C.** Phạm vi `protected` cho lớp đó và các lớp con kế thừa.
- **D.** Phạm vi `internal` cho tất cả tệp nằm trong cùng project.

### Câu 12
Khi vẽ sơ đồ lớp UML cho dự án `NhaThuoc.KhoThuoc`, ký hiệu dấu ngã **`~`** trước tên hàm biểu thị phạm vi truy cập nào?

- **A.** Phạm vi `private` chỉ cho phép chính lớp hiện tại dùng.
- **B.** Phạm vi `public` cho phép mọi assembly ngoài truy cập.
- **C.** Phạm vi `protected` chỉ mở rộng cho các lớp con trực tiếp.
- **D.** Phạm vi `internal` chỉ dùng được trong cùng project.

### Câu 13
Trong `04_UML_Class_Diagram.md`, hộp lớp `PhieuNhap` có dòng:
```text
-List~ChiTietPhieuNhap~ _danhSachChiTiet
```
Dấu **`-`** ở đầu dòng cho biết điều gì?

- **A.** Danh sách này dùng chung giữa các project trong solution.
- **B.** Đây là trường `private` chỉ dùng nội bộ lớp `PhieuNhap`.
- **C.** Đây là trường `public` để giao diện sửa trực tiếp từng dòng.
- **D.** Đây là hàm `protected` để các lớp con tự ghi đè lại.

### Câu 14
Trong sơ đồ lớp `ChungTuCoSo` có dòng sau:
```text
#DamBaoTrangThai(TrangThaiChungTu trangThaiMongDoi, string tenHanhDong) void
```
Ai được phép gọi phương thức này nhờ dấu **`#`**?

- **A.** Chỉ `ChungTuCoSo` và các lớp con kế thừa như `HoaDon`.
- **B.** Bất kỳ lớp nào ở ngoài miễn có tham chiếu đến chứng từ.
- **C.** Duy nhất lớp `ChungTuCoSo`, lớp con tuyệt đối không thấy.
- **D.** Mọi lớp nằm trong cùng project kể cả không có kế thừa.

### Câu 15
Cho đoạn mã sau trong tệp `ChiTietPhieuNhap.cs`:
```csharp
internal void GanIdPhieuNhap(int idPhieuNhap)
{
    IdPhieuNhap = idPhieuNhap;
}
```
Khi vẽ lên biểu đồ lớp UML, phương thức này sẽ mang ký hiệu phạm vi nào?

- **A.** Ký hiệu dấu cộng **`+`** đặt ngay trước tên phương thức.
- **B.** Ký hiệu dấu trừ **`-`** đặt ngay trước tên phương thức.
- **C.** Ký hiệu dấu ngã **`~`** đặt ngay trước tên phương thức.
- **D.** Ký hiệu dấu thăng **`#`** đặt ngay trước tên phương thức.

### Câu 16
Cho dòng khai báo sau trong tệp `HoaDon.cs`:
```csharp
private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();
```
Khi đưa lên biểu đồ lớp UML, ký hiệu phạm vi đứng đầu dòng này là gì?

- **A.** Dấu cộng **`+`**, vì trường này đã được khởi tạo bằng `new()`.
- **B.** Dấu thăng **`#`**, vì đây là một danh sách chỉ đọc nội bộ.
- **C.** Dấu ngã **`~`**, vì chỉ dùng trong phân hệ bán hàng.
- **D.** Dấu trừ **`-`**, vì trường này khai báo với từ khóa `private`.

### Câu 17
Cho đoạn mã sau trong tệp `HoaDon.cs`:
```csharp
public override string MaLoaiChungTu => "HD";
```
Ký hiệu phạm vi UML tương ứng với thuộc tính `MaLoaiChungTu` là gì?

- **A.** Ký hiệu **`#`** vì thuộc tính ghi đè từ lớp cha trừu tượng.
- **B.** Ký hiệu **`-`** vì thuộc tính chỉ có phần đọc giá trị.
- **C.** Ký hiệu **`+`** vì thuộc tính được khai báo là `public`.
- **D.** Ký hiệu **`~`** vì thuộc tính trả về một chuỗi cố định.

### Câu 18
Trong hộp lớp của `04_UML_Class_Diagram.md`, nhãn **`<<interface>>`** (ví dụ ở `IDichVuKho`) cho biết điều gì?

- **A.** Đây là lớp con cụ thể đã hoàn chỉnh mọi thuật toán lưu kho.
- **B.** Đây là bản hợp đồng khai báo hàm, không tự tạo đối tượng được.
- **C.** Đây là bảng dữ liệu SQL Server chứa sẵn dữ liệu thuốc thật.
- **D.** Đây là lớp chứa hàm tĩnh để tiện ích gọi mà không cần `new`.

## Phần 3: 6 quan hệ chuẩn UML trên `04_UML_Class_Diagram.md` (Câu 19–30) — Tiêu chí `4.1` & Khóa 2

### Câu 19
Trên `04_UML_Class_Diagram.md`, quan hệ **Kế thừa (Generalization)** giữa `DoiTuongNguoiCoSo` và `KhachHang` dùng ký hiệu Mermaid nào?

- **A.** Ký hiệu `<|..` (đường nét đứt có đầu tam giác rỗng).
- **B.** Ký hiệu `*--` (đường nét liền có hình thoi đặc ở cha).
- **C.** Ký hiệu `<|--` (đường nét liền có đầu tam giác rỗng).
- **D.** Ký hiệu `..>` (đường nét đứt có mũi tên mở một phía).

### Câu 20
Trên `04_UML_Class_Diagram.md`, quan hệ **Hiện thực Interface (Realization)** giữa `IBoXuatBaoCao` và `BoXuatExcel` dùng ký hiệu nào?

- **A.** Ký hiệu `<|--` (đường nét liền đầu tam giác rỗng).
- **B.** Ký hiệu `o--` (đường nét liền đầu hình thoi rỗng).
- **C.** Ký hiệu `-->` (đường nét liền đầu mũi tên mở thường).
- **D.** Ký hiệu `<|..` (đường nét đứt đầu tam giác rỗng).

### Câu 21
Trên `04_UML_Class_Diagram.md`, quan hệ **Hợp thành (Composition)** như `HoaDon` với `ChiTietHoaDon` dùng ký hiệu Mermaid nào?

- **A.** Ký hiệu `*--` (hình thoi **đặc** gắn vào phía lớp cha).
- **B.** Ký hiệu `o--` (hình thoi **rỗng** gắn vào phía lớp chứa).
- **C.** Ký hiệu `-->` (mũi tên **mở** nối liền giữa hai lớp).
- **D.** Ký hiệu `..>` (mũi tên **mở** vẽ bằng đường nét đứt).

### Câu 22
Trên `04_UML_Class_Diagram.md`, quan hệ **Tập hợp (Aggregation)** như `TrucSuKienNhaThuoc` với `IBoQuanSatSuKien` dùng ký hiệu nào?

- **A.** Ký hiệu `*--` với hình thoi tô đặc màu đen ở lớp cha.
- **B.** Ký hiệu `<|--` với hình tam giác rỗng hướng lên cha.
- **C.** Ký hiệu `o--` với hình thoi rỗng ở phía lớp quản lý.
- **D.** Ký hiệu `<|..` với đường nét đứt hướng về interface.

### Câu 23
Trong `17` bảng 3NF của `PharmCare Pro` (`6` danh mục = `35.3% ≤ 40%`, Khóa 2), khóa ngoại như `NhaCungCap`–`PhieuNhap` vẽ bằng ký hiệu nào?

- **A.** Ký hiệu `..>` (mũi tên mở vẽ bằng đường gạch đứt).
- **B.** Ký hiệu `-->` (mũi tên mở vẽ bằng đường nét liền).
- **C.** Ký hiệu `*--` (hình thoi đặc gắn vào phía lớp cha).
- **D.** Ký hiệu `<|--` (tam giác rỗng hướng về phía lớp cha).

### Câu 24
Trên `04_UML_Class_Diagram.md`, quan hệ **Phụ thuộc (Dependency)** — như `DichVuKho` dùng `BoPhanBoFefo` — được vẽ bằng ký hiệu nào?

- **A.** Ký hiệu `-->` với đường nét liền và mũi tên nhọn mở.
- **B.** Ký hiệu `o--` với đường nét liền và hình thoi rỗng.
- **C.** Ký hiệu `*--` với đường nét liền và hình thoi đặc.
- **D.** Ký hiệu `..>` với đường nét đứt và mũi tên nhọn mở.

### Câu 25
Trong `PharmCare Pro`, điểm khác biệt dễ nhớ nhất giữa `HoaDon *-- ChiTietHoaDon` (Composition) và `BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy` (Aggregation) là gì?

- **A.** Ở Composition, phần con gắn chặt vòng đời với đối tượng cha.
- **B.** Ở Composition, phần con luôn sống độc lập ngoài đối tượng cha.
- **C.** Ở Aggregation, xóa lớp quản lý sẽ tự động xóa sạch phần con.
- **D.** Ở Aggregation, hai lớp bắt buộc phải có chung một lớp cha.

### Câu 26
Trên `04_UML_Class_Diagram.md`, hai ký hiệu `ChungTuCoSo <|-- HoaDon` (nét liền) và `IDichVuKho <|.. DichVuKho` (nét đứt) khác nhau ở điểm nào?

- **A.** Nét liền chỉ tham chiếu khóa ngoại; nét đứt chỉ gọi hàm.
- **B.** Nét liền là kế thừa lớp; nét đứt là hiện thực interface.
- **C.** Nét liền biểu diễn chứa phần con; nét đứt là kế thừa lớp.
- **D.** Nét liền dùng cho lớp riêng tư; nét đứt dùng cho lớp công khai.

### Câu 27
Trong `04_UML_Class_Diagram.md`, dòng `BoKiemToanChungTu ..> ChungTuCoSo` với đường nét đứt mũi tên mở có nghĩa là gì?

- **A.** `BoKiemToanChungTu` kế thừa trực tiếp từ `ChungTuCoSo`.
- **B.** `BoKiemToanChungTu` sở hữu vòng đời đối tượng `ChungTuCoSo`.
- **C.** Hai lớp này bắt buộc phải đặt chung trong một tệp C#.
- **D.** `BoKiemToanChungTu` tạm dùng `ChungTuCoSo` qua tham số hàm.

### Câu 28
Theo `04_UML_Class_Diagram.md`, mối quan hệ giữa `KhachHang` và `HoaDon` thuộc loại quan hệ UML nào?

- **A.** Kế thừa (Generalization `<|--`) vì cùng là chứng từ bán.
- **B.** Hợp thành (Composition `*--`) vì xóa khách phải xóa hóa đơn.
- **C.** Tập hợp (Aggregation `o--`) vì khách chứa danh sách hóa đơn.
- **D.** Kết hợp (Association `-->`) vì hóa đơn gắn khóa ngoại khách.

### Câu 29
Theo `04_UML_Class_Diagram.md`, cặp lớp nào dưới đây là ví dụ chuẩn của quan hệ **Aggregation (`o--`)**?

- **A.** `BoChonChienLuocGiamGia` với `IChienLuocGiamGiaStrategy`.
- **B.** `HoaDon` với `ChiTietHoaDon` qua danh sách `_danhSachChiTiet`.
- **C.** `HoaDon` với `KhachHang` qua thuộc tính mã `IdKhachHang`.
- **D.** `DichVuKho` với `IDichVuKho` thông qua từ khóa kế thừa `:`.

### Câu 30
Ngoài `BoChonChienLuocGiamGia`, hai lớp nào sau đây cũng thể hiện quan hệ **Aggregation (`o--`)** trong dự án?

- **A.** `PhieuNhap` và `PhieuXuatHuy` đối với các dòng chi tiết.
- **B.** `NhaMayXuatBaoCaoFactory` và `TrucSuKienNhaThuoc`.
- **C.** `ThanhToanFacade` và `DichVuDoiTra` đối với giao dịch SQL.
- **D.** `KhachHang` và `NhaCungCap` đối với lớp cha người cơ sở.

## Phần 4: Đọc ký hiệu Mermaid UML & ánh xạ code C# (Câu 31–44) — Tiêu chí `3.1`, `3.2`, `4.1`

### Câu 31
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md`:
```mermaid
ChungTuCoSo <|-- PhieuNhap
```
Dòng này thể hiện mối quan hệ nào?

- **A.** `PhieuNhap` hiện thực hóa interface `ChungTuCoSo`.
- **B.** `ChungTuCoSo` sở hữu vòng đời của lớp `PhieuNhap`.
- **C.** `PhieuNhap` kế thừa từ lớp trừu tượng `ChungTuCoSo`.
- **D.** `ChungTuCoSo` tạm gọi `PhieuNhap` qua tham số hàm.

### Câu 32
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md`:
```mermaid
IDichVuKho <|.. DichVuKho
```
Phát biểu nào giải thích đúng nhất dòng này?

- **A.** `DichVuKho` hiện thực hợp đồng interface `IDichVuKho`.
- **B.** `IDichVuKho` là lớp con được kế thừa từ lớp `DichVuKho`.
- **C.** `DichVuKho` là thành phần con gắn chặt vào `IDichVuKho`.
- **D.** `IDichVuKho` chỉ chứa danh sách tạm các đối tượng kho.

### Câu 33
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md`:
```mermaid
HoaDon "1" *-- "1..*" ChiTietHoaDon : gom dong hoa don
```
Ý nghĩa đúng của quan hệ `*--` ở đây là gì?

- **A.** `HoaDon` chỉ mượn tạm `ChiTietHoaDon` khi in phiếu QR.
- **B.** `ChiTietHoaDon` có thể tồn tại độc lập không cần `HoaDon`.
- **C.** `ChiTietHoaDon` kế thừa toàn bộ hàm từ lớp `HoaDon`.
- **D.** `HoaDon` hợp thành và quản lý vòng đời các dòng chi tiết.

### Câu 34
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md`:
```mermaid
BoChonChienLuocGiamGia "1" o-- "*" IChienLuocGiamGiaStrategy
```
Đây là quan hệ gì trong 6 quan hệ chuẩn UML?

- **A.** Hợp thành (Composition) — xóa bộ chọn là xóa hết chiến lược.
- **B.** Tập hợp (Aggregation) — quản lý các chiến lược tạo độc lập.
- **C.** Kế thừa (Generalization) — bộ chọn chính là một chiến lược.
- **D.** Kết hợp (Association) — lưu khóa ngoại giữa hai bảng dữ liệu.

### Câu 35
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md`:
```mermaid
KhachHang "0..1" --> "*" HoaDon : mua hang
```
Dòng này mô tả quan hệ nào giữa khách hàng và hóa đơn?

- **A.** Kế thừa (Generalization) giữa hai chứng từ bán lẻ.
- **B.** Hợp thành (Composition) gắn chặt vòng đời hai lớp.
- **C.** Kết hợp (Association) giữa thực thể khách và hóa đơn.
- **D.** Hiện thực (Realization) một interface thanh toán chung.

### Câu 36
Đọc dòng Mermaid UML sau trích từ `04_UML_Class_Diagram.md` (luồng bán hàng UC07 – Tiêu chí `3.1`):
```mermaid
ThanhToanFacade ..> IDichVuKho : tru / hoan kho FEFO
```
Ký hiệu `..>` cho biết điều gì về hai thành phần này?

- **A.** `ThanhToanFacade` chứa và sở hữu vòng đời của `IDichVuKho`.
- **B.** `ThanhToanFacade` kế thừa trực tiếp từ lớp `IDichVuKho`.
- **C.** `ThanhToanFacade` hiện thực hợp đồng interface `IDichVuKho`.
- **D.** `ThanhToanFacade` phụ thuộc (Dependency) vào `IDichVuKho`.

### Câu 37
Xem đoạn code sau trong tệp `HoaDon.cs`:
```csharp
private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();
// ... trong ThemDongChiTiet:
var dong = new ChiTietHoaDon(Id, idThuoc, idLoThuoc, soLuong, ...);
_danhSachChiTiet.Add(dong);
```
Việc `HoaDon` tự tạo `new ChiTietHoaDon(...)` và giữ kín trong list `private` chứng minh rõ nhất quan hệ nào?

- **A.** Hợp thành (Composition `HoaDon *-- ChiTietHoaDon`).
- **B.** Hiện thực (Realization `HoaDon <|.. ChiTietHoaDon`).
- **C.** Kế thừa (Generalization `HoaDon <|-- ChiTietHoaDon`).
- **D.** Phụ thuộc (Dependency `HoaDon ..> ChiTietHoaDon`).

### Câu 38
Xem đoạn code sau trong tệp `PhieuNhap.cs`:
```csharp
var chiTiet = new ChiTietPhieuNhap(idThuoc, soLo, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, Id);
_danhSachChiTiet.Add(chiTiet);
```
Tương tự `HoaDon`, đoạn code này thể hiện quan hệ UML nào giữa `PhieuNhap` và `ChiTietPhieuNhap`?

- **A.** Quan hệ Aggregation (`o--`) với đối tượng tạo sẵn bên ngoài.
- **B.** Quan hệ Composition (`*--`) với dòng chi tiết thuộc phiếu.
- **C.** Quan hệ Association (`-->`) thông qua mã số nhà cung cấp.
- **D.** Quan hệ Realization (`<|..`) để dùng chung giao diện nhập.

### Câu 39
Xem đoạn code sau trong tệp `BoChonChienLuocGiamGia.cs`:
```csharp
public BoChonChienLuocGiamGia(
    IEnumerable<IChienLuocGiamGiaStrategy> danhSachChienLuoc, ...)
{
    sapXep.Add(chienLuoc);
}
```
Vì sao đây là **Aggregation (`o--`)** thay vì **Composition (`*--`)**?

- **A.** Vì các chiến lược được tạo bên ngoài rồi truyền vào bộ chọn.
- **B.** Vì bộ chọn tự gọi từ khóa `new` tạo từng chiến lược riêng.
- **C.** Vì `BoChonChienLuocGiamGia` kế thừa trực tiếp từ interface này.
- **D.** Vì không thể dùng vòng lặp `foreach` trên một quan hệ chứa.

### Câu 40
Xem đoạn code sau trong tệp `TrucSuKienNhaThuoc.cs`:
```csharp
private readonly Dictionary<Type, List<object>> _danhSachDangKy = new();
public void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
{
    danhSach.Add(boQuanSat);
}
```
Các Observer đăng ký vào `TrucSuKienNhaThuoc` rồi có thể hủy đăng ký độc lập. Đây là quan hệ nào?

- **A.** Kế thừa (Generalization `<|--`) giữa trục và bộ quan sát.
- **B.** Hợp thành (Composition `*--`) vì trục tự tạo bộ quan sát.
- **C.** Tập hợp (Aggregation `o--`) vì bộ quan sát tồn tại độc lập.
- **D.** Hiện thực (Realization `<|..`) vì bộ quan sát là lớp trừu tượng.

### Câu 41
Xem đoạn code sau trong tệp `NhaMayXuatBaoCaoFactory.cs`:
```csharp
public void DangKy(IBoXuatBaoCao boXuat)
{
    DangKy(boXuat.MaDinhDang, boXuat.TenHienThi, boXuat.PhanMoRongTep, () => boXuat);
}
```
Quan hệ giữa `NhaMayXuatBaoCaoFactory` và các bộ xuất `IBoXuatBaoCao` được vẽ trong UML như thế nào?

- **A.** `NhaMayXuatBaoCaoFactory "1" o-- "*" IBoXuatBaoCao` (Aggregation).
- **B.** `NhaMayXuatBaoCaoFactory "1" *-- "*" IBoXuatBaoCao` (Composition).
- **C.** `NhaMayXuatBaoCaoFactory <|-- IBoXuatBaoCao` (Generalization).
- **D.** `NhaMayXuatBaoCaoFactory <|.. IBoXuatBaoCao` (Realization).

### Câu 42
Xem đoạn code sau trong tệp `DichVuKho.cs`:
```csharp
public sealed class DichVuKho : IDichVuKho, IDichVuTruyVanKho
{
    // Cài đặt các hàm ghi và đọc tồn kho...
}
```
Nếu biểu diễn `DichVuKho` và `IDichVuTruyVanKho` bằng Mermaid UML, dòng nào sau đây là đúng?

- **A.** `IDichVuTruyVanKho <|-- DichVuKho` (quan hệ kế thừa lớp).
- **B.** `IDichVuTruyVanKho *-- DichVuKho` (quan hệ hợp thành cha-con).
- **C.** `IDichVuTruyVanKho o-- DichVuKho` (quan hệ tập hợp rời rạc).
- **D.** `IDichVuTruyVanKho <|.. DichVuKho` (quan hệ hiện thực).

### Câu 43
Xem chữ ký phương thức sau trong tệp `HoaDon.cs`:
```csharp
public decimal ApDungGiamGia(IChienLuocGiamGiaStrategy chienLuoc, KhachHang? khachHang, ...)
{
    decimal tienGiam = chienLuoc.TinhGiamGia(this, khachHang);
}
```
`HoaDon` không lưu giữ `chienLuoc` thành trường dữ liệu mà chỉ nhận qua tham số hàm. Đây là quan hệ nào?

- **A.** Quan hệ Composition (`*--`), vì hóa đơn tạo mới chiến lược.
- **B.** Quan hệ Dependency (`..>`), vì hóa đơn chỉ tạm dùng hàm.
- **C.** Quan hệ Generalization (`<|--`), vì hóa đơn là chiến lược.
- **D.** Quan hệ Aggregation (`o--`), vì hóa đơn chứa danh sách lớp.

### Câu 44
Xem thuộc tính sau trong tệp `HoaDon.cs`:
```csharp
public int? IdKhachHang { get; private set; }
```
Kiểu `int?` (có thể `null`) của mã khách hàng giúp biểu diễn đúng quan hệ nào trên UML?

- **A.** Hợp thành `*--`, vì hóa đơn bắt buộc xóa theo khách hàng.
- **B.** Tập hợp `o--`, vì hóa đơn luôn chứa danh sách nhiều khách.
- **C.** Kết hợp `-->` với bản số `0..1`, hỗ trợ cả khách vãng lai.
- **D.** Kế thừa `<|--`, vì hóa đơn là phiên bản mở rộng của khách.

## Phần 5: Bản số, bất biến Composition & Dependency liên phân hệ (Câu 45–50) — Tiêu chí `3.2`, `4.1` & Khóa 2

### Câu 45
Trên đường nối `KhachHang "0..1" --> "*" HoaDon`, ký hiệu bản số **`0..1`** phía `KhachHang` có nghĩa là gì?

- **A.** Một hóa đơn gắn tối đa một khách, hoặc không cần (vãng lai).
- **B.** Một khách hàng chỉ được mua tối đa đúng một hóa đơn duy nhất.
- **C.** Một hóa đơn bắt buộc phải có từ một khách hàng trở lên.
- **D.** Không có khách hàng nào được phép mua hàng tại nhà thuốc.

### Câu 46
Trên đường nối `PhieuNhap "1" *-- "1..*" ChiTietPhieuNhap`, ký hiệu bản số **`1..*`** có nghĩa là gì?

- **A.** Phiếu nhập hợp lệ có thể để trống hoàn toàn không có dòng nào.
- **B.** Phiếu nhập chỉ được phép chứa tối đa đúng một dòng thuốc.
- **C.** Một dòng chi tiết có thể thuộc về nhiều phiếu nhập cùng lúc.
- **D.** Mỗi phiếu nhập hoàn chỉnh phải có ít nhất một dòng chi tiết.

### Câu 47
Trong tệp `ChiTietHoaDon.cs`, phương thức `GanVaoHoaDon(int idHoaDon)` báo lỗi nếu dòng đã thuộc một hóa đơn khác (`IdHoaDon > 0 && IdHoaDon != idHoaDon`). Điều này bảo vệ quy tắc UML nào?

- **A.** Đảm bảo quan hệ `HoaDon ..> ChiTietHoaDon` chỉ là tạm thời.
- **B.** Đảm bảo `ChiTietHoaDon` kế thừa đúng từ lớp `HoaDon`.
- **C.** Đảm bảo tính Composition: mỗi dòng thuộc đúng một hóa đơn.
- **D.** Đảm bảo khách hàng có thể sửa giá bán lịch sử của từng dòng.

### Câu 48
Trong tệp `HoaDon.cs`, thuộc tính công khai có dạng:
```csharp
public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();
```
Vì sao `HoaDon` không trả thẳng `List<ChiTietHoaDon>` ra bên ngoài?

- **A.** Vì C# không cho phép thuộc tính `public` có kiểu `List<T>`.
- **B.** Để ngăn bên ngoài tự `.Add()`/`.Remove()` phá vỡ đóng gói.
- **C.** Để biến quan hệ Composition thành quan hệ kế thừa lớp.
- **D.** Để giúp hóa đơn tự động xóa mất dòng chi tiết khi in.

### Câu 49
Trong `04_UML_Class_Diagram.md`, cả 4 cặp `PhieuNhap`–`ChiTietPhieuNhap`, `PhieuXuatHuy`–`ChiTietPhieuXuatHuy`, `HoaDon`–`ChiTietHoaDon`, `PhieuDoiTra`–`ChiTietPhieuDoiTra` (tương ứng 4 bảng n–n lịch sử – Tiêu chí `3.2`) đều dùng ký hiệu nào?

- **A.** Ký hiệu `"1" *-- "1..*"` (Composition, từ 1 dòng trở lên).
- **B.** Ký hiệu `"1" o-- "*"` (Aggregation, có thể tạo độc lập).
- **C.** Ký hiệu `"0..1" --> "*"` (Association qua khóa ngoại tùy chọn).
- **D.** Ký hiệu `"1" ..> "*"` (Dependency tạm trong hàm kiểm toán).

### Câu 50
Xem hai đoạn khai báo ngắn sau:
```csharp
// Trong DichVuKho.cs (tiêm qua constructor)
public DichVuKho(IKhoThuoc khoThuoc, IKhoLoThuoc khoLoThuoc, BoPhanBoFefo boPhanBoFefo, ...)
// Trong NguoiDung (truyền qua tham số phương thức)
public bool XacThucMatKhau(string matKhauThuan, IBoBamMatKhau boBamMatKhau)
```
Trong `04_UML_Class_Diagram.md`, hai cách sử dụng `BoPhanBoFefo` và `IBoBamMatKhau` như trên đều được vẽ bằng quan hệ nào?

- **A.** Kế thừa (Generalization `<|--`), vì cùng nằm chung hệ thống.
- **B.** Hợp thành (Composition `*--`), vì dùng xong sẽ bị hủy ngay.
- **C.** Phụ thuộc (Dependency `..>`), qua tiêm phụ thuộc và tham số.
- **D.** Hiện thực (Realization `<|..`), vì có chứa interface dùng chung.

---

<details>
<summary><b>Đáp án & Giải thích dễ hiểu (Câu 1–50)</b></summary>

| Câu | ĐA | Giải thích ngắn |
| :-: | :-: | :--- |
| 1 | **B** | Quan hệ `is-a` ("là một") là kế thừa: `HoaDon` là một loại `ChungTuCoSo` cụ thể. |
| 2 | **D** | Quan hệ `has-a` ("có một") mô tả lớp cha giữ đối tượng khác, như `PhieuNhap` giữ các `ChiTietPhieuNhap`. |
| 3 | **A** | Dấu `:` kế thừa từ lớp `ChungTuCoSo` nên `HoaDon` là một (`is-a`) chứng từ cơ sở. |
| 4 | **C** | `ChiTietHoaDon : ThucTheCoSo` là kế thừa lớp, nghĩa là mỗi dòng chi tiết là một thực thể. |
| 5 | **A** | `PhieuNhap` chứa danh sách `ChiTietPhieuNhap` nên đây là quan hệ chứa (`has-a`). |
| 6 | **B** | `KhachHang` kế thừa `DoiTuongNguoiCoSo` nên nói "là một" (`is-a`) hoàn toàn chính xác. |
| 7 | **D** | Tên bắt đầu bằng chữ `I` (`IDichVuKho`, `IDichVuTruyVanKho`) là interface; `DichVuKho` hiện thực chúng. |
| 8 | **B** | Nhờ quan hệ `is-a`, ta có thể truyền hoặc gán đối tượng `KhachHang` vào chỗ cần `DoiTuongNguoiCoSo`. |
| 9 | **A** | Dấu `+` trên UML đại diện cho `public` — mọi nơi đều gọi được `HoaDon.TinhTongTien()`. |
| 10 | **B** | Dấu `-` trên UML đại diện cho `private` — trường `_soVongLap` được giấu kín trong `BoBamMatKhauPbkdf2`. |
| 11 | **C** | Dấu `#` ứng với `protected` — chỉ `ThucTheCoSo` và lớp con như `ChungTuCoSo`, `Thuoc` gọi được. |
| 12 | **D** | Dấu ngã `~` ứng với `internal` — chỉ các lớp cùng project `NhaThuoc.KhoThuoc` mới truy cập được. |
| 13 | **B** | Dấu `-` ở đầu `_danhSachChiTiet` báo hiệu trường này là `private`, bảo vệ danh sách nội bộ. |
| 14 | **A** | Dấu `#` (`protected`) cho phép `ChungTuCoSo` và các lớp con như `HoaDon`, `PhieuNhap` gọi hàm này. |
| 15 | **C** | Từ khóa `internal` trong C# luôn được ánh xạ thành ký hiệu `~` trong biểu đồ lớp UML. |
| 16 | **D** | Từ khóa `private` tương ứng ký hiệu `-` trong UML để thể hiện tính đóng gói dữ liệu. |
| 17 | **C** | Thuộc tính được khai báo `public` nên trên UML luôn mang dấu `+`. |
| 18 | **B** | `<<interface>>` là bản hợp đồng liệt kê tên hàm/thuộc tính, phải có lớp khác hiện thực chứ không `new` trực tiếp. |
| 19 | **C** | Kế thừa lớp dùng nét liền tam giác rỗng `<|--`: `DoiTuongNguoiCoSo <|-- KhachHang`. |
| 20 | **D** | Hiện thực interface dùng nét đứt tam giác rỗng `<|..`: `IBoXuatBaoCao <|.. BoXuatExcel`. |
| 21 | **A** | Hợp thành (Composition) dùng hình thoi **đặc** `*--`: `HoaDon "1" *-- "1..*" ChiTietHoaDon`. |
| 22 | **C** | Tập hợp (Aggregation) dùng hình thoi **rỗng** `o--`: `TrucSuKienNhaThuoc "1" o-- "*" IBoQuanSatSuKien`. |
| 23 | **B** | Kết hợp (Association) dùng nét liền `-->` ánh xạ FK trong `03_ERD_Diagram.md`, như `NhaCungCap --> PhieuNhap`. |
| 24 | **D** | Phụ thuộc (Dependency) dùng nét đứt mũi tên mở `..>`: `DichVuKho ..> BoPhanBoFefo`. |
| 25 | **A** | Với `HoaDon *-- ChiTietHoaDon` (Composition), phần con mất theo cha; còn Strategy tồn tại độc lập. |
| 26 | **B** | Đường nét liền `<|--` là kế thừa lớp (`ChungTuCoSo`), còn nét đứt `<|..` là hiện thực `IDichVuKho`. |
| 27 | **D** | Ký hiệu `..>` là Dependency: `BoKiemToanChungTu` nhận `IEnumerable<ChungTuCoSo>` qua tham số hàm. |
| 28 | **D** | Theo `04_UML_Class_Diagram.md`, `KhachHang "0..1" --> "*" HoaDon` là Association (`-->`) vì hóa đơn chỉ giữ khóa ngoại. |
| 29 | **A** | `BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy` là ví dụ Aggregation chuẩn trong tài liệu UML. |
| 30 | **B** | `NhaMayXuatBaoCaoFactory o-- IBoXuatBaoCao` và `TrucSuKienNhaThuoc o-- IBoQuanSatSuKien` là hai ví dụ Aggregation chuẩn khác. |
| 31 | **C** | `ChungTuCoSo <|-- PhieuNhap` đọc là `PhieuNhap` kế thừa từ lớp cha `ChungTuCoSo`. |
| 32 | **A** | `IDichVuKho <|.. DichVuKho` nghĩa là lớp `DichVuKho` cài đặt/hiện thực interface `IDichVuKho`. |
| 33 | **D** | Hình thoi đặc `*--` biểu diễn Composition: `HoaDon` tạo và quản lý vòng đời các `ChiTietHoaDon`. |
| 34 | **B** | Hình thoi rỗng `o--` là Aggregation: các chiến lược được tạo độc lập rồi đăng ký vào bộ chọn. |
| 35 | **C** | Mũi tên nét liền `-->` giữa `KhachHang` và `HoaDon` là quan hệ Association (kết hợp qua khóa ngoại). |
| 36 | **D** | Mũi tên nét đứt `..>` cho biết `ThanhToanFacade` phụ thuộc (Dependency) vào hợp đồng `IDichVuKho`. |
| 37 | **A** | `HoaDon` tự gọi `new ChiTietHoaDon(...)` và giấu kín trong list `private` — đặc trưng rõ nhất của Composition. |
| 38 | **B** | `PhieuNhap` tự khởi tạo `new ChiTietPhieuNhap(...)` và giữ nội bộ, tạo thành quan hệ Composition (`*--`). |
| 39 | **A** | Các chiến lược được tạo sẵn bên ngoài (ở `CauHinhPhuThuoc.cs`) rồi truyền vào constructor nên là Aggregation. |
| 40 | **C** | Observer tồn tại độc lập, có thể gọi `DangKy` hoặc `HuyDangKy` với `TrucSuKienNhaThuoc` nên là Aggregation. |
| 41 | **A** | Nhà máy nhận `IBoXuatBaoCao` từ bên ngoài vào sổ đăng ký nên chuẩn UML là `o--` (Aggregation). |
| 42 | **D** | Vì `IDichVuTruyVanKho` là interface nên quan hệ hiện thực phải dùng nét đứt tam giác rỗng `<|..`. |
| 43 | **B** | Chỉ nhận `IChienLuocGiamGiaStrategy` làm tham số hàm mà không lưu thành field là quan hệ Dependency (`..>`). |
| 44 | **C** | `int?` cho phép `null` (khách vãng lai), khớp đúng Association `KhachHang "0..1" --> "*" HoaDon`. |
| 45 | **A** | Bản số `0..1` nghĩa là một hóa đơn có thể gắn 0 khách (vãng lai) hoặc tối đa 1 khách hàng. |
| 46 | **D** | Bản số `1..*` nghĩa là một phiếu nhập phải có ít nhất 1 dòng chi tiết trở lên (không được rỗng). |
| 47 | **C** | Trong Composition, mỗi phần con (`ChiTietHoaDon`) chỉ được thuộc về duy nhất một cha (`HoaDon`). |
| 48 | **B** | Trả về `IReadOnlyList` giúp giữ kín danh sách gốc, ép bên ngoài phải đi qua hàm kiểm tra của `HoaDon`. |
| 49 | **A** | Cả 4 chứng từ hợp thành (`*--`) ít nhất 1 dòng chi tiết (`1..*`), tương ứng 4 bảng n–n trong 17 bảng 3NF (6 danh mục = 35.3% ≤ 40%, Khóa 2). |
| 50 | **C** | Cả tiêm qua constructor (`DichVuKho`) lẫn truyền tham số (`NguoiDung`) đều được UML vẽ là Dependency (`..>`). |

</details>
