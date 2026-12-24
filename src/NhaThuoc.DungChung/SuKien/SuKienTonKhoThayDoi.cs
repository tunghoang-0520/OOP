namespace NhaThuoc.DungChung.SuKien;

/// <summary>
/// Sự kiện thay đổi tồn kho để kích hoạt cảnh báo thiếu hàng / cận date.
/// </summary>
public sealed record SuKienTonKhoThayDoi(
    int IdThuoc,
    string TenThuoc,
    int SoLuongTonHienTai,
    int DinhMucTonToiThieu,
    string LyDo,
    DateTime ThoiDiemPhatSinh,
    DateTime? HanSuDungGanNhat = null);
