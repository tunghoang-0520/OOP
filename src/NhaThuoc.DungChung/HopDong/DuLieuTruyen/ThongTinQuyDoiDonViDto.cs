namespace NhaThuoc.DungChung.HopDong.DuLieuTruyen;

/// <summary>
/// Thông tin quy đổi đơn vị tính dùng chung cho POS checkout xác thực phía máy chủ.
/// </summary>
public sealed record ThongTinQuyDoiDonViDto(
    int Id,
    int IdThuoc,
    string TenDonVi,
    int HeSoQuyDoi,
    decimal GiaBan,
    bool LaDonViCoSo);
