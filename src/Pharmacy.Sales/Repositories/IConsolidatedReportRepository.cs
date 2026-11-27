using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy vấn báo cáo phân hệ Bán hàng &amp; Báo cáo Tổng hợp liên phân hệ TV1 ↔ TV2 (BC03, BC04, BC05).
/// </summary>
public interface IConsolidatedReportRepository
{
    /// <summary>
    /// BC03: Doanh thu theo khoảng ngày, nhân viên và phân loại OTC vs Rx (chỉ tính HĐ Completed, loại trừ Cancelled/Draft).
    /// </summary>
    IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null,
        bool? isPrescriptionOnly = null,
        IUnitOfWork? uow = null);

    /// <summary>
    /// BC04: Thống kê Khách hàng &amp; tiêu thụ Đơn thuốc bác sĩ (Rx).
    /// </summary>
    IReadOnlyList<CustomerPrescriptionReportRow> GetCustomerPrescriptionReport(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerTier? memberTier = null,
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
