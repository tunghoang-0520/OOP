# Sơ đồ Lớp UML Tổng thể (UML Class Diagram — 50 Lớp & Interface Thực chất)

> Đồng bộ **1–1 tuyệt đối** với mã nguồn C# và Composition Root [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs).  
> Đáp ứng tiêu chí **`4.1`**, **`4.4`**, **`4.5`**, **`4.6`** của [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md).

## 1. Thống kê tổng quan & Quy tắc đếm lớp thực chất

| Phân hệ / Tầng | Số lớp / interface | Phạm vi thực chất |
| :--- | :---: | :--- |
| **`NhaThuoc.DungChung`** (`[Shared]`) | **14** | 3 abstract base classes (`ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo`), 3 Domain Entities dùng chung (`Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung`), 8 Interfaces hợp đồng/bảo mật |
| **`NhaThuoc.KhoThuoc`** (`[TV2]`) | **16** | 7 Domain Entities, 5 Services (`BoPhanBoFefo`, `DichVuKho`, `DichVuNhapHang`, `DichVuXuatHuyKho`, `DichVuThanhToanCongNo`), 1 Engine đa hình (`BoKiemToanChungTu`), 3 lớp Pattern (`NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver`) |
| **`NhaThuoc.BanHang`** (`[TV1]`) | **16** | 6 Domain Entities, 1 Interface + 4 Strategy classes, 1 Resolver, 2 lớp Observer/EventBus, 1 Facade (`ThanhToanFacade`), 1 Service (`DichVuDoiTra`) |
| **`NhaThuoc.HaTang`** (`[Infrastructure]`) | **4** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` (chứng minh DIP & Realization) |
| **Tổng cộng** | **50** | **100% lớp/interface có hành vi/bất biến/hợp đồng thực chất** (KHÔNG tính DTO rỗng, Enum ≤ 2 giá trị, `Program.cs` hay tệp sinh tự động) |

---

## 2. Sơ đồ Lớp UML Tổng (`classDiagram` — Mermaid)

```mermaid
classDiagram
    direction TB

    namespace NhaThuoc_DungChung {
        class ThucTheCoSo {
            <<abstract>>
            +int Id
            +DateTime NgayTao
            +DateTime? NgayCapNhat
            #ThucTheCoSo(int id, DateTime? createdAt, DateTime? updatedAt)
            +GanId(int id) void
            +MarkUpdated(DateTime? now) void
            +Equals(object? obj) bool
            +GetHashCode() int
        }

        class ChungTuCoSo {
            <<abstract>>
            +string MaChungTu
            +DateTime NgayLap
            +int IdNguoiLap
            +TrangThaiChungTu Status
            +string? GhiChu
            +string MaLoaiChungTu*
            #DamBaoTrangThai(TrangThaiChungTu expected, string tenHanhDong) void
            +CapNhatGhiChu(string? notes, DateTime? now) void
            +TinhTongTien()* decimal
            +KiemTraBatBienNghiepVu()* void
            +LayTomTatSoCai()* TomTatSoCaiChungTu
        }

        class DoiTuongNguoiCoSo {
            <<abstract>>
            +string Code
            +string HoTen
            +string? SoDienThoai
            +string? Email
            +string? DiaChi
            +bool DangHoatDong
            +CapNhatLienHe(string hoTen, string? soDienThoai, string? email, string? address, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
            +LayHoSoHienThi()* string
            +LayTomTatLienHe() string
        }

        class Thuoc {
            +string MaThuoc
            +string? Barcode
            +string TenThuoc
            +string HoatChat
            +string Unit
            +decimal GiaNiemYet
            +int DinhMucTonToiThieu
            +int? MaximumStockLevel
            +string StorageCondition
            +bool LaThuocKeDon
            +bool DuocPhepDoiTra
            +bool DangHoatDong
            +CapNhatThongTin(string tenThuoc, string activeIngredient, string unit, DateTime? now) void
            +CapNhatGiaNiemYet(decimal giaMoi, DateTime? now) void
            +CapNhatDinhMucToiThieu(int newThreshold, DateTime? now) void
            +CapNhatDinhMucToiDa(int? dinhMucToiDaMoi, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
        }

        class QuyDoiDonViThuoc {
            +int IdThuoc
            +string TenDonVi
            +int ConversionFactor
            +decimal DonGiaBan
            +bool LaDonViCoSo
            +int SortOrder
        }

        class NguoiDung {
            +string MaNguoiDung
            +string TenDangNhap
            +string PasswordHash
            +VaiTroNguoiDung Role
            +string? Degree
            +string? SoBangCap
            +string? DegreeIssuedBy
            +DateTime? NgayCapBangCap
            +string? DegreeImageUrl
            +TaoVoiMatKhauGoc(string userCode, string username, string plainPassword, string hoTen, VaiTroNguoiDung role, IBoBamMatKhau passwordHasher)$ NguoiDung
            +CapNhatBangCap(string? degree, string? soBangCap, string? degreeIssuedBy, DateTime? ngayCapBangCap, string? degreeImageUrl, DateTime? now) void
            +XacThucMatKhau(string plainPassword, IBoBamMatKhau passwordHasher) bool
            +DamBaoTaiKhoanHoatDong() void
            +DoiMatKhau(string currentPlainPassword, string newPlainPassword, IBoBamMatKhau passwordHasher, DateTime? now) void
            +ResetPassword(string newPlainPassword, IBoBamMatKhau passwordHasher, DateTime? now) void
            +LockAccount(DateTime? now) void
            +UnlockAccount(DateTime? now) void
            +DoiVaiTro(VaiTroNguoiDung vaiTroMoi, DateTime? now) void
            +CoVaiTro(VaiTroNguoiDung role) bool
            +CoBatKyVaiTroNao(VaiTroNguoiDung[] roles) bool
            +LayHoSoHienThi() string
            +LayTomTatLienHe() string
        }

        class IDonViCongViec {
            <<interface>>
            +bool DangCoGiaoDich
            +BatDauGiaoDich() void
            +XacNhanGiaoDich() void
            +HoanTacGiaoDich() void
        }

        class IDichVuKho {
            <<interface>>
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ items, IDonViCongViec uow) void
            +TruTonLoCuThe(IReadOnlyList~YeuCauTruTonLo~ items, DateTime ngayThamChieu, IDonViCongViec uow) void
            +GhiNhanHangLoiChoXuatHuy(string returnMaChungTu, IReadOnlyList~YeuCauHoanTonLo~ danhSachHangLoi, int idNguoiThucHien, DateTime ngayDoiTra, IDonViCongViec uow) void
        }

        class IDichVuTruyVanKho {
            <<interface>>
            +LayThongTinThuoc(int idThuoc) ThongTinTomTatThuocDto?
            +TimKiemThuocKhaDung(string? keyword) IReadOnlyList~ThongTinTomTatThuocDto~
            +LayQuyDoiDonViThuoc(int idThuoc) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class ITrucSuKienNhaThuoc {
            <<interface>>
            +Subscribe~TSuKien~(IBoQuanSatSuKien~TSuKien~ observer) void
            +Unsubscribe~TSuKien~(IBoQuanSatSuKien~TSuKien~ observer) void
            +Publish~TSuKien~(TSuKien suKienMien) void
        }

        class IBoQuanSatSuKien {
            <<interface>>
            +Handle(TSuKien suKienMien) void
        }

        class IBoXuatBaoCao {
            <<interface>>
            +string MaDinhDang
            +string TenHienThi
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class IBoBamMatKhau {
            <<interface>>
            +BamMatKhau(string plainPassword) string
            +XacThucMatKhau(string plainPassword, string storedHash) bool
        }

        class INguoiDungHienTai {
            <<interface>>
            +int? IdNguoiDung
            +string? TenDangNhap
            +string? HoTen
            +VaiTroNguoiDung? Role
            +bool IsAuthenticated
            +DatNguoiDungHienTai(int userId, string username, string hoTen, VaiTroNguoiDung role) void
            +Clear() void
        }
    }

    namespace NhaThuoc_KhoThuoc_TV2 {
        class NhaCungCap {
            +string MaNhaCungCap
            +string TenNhaCungCap
            +string? MaSoThue
            +string? ContactPerson
            +int HanThanhToanNgay
            +decimal CongNoHienTai
            +CapNhatHoSo(string tenNhaCungCap, string? maSoThue, string? soDienThoai, string? email, string? address, string? contactPerson, int hanThanhToanNgay) void
            +TangCongNo(decimal amount, DateTime? now) void
            +GiamCongNo(decimal amount, DateTime? now) void
            +LayHoSoHienThi() string
            +LayTomTatLienHe() string
        }

        class LoThuoc {
            +int IdThuoc
            +int IdPhieuNhap
            +string BatchNumber
            +DateTime ManufactureDate
            +DateTime HanSuDung
            +int SoLuongNhapBanDau
            +int SoLuongTon
            +decimal GiaVonLichSu
            +TrangThaiLoThuoc Status
            +IsExpiredAt(DateTime ngayThamChieu) bool
            +CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao) bool
            +DuocPhepBanTai(DateTime ngayBan) bool
            +CanCancelImport() bool
            +TinhGiaTriTonConLai() decimal
            +TruTonKho(int quantity, DateTime ngayBan, DateTime? now) void
            +HoanTonKho(int quantity, DateTime? now) void
            +TruNguocTonDaHoan(int quantity, DateTime? now) void
            +MarkExpired(DateTime ngayThamChieu, DateTime? now) void
            +XuatHuyTonKho(int soLuongXuatHuy, DateTime? now) void
            +DieuChinhSoLuongTon(int soLuongThucTe, DateTime? now) void
        }

        class PhieuNhap {
            -List~ChiTietPhieuNhap~ _items
            +int IdNhaCungCap
            +decimal SoTienGiam
            +decimal PhanTramVat
            +decimal SoTienVat
            +decimal SoTienDaThanhToan
            +decimal TongTienNhap
            +decimal SoTienTangCongNo
            +string MaPhieuNhap
            +IReadOnlyList~ChiTietPhieuNhap~ Items
            +string MaLoaiChungTu
            +CapNhatDieuKhoanTaiChinh(decimal soTienGiam, decimal phanTramVat, decimal soTienDaThanhToan, DateTime? now) void
            +DoiNhaCungCap(int idNhaCungCap, DateTime? thoiDiemHienTai) void
            +ThemDongChiTiet(int idThuoc, string soLo, DateTime ngaySanXuat, DateTime hanSuDung, int soLuong, decimal giaNhapDonVi, DateTime? thoiDiemHienTai) ChiTietPhieuNhap
            +CapNhatDongChiTiet(int idThuoc, string soLoCu, string soLoMoi, DateTime ngaySanXuat, DateTime hanSuDung, int soLuong, decimal giaNhapDonVi, DateTime? thoiDiemHienTai) void
            +XoaDongChiTiet(int idThuoc, string soLo, DateTime? thoiDiemHienTai) void
            +Approve(DateTime? now) IReadOnlyList~LoThuoc~
            +Cancel(bool coLoDaSuDung, string? reason, DateTime? now) void
            +TinhTamTinh() decimal
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuNhap {
            +int IdPhieuNhap
            +int IdThuoc
            +string BatchNumber
            +DateTime ManufactureDate
            +DateTime HanSuDung
            +int SoLuong
            +decimal GiaNhapDonVi
            +decimal ThanhTien
            +KiemTraHanSuDungKhiNhap(DateTime ngayNhap) void
            +CapNhatDong(string soLo, DateTime ngaySanXuat, DateTime hanSuDung, int quantity, decimal giaNhapDonVi, DateTime? now) void
        }

        class PhieuXuatHuy {
            -List~ChiTietPhieuXuatHuy~ _items
            +string MaPhieuXuatHuy
            +bool TuPhieuDoiTraHangLoi
            +string LyDoXuatHuy
            +LoaiXuatHuy LoaiXuatHuy
            +int? IdNguoiDuyet
            +DateTime? ApprovedAt
            +IReadOnlyList~ChiTietPhieuXuatHuy~ Items
            +string MaLoaiChungTu
            +CapNhatLyDo(string lyDoXuatHuy, DateTime? now) void
            +CapNhatLoaiXuatHuy(LoaiXuatHuy disposalType, DateTime? now) void
            +ThemDongChiTiet(int idLoThuoc, int soLuongXuatHuy, decimal giaVonLichSu, DateTime? now) ChiTietPhieuXuatHuy
            +CapNhatDongChiTiet(int idLoThuoc, int soLuongXuatHuy, DateTime? now) void
            +XoaDongChiTiet(int idLoThuoc, DateTime? now) void
            +DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai) void
            +Cancel(string? reason, DateTime? now) void
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuXuatHuy {
            +int IdPhieuXuatHuy
            +int BatchId
            +int SoLuongXuatHuy
            +decimal GiaVonLichSu
            +decimal LossAmount
            +CapNhatSoLuong(int soLuongXuatHuy, DateTime? now) void
        }

        class PhieuThanhToanCongNo {
            +string MaPhieuThanhToan
            +DateTime NgayThanhToan
            +int IdNhaCungCap
            +decimal SoTienThanhToan
            +PhuongThucThanhToan PhuongThucThanhToan
            +string? SoChungTuThamChieu
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +string MaLoaiChungTu
            +Complete(decimal congNoHienTai, DateTime? now) void
            +Cancel(VaiTroNguoiDung vaiTroThucHien, int idNguoiThucHien, DateTime thoiDiemHuy, string reason, int? soGioHuyToiDa) void
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class BoPhanBoFefo {
            +PhanBo(int idThuoc, int soLuongYeuCau, DateTime ngayBan, IEnumerable~LoThuoc~ danhSachLoUngVien, DateTime? thoiDiemHienTai, string chienLuocXuatKho, int soNgayKhoaCanHan) IReadOnlyList~KetQuaPhanBoLo~
        }

        class DichVuKho {
            -IKhoThuoc _khoThuoc
            -IKhoLoThuoc _khoLoThuoc
            -BoPhanBoFefo _fefoAllocator
            -ITrucSuKienNhaThuoc _trucSuKien
            -IKhoPhieuXuatHuy? _khoPhieuXuatHuy
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            -IKhoQuyDoiDonViThuoc? _khoQuyDoiDonVi
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ items, IDonViCongViec uow) void
            +TruTonLoCuThe(IReadOnlyList~YeuCauTruTonLo~ items, DateTime ngayThamChieu, IDonViCongViec uow) void
            +GhiNhanHangLoiChoXuatHuy(string returnMaChungTu, IReadOnlyList~YeuCauHoanTonLo~ danhSachHangLoi, int idNguoiThucHien, DateTime ngayDoiTra, IDonViCongViec uow) void
            +LayThongTinThuoc(int idThuoc) ThongTinTomTatThuocDto?
            +TimKiemThuocKhaDung(string? keyword) IReadOnlyList~ThongTinTomTatThuocDto~
            +LayQuyDoiDonViThuoc(int idThuoc) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class DichVuNhapHang {
            -IKhoPhieuNhap _khoPhieuNhap
            -IKhoLoThuoc _khoLoThuoc
            -IKhoNhaCungCap _khoNhaCungCap
            -IKhoThuoc _khoThuoc
            -IDonViCongViec _uow
            -INguoiDungHienTai _nguoiDungHienTai
            -ITrucSuKienNhaThuoc _trucSuKien
            +LayDanhSachPhieuNhap(DateTime? tuNgay, DateTime? denNgay, TrangThaiChungTu? status) IReadOnlyList~PhieuNhap~
            +LayPhieuNhapTheoId(int idPhieuNhap) PhieuNhap?
            +TaoPhieuNhapTam(PhieuNhap phieuNhap) int
            +CapNhatPhieuNhapTam(PhieuNhap phieuNhap) void
            +DuyetPhieuNhap(int idPhieuNhap, DateTime? thoiDiemHienTai) IReadOnlyList~LoThuoc~
            +HuyPhieuNhap(int idPhieuNhap, string? lyDo, DateTime? thoiDiemHienTai) void
        }

        class DichVuXuatHuyKho {
            -IKhoPhieuXuatHuy _khoPhieuXuatHuy
            -IKhoLoThuoc _khoLoThuoc
            -IKhoThuoc _khoThuoc
            -IDonViCongViec _uow
            -INguoiDungHienTai _nguoiDungHienTai
            -ITrucSuKienNhaThuoc _trucSuKien
            +LayDanhSachPhieuXuatHuy(DateTime? tuNgay, DateTime? denNgay, TrangThaiChungTu? status) IReadOnlyList~PhieuXuatHuy~
            +LayPhieuXuatHuyTheoId(int idPhieuXuatHuy) PhieuXuatHuy?
            +TaoPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy) int
            +CapNhatPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy) void
            +HuyPhieuXuatHuyTam(int idPhieuXuatHuy, string? lyDo, DateTime? thoiDiemHienTai) void
            +DuyetPhieuXuatHuy(int idPhieuXuatHuy, DateTime? thoiDiemHienTai) void
        }

        class DichVuThanhToanCongNo {
            -IKhoPhieuThanhToanCongNo _khoPhieuThanhToanCongNo
            -IKhoNhaCungCap _khoNhaCungCap
            -IDonViCongViec _uow
            -INguoiDungHienTai _nguoiDungHienTai
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +LayDanhSachPhieuThanhToan(DateTime? tuNgay, DateTime? denNgay, int? idNhaCungCap) IReadOnlyList~PhieuThanhToanCongNo~
            +LayTheoId(int paymentId) PhieuThanhToanCongNo?
            +ThanhToanCongNoNcc(string maPhieuThanhToan, int idNhaCungCap, decimal soTienThanhToan, PhuongThucThanhToan phuongThucThanhToan, string? soChungTuThamChieu, string? notes, DateTime? ngayThanhToan) PhieuThanhToanCongNo
            +CancelPayment(int paymentId, string reason, DateTime? thoiDiemHuy) PhieuThanhToanCongNo
        }

        class BoKiemToanChungTu {
            +TaoTomTatKiemToan(IEnumerable~ChungTuCoSo~ cacChungTu) BaoCaoKiemToanChungTu
        }

        class NhaMayXuatBaoCaoFactory {
            -Dictionary _registry
            +DangKy(IBoXuatBaoCao exporter) void
            +Create(string maDinhDang) IBoXuatBaoCao
            +Supports(string maDinhDang) bool
            +LayCacDinhDangHoTro() IReadOnlyList~TuyChonDinhDangBaoCao~
        }

        class QuanSatTonThapObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -Dictionary _danhSachCanhBao
            -bool _subscribed
            +Attach() void
            +Detach() void
            +LayDanhSachCanhBao() IReadOnlyList~MucCanhBaoKho~
            +Handle(SuKienTonKhoThayDoi suKienMien) void
            +Dispose() void
        }

        class QuanSatCanHanObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -int _soNgayCanhBao
            -Dictionary _danhSachCanhBao
            -bool _subscribed
            +DateTime? LastInvoiceCompletedAt
            +string? LastInvoiceCode
            +Attach() void
            +Detach() void
            +LayDanhSachCanhBao() IReadOnlyList~MucCanhBaoKho~
            +Handle(SuKienTonKhoThayDoi suKienMien) void
            +Handle(SuKienHoaDonHoanTat suKienMien) void
            +Dispose() void
        }
    }

    namespace NhaThuoc_BanHang_TV1 {
        class KhachHang {
            +string MaKhachHang
            +DateTime? DateOfBirth
            +byte? Gender
            +string? CitizenId
            +string? SoTheBhyt
            +string? GhiChuDiUng
            +int LoyaltyPoints
            +HangKhachHang HangKhachHang
            +TinhHang(int points)$ HangKhachHang
            +TinhDiemTuSoTien(decimal soTienDaThanhToan, decimal? soTienTrenMotDiem)$ int
            +TichDiem(decimal soTienDaThanhToan, DateTime? now, decimal? soTienTrenMotDiem) int
            +TruDiem(int points, DateTime? now) int
            +HoanDiem(int points, DateTime? now) int
            +LayHoSoHienThi() string
            +LayTomTatLienHe() string
        }

        class HoaDon {
            -List~ChiTietHoaDon~ _items
            +string MaHoaDon
            +int? IdKhachHang
            +PhuongThucThanhToan PhuongThucThanhToan
            +string MaChienLuocGiamGia
            +decimal Subtotal
            +decimal SoTienGiam
            +decimal TongThanhToan
            +int DiemTichLuyNhanDuoc
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +IReadOnlyList~ChiTietHoaDon~ Items
            +string MaLoaiChungTu
            +ThemDongChiTiet(int idThuoc, int idLoThuoc, int quantity, decimal donGiaBanLichSu, decimal giaVonLichSu, DateTime? now) ChiTietHoaDon
            +XoaDongChiTiet(int idLoThuoc, DateTime? now) void
            +LoadExistingLineItem(ChiTietHoaDon item) void
            +GanKhachHang(int? idKhachHang, DateTime? thoiDiemHienTai) void
            +DoiPhuongThucThanhToan(PhuongThucThanhToan phuongThucThanhToan, DateTime? now) void
            +ApplySoTienGiam(decimal soTienGiam, string maChienLuoc, DateTime? now) void
            +ApDungGiamGia(IChienLuocGiamGiaStrategy chienLuoc, KhachHang? khachHang, DateTime? thoiDiemHienTai) decimal
            +Complete(int diemTichLuyNhanDuoc, DateTime? now) void
            +Cancel(VaiTroNguoiDung vaiTroThucHien, int idNguoiThucHien, DateTime thoiDiemHuy, string reason, int? soGioHuyToiDa) void
            +TinhTongGiaVon() decimal
            +TinhLoiNhuanGop() decimal
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietHoaDon {
            +int IdHoaDon
            +int IdThuoc
            +int BatchId
            +int SoLuong
            +decimal DonGiaBanLichSu
            +decimal GiaVonLichSu
            +decimal ThanhTien
            +decimal TongGiaVon
            +TinhLoiNhuanGop() decimal
            +GanIdHoaDon(int idHoaDon) void
        }

        class PhieuDoiTra {
            -List~ChiTietPhieuDoiTra~ _items
            +string MaPhieuDoiTra
            +int IdHoaDonGoc
            +int? IdKhachHang
            +string LyDo
            +decimal TongTienHoan
            +IReadOnlyList~ChiTietPhieuDoiTra~ Items
            +string MaLoaiChungTu
            +ThemDongChiTiet(int idThuoc, int idLoThuoc, int soLuongTra, decimal donGiaHoanLichSu, bool hoanTonVeKho, DateTime? thoiDiemHienTai) ChiTietPhieuDoiTra
            +LoadExistingLineItem(ChiTietPhieuDoiTra item) void
            +DamBaoTrongThoiHanDoiTra(DateTime ngayLapHoaDonGoc, int? soNgayDoiTraToiDa) void
            +Complete(DateTime? now) void
            +Cancel(VaiTroNguoiDung vaiTroThucHien, DateTime thoiDiemHuy, string reason, int? soGioHuyToiDa) void
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuDoiTra {
            +int IdPhieuDoiTra
            +int IdThuoc
            +int BatchId
            +int SoLuongTra
            +decimal DonGiaHoanLichSu
            +bool RestockToInventory
            +decimal RefundThanhTien
            +GanIdPhieuDoiTra(int returnDocumentId) void
        }

        class KhuyenMai {
            +string MaKhuyenMai
            +string TenChuongTrinh
            +LoaiGiamGiaKhuyenMai LoaiGiamGia
            +decimal GiaTriGiam
            +decimal? MaxSoTienGiam
            +decimal DonHangToiThieu
            +PhamViApDungKhuyenMai ApplicableScope
            +int? IdThuocApDung
            +HangKhachHang? HangKhachHangToiThieu
            +int? GioiHanLuotDung
            +int SoLuotDaDung
            +DateTime NgayBatDau
            +DateTime NgayKetThuc
            +bool DangHoatDong
            +Activate(DateTime? now) void
            +Deactivate(DateTime? now) void
            +HasRemainingUsage() bool
            +DuDieuKienChoKhachHang(KhachHang? khachHang) bool
            +IncrementUsage(DateTime? now) void
            +DecrementUsage(DateTime? now) void
            +IsEffectiveOn(DateTime ngayBan) bool
            +IsEligibleAt(DateTime ngayBan, decimal subtotal) bool
            +CalculateSoTienGiam(DateTime ngayBan, decimal subtotal, decimal? tamTinhKiemTra) decimal
            +LayTomTatGiamGia() string
        }

        class IChienLuocGiamGiaStrategy {
            <<interface>>
            +string Code
            +string TenHienThi
            +bool CanChiTietThuoc
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            +TinhGiamGiaTheoThuoc(HoaDon hoaDon, KhachHang? khachHang, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ banDoThuoc) decimal
        }

        class ChienLuocKhongGiamGiaStrategy {
            +string Code
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
        }

        class ChienLuocGiamTheoHangThanhVienStrategy {
            +string Code
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            -LayTyLeTheoHang(HangKhachHang tier)$ decimal
        }

        class ChienLuocGiamTheoDonLonStrategy {
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +string Code
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
        }

        class ChienLuocGiamTheoKhuyenMaiStrategy {
            +KhuyenMai KhuyenMai
            +string Code
            +string TenHienThi
            +bool CanChiTietThuoc
            +KhuyenMai? KhuyenMaiLienKet
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            +TinhGiamGiaTheoThuoc(HoaDon hoaDon, KhachHang? khachHang, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ banDoThuoc) decimal
            +ExtractMaKhuyenMai(string maChienLuoc)$ string
        }

        class BoChonChienLuocGiamGia {
            -Dictionary _chienLuocTheoMa
            -IReadOnlyList~IChienLuocGiamGiaStrategy~ _orderedStrategies
            -IKhoKhuyenMai? _khoKhuyenMai
            +LayTatCaChienLuoc() IReadOnlyList~IChienLuocGiamGiaStrategy~
            +LayTatCaChienLuocKemKhuyenMai(DateTime? ngayThamChieu) IReadOnlyList~IChienLuocGiamGiaStrategy~
            +ChonChienLuoc(string? code) IChienLuocGiamGiaStrategy
            +ThuChonChienLuoc(string? code, out IChienLuocGiamGiaStrategy? strategy) bool
        }

        class TrucSuKienNhaThuoc {
            -object _syncRoot
            -Dictionary _subscribers
            +Subscribe~TSuKien~(IBoQuanSatSuKien~TSuKien~ observer) void
            +Unsubscribe~TSuKien~(IBoQuanSatSuKien~TSuKien~ observer) void
            +Publish~TSuKien~(TSuKien suKienMien) void
            +LaySoNguoiDangKy~TSuKien~() int
        }

        class QuanSatDashboardObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -Queue~string~ _recentActivities
            -bool _subscribed
            +Attach() void
            +Detach() void
            +Handle(SuKienHoaDonHoanTat suKienMien) void
            +Handle(SuKienHoaDonDaHuy suKienMien) void
            +Handle(SuKienDoiTraHoanTat suKienMien) void
            +Handle(SuKienDoiTraDaHuy suKienMien) void
            +LayBanChup() BanChupChiSoDashboard
            +ResetSessionMetrics() void
            +Dispose() void
        }

        class ThanhToanFacade {
            -IDichVuKho _dichVuKho
            -IDichVuTruyVanKho _dichVuTruyVanKho
            -IKhoHoaDon _khoHoaDon
            -IKhoKhachHang _khoKhachHang
            -BoChonChienLuocGiamGia _boChonChienLuoc
            -IDonViCongViec _uow
            -ITrucSuKienNhaThuoc _trucSuKien
            -INguoiDungHienTai _nguoiDungHienTai
            -IKhoPhieuDoiTra? _khoPhieuDoiTra
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            -IKhoKhuyenMai? _khoKhuyenMai
            +HoanTatBanHang(YeuCauHoanTatBanHang request) KetQuaHoanTatBanHang
            +HuyHoaDon(int idHoaDon, string lyDo, DateTime? thoiDiemHuy) HoaDon
            -ExecuteSaleTransaction(...) HoaDon
            -ThucThiGiaoDichHuy(...) void
        }

        class DichVuDoiTra {
            -IKhoPhieuDoiTra _khoPhieuDoiTra
            -IKhoHoaDon _khoHoaDon
            -IKhoKhachHang _khoKhachHang
            -IDichVuKho _dichVuKho
            -IDichVuTruyVanKho? _dichVuTruyVanKho
            -IDonViCongViec _uow
            -ITrucSuKienNhaThuoc _trucSuKien
            -INguoiDungHienTai _nguoiDungHienTai
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +LayTheoId(int returnDocumentId) PhieuDoiTra?
            +LayCacDongCoTheDoiTra(int idHoaDonGoc) IReadOnlyList~DongHoaDonCoTheDoiTraDto~
            +TaoVaHoanTatDoiTra(YeuCauTaoPhieuDoiTra request) KetQuaDoiTra
            +CancelReturn(int returnDocumentId, string reason, DateTime? thoiDiemHuy) PhieuDoiTra
        }
    }

    namespace NhaThuoc_HaTang {
        class DonViCongViecSql {
            -NhaMayKetNoiSql _nhaMayKetNoi
            -List~Action~ _afterCommitCallbacks
            -SqlConnection? _connection
            -SqlTransaction? _transaction
            +bool DangCoGiaoDich
            +BatDauGiaoDich() void
            +DangKySauCommit(Action callback) void
            +XacNhanGiaoDich() void
            +HoanTacGiaoDich() void
            +Dispose() void
        }

        class BoXuatExcel {
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +string MaDinhDang
            +string TenHienThi
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class BoXuatPdf {
            +string MaDinhDang
            +string TenHienThi
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class BoBamMatKhauPbkdf2 {
            -int _iterations
            +BamMatKhau(string plainPassword) string
            +XacThucMatKhau(string plainPassword, string storedHash) bool
        }
    }

    %% 1. INHERITANCE (Ke thua)
    ThucTheCoSo <|-- ChungTuCoSo
    ThucTheCoSo <|-- DoiTuongNguoiCoSo
    ThucTheCoSo <|-- Thuoc
    ThucTheCoSo <|-- QuyDoiDonViThuoc
    ThucTheCoSo <|-- LoThuoc
    ThucTheCoSo <|-- ChiTietPhieuNhap
    ThucTheCoSo <|-- ChiTietPhieuXuatHuy
    ThucTheCoSo <|-- ChiTietHoaDon
    ThucTheCoSo <|-- ChiTietPhieuDoiTra
    ThucTheCoSo <|-- KhuyenMai

    ChungTuCoSo <|-- PhieuNhap
    ChungTuCoSo <|-- PhieuXuatHuy
    ChungTuCoSo <|-- PhieuThanhToanCongNo
    ChungTuCoSo <|-- HoaDon
    ChungTuCoSo <|-- PhieuDoiTra

    DoiTuongNguoiCoSo <|-- NguoiDung
    DoiTuongNguoiCoSo <|-- NhaCungCap
    DoiTuongNguoiCoSo <|-- KhachHang

    %% 2. REALIZATION (Hien thuc Interface)
    IDichVuKho <|.. DichVuKho
    IDichVuTruyVanKho <|.. DichVuKho
    IChienLuocGiamGiaStrategy <|.. ChienLuocKhongGiamGiaStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoHangThanhVienStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoDonLonStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoKhuyenMaiStrategy
    IBoXuatBaoCao <|.. BoXuatExcel
    IBoXuatBaoCao <|.. BoXuatPdf
    ITrucSuKienNhaThuoc <|.. TrucSuKienNhaThuoc
    IBoQuanSatSuKien <|.. QuanSatTonThapObserver
    IBoQuanSatSuKien <|.. QuanSatCanHanObserver
    IBoQuanSatSuKien <|.. QuanSatDashboardObserver
    IDonViCongViec <|.. DonViCongViecSql
    IBoBamMatKhau <|.. BoBamMatKhauPbkdf2

    %% 3. COMPOSITION (Hop thanh — vong doi chi tiet gan chat chung tu cha)
    PhieuNhap "1" *-- "1..*" ChiTietPhieuNhap : gom dong nhap
    PhieuXuatHuy "1" *-- "1..*" ChiTietPhieuXuatHuy : gom dong huy
    HoaDon "1" *-- "1..*" ChiTietHoaDon : gom dong hoa don
    PhieuDoiTra "1" *-- "1..*" ChiTietPhieuDoiTra : gom dong tra

    %% 4. AGGREGATION (Tap hop — quan ly danh sach doi tuong doc lap)
    BoChonChienLuocGiamGia "1" o-- "*" IChienLuocGiamGiaStrategy : quan ly chien luoc
    NhaMayXuatBaoCaoFactory "1" o-- "*" IBoXuatBaoCao : dang ky bo xuat
    TrucSuKienNhaThuoc "1" o-- "*" IBoQuanSatSuKien : luu danh sach subscriber

    %% 5. ASSOCIATION (Ket hop — tham chieu mien / FK CSDL)
    Thuoc "1" --> "*" LoThuoc : co lo FEFO
    Thuoc "1" --> "*" QuyDoiDonViThuoc : quy doi DVT
    Thuoc "0..1" --> "*" KhuyenMai : muc tieu KM
    LoThuoc "1" --> "*" ChiTietPhieuXuatHuy : xuat huy lo
    NhaCungCap "1" --> "*" PhieuNhap : cung cap
    NhaCungCap "1" --> "*" PhieuThanhToanCongNo : thanh toan no
    KhachHang "0..1" --> "*" HoaDon : mua hang
    HoaDon "1" --> "*" PhieuDoiTra : hoa don goc
    ChienLuocGiamTheoKhuyenMaiStrategy "1" --> "1" KhuyenMai : boc quy tac KM

    %% 6. DEPENDENCY (Phu thuoc — DI qua Interface / tham so phuong thuc)
    ThanhToanFacade ..> IDichVuKho : tru / hoan kho FEFO
    ThanhToanFacade ..> IDichVuTruyVanKho : tra cuu thuoc
    ThanhToanFacade ..> BoChonChienLuocGiamGia : chon Strategy
    ThanhToanFacade ..> IDonViCongViec : ACID transaction
    ThanhToanFacade ..> ITrucSuKienNhaThuoc : phat su kien
    ThanhToanFacade ..> INguoiDungHienTai : kiem tra RBAC
    DichVuDoiTra ..> IDichVuKho : hoan kho / bao loi
    DichVuDoiTra ..> IDonViCongViec : ACID transaction
    DichVuDoiTra ..> ITrucSuKienNhaThuoc : phat su kien
    BoKiemToanChungTu ..> ChungTuCoSo : kiem toan da hinh LSP
    DichVuKho ..> BoPhanBoFefo : phan bo FEFO/FIFO
    DichVuKho ..> ITrucSuKienNhaThuoc : phat SuKienTonKhoThayDoi
    DichVuNhapHang ..> IDonViCongViec : ACID transaction
    DichVuXuatHuyKho ..> IDonViCongViec : ACID transaction
    DichVuThanhToanCongNo ..> IDonViCongViec : ACID transaction
    NguoiDung ..> IBoBamMatKhau : bam & xac thuc
```

---

## 3. Bảng chú thích 6 loại quan hệ chuẩn UML (Tiêu chí `4.1`)

| # | Loại quan hệ UML | Ký hiệu Mermaid | Cặp lớp / interface minh chứng thực tế | Bằng chứng trong mã nguồn / CSDL |
| :-: | :--- | :---: | :--- | :--- |
| **1** | **Kế thừa** (*Inheritance / Generalization*) | `<\|--` | `ThucTheCoSo`, `ChungTuCoSo` → `PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `HoaDon`, `PhieuDoiTra`; `DoiTuongNguoiCoSo` → `NguoiDung`, `NhaCungCap`, `KhachHang` | Hai cây kế thừa trừu tượng dùng chung TV1–TV2 ([`ChungTuCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/ChungTuCoSo.cs), [`DoiTuongNguoiCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/DoiTuongNguoiCoSo.cs)) |
| **2** | **Hiện thực** (*Realization*) | `<\|..` | `IDichVuKho`/`IDichVuTruyVanKho` ← `DichVuKho`; `IChienLuocGiamGiaStrategy` ← 4 lớp giảm giá; `IBoXuatBaoCao` ← `BoXuatExcel`/`BoXuatPdf`; `ITrucSuKienNhaThuoc` ← `TrucSuKienNhaThuoc`; `IBoQuanSatSuKien` ← 3 Observer; `IDonViCongViec` ← `DonViCongViecSql`; `IBoBamMatKhau` ← `BoBamMatKhauPbkdf2` | Đảm bảo DIP — lõi nghiệp vụ chỉ phụ thuộc Abstraction trong `NhaThuoc.DungChung` |
| **3** | **Hợp thành** (*Composition*) | `*--` | `PhieuNhap *-- ChiTietPhieuNhap`; `PhieuXuatHuy *-- ChiTietPhieuXuatHuy`; `HoaDon *-- ChiTietHoaDon`; `PhieuDoiTra *-- ChiTietPhieuDoiTra` | Danh sách `_items` `private readonly List<T>` khởi tạo nội bộ trong chứng từ cha, expose qua `IReadOnlyList<T>`, dòng chi tiết không tồn tại độc lập ngoài chứng từ |
| **4** | **Tập hợp** (*Aggregation*) | `o--` | `BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy`; `NhaMayXuatBaoCaoFactory o-- IBoXuatBaoCao`; `TrucSuKienNhaThuoc o-- IBoQuanSatSuKien` | Các Strategy / Exporter / Observer được khởi tạo độc lập tại [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs) rồi đăng ký vào tập hợp qua Constructor / `Subscribe()` |
| **5** | **Kết hợp** (*Association*) | `-->` | `Thuoc --> LoThuoc`; `Thuoc --> QuyDoiDonViThuoc`; `Thuoc --> KhuyenMai`; `NhaCungCap --> PhieuNhap`; `NhaCungCap --> PhieuThanhToanCongNo`; `KhachHang --> HoaDon`; `HoaDon --> PhieuDoiTra`; `LoThuoc --> ChiTietPhieuXuatHuy`; `ChienLuocGiamTheoKhuyenMaiStrategy --> KhuyenMai` | Tương ứng khóa ngoại thực tế trong [`01_TaoLuocDo_3NF.sql`](../../Database/01_TaoLuocDo_3NF.sql) & [`03_BoSungQuyDoiDonViVaDinhMuc.sql`](../../Database/03_BoSungQuyDoiDonViVaDinhMuc.sql) |
| **6** | **Phụ thuộc** (*Dependency*) | `..>` | `ThanhToanFacade ..> IDichVuKho`, `IDichVuTruyVanKho`, `BoChonChienLuocGiamGia`, `IDonViCongViec`, `ITrucSuKienNhaThuoc`, `INguoiDungHienTai`; `DichVuDoiTra ..> IDichVuKho`; `BoKiemToanChungTu ..> ChungTuCoSo`; `DichVuKho ..> BoPhanBoFefo`; `NguoiDung ..> IBoBamMatKhau` | Constructor Injection (100% Interface ở biên TV1↔TV2) và tham số phương thức (`BoKiemToanChungTu.TaoTomTatKiemToan(IEnumerable<ChungTuCoSo>)`, `NguoiDung.XacThucMatKhau(..., IBoBamMatKhau)`) |

---

## 4. Phân định sở hữu & Kiểm chứng OOP / SOLID / LSP (Tiêu chí `4.4`, `4.5`)

| Nhóm sở hữu | Lớp / Interface | Vai trò & Bất biến đóng gói (*Encapsulation*) | Tệp nguồn |
| :---: | :--- | :--- | :--- |
| **`[Shared]`** | `ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo` | Khung trừu tượng dùng chung TV1–TV2; `protected set`, `DamBaoTrangThai(...)` State Guard | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung` | Miền chung: validate giá > 0, hệ số quy đổi ≥ 1, hash mật khẩu (`[JsonIgnore]`), khóa/mở khóa tài khoản | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `IDichVuKho`, `IDichVuTruyVanKho`, `IDonViCongViec`, `ITrucSuKienNhaThuoc`, `IBoQuanSatSuKien`, `IBoXuatBaoCao`, `IBoBamMatKhau`, `INguoiDungHienTai` | Hợp đồng ISP nhỏ gọn & ranh giới DIP giữa TV1, TV2, Infrastructure và WebApi | `src/NhaThuoc.DungChung/HopDong/`, `BaoMat/` |
| **`[TV2]`** | `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietPhieuXuatHuy`, `PhieuThanhToanCongNo` | Nghiệp vụ kho, lô FEFO, nhập/xuất hủy, công nợ NCC (0 public setter, `IReadOnlyList<T>` cho `_items`) | `src/NhaThuoc.KhoThuoc/MienNghiepVu/` |
| **`[TV2]`** | `BoPhanBoFefo`, `DichVuKho`, `DichVuNhapHang`, `DichVuXuatHuyKho`, `DichVuThanhToanCongNo`, `BoKiemToanChungTu` | Phân bổ FEFO/FIFO, giao dịch nhập/hủy/trả nợ ACID, kiểm toán đa hình chứng từ xuyên phân hệ | `src/NhaThuoc.KhoThuoc/DichVu/` |
| **`[TV2]`** | `NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver` | Factory Method xuất báo cáo + Observer cảnh báo tồn thấp / cận hạn | `src/NhaThuoc.KhoThuoc/MauThietKe/` |
| **`[TV1]`** | `KhachHang`, `HoaDon`, `ChiTietHoaDon`, `PhieuDoiTra`, `ChiTietPhieuDoiTra`, `KhuyenMai` | Tích điểm & hạng thành viên, hóa đơn snapshot giá lịch sử (BR08), hủy ≤ 24h (BR09), đổi trả (BR15), khuyến mãi (BR14) | `src/NhaThuoc.BanHang/MienNghiepVu/` |
| **`[TV1]`** | `IChienLuocGiamGiaStrategy`, `ChienLuocKhongGiamGiaStrategy`, `ChienLuocGiamTheoHangThanhVienStrategy`, `ChienLuocGiamTheoDonLonStrategy`, `ChienLuocGiamTheoKhuyenMaiStrategy`, `BoChonChienLuocGiamGia` | Strategy Pattern tính giảm giá động tại Runtime (không `if/else` cứng) | `src/NhaThuoc.BanHang/MauThietKe/` |
| **`[TV1]`** | `TrucSuKienNhaThuoc`, `QuanSatDashboardObserver`, `ThanhToanFacade`, `DichVuDoiTra` | Event Bus nội bộ, Observer KPI doanh thu, Facade điều phối bán/hủy & đổi/trả liên phân hệ qua `IDichVuKho` | `src/NhaThuoc.BanHang/MauThietKe/`, `DichVu/` |
| **`[Infrastructure]`** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` | Cài đặt chi tiết SQL Server ACID Transaction, ClosedXML, QuestPDF Unicode, PBKDF2-SHA256 | `src/NhaThuoc.HaTang/` |

### Chứng minh Cross-Module LSP (`4.4`)
1. **Cây #1 — `ChungTuCoSo`:** [`BoKiemToanChungTu`](../../src/NhaThuoc.KhoThuoc/DichVu/BoKiemToanChungTu.cs) (thuộc **TV2**) nhận `IEnumerable<ChungTuCoSo>` và gọi đa hình `KiemTraBatBienNghiepVu()`, `LayTomTatSoCai()`, `TinhTongTien()` trên cả chứng từ **TV2** (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`) lẫn chứng từ **TV1** (`HoaDon`, `PhieuDoiTra`) mà **không có bất kỳ `is`/`as`/cast nào**.
2. **Cây #2 — `DoiTuongNguoiCoSo`:** `NguoiDung` (**Shared**), `NhaCungCap` (**TV2**) và `KhachHang` (**TV1**) đều thay thế được cho `DoiTuongNguoiCoSo` qua `LayHoSoHienThi()` và `LayTomTatLienHe()` với validation SĐT/Email thống nhất.

---

## 5. Ánh xạ 4 mẫu GoF & 2 điểm mở Live OCP (Tiêu chí `4.6`)

| Mẫu GoF | Nhóm GoF | Vai trò / Lớp thực tế | Chủ sở hữu & Cầu nối | Điểm mở Live OCP (0 sửa lớp cũ) |
| :--- | :--- | :--- | :---: | :--- |
| **Factory Method** | *Creational* | `NhaMayXuatBaoCaoFactory` → `IBoXuatBaoCao` (`BoXuatExcel`, `BoXuatPdf`) | `[TV2]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: `CsvReportExporter`) |
| **Strategy** | *Behavioral* | `BoChonChienLuocGiamGia` → `IChienLuocGiamGiaStrategy` (`ChienLuocKhongGiamGia`, `GiamTheoHangThanhVien`, `GiamTheoDonLon`, `GiamTheoKhuyenMai`) | `[TV1]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: `HolidayDiscountStrategy`) |
| **Observer** | *Behavioral* | `ITrucSuKienNhaThuoc` (`TrucSuKienNhaThuoc`) → `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver` | **Cầu nối `TV1 ↔ TV2`** | Tạo Observer mới cài đặt `IBoQuanSatSuKien<TSuKien>` và `Subscribe()` |
| **Facade** | *Structural* | `ThanhToanFacade` điều phối `IDichVuKho` (TV2) + `BoChonChienLuocGiamGia` + `IKhoHoaDon` + `IKhoKhachHang` + `IDonViCongViec` + `ITrucSuKienNhaThuoc` | **Cầu nối `TV1 → TV2`** | Thay đổi cài đặt `IDichVuKho` / `IChienLuocGiamGiaStrategy` không sửa Facade |

> **Lưu ý kiểm toán ngược (`B → A`):** Các phương thức dài nhiều tham số (như `CapNhatThongTin`, `CapNhatHoSo`, `ExecuteSaleTransaction`) được hiển thị đúng tên và tham số cốt lõi trên sơ đồ; khi kiểm toán chi tiết từng tham số tùy chọn (`optional = null`), đối chiếu trực tiếp tệp `.cs` tương ứng ở bảng Mục 4.
