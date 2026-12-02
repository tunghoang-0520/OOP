using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed record OpenWorkShiftRequest(
    decimal OpeningCash,
    string? OpenNotes = null,
    string? ShiftCode = null);

public sealed record CloseWorkShiftRequest(
    decimal ActualClosingCash,
    string? CloseNotes = null);

public sealed record RecordCashFlowRequest(
    CashFlowType FlowType,
    decimal Amount,
    string Reason);

public sealed record WorkShiftCashFlowDto(
    int Id,
    CashFlowType FlowType,
    decimal Amount,
    string Reason,
    int CreatedByUserId,
    string CreatedByUserName,
    DateTime CreatedAt);

public sealed record WorkShiftDetailDto(
    int Id,
    string ShiftCode,
    int OpenedByUserId,
    string OpenedByUserName,
    DateTime OpenedAt,
    decimal OpeningCash,
    int? ClosedByUserId,
    string? ClosedByUserName,
    DateTime? ClosedAt,
    WorkShiftStatus Status,
    string? OpenNotes,
    string? CloseNotes,
    int CompletedInvoiceCount,
    int CancelledInvoiceCount,
    decimal CashSalesTotal,
    decimal BankTransferSalesTotal,
    int ReturnReceiptCount,
    decimal CashRefundTotal,
    decimal ExpectedCash,
    decimal? ActualClosingCash,
    decimal? CashVariance,
    decimal CashInTotal = 0m,
    decimal CashOutTotal = 0m,
    int PendingInvoiceCount = 0,
    IReadOnlyList<WorkShiftCashFlowDto>? CashFlows = null);

/// <summary>
/// Dịch vụ Quản lý Ca thu ngân / Giao ca POS (Mở ca, Đóng ca, Đối soát két tiền, Lịch sử ca).
/// </summary>
public sealed class WorkShiftService
{
    private readonly IWorkShiftRepository _shiftRepo;
    private readonly IUserRepository _userRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IAuditLogService? _auditLogService;

    public WorkShiftService(
        IWorkShiftRepository shiftRepo,
        IUserRepository userRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IAuditLogService? auditLogService = null)
    {
        ArgumentNullException.ThrowIfNull(shiftRepo);
        ArgumentNullException.ThrowIfNull(userRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _shiftRepo = shiftRepo;
        _userRepo = userRepo;
        _uow = uow;
        _userContext = userContext;
        _auditLogService = auditLogService;
    }

    public WorkShiftDetailDto? GetCurrentOpenShift()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        WorkShift? openShift = _shiftRepo.GetCurrentOpen();
        return openShift is null ? null : BuildDetailDto(openShift);
    }

    public WorkShiftDetailDto? GetById(int shiftId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (shiftId <= 0)
        {
            throw new ValidationDomainException("Mã ca làm việc phải lớn hơn 0.");
        }

        WorkShift? shift = _shiftRepo.GetById(shiftId);
        return shift is null ? null : BuildDetailDto(shift);
    }

    public IReadOnlyList<WorkShiftDetailDto> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        WorkShiftStatus? status = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày lọc ca làm việc không được lớn hơn đến ngày.");
        }

        IReadOnlyList<WorkShift> shifts = _shiftRepo.Search(fromDate, toDate, status, keyword);
        return shifts.Select(s => BuildDetailDto(s)).ToList();
    }

    public WorkShiftDetailDto OpenShift(OpenWorkShiftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        if (request.OpeningCash < 0m)
        {
            throw new ValidationDomainException("Tiền mặt đầu ca không được âm.");
        }

        DateTime now = DateTime.Now;
        string shiftCode = string.IsNullOrWhiteSpace(request.ShiftCode)
            ? $"CA-{now:yyyyMMdd-HHmmss}"
            : request.ShiftCode.Trim();

        WorkShift createdShift;

        _uow.BeginTransaction();
        try
        {
            WorkShift? existingOpen = _shiftRepo.GetCurrentOpen(_uow);
            if (existingOpen is not null)
            {
                throw new BusinessRuleException(
                    $"Nhà thuốc đang có ca '{existingOpen.ShiftCode}' chưa đóng. Vui lòng đóng ca hiện tại trước khi mở ca mới.");
            }

            if (_shiftRepo.GetByCode(shiftCode, _uow) is not null)
            {
                throw new BusinessRuleException($"Mã ca làm việc '{shiftCode}' đã tồn tại.");
            }

            createdShift = new WorkShift(
                shiftCode: shiftCode,
                openedByUserId: actorUserId,
                openedAt: now,
                openingCash: request.OpeningCash,
                status: WorkShiftStatus.Open,
                openNotes: request.OpenNotes);

            int newId = _shiftRepo.Insert(createdShift, _uow);
            createdShift.SetId(newId);

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        _auditLogService?.Record(
            eventType: "SHIFT_OPEN",
            severity: "Info",
            actionSummary: $"Mở ca làm việc {createdShift.ShiftCode} với tiền đầu ca {createdShift.OpeningCash:#,##0} VNĐ",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username,
            details: createdShift.OpenNotes);

        return BuildDetailDto(createdShift);
    }

    public WorkShiftDetailDto CloseShift(int shiftId, CloseWorkShiftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        if (shiftId <= 0)
        {
            throw new ValidationDomainException("Mã ca làm việc phải lớn hơn 0.");
        }

        if (request.ActualClosingCash < 0m)
        {
            throw new ValidationDomainException("Tiền mặt thực kiểm cuối ca không được âm.");
        }

        WorkShift shift;
        WorkShiftSummaryMetrics metrics;

        _uow.BeginTransaction();
        try
        {
            shift = _shiftRepo.GetById(shiftId, _uow)
                ?? throw new BusinessRuleException($"Không tìm thấy ca làm việc có Id={shiftId}.");

            metrics = _shiftRepo.GetShiftMetrics(shift.Id, _uow);

            if (metrics.PendingInvoiceCount > 0)
            {
                throw new BusinessRuleException(
                    $"Hiện còn {metrics.PendingInvoiceCount} đơn treo chưa thanh toán hoặc hủy. Vui lòng xử lý hết đơn treo trước khi chốt ca.");
            }

            decimal expectedCash = shift.OpeningCash
                + metrics.CashSalesTotal
                + metrics.CashInTotal
                - metrics.CashRefundTotal
                - metrics.CashOutTotal;

            shift.Close(
                closedByUserId: actorUserId,
                closedAt: DateTime.Now,
                expectedCash: expectedCash,
                actualClosingCash: request.ActualClosingCash,
                closeNotes: request.CloseNotes);

            _shiftRepo.Update(shift, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        _auditLogService?.Record(
            eventType: "SHIFT_CLOSE",
            severity: shift.CashVariance is not null && shift.CashVariance != 0m ? "Warning" : "Info",
            actionSummary: $"Đóng ca {shift.ShiftCode}: Lý thuyết {shift.ExpectedCash:#,##0} đ, Thực kiểm {shift.ActualClosingCash:#,##0} đ, Chênh lệch {shift.CashVariance:#,##0} đ",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username,
            details: shift.CloseNotes);

        return BuildDetailDto(shift, metrics);
    }

    public WorkShiftCashFlowDto RecordCashFlow(int shiftId, RecordCashFlowRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        if (shiftId <= 0)
        {
            throw new ValidationDomainException("Mã ca làm việc phải lớn hơn 0.");
        }

        WorkShiftCashFlow createdFlow;

        _uow.BeginTransaction();
        try
        {
            WorkShift shift = _shiftRepo.GetById(shiftId, _uow)
                ?? throw new BusinessRuleException($"Không tìm thấy ca làm việc có Id={shiftId}.");

            if (shift.Status != WorkShiftStatus.Open)
            {
                throw new BusinessRuleException("Chỉ có thể ghi nhận thu/chi nội bộ khi ca làm việc đang mở.");
            }

            createdFlow = new WorkShiftCashFlow(
                workShiftId: shift.Id,
                flowType: request.FlowType,
                amount: request.Amount,
                reason: request.Reason,
                createdByUserId: actorUserId,
                createdAt: DateTime.Now);

            int flowId = _shiftRepo.InsertCashFlow(createdFlow, _uow);
            createdFlow.SetId(flowId);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        string flowLabel = createdFlow.FlowType == CashFlowType.CashIn ? "Thu nội bộ (nộp tiền lẻ)" : "Chi nội bộ";
        _auditLogService?.Record(
            eventType: "SHIFT_CASH_FLOW",
            severity: "Info",
            actionSummary: $"{flowLabel} ca {shiftId}: {createdFlow.Amount:#,##0} VNĐ",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username,
            details: createdFlow.Reason);

        return new WorkShiftCashFlowDto(
            Id: createdFlow.Id,
            FlowType: createdFlow.FlowType,
            Amount: createdFlow.Amount,
            Reason: createdFlow.Reason,
            CreatedByUserId: createdFlow.CreatedByUserId,
            CreatedByUserName: ResolveUserDisplayName(createdFlow.CreatedByUserId),
            CreatedAt: createdFlow.CreatedAt);
    }

    private WorkShiftDetailDto BuildDetailDto(WorkShift shift, WorkShiftSummaryMetrics? preloadedMetrics = null)
    {
        WorkShiftSummaryMetrics metrics = preloadedMetrics ?? _shiftRepo.GetShiftMetrics(shift.Id);
        decimal expectedCash = shift.ExpectedCash
            ?? (shift.OpeningCash + metrics.CashSalesTotal + metrics.CashInTotal - metrics.CashRefundTotal - metrics.CashOutTotal);

        IReadOnlyList<WorkShiftCashFlowDto> cashFlows = _shiftRepo.GetCashFlows(shift.Id)
            .Select(cf => new WorkShiftCashFlowDto(
                Id: cf.Id,
                FlowType: cf.FlowType,
                Amount: cf.Amount,
                Reason: cf.Reason,
                CreatedByUserId: cf.CreatedByUserId,
                CreatedByUserName: ResolveUserDisplayName(cf.CreatedByUserId),
                CreatedAt: cf.CreatedAt))
            .ToList();

        string openedByName = ResolveUserDisplayName(shift.OpenedByUserId);
        string? closedByName = shift.ClosedByUserId.HasValue
            ? ResolveUserDisplayName(shift.ClosedByUserId.Value)
            : null;

        return new WorkShiftDetailDto(
            Id: shift.Id,
            ShiftCode: shift.ShiftCode,
            OpenedByUserId: shift.OpenedByUserId,
            OpenedByUserName: openedByName,
            OpenedAt: shift.OpenedAt,
            OpeningCash: shift.OpeningCash,
            ClosedByUserId: shift.ClosedByUserId,
            ClosedByUserName: closedByName,
            ClosedAt: shift.ClosedAt,
            Status: shift.Status,
            OpenNotes: shift.OpenNotes,
            CloseNotes: shift.CloseNotes,
            CompletedInvoiceCount: metrics.CompletedInvoiceCount,
            CancelledInvoiceCount: metrics.CancelledInvoiceCount,
            CashSalesTotal: metrics.CashSalesTotal,
            BankTransferSalesTotal: metrics.BankTransferSalesTotal,
            ReturnReceiptCount: metrics.ReturnReceiptCount,
            CashRefundTotal: metrics.CashRefundTotal,
            ExpectedCash: expectedCash,
            ActualClosingCash: shift.ActualClosingCash,
            CashVariance: shift.CashVariance,
            CashInTotal: metrics.CashInTotal,
            CashOutTotal: metrics.CashOutTotal,
            PendingInvoiceCount: metrics.PendingInvoiceCount,
            CashFlows: cashFlows);
    }

    private string ResolveUserDisplayName(int userId)
    {
        User? user = _userRepo.GetById(userId);
        return user is null ? $"User #{userId}" : $"{user.FullName} ({user.Username})";
    }
}
