namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Hợp đồng quản lý giao dịch ACID dùng chung xuyên phân hệ TV1 ↔ TV2.
/// Không lộ chi tiết SqlConnection/SqlTransaction ra tầng nghiệp vụ.
/// </summary>
public interface IDonViCongViec : IDisposable
{
    bool DangCoGiaoDich { get; }

    void BatDauGiaoDich();
    void XacNhanGiaoDich();
    void HoanTacGiaoDich();
}

/// <summary>
/// Hợp đồng hook tùy chọn sau commit để trì hoãn phát sự kiện miền cho tới khi giao dịch ACID xác nhận thành công.
/// </summary>
public interface IDangKySauCommit
{
    void DangKySauCommit(Action hanhDong);
}
