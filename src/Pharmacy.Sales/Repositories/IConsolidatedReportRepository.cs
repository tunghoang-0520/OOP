using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy vấn báo cáo phân hệ Bán hàng &amp; Báo cáo Tổng hợp liên phân hệ TV1 ↔ TV2 (BC03, BC04, BC05).
/// </summary>
public interface IConsolidatedReportRepository
{
    /// <summary>
    /// BC03: Doanh thu theo khoảng ngày và nhân viên (chỉ tính HĐ Completed, loại trừ Cancelled/Draft).
    /// </summary>
    IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null,
        IUnitOfWork? uow = null);

    /// <summary>
    /// BC04: Báo cáo Đơn thuốc (thống kê hóa đơn &amp; dòng thuốc kê đơn Rx / OTC đã bán).
    /// </summary>
    PrescriptionSalesReportResult GetPrescriptionSalesReport(
        DateTime fromDate,
        DateTime toDate,
        string rxFilter = "RX",
        string? keyword = null,
        IUnitOfWork? uow = null);

    /// <summary>
    /// BC05 (Liên phân hệ TV1 ↔ TV2): Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp = Doanh thu thực - COGS - Thiệt hại xuất hủy.
    /// </summary>
    ConsolidatedProfitSummaryDto GetConsolidatedProfitReport(
        DateTime fromDate,
        DateTime toDate,
        IUnitOfWork? uow = null);
}
