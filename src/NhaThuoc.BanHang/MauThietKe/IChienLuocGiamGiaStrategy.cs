using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Hợp đồng GoF Strategy cho các chính sách giảm giá hóa đơn bán thuốc (điểm mở Live OCP của TV2).
/// Thêm chính sách mới chỉ cần tạo lớp mới cài đặt interface này và đăng ký tại CompositionRoot (0 sửa code cũ).
/// </summary>
public interface IChienLuocGiamGiaStrategy
{
    string Ma { get; }
    string TenHienThi { get; }

    /// <summary>
    /// Cho biết chiến lược có cần thông tin chi tiết danh mục thuốc khi tính giảm giá hay không.
    /// </summary>
    bool CanChiTietThuoc => false;

    /// <summary>
    /// Trả về chương trình khuyến mãi danh mục gắn kèm nếu có; mặc định null.
    /// </summary>
    KhuyenMai? KhuyenMaiLienKet => null;

    /// <summary>
    /// Tính số tiền giảm giá (VNĐ, kiểu decimal chính xác) cho hóa đơn và khách hàng tương ứng.
    /// </summary>
    decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang);

    /// <summary>
    /// Tính số tiền giảm giá có xét thông tin danh mục thuốc của từng dòng hàng.
    /// Mặc định ủy quyền sang <see cref="TinhGiamGia(HoaDon, KhachHang?)"/>.
    /// </summary>
    decimal TinhGiamGiaChoThuoc(
        HoaDon hoaDon,
        KhachHang? khachHang,
        IReadOnlyDictionary<int, ThongTinTomTatThuocDto> banDoThuoc) => TinhGiamGia(hoaDon, khachHang);
}
