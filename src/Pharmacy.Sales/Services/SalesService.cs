using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Bản xem trước tính tiền động trên giao diện POS theo chiến lược giảm giá (IDiscountStrategy).
/// </summary>
public sealed record DiscountPreviewResult(
    string StrategyCode,
    string StrategyDisplayName,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    int EstimatedPoints);

/// <summary>
/// Dịch vụ tra cứu, xem trước giảm giá và điều phối hủy hóa đơn (RBAC chặt tại tầng Service).
/// </summary>
public sealed class SalesService
{
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly ICurrentUserContext _userContext;

    public SalesService(
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        DiscountStrategyResolver discountStrategyResolver,
        PharmacyCheckoutFacade checkoutFacade,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(invoiceRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(checkoutFacade);
        ArgumentNullException.ThrowIfNull(userContext);

        _invoiceRepo = invoiceRepo;
        _customerRepo = customerRepo;
        _discountStrategyResolver = discountStrategyResolver;
        _checkoutFacade = checkoutFacade;
        _userContext = userContext;
    }

    public Invoice? GetById(int invoiceId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (invoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn phải lớn hơn 0.");
        }

        return _invoiceRepo.GetById(invoiceId);
    }

    public Invoice? GetByCode(string invoiceCode)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (string.IsNullOrWhiteSpace(invoiceCode))
        {
            throw new ValidationDomainException("Mã hóa đơn cần tìm không được để trống.");
        }

        return _invoiceRepo.GetByCode(invoiceCode.Trim());
    }

    public IReadOnlyList<Invoice> SearchInvoices(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        int? createdByUserId = null,
        DocumentStatus? status = null,
        bool? isPrescriptionSale = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày không được lớn hơn đến ngày.");
        }

        return _invoiceRepo.Search(fromDate, toDate, customerId, createdByUserId, status, isPrescriptionSale, keyword);
    }

    public IReadOnlyList<IDiscountStrategy> GetAvailableDiscountStrategies(DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _discountStrategyResolver.GetAllStrategiesWithCatalogPromotions(asOfDate);
    }

    /// <summary>
    /// Xem trước số tiền giảm giá và điểm dự kiến ngay khi người dùng thay đổi giỏ hàng hoặc chọn Strategy/CTKM trên POS.
    /// </summary>
    public DiscountPreviewResult PreviewDiscount(
        decimal subtotal,
        string? strategyCode,
        int? customerId = null,
        DateTime? saleDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (subtotal < 0m)
        {
            throw new ValidationDomainException("Tạm tính không được âm.");
        }

        IDiscountStrategy strategy = _discountStrategyResolver.Resolve(strategyCode);
        Customer? customer = customerId.HasValue ? _customerRepo.GetById(customerId.Value) : null;
        DateTime effectiveTime = saleDate ?? DateTime.Now;

        var previewInvoice = new Invoice(
            invoiceCode: "PREVIEW",
            documentDate: effectiveTime,
            createdByUserId: actorUserId,
            customerId: customer?.Id,
            subtotal: subtotal,
            discountAmount: 0m);

        decimal discount = strategy.CalculateDiscount(previewInvoice, customer);
        if (discount < 0m)
        {
            discount = 0m;
        }
        else if (discount > subtotal)
        {
            discount = subtotal;
        }

        decimal payable = subtotal - discount;
        int estimatedPoints = customer is not null ? Customer.CalculatePointsFromAmount(payable) : 0;

        return new DiscountPreviewResult(
            StrategyCode: strategy.Code,
            StrategyDisplayName: strategy.DisplayName,
            Subtotal: subtotal,
            DiscountAmount: discount,
            TotalAmount: payable,
            EstimatedPoints: estimatedPoints);
    }

    /// <summary>
    /// Hủy hóa đơn (UC08, BR09): chặn RBAC chỉ Admin ở dòng đầu tiên, ủy quyền Facade chạy ACID hoàn kho TV1 &amp; trừ điểm KH.
    /// </summary>
    public Invoice CancelInvoice(int invoiceId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return _checkoutFacade.CancelInvoice(invoiceId, reason, cancelTime);
    }
}
