namespace NhaThuoc.KhoThuoc.MauThietKe;

public enum MucDoCanhBaoKho
{
    ThongTin = 1,
    CanhBao = 2,
    NghiemTrong = 3
}

/// <summary>
/// Bản ghi cảnh báo kho thời gian thực hiển thị trên giao diện từ các Observer.
/// </summary>
public sealed record MucCanhBaoKho(
    string DanhMuc,
    MucDoCanhBaoKho MucDo,
    int IdThuoc,
    string TieuDe,
    string ThongDiep,
    DateTime ThoiDiemPhatSinh);
