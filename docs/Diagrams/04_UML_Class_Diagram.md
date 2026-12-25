# Sơ đồ Lớp UML Tổng thể (UML Class Diagram — 52 Lớp & Interface Thực chất)

> Đồng bộ **1–1 tuyệt đối** với mã nguồn C# và Composition Root [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs).  
> Đáp ứng tiêu chí **`4.1`**, **`4.4`**, **`4.5`**, **`4.6`** của [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md).

## 1. Thống kê tổng quan & Quy tắc đếm lớp thực chất

| Phân hệ / Tầng | Số lớp / interface | Phạm vi thực chất |
| :--- | :---: | :--- |
| **`NhaThuoc.DungChung`** (`[Shared]`) | **15** | 3 abstract base classes (`ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo`), 3 Domain Entities dùng chung (`Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung`), 9 Interfaces hợp đồng/bảo mật (gồm `IDangKySauCommit`) |
| **`NhaThuoc.KhoThuoc`** (`[TV2]`) | **16** | 7 Domain Entities, 5 Services (`BoPhanBoFefo`, `DichVuKho`, `DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc`), 1 Engine đa hình (`BoKiemToanChungTu`), 3 lớp Pattern (`NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver`) |
| **`NhaThuoc.BanHang`** (`[TV1]`) | **17** | 6 Domain Entities, 1 Interface + 4 Strategy classes (`KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`), 1 Resolver, 2 lớp Observer/EventBus, 1 Builder (`BoTaoChuoiVietQrBuilder`), 1 Facade (`ThanhToanFacade`), 1 Service (`DichVuDoiTra`) |
| **`NhaThuoc.HaTang`** (`[Infrastructure]`) | **4** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` (chứng minh DIP & Realization) |
| **Tổng cộng** | **52** | **100% lớp/interface có hành vi/bất biến/hợp đồng thực chất** (KHÔNG tính DTO rỗng, Enum ≤ 2 giá trị, `Program.cs` hay tệp sinh tự động) |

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
            #ThucTheCoSo(int id, DateTime? ngayTao, DateTime? ngayCapNhat)
            +GanId(int id) void
            +DanhDauCapNhat(DateTime? thoiDiemHienTai) void
            +Equals(object? obj) bool
            +GetHashCode() int
        }

        class ChungTuCoSo {
            <<abstract>>
            +string MaChungTu
            +DateTime NgayLap
            +int IdNguoiLap
            +TrangThaiChungTu TrangThai
            +string? GhiChu
            +string MaLoaiChungTu*
            #DamBaoTrangThai(TrangThaiChungTu trangThaiMongDoi, string tenHanhDong) void
            +CapNhatGhiChu(string? ghiChu, DateTime? thoiDiemHienTai) void
            +TinhTongTien()* decimal
            +KiemTraBatBienNghiepVu()* void
            +LayTomTatSoCai()* TomTatSoCaiChungTu
        }

        class DoiTuongNguoiCoSo {
            <<abstract>>
            +string MaDoiTuong
            +string HoTen
            +string? SoDienThoai
            +string? Email
            +string? DiaChi
            +bool DangHoatDong
            +CapNhatThongTinLienHe(string hoTen, string? soDienThoai, string? email, string? diaChi, DateTime? thoiDiemHienTai) void
            +VoHieuHoa(DateTime? thoiDiemHienTai) void
            +KichHoat(DateTime? thoiDiemHienTai) void
            +LayHoSoHienThi()* string
            +LayTomTatLienHe() string
        }

        class Thuoc {
            +string MaThuoc
            +string? MaVach
            +string TenThuoc
            +string HoatChat
            +string DonViTinh
            +decimal GiaNiemYet
            +int DinhMucTonToiThieu
            +int? DinhMucTonToiDa
            +string DieuKienBaoQuan
            +bool DuocPhepDoiTra
            +bool DangHoatDong
            +string? SoDangKy
            +string? DangBaoChe
            +string? HamLuong
            +string? NhaSanXuat
            +bool LaThuocKeDon
            +string? ViTriLuuTru
            +CapNhatThongTin(string tenThuoc, string hoatChat, string donViTinh, DateTime? thoiDiemHienTai) void
            +DoiGiaNiemYet(decimal giaMoi, DateTime? thoiDiemHienTai) void
            +CapNhatDinhMucTonToiThieu(int dinhMucMoi, DateTime? thoiDiemHienTai) void
            +CapNhatDinhMucTonToiDa(int? dinhMucToiDaMoi, DateTime? thoiDiemHienTai) void
            +VoHieuHoa(DateTime? thoiDiemHienTai) void
            +KichHoat(DateTime? thoiDiemHienTai) void
        }

        class QuyDoiDonViThuoc {
            +int IdThuoc
            +string TenDonVi
            +int HeSoQuyDoi
            +decimal GiaBan
            +bool LaDonViCoSo
            +int ThuTuHienThi
        }

        class NguoiDung {
            +string MaNguoiDung
            +string TenDangNhap
            +string MatKhauBam
            +VaiTroNguoiDung VaiTro
            +string? BangCap
            +string? SoBangCap
            +string? NoiCapBangCap
            +DateTime? NgayCapBangCap
            +string? DuongDanAnhBangCap
            +TaoVoiMatKhauThuan(string maNguoiDung, string tenDangNhap, string matKhauThuan, string hoTen, VaiTroNguoiDung vaiTro, IBoBamMatKhau boBamMatKhau)$ NguoiDung
            +CapNhatBangCap(string? bangCap, string? soBangCap, string? noiCapBangCap, DateTime? ngayCapBangCap, string? duongDanAnhBangCap, DateTime? thoiDiemHienTai) void
            +CapNhatAnhBangCap(string? duongDanAnhBangCap, DateTime? thoiDiemHienTai) void
            +XacThucMatKhau(string matKhauThuan, IBoBamMatKhau boBamMatKhau) bool
            +DamBaoTaiKhoanHoatDong() void
            +DoiMatKhau(string matKhauHienTai, string matKhauMoi, IBoBamMatKhau boBamMatKhau, DateTime? thoiDiemHienTai) void
            +DatLaiMatKhau(string matKhauMoi, IBoBamMatKhau boBamMatKhau, DateTime? thoiDiemHienTai) void
            +KhoaTaiKhoan(DateTime? thoiDiemHienTai) void
            +MoKhoaTaiKhoan(DateTime? thoiDiemHienTai) void
            +DoiVaiTro(VaiTroNguoiDung vaiTroMoi, DateTime? thoiDiemHienTai) void
            +CoVaiTro(VaiTroNguoiDung vaiTro) bool
            +CoBatKyVaiTroNao(VaiTroNguoiDung[] cacVaiTro) bool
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

        class IDangKySauCommit {
            <<interface>>
            +DangKySauCommit(Action hanhDong) void
        }

        class IDichVuKho {
            <<interface>>
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec) IReadOnlyList~KetQuaPhanBoLo~
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec, bool boQuaKhoaCanHan) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ danhSachLo, IDonViCongViec donViCongViec) void
            +TruTonLoCuThe(IReadOnlyList~YeuCauTruTonLo~ danhSachLo, DateTime ngayThamChieu, IDonViCongViec donViCongViec) void
            +GhiNhanHangLoiChoXuatHuy(string maPhieuDoiTra, IReadOnlyList~YeuCauHoanTonLo~ danhSachHangLoi, int idNguoiThucHien, DateTime ngayDoiTra, IDonViCongViec donViCongViec) void
        }

        class IDichVuTruyVanKho {
            <<interface>>
            +LayThongTinThuoc(int idThuoc) ThongTinTomTatThuocDto?
            +TimKiemThuocKhaDung(string? tuKhoa) IReadOnlyList~ThongTinTomTatThuocDto~
            +LayQuyDoiDonViThuoc(int idThuoc) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class ITrucSuKienNhaThuoc {
            <<interface>>
            +DangKy~TSuKien~(IBoQuanSatSuKien~TSuKien~ boQuanSat) void
            +HuyDangKy~TSuKien~(IBoQuanSatSuKien~TSuKien~ boQuanSat) void
            +PhatSuKien~TSuKien~(TSuKien suKienMien) void
        }

        class IBoQuanSatSuKien {
            <<interface>>
            +XuLy(TSuKien suKienMien) void
        }

        class IBoXuatBaoCao {
            <<interface>>
            +string MaDinhDang
            +string TenHienThi
            +string PhanMoRongTep
            +XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat) void
        }

        class IBoBamMatKhau {
            <<interface>>
            +BamMatKhau(string matKhauThuan) string
            +XacThucMatKhau(string matKhauThuan, string chuoiBamLuuTru) bool
        }

        class INguoiDungHienTai {
            <<interface>>
            +int? IdNguoiDung
            +string? TenDangNhap
            +string? HoTen
            +VaiTroNguoiDung? VaiTro
            +bool DaDangNhap
            +DatNguoiDungHienTai(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro) void
            +XoaPhien() void
        }
    }

    namespace NhaThuoc_KhoThuoc_TV2 {
        class NhaCungCap {
            +string MaNhaCungCap
            +string TenNhaCungCap
            +string? MaSoThue
            +string? NguoiLienHe
            +int HanThanhToanNgay
            +decimal CongNoHienTai
            +CapNhatHoSo(string tenNhaCungCap, string? maSoThue, string? soDienThoai, string? email, string? diaChi, string? nguoiLienHe, int hanThanhToanNgay, DateTime? thoiDiemHienTai) void
            +TangCongNo(decimal soTien, DateTime? thoiDiemHienTai) void
            +GiamCongNo(decimal soTien, DateTime? thoiDiemHienTai) void
            +LayHoSoHienThi() string
            +LayTomTatLienHe() string
        }

        class LoThuoc {
            +int IdThuoc
            +int IdPhieuNhap
            +string SoLo
            +DateTime NgaySanXuat
            +DateTime HanSuDung
            +int SoLuongNhapBanDau
            +int SoLuongTon
            +decimal GiaVonLichSu
            +TrangThaiLoThuoc TrangThai
            +DaHetHanTai(DateTime ngayThamChieu) bool
            +CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao) bool
            +DuocPhepBanTai(DateTime ngayBan) bool
            +CoTheHuyPhieuNhap() bool
            +TinhGiaTriTonConLai() decimal
            +TruTonKho(int soLuong, DateTime ngayBan, DateTime? thoiDiemHienTai) void
            +HoanTonKho(int soLuong, DateTime? thoiDiemHienTai) void
            +TruNguocTonDaHoan(int soLuong, DateTime? thoiDiemHienTai) void
            +DanhDauHetHan(DateTime ngayThamChieu, DateTime? thoiDiemHienTai) void
            +XuatHuyTonKho(int soLuongXuatHuy, DateTime? thoiDiemHienTai) void
            +DieuChinhSoLuongTon(int soLuongThucTe, DateTime? thoiDiemHienTai) void
            ~DanhDauHuyDoPhieuNhap(DateTime? thoiDiemHienTai) void
        }

        class PhieuNhap {
            -List~ChiTietPhieuNhap~ _danhSachChiTiet
            +int IdNhaCungCap
            +decimal SoTienChietKhau
            +decimal PhanTramVat
            +decimal SoTienVat
            +decimal SoTienDaThanhToan
            +decimal TongTienNhap
            +decimal SoTienTangCongNo
            +string MaPhieuNhap
            +IReadOnlyList~ChiTietPhieuNhap~ DanhSachChiTiet
            +string MaLoaiChungTu
            +CapNhatDieuKhoanTaiChinh(decimal soTienChietKhau, decimal phanTramVat, decimal soTienDaThanhToan, DateTime? thoiDiemHienTai) void
            +DoiNhaCungCap(int idNhaCungCap, DateTime? thoiDiemHienTai) void
            +ThemDongChiTiet(int idThuoc, string soLo, DateTime ngaySanXuat, DateTime hanSuDung, int soLuong, decimal donGiaNhap, DateTime? thoiDiemHienTai) ChiTietPhieuNhap
            +ThemDongChiTietTaiTao(ChiTietPhieuNhap dongChiTiet) void
            +CapNhatDongChiTiet(int idThuoc, string soLoHienTai, string soLoMoi, DateTime ngaySanXuat, DateTime hanSuDung, int soLuong, decimal donGiaNhap, DateTime? thoiDiemHienTai) void
            +XoaDongChiTiet(int idThuoc, string soLo, DateTime? thoiDiemHienTai) void
            +DuyetPhieu(DateTime? thoiDiemHienTai) IReadOnlyList~LoThuoc~
            +HuyPhieu(bool coLoDaSuDung, string? lyDo, DateTime? thoiDiemHienTai) void
            +TinhTamTinh() decimal
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuNhap {
            +int SoNgayHanDungToiThieuKhiNhap$
            +int IdPhieuNhap
            +int IdThuoc
            +string SoLo
            +DateTime NgaySanXuat
            +DateTime HanSuDung
            +int SoLuong
            +decimal DonGiaNhap
            +decimal ThanhTien
            +KiemTraHanDungKhiNhap(DateTime ngayNhap) void
            +CapNhatDong(string soLo, DateTime ngaySanXuat, DateTime hanSuDung, int soLuong, decimal donGiaNhap, DateTime? thoiDiemHienTai) void
            ~GanIdPhieuNhap(int idPhieuNhap) void
        }

        class PhieuXuatHuy {
            -List~ChiTietPhieuXuatHuy~ _danhSachChiTiet
            +string MaPhieuXuatHuy
            +bool TuPhieuDoiTraHangLoi
            +string LyDoXuatHuy
            +LoaiXuatHuy LoaiXuatHuy
            +int? IdNguoiDuyet
            +DateTime? ThoiDiemDuyet
            +IReadOnlyList~ChiTietPhieuXuatHuy~ DanhSachChiTiet
            +string MaLoaiChungTu
            +CapNhatLyDo(string lyDoXuatHuy, DateTime? thoiDiemHienTai) void
            +CapNhatLoaiXuatHuy(LoaiXuatHuy loaiXuatHuy, DateTime? thoiDiemHienTai) void
            +ThemDongChiTiet(int idLoThuoc, int soLuongXuatHuy, decimal giaVonLichSu, DateTime? thoiDiemHienTai) ChiTietPhieuXuatHuy
            +ThemDongChiTietTaiTao(ChiTietPhieuXuatHuy dongChiTiet) void
            +CapNhatDongChiTiet(int idLoThuoc, int soLuongXuatHuy, DateTime? thoiDiemHienTai) void
            +XoaDongChiTiet(int idLoThuoc, DateTime? thoiDiemHienTai) void
            +DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai) void
            +HuyPhieu(string? lyDo, DateTime? thoiDiemHienTai) void
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuXuatHuy {
            +int IdPhieuXuatHuy
            +int IdLoThuoc
            +int SoLuongXuatHuy
            +decimal GiaVonLichSu
            +decimal GiaTriThietHai
            +CapNhatSoLuong(int soLuongXuatHuy, DateTime? thoiDiemHienTai) void
            ~GanIdPhieuXuatHuy(int idPhieuXuatHuy) void
        }

        class PhieuThanhToanCongNo {
            +string MaPhieuThanhToan
            +DateTime NgayThanhToan
            +int IdNhaCungCap
            +decimal SoTienThanhToan
            +PhuongThucThanhToan PhuongThucThanhToan
            +string? SoChungTuThamChieu
            +string? LyDoHuy
            +int? IdNguoiHuy
            +DateTime? ThoiDiemHuy
            +string MaLoaiChungTu
            +HoanTat(decimal congNoNccHienTai, DateTime? thoiDiemHienTai) void
            +HuyPhieu(VaiTroNguoiDung vaiTroThucHien, int idNguoiThucHien, DateTime thoiDiemHuy, string lyDo, int? soGioChoPhepHuyToiDa) void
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
            -BoPhanBoFefo _boPhanBoFefo
            -ITrucSuKienNhaThuoc _trucSuKien
            -IKhoPhieuXuatHuy? _khoPhieuXuatHuy
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            -IKhoQuyDoiDonViThuoc? _khoQuyDoiDonVi
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec) IReadOnlyList~KetQuaPhanBoLo~
            +PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec, bool boQuaKhoaCanHan) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ danhSachLo, IDonViCongViec donViCongViec) void
            +TruTonLoCuThe(IReadOnlyList~YeuCauTruTonLo~ danhSachLo, DateTime ngayThamChieu, IDonViCongViec donViCongViec) void
            +GhiNhanHangLoiChoXuatHuy(string maPhieuDoiTra, IReadOnlyList~YeuCauHoanTonLo~ danhSachHangLoi, int idNguoiThucHien, DateTime ngayDoiTra, IDonViCongViec donViCongViec) void
            +LayThongTinThuoc(int idThuoc) ThongTinTomTatThuocDto?
            +TimKiemThuocKhaDung(string? tuKhoa) IReadOnlyList~ThongTinTomTatThuocDto~
            +LayQuyDoiDonViThuoc(int idThuoc) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class DichVuNhapKho {
            -IKhoPhieuNhap _khoPhieuNhap
            -IKhoLoThuoc _khoLoThuoc
            -IKhoNhaCungCap _khoNhaCungCap
            -IKhoThuoc _khoThuoc
            -IDonViCongViec _donViCongViec
            -INguoiDungHienTai _nguoiDungHienTai
            -ITrucSuKienNhaThuoc _trucSuKien
            +LayDanhSachPhieuNhap(DateTime? tuNgay, DateTime? denNgay, int? idNhaCungCap, TrangThaiChungTu? trangThai) IReadOnlyList~PhieuNhap~
            +LayPhieuNhapTheoId(int idPhieuNhap) PhieuNhap?
            +TaoPhieuNhapTam(PhieuNhap phieuNhap) int
            +CapNhatPhieuNhapTam(PhieuNhap phieuNhap) void
            +DuyetPhieuNhap(int idPhieuNhap, DateTime? thoiDiemHienTai) IReadOnlyList~LoThuoc~
            +HuyPhieuNhap(int idPhieuNhap, string? lyDo, DateTime? thoiDiemHienTai) void
        }

        class DichVuXuatHuy {
            -IKhoPhieuXuatHuy _khoPhieuXuatHuy
            -IKhoLoThuoc _khoLoThuoc
            -IKhoThuoc _khoThuoc
            -IDonViCongViec _donViCongViec
            -INguoiDungHienTai _nguoiDungHienTai
            -ITrucSuKienNhaThuoc _trucSuKien
            +LayDanhSachPhieuXuatHuy(DateTime? tuNgay, DateTime? denNgay, TrangThaiChungTu? trangThai) IReadOnlyList~PhieuXuatHuy~
            +LayPhieuXuatHuyTheoId(int idPhieuXuatHuy) PhieuXuatHuy?
            +LayGiaVonLichSuLo(int idLoThuoc) decimal
            +TaoPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy) int
            +CapNhatPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy) void
            +LayCacLoCoTheXuatHuy() IReadOnlyList~DongBaoCaoLoTonKho~
            +HuyPhieuXuatHuyTam(int idPhieuXuatHuy, string? lyDo, DateTime? thoiDiemHienTai) void
            +DuyetPhieuXuatHuy(int idPhieuXuatHuy, DateTime? thoiDiemHienTai) void
            +DanhGiaKiemKeKho(IReadOnlyList~DongNhapKiemKeKho~ danhSachNhap, DateTime? ngayThamChieu) KetQuaDanhGiaKiemKe
        }

        class DichVuCongNoNcc {
            -IKhoPhieuThanhToanCongNo _khoThanhToanCongNo
            -IKhoNhaCungCap _khoNhaCungCap
            -IDonViCongViec _donViCongViec
            -INguoiDungHienTai _nguoiDungHienTai
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +LayDanhSachPhieuThanhToan(DateTime? tuNgay, DateTime? denNgay, int? idNhaCungCap, TrangThaiChungTu? trangThai) IReadOnlyList~PhieuThanhToanCongNo~
            +LayTheoId(int idPhieuThanhToan) PhieuThanhToanCongNo?
            +ThanhToanCongNoNcc(string maPhieuThanhToan, int idNhaCungCap, decimal soTienThanhToan, PhuongThucThanhToan phuongThucThanhToan, string? soChungTuThamChieu, string? ghiChu, DateTime? ngayThanhToan) PhieuThanhToanCongNo
            +HuyPhieuThanhToan(int idPhieuThanhToan, string lyDo, DateTime? thoiDiemHuy) PhieuThanhToanCongNo
        }

        class BoKiemToanChungTu {
            +TaoTomTatKiemToan(IEnumerable~ChungTuCoSo~ cacChungTu) BaoCaoKiemToanChungTu
        }

        class NhaMayXuatBaoCaoFactory {
            -Dictionary _soDangKy
            +DangKy(IBoXuatBaoCao boXuat) void
            +TaoBoXuat(string maDinhDang) IBoXuatBaoCao
            +HoTro(string maDinhDang) bool
            +LayCacDinhDangHoTro() IReadOnlyList~TuyChonDinhDangBaoCao~
        }

        class QuanSatTonThapObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -Dictionary _cacCanhBaoDangHoatDong
            -bool _daDangKy
            +GanTheoDoi() void
            +GoTheoDoi() void
            +LayCanhBaoHienTai() IReadOnlyList~MucCanhBaoKho~
            +XuLy(SuKienTonKhoThayDoi suKienMien) void
            +Dispose() void
        }

        class QuanSatCanHanObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -int _soNgayCanhBao
            -Dictionary _cacCanhBaoDangHoatDong
            -bool _daDangKy
            +DateTime? ThoiDiemHoaDonHoanTatCuoi
            +string? MaHoaDonCuoi
            +GanTheoDoi() void
            +GoTheoDoi() void
            +LayCanhBaoHienTai() IReadOnlyList~MucCanhBaoKho~
            +XuLy(SuKienTonKhoThayDoi suKienMien) void
            +XuLy(SuKienHoaDonHoanTat suKienMien) void
            +Dispose() void
        }
    }

    namespace NhaThuoc_BanHang_TV1 {
        class KhachHang {
            +string MaKhachHang
            +DateTime? NgaySinh
            +byte? GioiTinh
            +string? SoCccd
            +string? SoTheBhyt
            +string? GhiChuDiUng
            +int DiemTichLuy
            +HangKhachHang HangKhachHang
            +CapNhatHoSo(string hoTen, string? soDienThoai, string? diaChi, DateTime? ngaySinh, byte? gioiTinh, string? soCccd, string? soTheBhyt, string? ghiChuDiUng, DateTime? thoiDiemHienTai) void
            +TinhHang(int diem)$ HangKhachHang
            +TinhDiemTuSoTien(decimal soTienThanhToan, decimal? soTienTrenMotDiem)$ int
            +TichDiem(decimal soTienThanhToan, DateTime? thoiDiemHienTai, decimal? soTienTrenMotDiem) int
            +TruDiem(int diem, DateTime? thoiDiemHienTai) int
            +HoanDiem(int diem, DateTime? thoiDiemHienTai) int
            +LayHoSoHienThi() string
            +LayTomTatLienHe() string
        }

        class HoaDon {
            -List~ChiTietHoaDon~ _danhSachChiTiet
            +string MaHoaDon
            +int? IdKhachHang
            +PhuongThucThanhToan PhuongThucThanhToan
            +string MaChienLuocGiamGia
            +decimal TamTinh
            +decimal SoTienGiam
            +decimal TongThanhToan
            +int DiemTichLuyNhanDuoc
            +string? LyDoHuy
            +int? IdNguoiHuy
            +DateTime? ThoiDiemHuy
            +IReadOnlyList~ChiTietHoaDon~ ChiTiet
            +string MaLoaiChungTu
            +ThemDongChiTiet(int idThuoc, int idLoThuoc, int soLuong, decimal donGiaBanLichSu, decimal giaVonLichSu, DateTime? thoiDiemHienTai) ChiTietHoaDon
            +XoaDongChiTiet(int idLoThuoc, DateTime? thoiDiemHienTai) void
            +NapDongChiTietDaCo(ChiTietHoaDon dong) void
            +GanKhachHang(int? idKhachHang, DateTime? thoiDiemHienTai) void
            +DoiPhuongThucThanhToan(PhuongThucThanhToan phuongThucThanhToan, DateTime? thoiDiemHienTai) void
            +ApDungSoTienGiam(decimal soTienGiam, string maChienLuoc, DateTime? thoiDiemHienTai) void
            +ApDungGiamGia(IChienLuocGiamGiaStrategy chienLuoc, KhachHang? khachHang, DateTime? thoiDiemHienTai) decimal
            +HoanTat(int diemThuong, DateTime? thoiDiemHienTai) void
            +Huy(VaiTroNguoiDung vaiTroThucHien, int idNguoiThucHien, DateTime thoiDiemHuy, string lyDo, int? soGioHuyToiDa) void
            +TinhTongGiaVon() decimal
            +TinhLoiNhuanGop() decimal
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietHoaDon {
            +int IdHoaDon
            +int IdThuoc
            +int IdLoThuoc
            +int SoLuong
            +decimal DonGiaBanLichSu
            +decimal GiaVonLichSu
            +decimal ThanhTien
            +decimal TongGiaVon
            +TinhLoiNhuanGop() decimal
            +GanVaoHoaDon(int idHoaDon) void
        }

        class PhieuDoiTra {
            -List~ChiTietPhieuDoiTra~ _danhSachChiTiet
            +string MaPhieuDoiTra
            +int IdHoaDonGoc
            +int? IdKhachHang
            +string LyDo
            +decimal TongTienHoan
            +IReadOnlyList~ChiTietPhieuDoiTra~ ChiTiet
            +string MaLoaiChungTu
            +ThemDongChiTiet(int idThuoc, int idLoThuoc, int soLuongTra, decimal donGiaHoanLichSu, bool hoanTonVeKho, DateTime? thoiDiemHienTai) ChiTietPhieuDoiTra
            +NapDongChiTietDaCo(ChiTietPhieuDoiTra dong) void
            +DamBaoTrongThoiHanDoiTra(DateTime ngayLapHoaDonGoc, int? soNgayDoiTraToiDa) void
            +HoanTat(DateTime? thoiDiemHienTai) void
            +Huy(VaiTroNguoiDung vaiTroThucHien, DateTime thoiDiemHuy, string lyDo, int? soGioHuyToiDa) void
            +TinhTongTien() decimal
            +KiemTraBatBienNghiepVu() void
            +LayTomTatSoCai() TomTatSoCaiChungTu
        }

        class ChiTietPhieuDoiTra {
            +int IdPhieuDoiTra
            +int IdThuoc
            +int IdLoThuoc
            +int SoLuongTra
            +decimal DonGiaHoanLichSu
            +bool HoanTonVeKho
            +decimal ThanhTienHoan
            +GanVaoPhieuDoiTra(int idPhieuDoiTra) void
        }

        class KhuyenMai {
            +string MaKhuyenMai
            +string TenChuongTrinh
            +LoaiGiamGiaKhuyenMai LoaiGiamGia
            +decimal GiaTriGiam
            +decimal? GiamToiDa
            +decimal DonHangToiThieu
            +PhamViApDungKhuyenMai PhamViApDung
            +int? IdThuocApDung
            +HangKhachHang? HangKhachHangToiThieu
            +int? GioiHanLuotDung
            +int SoLuotDaDung
            +DateTime NgayBatDau
            +DateTime NgayKetThuc
            +bool DangHoatDong
            +string? MoTa
            +CapNhatThongTin(...) void
            +KichHoat(DateTime? thoiDiemHienTai) void
            +VoHieuHoa(DateTime? thoiDiemHienTai) void
            +ConLuotSuDung() bool
            +DuDieuKienChoKhachHang(KhachHang? khachHang) bool
            +TangLuotSuDung(DateTime? thoiDiemHienTai) void
            +GiamLuotSuDung(DateTime? thoiDiemHienTai) void
            +CoHieuLucNgay(DateTime ngayBan) bool
            +DuDieuKienTai(DateTime ngayBan, decimal tamTinh) bool
            +TinhSoTienGiam(DateTime ngayBan, decimal tamTinh, decimal? tamTinhKiemTraDieuKien) decimal
            +TinhSoTienGiamChoDanhSachHang(DateTime ngayBan, IReadOnlyList danhSachHang, KhachHang? khachHang, decimal? tamTinhKiemTraDieuKien) decimal
            +LayTomTatGiamGia() string
        }

        class IChienLuocGiamGiaStrategy {
            <<interface>>
            +string Ma
            +string TenHienThi
            +bool CanChiTietThuoc
            +KhuyenMai? KhuyenMaiLienKet
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            +TinhGiamGiaChoThuoc(HoaDon hoaDon, KhachHang? khachHang, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ banDoThuoc) decimal
        }

        class KhongGiamGiaStrategy {
            +string Ma
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
        }

        class GiamGiaHangThanhVienStrategy {
            +string Ma
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            -LayTyLeTheoHang(HangKhachHang hang)$ decimal
        }

        class GiamGiaDonLonStrategy {
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +string Ma
            +string TenHienThi
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
        }

        class GiamGiaKhuyenMaiStrategy {
            +KhuyenMai KhuyenMai
            +string Ma
            +string TenHienThi
            +bool CanChiTietThuoc
            +KhuyenMai? KhuyenMaiLienKet
            +TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang) decimal
            +TinhGiamGiaChoThuoc(HoaDon hoaDon, KhachHang? khachHang, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ banDoThuoc) decimal
            +TachMaKhuyenMai(string maChienLuoc)$ string
        }

        class BoChonChienLuocGiamGia {
            -Dictionary _chienLuocTheoMa
            -IReadOnlyList~IChienLuocGiamGiaStrategy~ _danhSachChienLuoc
            -IKhoKhuyenMai? _khoKhuyenMai
            +LayTatCaChienLuoc() IReadOnlyList~IChienLuocGiamGiaStrategy~
            +LayTatCaChienLuocKemKhuyenMai(DateTime? taiNgay) IReadOnlyList~IChienLuocGiamGiaStrategy~
            +ChonChienLuoc(string? ma) IChienLuocGiamGiaStrategy
            +ThuChonChienLuoc(string? ma, out IChienLuocGiamGiaStrategy? chienLuoc) bool
        }

        class TrucSuKienNhaThuoc {
            -object _khoaDongBo
            -Dictionary _danhSachDangKy
            +DangKy~TSuKien~(IBoQuanSatSuKien~TSuKien~ boQuanSat) void
            +HuyDangKy~TSuKien~(IBoQuanSatSuKien~TSuKien~ boQuanSat) void
            +PhatSuKien~TSuKien~(TSuKien suKienMien) void
            +LaySoNguoiDangKy~TSuKien~() int
        }

        class QuanSatDashboardObserver {
            -ITrucSuKienNhaThuoc _trucSuKien
            -Queue~string~ _hoatDongGanDay
            -bool _daDangKy
            +DangKy() void
            +HuyDangKy() void
            +XuLy(SuKienHoaDonHoanTat suKienMien) void
            +XuLy(SuKienHoaDonDaHuy suKienMien) void
            +XuLy(SuKienPhieuDoiTraHoanTat suKienMien) void
            +XuLy(SuKienPhieuDoiTraDaHuy suKienMien) void
            +LayBanChup() BanChupChiSoDashboard
            +DatLaiChiSoPhien() void
            +Dispose() void
        }

        class BoTaoChuoiVietQrBuilder {
            +string NapasAid$
            +string MaDichVuTaiKhoan$
            +string MaTienTeVnd$
            +string MaQuocGiaVn$
            +int DoDaiNoiDungToiDa$
            +TaoChuoi(string maBinNganHang, string tenNganHang, string soTaiKhoan, string tenChuTaiKhoan, string? tienToNoiDung, string maHoaDon, decimal soTien)$ KetQuaChuoiVietQr
        }

        class ThanhToanFacade {
            -IDichVuKho _dichVuKho
            -IDichVuTruyVanKho _dichVuTruyVanKho
            -IKhoHoaDon _khoHoaDon
            -IKhoKhachHang _khoKhachHang
            -BoChonChienLuocGiamGia _boChonChienLuoc
            -IDonViCongViec _donViCongViec
            -ITrucSuKienNhaThuoc _trucSuKien
            -INguoiDungHienTai _nguoiDungHienTai
            -IKhoPhieuDoiTra? _khoPhieuDoiTra
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            -IKhoKhuyenMai? _khoKhuyenMai
            +HoanTatBanHang(YeuCauHoanTatBanHang yeuCau) KetQuaHoanTatBanHang
            +HuyHoaDon(int idHoaDon, string lyDo, DateTime? thoiDiemHuy) HoaDon
            -ThucThiGiaoDichBanHang(...) HoaDon
            -ThucThiGiaoDichHuy(...) void
        }

        class DichVuDoiTra {
            -IKhoPhieuDoiTra _khoPhieuDoiTra
            -IKhoHoaDon _khoHoaDon
            -IKhoKhachHang _khoKhachHang
            -IDichVuKho _dichVuKho
            -IDichVuTruyVanKho? _dichVuTruyVanKho
            -IDonViCongViec _donViCongViec
            -ITrucSuKienNhaThuoc _trucSuKien
            -INguoiDungHienTai _nguoiDungHienTai
            -ICungCapCauHinhHeThong? _cungCapCauHinh
            +LayTheoId(int idPhieuDoiTra) PhieuDoiTra?
            +TimKiem(DateTime? tuNgay, DateTime? denNgay, int? idHoaDonGoc, TrangThaiChungTu? trangThai, string? tuKhoa) IReadOnlyList~PhieuDoiTra~
            +LayCacDongCoTheDoiTra(int idHoaDonGoc) IReadOnlyList~DongHoaDonCoTheDoiTraDto~
            +TaoVaHoanTatDoiTra(YeuCauTaoPhieuDoiTra yeuCau) KetQuaDoiTra
            +HuyPhieuDoiTra(int idPhieuDoiTra, string lyDo, DateTime? thoiDiemHuy) PhieuDoiTra
        }
    }

    namespace NhaThuoc_HaTang {
        class DonViCongViecSql {
            -NhaMayKetNoiSql _nhaMayKetNoi
            -List~Action~ _cacHanhDongSauCommit
            -SqlConnection? _ketNoi
            -SqlTransaction? _giaoDich
            +bool DangCoGiaoDich
            +BatDauGiaoDich() void
            +DangKySauCommit(Action hanhDong) void
            +XacNhanGiaoDich() void
            +HoanTacGiaoDich() void
            +Dispose() void
        }

        class BoXuatExcel {
            -ICungCapCauHinhHeThong? _boCungCapCauHinhHeThong
            +string MaDinhDang
            +string TenHienThi
            +string PhanMoRongTep
            +XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat) void
        }

        class BoXuatPdf {
            +string MaDinhDang
            +string TenHienThi
            +string PhanMoRongTep
            +XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat) void
        }

        class BoBamMatKhauPbkdf2 {
            -int _soVongLap
            +BamMatKhau(string matKhauThuan) string
            +XacThucMatKhau(string matKhauThuan, string chuoiBamLuuTru) bool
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
    IChienLuocGiamGiaStrategy <|.. KhongGiamGiaStrategy
    IChienLuocGiamGiaStrategy <|.. GiamGiaHangThanhVienStrategy
    IChienLuocGiamGiaStrategy <|.. GiamGiaDonLonStrategy
    IChienLuocGiamGiaStrategy <|.. GiamGiaKhuyenMaiStrategy
    IBoXuatBaoCao <|.. BoXuatExcel
    IBoXuatBaoCao <|.. BoXuatPdf
    ITrucSuKienNhaThuoc <|.. TrucSuKienNhaThuoc
    IBoQuanSatSuKien <|.. QuanSatTonThapObserver
    IBoQuanSatSuKien <|.. QuanSatCanHanObserver
    IBoQuanSatSuKien <|.. QuanSatDashboardObserver
    IDonViCongViec <|.. DonViCongViecSql
    IDangKySauCommit <|.. DonViCongViecSql
    IBoBamMatKhau <|.. BoBamMatKhauPbkdf2

    %% 3. COMPOSITION (Hop thanh — vong doi chi tiet gan chat chung tu cha)
    PhieuNhap "1" *-- "1..*" ChiTietPhieuNhap : gom dong nhap
    PhieuXuatHuy "1" *-- "1..*" ChiTietPhieuXuatHuy : gom dong huy
    HoaDon "1" *-- "1..*" ChiTietHoaDon : gom dong hoa don
    PhieuDoiTra "1" *-- "1..*" ChiTietPhieuDoiTra : gom dong tra

    %% 4. AGGREGATION (Tap hop — quan ly danh sach doi tuong doc lap)
    BoChonChienLuocGiamGia "1" o-- "*" IChienLuocGiamGiaStrategy : quan ly chien luoc
    NhaMayXuatBaoCaoFactory "1" o-- "*" IBoXuatBaoCao : dang ky bo xuat
    TrucSuKienNhaThuoc "1" o-- "*" IBoQuanSatSuKien : luu danh sach dang ky

    %% 5. ASSOCIATION (Ket hop — tham chieu mien / FK CSDL)
    Thuoc "1" --> "*" LoThuoc : co lo FEFO
    Thuoc "1" --> "*" QuyDoiDonViThuoc : quy doi DVT
    Thuoc "0..1" --> "*" KhuyenMai : muc tieu KM
    LoThuoc "1" --> "*" ChiTietPhieuXuatHuy : xuat huy lo
    NhaCungCap "1" --> "*" PhieuNhap : cung cap
    NhaCungCap "1" --> "*" PhieuThanhToanCongNo : thanh toan no
    KhachHang "0..1" --> "*" HoaDon : mua hang
    HoaDon "1" --> "*" PhieuDoiTra : hoa don goc
    GiamGiaKhuyenMaiStrategy "1" --> "1" KhuyenMai : boc quy tac KM

    %% 6. DEPENDENCY (Phu thuoc — DI qua Interface / tham so phuong thuc)
    ThanhToanFacade ..> IDichVuKho : tru / hoan kho FEFO
    ThanhToanFacade ..> IDichVuTruyVanKho : tra cuu thuoc
    ThanhToanFacade ..> BoChonChienLuocGiamGia : chon Strategy
    ThanhToanFacade ..> IDonViCongViec : ACID transaction
    ThanhToanFacade ..> ITrucSuKienNhaThuoc : phat su kien
    ThanhToanFacade ..> INguoiDungHienTai : kiem tra RBAC
    DichVuDoiTra ..> IDichVuKho : hoan kho / bao loi
    DichVuDoiTra ..> IDichVuTruyVanKho : tra cuu thuoc
    DichVuDoiTra ..> IDonViCongViec : ACID transaction
    DichVuDoiTra ..> ITrucSuKienNhaThuoc : phat su kien
    BoKiemToanChungTu ..> ChungTuCoSo : kiem toan da hinh LSP
    DichVuKho ..> BoPhanBoFefo : phan bo FEFO/FIFO
    DichVuKho ..> ITrucSuKienNhaThuoc : phat SuKienTonKhoThayDoi
    DichVuNhapKho ..> IDonViCongViec : ACID transaction
    DichVuXuatHuy ..> IDonViCongViec : ACID transaction
    DichVuCongNoNcc ..> IDonViCongViec : ACID transaction
    NguoiDung ..> IBoBamMatKhau : bam & xac thuc
```

---

## 3. Bảng chú thích 6 loại quan hệ chuẩn UML (Tiêu chí `4.1`)

| # | Loại quan hệ UML | Ký hiệu Mermaid | Cặp lớp / interface minh chứng thực tế | Bằng chứng trong mã nguồn / CSDL |
| :-: | :--- | :---: | :--- | :--- |
| **1** | **Kế thừa** (*Inheritance / Generalization*) | `<\|--` | `ThucTheCoSo`, `ChungTuCoSo` → `PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `HoaDon`, `PhieuDoiTra`; `DoiTuongNguoiCoSo` → `NguoiDung`, `NhaCungCap`, `KhachHang` | Hai cây kế thừa trừu tượng dùng chung TV1–TV2 ([`ChungTuCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/ChungTuCoSo.cs), [`DoiTuongNguoiCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/DoiTuongNguoiCoSo.cs)) |
| **2** | **Hiện thực** (*Realization*) | `<\|..` | `IDichVuKho`/`IDichVuTruyVanKho` ← `DichVuKho`; `IChienLuocGiamGiaStrategy` ← 4 lớp giảm giá (`KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`); `IBoXuatBaoCao` ← `BoXuatExcel`/`BoXuatPdf`; `ITrucSuKienNhaThuoc` ← `TrucSuKienNhaThuoc`; `IBoQuanSatSuKien` ← 3 Observer; `IDonViCongViec`, `IDangKySauCommit` ← `DonViCongViecSql`; `IBoBamMatKhau` ← `BoBamMatKhauPbkdf2` | Đảm bảo DIP — lõi nghiệp vụ chỉ phụ thuộc Abstraction trong `NhaThuoc.DungChung` |
| **3** | **Hợp thành** (*Composition*) | `*--` | `PhieuNhap *-- ChiTietPhieuNhap`; `PhieuXuatHuy *-- ChiTietPhieuXuatHuy`; `HoaDon *-- ChiTietHoaDon`; `PhieuDoiTra *-- ChiTietPhieuDoiTra` | Danh sách `_danhSachChiTiet` `private readonly List<T>` khởi tạo nội bộ trong chứng từ cha, expose qua `IReadOnlyList<T>` (`DanhSachChiTiet` / `ChiTiet`), dòng chi tiết không tồn tại độc lập ngoài chứng từ |
| **4** | **Tập hợp** (*Aggregation*) | `o--` | `BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy`; `NhaMayXuatBaoCaoFactory o-- IBoXuatBaoCao`; `TrucSuKienNhaThuoc o-- IBoQuanSatSuKien` | Các Strategy / Exporter / Observer được khởi tạo độc lập tại [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs) rồi đăng ký vào tập hợp qua Constructor / `DangKy()` |
| **5** | **Kết hợp** (*Association*) | `-->` | `Thuoc --> LoThuoc`; `Thuoc --> QuyDoiDonViThuoc`; `Thuoc --> KhuyenMai`; `NhaCungCap --> PhieuNhap`; `NhaCungCap --> PhieuThanhToanCongNo`; `KhachHang --> HoaDon`; `HoaDon --> PhieuDoiTra`; `LoThuoc --> ChiTietPhieuXuatHuy`; `GiamGiaKhuyenMaiStrategy --> KhuyenMai` | Tương ứng khóa ngoại thực tế trong [`01_TaoLuocDo_3NF.sql`](../../Database/01_TaoLuocDo_3NF.sql) & [`03_BoSungQuyDoiDonViVaDinhMuc.sql`](../../Database/03_BoSungQuyDoiDonViVaDinhMuc.sql) |
| **6** | **Phụ thuộc** (*Dependency*) | `..>` | `ThanhToanFacade ..> IDichVuKho`, `IDichVuTruyVanKho`, `BoChonChienLuocGiamGia`, `IDonViCongViec`, `ITrucSuKienNhaThuoc`, `INguoiDungHienTai`; `DichVuDoiTra ..> IDichVuKho`, `IDichVuTruyVanKho`; `BoKiemToanChungTu ..> ChungTuCoSo`; `DichVuKho ..> BoPhanBoFefo`; `DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc ..> IDonViCongViec`; `NguoiDung ..> IBoBamMatKhau` | Constructor Injection (100% Interface ở biên TV1↔TV2) và tham số phương thức (`BoKiemToanChungTu.TaoTomTatKiemToan(IEnumerable<ChungTuCoSo>)`, `NguoiDung.XacThucMatKhau(..., IBoBamMatKhau)`) |

---

## 4. Phân định sở hữu & Kiểm chứng OOP / SOLID / LSP (Tiêu chí `4.4`, `4.5`)

| Nhóm sở hữu | Lớp / Interface | Vai trò & Bất biến đóng gói (*Encapsulation*) | Tệp nguồn |
| :---: | :--- | :--- | :--- |
| **`[Shared]`** | `ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo` | Khung trừu tượng dùng chung TV1–TV2; `protected set`, `DamBaoTrangThai(...)` State Guard | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung` | Miền chung: validate giá > 0, hệ số quy đổi ≥ 1, hash mật khẩu (`[JsonIgnore]`), khóa/mở khóa tài khoản | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `IDichVuKho`, `IDichVuTruyVanKho`, `IDonViCongViec`, `IDangKySauCommit`, `ITrucSuKienNhaThuoc`, `IBoQuanSatSuKien`, `IBoXuatBaoCao`, `IBoBamMatKhau`, `INguoiDungHienTai` | Hợp đồng ISP nhỏ gọn & ranh giới DIP giữa TV1, TV2, Infrastructure và WebApi (gồm hook hậu-commit `IDangKySauCommit`) | `src/NhaThuoc.DungChung/HopDong/`, `BaoMat/` |
| **`[TV2]`** | `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietPhieuXuatHuy`, `PhieuThanhToanCongNo` | Nghiệp vụ kho, lô FEFO, nhập/xuất hủy, công nợ NCC (0 public setter, `IReadOnlyList<T>` cho `_danhSachChiTiet`) | `src/NhaThuoc.KhoThuoc/MienNghiepVu/` |
| **`[TV2]`** | `BoPhanBoFefo`, `DichVuKho`, `DichVuNhapKho`, `DichVuXuatHuy`, `DichVuCongNoNcc`, `BoKiemToanChungTu` | Phân bổ FEFO/FIFO, giao dịch nhập/hủy/kiểm kê/trả nợ ACID, kiểm toán đa hình chứng từ xuyên phân hệ | `src/NhaThuoc.KhoThuoc/DichVu/` |
| **`[TV2]`** | `NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver` | Factory Method xuất báo cáo + Observer cảnh báo tồn thấp / cận hạn | `src/NhaThuoc.KhoThuoc/MauThietKe/` |
| **`[TV1]`** | `KhachHang`, `HoaDon`, `ChiTietHoaDon`, `PhieuDoiTra`, `ChiTietPhieuDoiTra`, `KhuyenMai` | Tích điểm & hạng thành viên, hóa đơn snapshot giá lịch sử (BR08), hủy ≤ 24h (BR09), đổi trả (BR15), khuyến mãi (BR14) | `src/NhaThuoc.BanHang/MienNghiepVu/` |
| **`[TV1]`** | `IChienLuocGiamGiaStrategy`, `KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`, `BoChonChienLuocGiamGia` | Strategy Pattern tính giảm giá động tại Runtime (không `if/else` cứng) | `src/NhaThuoc.BanHang/MauThietKe/` |
| **`[TV1]`** | `TrucSuKienNhaThuoc`, `QuanSatDashboardObserver`, `BoTaoChuoiVietQrBuilder`, `ThanhToanFacade`, `DichVuDoiTra` | Event Bus nội bộ, Observer KPI doanh thu, Builder EMVCo VietQR/NAPAS 247, Facade điều phối bán/hủy & đổi/trả liên phân hệ qua `IDichVuKho` | `src/NhaThuoc.BanHang/MauThietKe/`, `DichVu/` |
| **`[Infrastructure]`** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` | Cài đặt chi tiết SQL Server ACID Transaction, ClosedXML, QuestPDF Unicode, PBKDF2-SHA256 | `src/NhaThuoc.HaTang/` |

### Chứng minh Cross-Module LSP (`4.4`)
1. **Cây #1 — `ChungTuCoSo`:** [`BoKiemToanChungTu`](../../src/NhaThuoc.KhoThuoc/DichVu/BoKiemToanChungTu.cs) (thuộc **TV2**) nhận `IEnumerable<ChungTuCoSo>` và gọi đa hình `KiemTraBatBienNghiepVu()`, `LayTomTatSoCai()`, `TinhTongTien()` trên cả chứng từ **TV2** (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`) lẫn chứng từ **TV1** (`HoaDon`, `PhieuDoiTra`) mà **không có bất kỳ `is`/`as`/cast nào**.
2. **Cây #2 — `DoiTuongNguoiCoSo`:** `NguoiDung` (**Shared**), `NhaCungCap` (**TV2**) và `KhachHang` (**TV1**) đều thay thế được cho `DoiTuongNguoiCoSo` qua `LayHoSoHienThi()` và `LayTomTatLienHe()` với validation SĐT/Email thống nhất.

---

## 5. Ánh xạ 5 mẫu GoF & 2 điểm mở Live OCP (Tiêu chí `4.6`)

| Mẫu GoF | Nhóm GoF | Vai trò / Lớp thực tế | Chủ sở hữu & Cầu nối | Điểm mở Live OCP (0 sửa lớp cũ) |
| :--- | :--- | :--- | :---: | :--- |
| **Factory Method** | *Creational* | `NhaMayXuatBaoCaoFactory` → `IBoXuatBaoCao` (`BoXuatExcel`, `BoXuatPdf`) | `[TV2]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: `BoXuatCsv`) |
| **Builder** | *Creational* | `BoTaoChuoiVietQrBuilder` → xây dựng chuỗi TLV chuẩn EMVCo / NAPAS 247 (`QRIBFTTA`) kèm CRC-16/CCITT-FALSE | `[TV1]` | Thêm trường/thẻ TLV tùy chọn mới mà không làm đổi luồng gọi ở `DichVuVietQr` |
| **Strategy** | *Behavioral* | `BoChonChienLuocGiamGia` → `IChienLuocGiamGiaStrategy` (`KhongGiamGiaStrategy`, `GiamGiaHangThanhVienStrategy`, `GiamGiaDonLonStrategy`, `GiamGiaKhuyenMaiStrategy`) | `[TV1]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: chiến lược giảm giá ngày lễ mới) |
| **Observer** | *Behavioral* | `ITrucSuKienNhaThuoc` (`TrucSuKienNhaThuoc`) → `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver` (kết hợp `IDangKySauCommit` trì hoãn phát sự kiện sau commit) | **Cầu nối `TV1 ↔ TV2`** | Tạo Observer mới cài đặt `IBoQuanSatSuKien<TSuKien>` và gọi `DangKy()` |
| **Facade** | *Structural* | `ThanhToanFacade` điều phối `IDichVuKho` (TV2) + `BoChonChienLuocGiamGia` + `IKhoHoaDon` + `IKhoKhachHang` + `IDonViCongViec` + `ITrucSuKienNhaThuoc` | **Cầu nối `TV1 → TV2`** | Thay đổi cài đặt `IDichVuKho` / `IChienLuocGiamGiaStrategy` không sửa Facade |

> **Lưu ý kiểm toán ngược (`B → A`):** Các phương thức dài nhiều tham số (như `CapNhatThongTin`, `ThucThiGiaoDichBanHang`, `ThucThiGiaoDichHuy`) được hiển thị đúng tên và tham số cốt lõi trên sơ đồ; khi kiểm toán chi tiết từng tham số tùy chọn (`optional = null`), đối chiếu trực tiếp tệp `.cs` tương ứng ở bảng Mục 4.
