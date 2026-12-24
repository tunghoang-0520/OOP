namespace NhaThuoc.WebApi.HopDong;

public sealed record YeuCauDatTrangThaiHoatDong(bool DangHoatDong);

public sealed record YeuCauTaoThuoc(
    string MaThuoc,
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    decimal GiaNiemYet,
    int DinhMucTonToiThieu,
    string? DieuKienBaoQuan = null,
    bool DuocPhepDoiTra = true,
    string? MaVach = null,
    int? DinhMucTonToiDa = null,
    string? SoDangKy = null,
    string? DangBaoChe = null,
    string? HamLuong = null,
    string? NhaSanXuat = null,
    bool LaThuocKeDon = false,
    string? ViTriLuuTru = null);

public sealed record YeuCauCapNhatThuoc(
    string TenThuoc,
    string HoatChat,
    string DonViTinh,
    decimal GiaNiemYet,
    int DinhMucTonToiThieu,
    string? DieuKienBaoQuan = null,
    bool? DuocPhepDoiTra = null,
    string? MaVach = null,
    int? DinhMucTonToiDa = null,
    string? SoDangKy = null,
    string? DangBaoChe = null,
    string? HamLuong = null,
    string? NhaSanXuat = null,
    bool? LaThuocKeDon = null,
    string? ViTriLuuTru = null);

public sealed record YeuCauTaoNhaCungCap(
    string MaNhaCungCap,
    string TenNhaCungCap,
    string? MaSoThue,
    string? SoDienThoai,
    string? Email,
    string? DiaChi,
    string? NguoiLienHe = null,
    int HanThanhToanNgay = 30);

public sealed record YeuCauCapNhatNhaCungCap(
    string TenNhaCungCap,
    string? MaSoThue,
    string? SoDienThoai,
    string? Email,
    string? DiaChi,
    string? NguoiLienHe = null,
    int HanThanhToanNgay = 30);

public sealed record YeuCauMucQuyDoiDonVi(
    string TenDonVi,
    int HeSoQuyDoi,
    decimal GiaBan,
    bool LaDonViCoSo = false);

public sealed record YeuCauLuuQuyDoiDonVi(IReadOnlyList<YeuCauMucQuyDoiDonVi> CacMuc);

public sealed record QuyTacKhoHoatDongDto(
    IReadOnlyList<string> DanhSachDonViChuan,
    int DinhMucTonToiThieuMacDinh,
    string ChienLuocXuatKhoMacDinh,
    int SoNgayCanhBaoCanHan,
    int SoNgayKhoaCanHan,
    bool ChoPhepQuanTriMoKhoaCanHan);
