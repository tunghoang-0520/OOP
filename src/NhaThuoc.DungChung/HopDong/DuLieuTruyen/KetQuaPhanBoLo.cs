namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Kết quả phân bổ một lô thuốc theo FEFO kèm giá nhập lịch sử để chụp nhanh vào ChiTietHoaDon.
/// </summary>
public sealed record KetQuaPhanBoLo(
    int IdLoThuoc,
    int IdThuoc,
    string SoLo,
    DateTime HanSuDung,
    int SoLuongPhanBo,
    decimal GiaVonLichSu);
