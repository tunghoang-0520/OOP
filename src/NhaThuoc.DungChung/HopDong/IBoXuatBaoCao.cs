using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Hợp đồng xuất báo cáo dùng cho Factory Method (mở điểm Live OCP).
/// </summary>
public interface IBoXuatBaoCao
{
    string MaDinhDang { get; }
    string TenHienThi { get; }
    string PhanMoRongTep { get; }

    void XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat);
}
