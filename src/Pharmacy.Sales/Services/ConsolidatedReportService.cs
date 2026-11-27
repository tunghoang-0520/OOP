using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Báo cáo phân hệ Bán hàng (BC03, BC04) và Báo cáo Tổng hợp Lợi nhuận gộp liên phân hệ TV1 ↔ TV2 (BC05).
/// RBAC tầng Service: BC03/BC04 cho Admin &amp; Pharmacist; BC05 CHỈ cho Admin.
/// </summary>
public sealed class ConsolidatedReportService
{
    private readonly IConsolidatedReportRepository _reportRepo;
    private readonly ICurrentUserContext _userContext;

    public ConsolidatedReportService(
        IConsolidatedReportRepository reportRepo,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(reportRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _reportRepo = reportRepo;
        _userContext = userContext;
    }

    /// <summary>
    /// BC03: Doanh thu theo kỳ, nhân viên và phân loại OTC vs Rx (đã loại trừ đơn Cancelled/Draft).
    /// </summary>
    public IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? nguoiLapId = null,
        bool? isPrescriptionOnly = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ValidateDateRange(fromDate, toDate);

        return _reportRepo.GetRevenueReport(fromDate, toDate, nguoiLapId, isPrescriptionOnly);
    }

    /// <summary>
    /// BC04: Thống kê Khách hàng &amp; tình hình tiêu thụ Đơn thuốc Rx.
    /// </summary>
    public IReadOnlyList<CustomerPrescriptionReportRow> GetCustomerPrescriptionReport(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerTier? hangThanhVien = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue)
        {
            ValidateDateRange(fromDate.Value, toDate.Value);
        }

        return _reportRepo.GetCustomerPrescriptionReport(fromDate, toDate, hangThanhVien, keyword);
    }

    /// <summary>
    /// BC05 (Liên phân hệ TV1 ↔ TV2): Báo cáo Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp — CHỈ Admin được xem.
    /// </summary>
    public ConsolidatedProfitSummaryDto GetGrossProfitReport(DateTime fromDate, DateTime toDate)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        ValidateDateRange(fromDate, toDate);

        return _reportRepo.GetConsolidatedProfitReport(fromDate, toDate);
    }

    public ReportExportRequest BuildBc03ExportRequest(
        DateTime fromDate,
        DateTime toDate,
        IReadOnlyList<RevenueReportRow> rows)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ArgumentNullException.ThrowIfNull(rows);

        var headers = new[]
        {
            "Ngày", "Mã NV", "Nhân viên", "Phân loại", "Số HĐ",
            "Tạm tính (VNĐ)", "Giảm giá (VNĐ)", "Tiền hoàn đổi trả (VNĐ)",
            "Doanh thu thuần sau đổi trả (VNĐ)", "Giá vốn COGS (VNĐ)", "Lợi nhuận gộp (VNĐ)"
        };

        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Ngay.ToString("dd/MM/yyyy"),
            r.MaNguoiDung,
            r.TenNhanVien,
            r.IsPrescriptionSale ? "Rx (Kê đơn)" : "OTC (Không kê đơn)",
            r.SoHoaDon.ToString("#,##0"),
            r.TongTamTinh.ToString("#,##0"),
            r.TongGiamGia.ToString("#,##0"),
            r.TienHoanDoiTra.ToString("#,##0"),
            r.DoanhThuThuc.ToString("#,##0"),
            r.TongGiaVon.ToString("#,##0"),
            r.LoiNhuanGop.ToString("#,##0")
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Tổng số hóa đơn hoàn tất"] = rows.Sum(r => r.SoHoaDon).ToString("#,##0"),
            ["Tổng tiền hoàn đổi trả (BR15)"] = $"{rows.Sum(r => r.TienHoanDoiTra):#,##0} VNĐ",
            ["Tổng doanh thu thuần sau đổi trả"] = $"{rows.Sum(r => r.DoanhThuThuc):#,##0} VNĐ",
            ["Tổng giá vốn COGS"] = $"{rows.Sum(r => r.TongGiaVon):#,##0} VNĐ",
            ["Tổng lợi nhuận gộp"] = $"{rows.Sum(r => r.LoiNhuanGop):#,##0} VNĐ"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO DOANH THU THEO KỲ / NHÂN VIÊN / OTC-RX (BC03)",
            Subtitle: $"Giai đoạn: {fromDate:dd/MM/yyyy} – {toDate:dd/MM/yyyy} (Loại trừ 100% đơn Cancelled)",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    public ReportExportRequest BuildBc04ExportRequest(
        DateTime? fromDate,
        DateTime? toDate,
        IReadOnlyList<CustomerPrescriptionReportRow> rows)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        ArgumentNullException.ThrowIfNull(rows);

        var headers = new[]
        {
            "Mã KH", "Họ tên", "SĐT", "Hạng", "Điểm", "Tiền sử dị ứng",
            "Tổng đơn Rx", "Đã cấp phát", "Chờ cấp phát", "Hết hạn", "Số HĐ", "Tổng chi tiêu (VNĐ)"
        };

        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.MaKhachHang,
            r.HoTen,
            r.SoDienThoai ?? string.Empty,
            r.HangThanhVien.ToString(),
            r.DiemTichLuy.ToString("#,##0"),
            r.TienSuDiUng ?? "Không",
            r.SoDonRxTong.ToString("#,##0"),
            r.SoDonRxDaCapPhat.ToString("#,##0"),
            r.SoDonRxChoCapPhat.ToString("#,##0"),
            r.SoDonRxHetHan.ToString("#,##0"),
            r.SoHoaDonHoanTat.ToString("#,##0"),
            r.TongChiTieu.ToString("#,##0")
        }).ToList();

        string periodText = fromDate.HasValue && toDate.HasValue
            ? $"Giai đoạn: {fromDate.Value:dd/MM/yyyy} – {toDate.Value:dd/MM/yyyy}"
            : "Toàn bộ thời gian";

        var totals = new Dictionary<string, string>
        {
            ["Tổng số khách hàng"] = rows.Count.ToString("#,##0"),
            ["Tổng đơn thuốc Rx"] = rows.Sum(r => r.SoDonRxTong).ToString("#,##0"),
            ["Tổng chi tiêu hoàn tất"] = $"{rows.Sum(r => r.TongChiTieu):#,##0} VNĐ"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO KHÁCH HÀNG & TIÊU THỤ ĐƠN THUỐC RX (BC04)",
            Subtitle: periodText,
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    public ReportExportRequest BuildBc05ExportRequest(ConsolidatedProfitSummaryDto summary)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        ArgumentNullException.ThrowIfNull(summary);

        var headers = new[]
        {
            "Mã thuốc", "Tên thuốc", "ĐVT", "Loại",
            "SL Nhập", "Giá trị Nhập (VNĐ)", "SL Bán", "Tiền bán trước giảm (VNĐ)",
            "Giá vốn COGS (VNĐ)", "SL Xuất hủy", "Thiệt hại hủy (VNĐ)", "Tồn hiện tại"
        };

        var tableRows = summary.ChiTietTheoThuoc.Select(r => (IReadOnlyList<string>)new[]
        {
            r.MaThuoc,
            r.TenThuoc,
            r.DonViTinh,
            r.IsPrescriptionOnly ? "Rx" : "OTC",
            r.TongSoLuongNhap.ToString("#,##0"),
            r.TongGiaTriNhap.ToString("#,##0"),
            r.TongSoLuongBan.ToString("#,##0"),
            r.TongTienBanTruocGiam.ToString("#,##0"),
            r.TongGiaVonBan.ToString("#,##0"),
            r.TongSoLuongXuatHuy.ToString("#,##0"),
            r.TongThietHaiXuatHuy.ToString("#,##0"),
            r.TonKhoHienTai.ToString("#,##0")
        }).ToList();

        var totals = new Dictionary<string, string>
        {
            ["Số hóa đơn hoàn tất / Đã hủy"] = $"{summary.SoHoaDonHoanTat:#,##0} / {summary.SoHoaDonBiHuy:#,##0}",
            ["Tổng giá trị nhập kho (TV1)"] = $"{summary.TongGiaTriNhapKho:#,##0} VNĐ",
            ["Tiền hoàn đổi trả (Completed — BR15)"] = $"{summary.TongTienHoanDoiTra:#,##0} VNĐ",
            ["Doanh thu thuần sau đổi trả"] = $"{summary.DoanhThuThuc:#,##0} VNĐ",
            ["Tổng giá vốn COGS thuần"] = $"{summary.TongGiaVonCogs:#,##0} VNĐ",
            ["Thiệt hại xuất hủy (Approved TV1)"] = $"{summary.TongThietHaiXuatHuy:#,##0} VNĐ",
            ["Lợi nhuận gộp liên phân hệ"] = $"{summary.LoiNhuanGop:#,##0} VNĐ ({summary.TySuatLoiNhuanPhanTram:0.##}%)"
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỔNG HỢP NHẬP–XUẤT–TỒN & LỢI NHUẬN GỘP TV1↔TV2 (BC05)",
            Subtitle: $"Giai đoạn: {summary.FromDate:dd/MM/yyyy} – {summary.ToDate:dd/MM/yyyy}",
            GeneratedAt: DateTime.Now,
            GeneratedBy: _userContext.FullName ?? _userContext.Username ?? "System",
            Headers: headers,
            Rows: tableRows,
            SummaryTotals: totals);
    }

    private static void ValidateDateRange(DateTime fromDate, DateTime toDate)
    {
        if (fromDate > toDate)
        {
            throw new ValidationDomainException(
                $"Từ ngày ({fromDate:dd/MM/yyyy}) không được lớn hơn đến ngày ({toDate:dd/MM/yyyy}).");
        }
    }
}
