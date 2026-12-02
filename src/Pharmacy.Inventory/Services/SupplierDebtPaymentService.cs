using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Bảo đảm giao dịch ACID qua IUnitOfWork và phân quyền RBAC tại tầng Service.
/// </summary>
public sealed class SupplierDebtPaymentService
{
    private readonly ISupplierDebtPaymentRepository _debtPaymentRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly ISystemConfigProvider? _systemConfigProvider;

    public SupplierDebtPaymentService(
        ISupplierDebtPaymentRepository debtPaymentRepo,
        ISupplierRepository supplierRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        ISystemConfigProvider? systemConfigProvider = null)
    {
        ArgumentNullException.ThrowIfNull(debtPaymentRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _debtPaymentRepo = debtPaymentRepo;
        _supplierRepo = supplierRepo;
        _uow = uow;
        _userContext = userContext;
        _systemConfigProvider = systemConfigProvider;
    }

    public IReadOnlyList<SupplierDebtPayment> GetPayments(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationDomainException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        return _debtPaymentRepo.GetAll(fromDate, toDate, supplierId, status);
    }

    public SupplierDebtPayment? GetById(int paymentId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu thanh toán công nợ phải lớn hơn 0.");
        }

        return _debtPaymentRepo.GetById(paymentId);
    }

    /// <summary>
    /// Lập và hoàn tất phiếu thanh toán công nợ NCC trong 1 giao dịch ACID (BR13).
    /// </summary>
    public SupplierDebtPayment PaySupplierDebt(
        string paymentCode,
        int supplierId,
        decimal paymentAmount,
        PaymentMethod paymentMethod = PaymentMethod.BankTransfer,
        string? referenceNumber = null,
        string? notes = null,
        DateTime? paymentDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (string.IsNullOrWhiteSpace(paymentCode))
        {
            throw new ValidationDomainException("Mã phiếu chi công nợ không được để trống.");
        }

        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Vui lòng chọn nhà cung cấp cần thanh toán.");
        }

        string normalizedCode = paymentCode.Trim();
        if (_debtPaymentRepo.GetByCode(normalizedCode) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu chi '{normalizedCode}' đã tồn tại trong hệ thống.");
        }

        DateTime effectiveDate = paymentDate ?? DateTime.Now;
        var payment = new SupplierDebtPayment(
            paymentCode: normalizedCode,
            paymentDate: effectiveDate,
            supplierId: supplierId,
            createdByUserId: actorUserId,
            paymentAmount: paymentAmount,
            paymentMethod: paymentMethod,
            referenceNumber: referenceNumber,
            status: DocumentStatus.Draft,
            notes: notes,
            createdAt: effectiveDate);

        _uow.BeginTransaction();
        try
        {
            Supplier supplier = _supplierRepo.GetById(supplierId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

            if (!supplier.IsActive)
            {
                throw new BusinessRuleException($"Nhà cung cấp '{supplier.SupplierName}' đã ngừng hợp tác.");
            }

            payment.Complete(supplier.CurrentDebt, effectiveDate);
            _debtPaymentRepo.Add(payment, _uow);

            supplier.DecreaseDebt(paymentAmount, effectiveDate);
            _supplierRepo.Update(supplier, _uow);

            _uow.Commit();
            return payment;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ trong vòng 24 giờ và hoàn lại dư nợ cho NCC (chỉ Admin — BR13).
    /// </summary>
    public SupplierDebtPayment CancelPayment(int paymentId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu chi cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        _uow.BeginTransaction();
        try
        {
            SupplierDebtPayment payment = _debtPaymentRepo.GetById(paymentId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu thanh toán công nợ #{paymentId}.");

            bool wasCompleted = payment.Status == DocumentStatus.Completed;
            payment.Cancel(
                _userContext.Role!.Value,
                actorUserId,
                effectiveCancelTime,
                reason,
                _systemConfigProvider?.Current.InvoiceCancelWindowHours);
            _debtPaymentRepo.Update(payment, _uow);

            if (wasCompleted)
            {
                Supplier supplier = _supplierRepo.GetById(payment.SupplierId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{payment.SupplierId}.");

                supplier.IncreaseDebt(payment.PaymentAmount, effectiveCancelTime);
                _supplierRepo.Update(supplier, _uow);
            }

            _uow.Commit();
            return payment;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }
}
