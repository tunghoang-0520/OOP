using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Thu thanh toán công nợ Khách hàng.
/// Bảo đảm giao dịch ACID qua IUnitOfWork và phân quyền RBAC tại tầng Service.
/// </summary>
public sealed class CustomerDebtPaymentService
{
    private readonly ICustomerDebtPaymentRepository _debtPaymentRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;

    public CustomerDebtPaymentService(
        ICustomerDebtPaymentRepository debtPaymentRepo,
        ICustomerRepository customerRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(debtPaymentRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _debtPaymentRepo = debtPaymentRepo;
        _customerRepo = customerRepo;
        _uow = uow;
        _userContext = userContext;
    }

    public IReadOnlyList<CustomerDebtPayment> Search(
        int? customerId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationDomainException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        return _debtPaymentRepo.Search(customerId, fromDate, toDate, status);
    }

    public CustomerDebtPayment? GetById(int paymentId)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu thu công nợ phải lớn hơn 0.");
        }

        return _debtPaymentRepo.GetById(paymentId);
    }

    /// <summary>
    /// Lập và hoàn tất phiếu thu công nợ khách hàng trong 1 giao dịch ACID.
    /// </summary>
    public CustomerDebtPayment CreateAndComplete(
        string paymentCode,
        int customerId,
        decimal paymentAmount,
        PaymentMethod paymentMethod = PaymentMethod.Cash,
        string? referenceNumber = null,
        string? notes = null,
        DateTime? paymentDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (string.IsNullOrWhiteSpace(paymentCode))
        {
            throw new ValidationDomainException("Mã phiếu thu công nợ không được để trống.");
        }

        if (customerId <= 0)
        {
            throw new ValidationDomainException("Vui lòng chọn khách hàng cần thu công nợ.");
        }

        string normalizedCode = paymentCode.Trim();
        if (_debtPaymentRepo.GetByCode(normalizedCode) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu thu '{normalizedCode}' đã tồn tại trong hệ thống.");
        }

        DateTime effectiveDate = paymentDate ?? DateTime.Now;
        var payment = new CustomerDebtPayment(
            paymentCode: normalizedCode,
            paymentDate: effectiveDate,
            customerId: customerId,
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
            Customer customer = _customerRepo.GetById(customerId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy khách hàng #{customerId}.");

            if (!customer.IsActive)
            {
                throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đã ngừng hoạt động.");
            }

            payment.Complete(customer.CurrentDebt, effectiveDate);
            _debtPaymentRepo.Insert(payment, _uow);

            UpdateCustomerDebt(customer, customer.CurrentDebt - paymentAmount, effectiveDate);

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
    /// Hủy phiếu thu công nợ trong vòng 24 giờ và hoàn lại dư nợ cho khách hàng (chỉ Admin).
    /// </summary>
    public CustomerDebtPayment Cancel(int paymentId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu thu cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        _uow.BeginTransaction();
        try
        {
            CustomerDebtPayment payment = _debtPaymentRepo.GetById(paymentId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu thu công nợ #{paymentId}.");

            bool wasCompleted = payment.Status == DocumentStatus.Completed;
            payment.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason);
            _debtPaymentRepo.Update(payment, _uow);

            if (wasCompleted)
            {
                Customer customer = _customerRepo.GetById(payment.CustomerId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy khách hàng #{payment.CustomerId}.");

                UpdateCustomerDebt(customer, customer.CurrentDebt + payment.PaymentAmount, effectiveCancelTime);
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

    private void UpdateCustomerDebt(Customer customer, decimal newDebt, DateTime timestamp)
    {
        customer.UpdateProfile(
            customer.FullName,
            customer.PhoneNumber,
            customer.Address,
            customer.CustomerGroupId,
            customer.DateOfBirth,
            customer.Gender,
            customer.CitizenId,
            customer.HealthInsuranceNumber,
            customer.AllergyNotes,
            currentDebt: newDebt,
            now: timestamp);
        _customerRepo.Update(customer, _uow);
    }
}
