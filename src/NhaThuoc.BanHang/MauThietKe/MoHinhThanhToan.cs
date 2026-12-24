using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.MauThietKe;

public sealed record YeuCauDongBanHang(
    int IdThuoc,
    int SoLuong,
    int? IdQuyDoiDonVi = null,
    int HeSoQuyDoi = 1,
    decimal? DonGiaGhiDe = null);

public sealed record YeuCauHoanTatBanHang(
    string MaHoaDon,
    IReadOnlyList<YeuCauDongBanHang> DanhSachMatHang,
    int? IdKhachHang = null,
    string? MaChienLuocGiamGia = null,
    PhuongThucThanhToan PhuongThucThanhToan = PhuongThucThanhToan.TienMat,
    string? GhiChu = null,
    DateTime? NgayBan = null,
    bool BoQuaKhoaCanHan = false,
    int SoDiemQuyDoi = 0,
    decimal SoTienGiamThuCong = 0m);

public sealed record KetQuaHoanTatBanHang(
    HoaDon HoaDon,
    int DiemTichLuyNhanDuoc,
    HangKhachHang? HangTruocDo,
    HangKhachHang? HangHienTai);
