namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Giao diện Observer tổng quát lắng nghe sự kiện miền qua trục sự kiện.
/// </summary>
public interface IBoQuanSatSuKien<in TSuKien>
{
    void XuLy(TSuKien suKienMien);
}
