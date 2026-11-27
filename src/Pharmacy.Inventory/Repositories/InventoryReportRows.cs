using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC01 (Tồn kho theo Lô &amp; Cảnh báo Cận date).
/// </summary>
public sealed record StockBatchReportRow(
    int LoThuocId,
    int ThuocId,
    string MaThuoc,
    string TenThuoc,
    string TenNhom,
    string HoatChat,
    string DonViTinh,
    string SoLo,
    DateTime NgaySanXuat,
    DateTime HanSuDung,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    decimal GiaNhapLichSu,
    decimal GiaBanNiemYet,
    BatchStatus TrangThai,
    int DinhMucTonToiThieu);

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC02 (Nhập hàng theo kỳ &amp; Công nợ NCC).
/// </summary>
public sealed record SupplierProcurementReportRow(
    int PhieuNhapId,
    string MaPhieuNhap,
    DateTime NgayLap,
    int NhaCungCapId,
    string MaNCC,
    string TenNCC,
    decimal CongNoHienTai,
    DocumentStatus TrangThai,
    decimal TongTienNhap,
    int SoDongThuoc);

/// <summary>
/// Dữ liệu đọc phẳng phục vụ màn hình Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf).
/// </summary>
public sealed record BatchManagementRow(
    int LoThuocId,
    int ThuocId,
    string MaThuoc,
    string TenThuoc,
    int NhomThuocId,
    string TenNhom,
    string HoatChat,
    string DonViTinh,
    int PhieuNhapId,
    string MaPhieuNhap,
    DateTime NgayNhap,
    string MaNCC,
    string TenNCC,
    string SoLo,
    DateTime NgaySanXuat,
    DateTime HanSuDung,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    decimal GiaNhapLichSu,
    decimal GiaBanNiemYet,
    BatchStatus TrangThai,
    int DinhMucTonToiThieu);
