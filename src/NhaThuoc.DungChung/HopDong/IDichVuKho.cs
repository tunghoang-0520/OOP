using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Hợp đồng ghi/thay đổi tồn kho theo FEFO do TV1 cung cấp cho TV2 (tách riêng theo ISP).
/// </summary>
public interface IDichVuKho
{
    /// <summary>
    /// Phân bổ và trừ tồn kho các lô đang bán theo thứ tự HSD gần nhất (FEFO) trong cùng giao dịch.
    /// </summary>
    IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(int idThuoc, int soLuong, DateTime ngayBan, IDonViCongViec donViCongViec);

    /// <summary>
    /// Phân bổ và trừ tồn kho theo cấu hình FEFO/FIFO, hỗ trợ Quản trị viên mở khóa lô cận hạn khi được phép.
    /// </summary>
    IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(
        int idThuoc,
        int soLuong,
        DateTime ngayBan,
        IDonViCongViec donViCongViec,
        bool boQuaKhoaCanHan)
        => PhanBoVaTruKhoFefo(idThuoc, soLuong, ngayBan, donViCongViec);

    /// <summary>
    /// Hoàn tồn kho về đúng từng lô thuốc khi hủy hóa đơn hoặc đổi trả trong cùng giao dịch.
    /// </summary>
    void HoanTonLoThuoc(IReadOnlyList<YeuCauHoanTonLo> danhSachLo, IDonViCongViec donViCongViec);

    /// <summary>
    /// Trừ ngược tồn kho trên đúng từng lô thuốc cụ thể trong cùng giao dịch
    /// (dùng khi Quản trị viên hủy phiếu đổi trả đã hoàn kho trước đó — BR15).
    /// </summary>
    void TruTonLoCuThe(IReadOnlyList<YeuCauTruTonLo> danhSachLo, DateTime ngayThamChieu, IDonViCongViec donViCongViec);

    /// <summary>
    /// Ghi nhận hàng trả lại bị lỗi/hư hỏng vào phiếu chờ xuất hủy (PhieuXuatHuy nháp)
    /// trong cùng giao dịch mà không cộng ngược vào tồn kho bán lẻ (BR15).
    /// </summary>
    void GhiNhanHangLoiChoXuatHuy(
        string maPhieuDoiTra,
        IReadOnlyList<YeuCauHoanTonLo> danhSachHangLoi,
        int idNguoiThucHien,
        DateTime ngayDoiTra,
        IDonViCongViec donViCongViec);
}
