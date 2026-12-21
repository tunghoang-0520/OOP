using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dòng giỏ hàng tối giản phục vụ xem trước giảm giá theo phạm vi CTKM trên POS.
/// </summary>
public sealed record PreviewCartLine(int DrugId, int Quantity, decimal? UnitPrice = null);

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
    private readonly IInventoryQueryService? _inventoryQueryService;
    private readonly ISystemConfigProvider? _systemConfigProvider;

    public SalesService(
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        DiscountStrategyResolver discountStrategyResolver,
        PharmacyCheckoutFacade checkoutFacade,
        ICurrentUserContext userContext,
        IInventoryQueryService? inventoryQueryService = null,
        ISystemConfigProvider? systemConfigProvider = null)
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
        _inventoryQueryService = inventoryQueryService;
        _systemConfigProvider = systemConfigProvider;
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

    public IReadOnlyList<Invoice> SearchInvoices(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        int? createdByUserId = null,
        DocumentStatus? status = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày không được lớn hơn đến ngày.");
        }

        return _invoiceRepo.Search(fromDate, toDate, customerId, createdByUserId, status, keyword);
    }

    public IReadOnlyList<InvoiceManagementSummaryDto> SearchManagementSummaries(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        PaymentMethod? paymentMethod = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày không được lớn hơn đến ngày.");
        }

        return _invoiceRepo.SearchManagementSummaries(fromDate, toDate, status, paymentMethod, keyword);
    }

    public InvoiceManagementDetailDto? GetManagementDetail(int invoiceId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (invoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn phải lớn hơn 0.");
        }

        return _invoiceRepo.GetManagementDetail(invoiceId);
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
        DateTime? saleDate = null,
        IReadOnlyList<PreviewCartLine>? items = null)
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

        decimal discount;
        if (items is { Count: > 0 }
            && _inventoryQueryService is not null
            && strategy is CatalogPromotionDiscountStrategy)
        {
            var drugMap = new Dictionary<int, DrugSummaryDto>();
            int syntheticBatchId = 1;
            foreach (PreviewCartLine line in items)
            {
                if (line.DrugId <= 0 || line.Quantity <= 0)
                {
                    continue;
                }

                if (!drugMap.TryGetValue(line.DrugId, out DrugSummaryDto? drug))
                {
                    drug = _inventoryQueryService.GetDrugInfo(line.DrugId);
                    if (drug is null)
                    {
                        continue;
                    }

                    drugMap[line.DrugId] = drug;
                }

                decimal unitPrice = line.UnitPrice is > 0m ? line.UnitPrice.Value : drug.ListPrice;
                if (unitPrice <= 0m)
                {
                    continue;
                }

                previewInvoice.AddLineItem(
                    drugId: line.DrugId,
                    batchId: syntheticBatchId++,
                    quantity: line.Quantity,
                    historicalUnitPrice: unitPrice,
                    historicalCostPrice: 0m,
                    now: effectiveTime);
            }

            discount = strategy switch
            {
                CatalogPromotionDiscountStrategy catalogPromo when previewInvoice.Items.Count > 0
                    => catalogPromo.CalculateDiscountForDrugs(previewInvoice, customer, drugMap),
                _ => strategy.CalculateDiscount(previewInvoice, customer)
            };
        }
        else
        {
            discount = strategy.CalculateDiscount(previewInvoice, customer);
        }

        decimal effectiveSubtotal = previewInvoice.Items.Count > 0 ? previewInvoice.Subtotal : subtotal;
        if (discount < 0m)
        {
            discount = 0m;
        }
        else if (discount > effectiveSubtotal)
        {
            discount = effectiveSubtotal;
        }

        decimal payable = effectiveSubtotal - discount;
        int estimatedPoints = customer is not null
            ? Customer.CalculatePointsFromAmount(payable, _systemConfigProvider?.Current.LoyaltyEarnAmountPerPoint)
            : 0;

        return new DiscountPreviewResult(
            StrategyCode: strategy.Code,
            StrategyDisplayName: strategy.DisplayName,
            Subtotal: effectiveSubtotal,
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
