namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Vai trò người dùng phục vụ phân quyền RBAC tại tầng Service.
/// </summary>
public enum VaiTroNguoiDung
{
    QuanTriVien = 1,
    ThuKho = 2,
    DuocSi = 3
}

/// <summary>
/// Trạng thái vòng đời chứng từ chung cho cả phân hệ Kho và Bán hàng.
/// </summary>
public enum TrangThaiChungTu
{
    Nhap = 1,
    HoanTat = 2,
    DaHuy = 3
}

/// <summary>
/// Trạng thái lô thuốc trong kho theo hạn sử dụng và tồn thực tế.
/// </summary>
public enum TrangThaiLoThuoc
{
    DangBan = 1,
    HetTon = 2,
    HetHan = 3,
    DaHuy = 4
}

/// <summary>
/// Hạng khách hàng thân thiết theo điểm tích lũy.
/// </summary>
public enum HangKhachHang
{
    CoBan = 1,
    Bac = 2,
    Vang = 3,
    VIP = 4
}

/// <summary>
/// Phương thức thanh toán hóa đơn bán lẻ.
/// </summary>
public enum PhuongThucThanhToan
{
    TienMat = 1,
    ChuyenKhoan = 2
}
