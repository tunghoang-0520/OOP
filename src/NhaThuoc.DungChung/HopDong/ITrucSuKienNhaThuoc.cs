namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Kênh phát/đăng ký sự kiện miền.
/// </summary>
public interface ITrucSuKienNhaThuoc
{
    void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat);
    void HuyDangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat);
    void PhatSuKien<TSuKien>(TSuKien suKienMien);
}
