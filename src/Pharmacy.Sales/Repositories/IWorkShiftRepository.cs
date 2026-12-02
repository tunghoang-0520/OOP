using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Số liệu tổng hợp giao dịch trong một ca làm việc (từ Invoice và ReturnReceipt đã Completed).
/// </summary>
public sealed record WorkShiftSummaryMetrics(
    int CompletedInvoiceCount,
    int CancelledInvoiceCount,
    decimal CashSalesTotal,
    decimal BankTransferSalesTotal,
    int ReturnReceiptCount,
    decimal CashRefundTotal,
    decimal CashInTotal = 0m,
    decimal CashOutTotal = 0m,
    int PendingInvoiceCount = 0);

/// <summary>
/// Hợp đồng truy xuất dữ liệu Ca làm việc POS (TV2 sở hữu).
/// </summary>
public interface IWorkShiftRepository
{
    WorkShift? GetCurrentOpen(IUnitOfWork? uow = null);
    WorkShift? GetById(int shiftId, IUnitOfWork? uow = null);
    WorkShift? GetByCode(string shiftCode, IUnitOfWork? uow = null);

    IReadOnlyList<WorkShift> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        WorkShiftStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    WorkShiftSummaryMetrics GetShiftMetrics(int shiftId, IUnitOfWork? uow = null);

    int Insert(WorkShift shift, IUnitOfWork? uow = null);
    void Update(WorkShift shift, IUnitOfWork? uow = null);

    int InsertCashFlow(WorkShiftCashFlow cashFlow, IUnitOfWork? uow = null);
    IReadOnlyList<WorkShiftCashFlow> GetCashFlows(int shiftId, IUnitOfWork? uow = null);
}
