using NhaThuoc.BanHang.MienNghiepVu;

namespace NhaThuoc.BanHang.DichVu;

public sealed record YeuCauDongDoiTra(
    int IdThuoc,
    int IdLoThuoc,
    int SoLuongTra,
    bool HoanTonVeKho = true);

public sealed record YeuCauTaoPhieuDoiTra(
    string MaPhieuDoiTra,
    int IdHoaDonGoc,
    string LyDo,
    IReadOnlyList<YeuCauDongDoiTra> DanhSachMatHang,
    string? GhiChu = null,
    DateTime? NgayDoiTra = null);

public sealed record KetQuaDoiTra(
    PhieuDoiTra PhieuDoiTra,
    int SoDiemDaTru,
    int SoLoDaHoanTon);

public sealed record DongHoaDonCoTheDoiTraDto(
    int IdThuoc,
    int IdLoThuoc,
    int SoLuongDaMua,
    int SoLuongDaTra,
    int SoLuongConDuocTra,
    decimal DonGiaBanLichSu,
    decimal DonGiaHoanHieuLuc = 0m,
    string? TenThuoc = null,
    string DieuKienBaoQuan = "Thường",
    bool DuocPhepDoiTra = true);
