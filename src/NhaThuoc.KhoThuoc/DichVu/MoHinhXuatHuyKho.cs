namespace NhaThuoc.KhoThuoc.DichVu;

public sealed record DongNhapKiemKeKho(
    int IdLoThuoc,
    int SoLuongThucTe,
    string? GhiChu = null);

public sealed record MucChenhLechKiemKe(
    int IdLoThuoc,
    string MaThuoc,
    string TenThuoc,
    string SoLo,
    DateTime HanSuDung,
    int SoLuongSoSach,
    int SoLuongThucTe,
    int SoLuongChenhLech,
    decimal GiaVonLichSu,
    decimal GiaTriThietHaiThieu,
    bool DaHetHan,
    int SoLuongDeXuatXuatHuy,
    string NhanTrangThai,
    string? GhiChu);

public sealed record KetQuaDanhGiaKiemKe(
    DateTime NgayThamChieu,
    int TongSoLoKiemKe,
    int SoLoKhopSoSach,
    int SoLoThieuHut,
    int SoLoThua,
    int SoLoHetHan,
    int TongDonViThieuHut,
    decimal TongGiaTriThietHaiThieu,
    IReadOnlyList<MucChenhLechKiemKe> DanhSachMuc);
