using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Một dòng thuốc khách hàng yêu cầu mua tại quầy POS.
/// </summary>
public sealed record SaleItemRequest(int DrugId, int Quantity);

/// <summary>
/// Yêu cầu thanh toán hóa đơn bán lẻ đi qua GoF Facade.
/// </summary>
public sealed record CompleteSaleRequest(
    string InvoiceCode,
    IReadOnlyList<SaleItemRequest> Items,
    int? CustomerId = null,
    string? DiscountStrategyCode = null,
    PaymentMethod PaymentMethod = PaymentMethod.Cash,
    string? Notes = null,
    DateTime? SaleDate = null,
    bool OverrideNearExpiryLock = false);

/// <summary>
/// Kết quả sau khi hoàn tất giao dịch bán thuốc nguyên tử xuyên phân hệ TV2 ↔ TV1.
/// </summary>
public sealed record CompleteSaleResult(
    Invoice Invoice,
    int PointsEarned,
    CustomerTier? PreviousTier,
    CustomerTier? CurrentTier);

/// <summary>
/// GoF Facade cầu nối xuyên phân hệ TV2 ↔ TV1 điều phối toàn bộ giao dịch Bán thuốc (UC07)
/// và Hủy hóa đơn hoàn kho (UC08) trong duy nhất 1 ACID Transaction (IUnitOfWork).
/// Chỉ phụ thuộc vào Interface trong Pharmacy.Shared (0 tham chiếu Pharmacy.Inventory / SQL / WinForms).
/// </summary>
public sealed class PharmacyCheckoutFacade
{
    private readonly IInventoryService _inventoryService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly IUnitOfWork _uow;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;
    private readonly IReturnReceiptRepository? _returnReceiptRepo;
    private readonly ISystemConfigProvider? _systemConfigProvider;
    private readonly IWorkShiftRepository? _shiftRepo;

    public PharmacyCheckoutFacade(
        IInventoryService inventoryService,
        IInventoryQueryService inventoryQueryService,
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        DiscountStrategyResolver discountStrategyResolver,
        IUnitOfWork uow,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext,
        IReturnReceiptRepository? returnReceiptRepo = null,
        ISystemConfigProvider? systemConfigProvider = null,
        IWorkShiftRepository? shiftRepo = null)
    {
        ArgumentNullException.ThrowIfNull(inventoryService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(invoiceRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _inventoryService = inventoryService;
        _inventoryQueryService = inventoryQueryService;
        _invoiceRepo = invoiceRepo;
        _customerRepo = customerRepo;
        _discountStrategyResolver = discountStrategyResolver;
        _uow = uow;
        _eventBus = eventBus;
        _userContext = userContext;
        _returnReceiptRepo = returnReceiptRepo;
        _systemConfigProvider = systemConfigProvider;
        _shiftRepo = shiftRepo;
    }

    /// <summary>
    /// UC07: Bán thuốc xuyên phân hệ TV2 → TV1:
    /// RBAC (Admin/Pharmacist) → BeginTransaction → AllocateAndDeductFefo (TV1) →
    /// Snapshot giá &amp; Strategy (BR08) → Insert Invoice + EarnPoints Customer (BR10) → Commit → Publish Events.
    /// Bất kỳ lỗi nào ở giữa đều Rollback sạch cả tồn kho DrugBatch bên TV1 và rethrow.
    /// </summary>
    public CompleteSaleResult CompleteSale(CompleteSaleRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.InvoiceCode))
        {
            throw new ValidationDomainException("Mã hóa đơn không được để trống.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Hóa đơn bán thuốc phải có ít nhất một dòng thuốc.");
        }

        DateTime saleDate = request.SaleDate ?? DateTime.Now;

        if (request.OverrideNearExpiryLock)
        {
            if (_userContext.Role != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    _userContext.Role,
                    "Chỉ Admin mới có quyền mở khóa xuất bán lô thuốc đang bị khóa cận hạn.");
            }

            if (_systemConfigProvider is not null && !_systemConfigProvider.Current.AllowAdminOverrideNearExpiryLock)
            {
                throw new BusinessRuleException("Cấu hình hệ thống hiện không cho phép mở khóa xuất bán lô cận hạn.");
            }
        }

        // Gộp các dòng trùng DrugId để phân bổ FEFO & đối chiếu đơn Rx chính xác
        var mergedItems = new Dictionary<int, int>();
        var orderedDrugIds = new List<int>();
        foreach (SaleItemRequest item in request.Items)
        {
            if (item.DrugId <= 0)
            {
                throw new ValidationDomainException("Mã thuốc cần bán phải lớn hơn 0.");
            }

            if (item.Quantity <= 0)
            {
                throw new ValidationDomainException("Số lượng bán của từng thuốc phải lớn hơn 0.");
            }

            if (mergedItems.TryGetValue(item.DrugId, out int existingQty))
            {
                mergedItems[item.DrugId] = checked(existingQty + item.Quantity);
            }
            else
            {
                mergedItems[item.DrugId] = item.Quantity;
                orderedDrugIds.Add(item.DrugId);
            }
        }

        IDiscountStrategy discountStrategy = _discountStrategyResolver.Resolve(request.DiscountStrategyCode);
        Promotion? appliedPromotion = discountStrategy switch
        {
            CatalogPromotionDiscountStrategy catalogPromotion => catalogPromotion.Promotion,
            MemberTierAndPromotionDiscountStrategy stackedPromotion => stackedPromotion.Promotion,
            _ => null
        };
        if (appliedPromotion is not null && !appliedPromotion.IsEffectiveOn(saleDate))
        {
            throw new BusinessRuleException(
                $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' đang bị khóa hoặc đã hết hiệu lực tại ngày {saleDate:dd/MM/yyyy} (BR14).");
        }

        // Tra cứu thuốc qua IInventoryQueryService (ISP — chỉ đọc TV1)
        var drugMap = new Dictionary<int, DrugSummaryDto>();
        foreach (int drugId in orderedDrugIds)
        {
            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(drugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thông tin thuốc #{drugId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể xuất bán.");
            }

            drugMap[drugId] = drug;
        }

        Customer? customer = null;
        CustomerTier? previousTier = null;
        int pointsEarned = 0;
        Invoice invoice;

        _uow.BeginTransaction();
        try
        {
            int? activeShiftId = null;
            if (_shiftRepo is not null)
            {
                WorkShift openShift = _shiftRepo.GetCurrentOpen(_uow)
                    ?? throw new BusinessRuleException("Chưa có ca làm việc nào đang mở. Vui lòng mở ca trước khi thanh toán hóa đơn POS.");
                activeShiftId = openShift.Id;
            }

            // Đọc Customer bên trong ACID transaction (_uow) để tránh Lost Update điểm/hạng
            if (request.CustomerId.HasValue)
            {
                customer = LoadCustomerWithinTransaction(request.CustomerId.Value)
                    ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{request.CustomerId.Value}.");

                if (!customer.IsActive)
                {
                    throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ở trạng thái ngừng hoạt động.");
                }

                previousTier = customer.MemberTier;
            }

            // Cảnh báo tương tác thuốc / trùng hoạt chất được hiển thị qua ClinicalSafetyAdvisor trên POS (không chặn bán).

            invoice = new Invoice(
                invoiceCode: request.InvoiceCode,
                documentDate: saleDate,
                createdByUserId: actorUserId,
                customerId: customer?.Id,
                paymentMethod: request.PaymentMethod,
                notes: request.Notes,
                createdAt: saleDate,
                shiftId: activeShiftId);

            // Gọi TV1 phân bổ và trừ kho theo FEFO trong CÙNG IUnitOfWork Transaction
            foreach (int drugId in orderedDrugIds)
            {
                DrugSummaryDto drug = drugMap[drugId];
                int quantity = mergedItems[drugId];

                IReadOnlyList<BatchAllocationResult> allocations = request.OverrideNearExpiryLock
                    ? _inventoryService.AllocateAndDeductFefo(drugId, quantity, saleDate, _uow, overrideNearExpiryLock: true)
                    : _inventoryService.AllocateAndDeductFefo(drugId, quantity, saleDate, _uow);

                if (allocations is null || allocations.Count == 0)
                {
                    throw new InsufficientStockException(drugId, quantity, 0);
                }

                foreach (BatchAllocationResult batchAlloc in allocations)
                {
                    invoice.AddLineItem(
                        drugId: batchAlloc.DrugId,
                        batchId: batchAlloc.BatchId,
                        quantity: batchAlloc.AllocatedQuantity,
                        historicalUnitPrice: drug.ListPrice,
                        historicalCostPrice: batchAlloc.HistoricalCostPrice,
                        now: saleDate);
                }
            }

            // Áp dụng GoF Strategy giảm giá & bảo toàn bất biến BR08
            invoice.ApplyDiscount(discountStrategy, customer, saleDate);

            // BR10: Tích điểm & tự động thăng hạng nếu có khách hàng thành viên
            if (customer is not null)
            {
                decimal? amountPerPoint = _systemConfigProvider?.Current.LoyaltyEarnAmountPerPoint;
                pointsEarned = customer.EarnPoints(invoice.TotalAmount, saleDate, amountPerPoint);
            }

            invoice.Complete(pointsEarned, saleDate);

            // Lưu Hóa đơn + Chi tiết trong cùng Transaction
            _invoiceRepo.Insert(invoice, _uow);

            // Cập nhật điểm & hạng khách hàng trong cùng Transaction
            if (customer is not null && pointsEarned > 0)
            {
                _customerRepo.UpdateLoyalty(
                    customer.Id,
                    customer.LoyaltyPoints,
                    customer.MemberTier,
                    saleDate,
                    _uow);
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        // Chỉ phát sự kiện sau khi Transaction Commit thành công
        _eventBus.Publish(new InvoiceCompletedEvent(
            InvoiceId: invoice.Id,
            InvoiceCode: invoice.InvoiceCode,
            CustomerId: invoice.CustomerId,
            TotalAmount: invoice.TotalAmount,
            CompletedAt: saleDate));

        if (customer is not null && previousTier.HasValue && customer.MemberTier != previousTier.Value)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                CustomerId: customer.Id,
                CustomerCode: customer.CustomerCode,
                FullName: customer.FullName,
                PreviousTier: previousTier.Value,
                NewTier: customer.MemberTier,
                CurrentPoints: customer.LoyaltyPoints,
                ChangedAt: saleDate));
        }

        return new CompleteSaleResult(
            Invoice: invoice,
            PointsEarned: pointsEarned,
            PreviousTier: previousTier,
            CurrentTier: customer?.MemberTier);
    }

    /// <summary>
    /// UC08: Hủy Hóa đơn &amp; Hoàn tồn kho xuyên phân hệ TV2 → TV1:
    /// RBAC (chỉ Admin) → State Guard BR09 (cấm hủy 2 lần, ≤ 24 giờ) →
    /// BeginTransaction → Update Invoice=Cancelled → RestoreBatchStock (TV1) → DeductPoints Customer → Commit → Publish Event.
    /// Lỗi ở bất kỳ bước nào đều Rollback sạch 100% và rethrow.
    /// </summary>
    public Invoice CancelInvoice(int invoiceId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (invoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn cần hủy phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy hóa đơn không được để trống.");
        }

        Invoice invoice = _invoiceRepo.GetById(invoiceId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn #{invoiceId}.");

        bool wasCompleted = invoice.Status == DocumentStatus.Completed;
        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        // BR09 State Guard: cấm hủy lần 2, kiểm tra Admin & thời hạn hủy theo cấu hình hệ thống
        int? cancelWindowHours = _systemConfigProvider?.Current.InvoiceCancelWindowHours;
        invoice.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason, cancelWindowHours);

        if (_returnReceiptRepo is not null)
        {
            IReadOnlyList<ReturnReceipt> existingReturns = _returnReceiptRepo.GetByOriginalInvoiceId(invoiceId);
            if (existingReturns.Any(r => r.Status == DocumentStatus.Completed || r.Status == DocumentStatus.Draft))
            {
                throw new BusinessRuleException(
                    "Không thể hủy hóa đơn đã phát sinh phiếu đổi trả hàng (BR09/BR15).");
            }
        }

        IReadOnlyList<BatchRestoreRequest> restoreRequests = wasCompleted
            ? invoice.Items
                .Select(line => new BatchRestoreRequest(line.BatchId, line.Quantity))
                .ToList()
                .AsReadOnly()
            : Array.Empty<BatchRestoreRequest>();

        Customer? customer = null;
        CustomerTier? previousTier = null;

        _uow.BeginTransaction();
        try
        {
            _invoiceRepo.UpdateStatusAndCancellation(invoice, _uow);

            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests, _uow);
            }

            if (wasCompleted && invoice.CustomerId.HasValue && invoice.EarnedPoints > 0)
            {
                customer = LoadCustomerWithinTransaction(invoice.CustomerId.Value);
                if (customer is not null)
                {
                    previousTier = customer.MemberTier;
                    int deducted = customer.DeductPoints(invoice.EarnedPoints, effectiveCancelTime);
                    if (deducted > 0)
                    {
                        _customerRepo.UpdateLoyalty(
                            customer.Id,
                            customer.LoyaltyPoints,
                            customer.MemberTier,
                            effectiveCancelTime,
                            _uow);
                    }
                }
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        _eventBus.Publish(new InvoiceCancelledEvent(
            InvoiceId: invoice.Id,
            InvoiceCode: invoice.InvoiceCode,
            CustomerId: invoice.CustomerId,
            TotalAmount: invoice.TotalAmount,
            CancelledAt: effectiveCancelTime,
            Reason: invoice.CancelReason ?? reason.Trim(),
            WasCompleted: wasCompleted));

        if (customer is not null && previousTier.HasValue && customer.MemberTier != previousTier.Value)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                CustomerId: customer.Id,
                CustomerCode: customer.CustomerCode,
                FullName: customer.FullName,
                PreviousTier: previousTier.Value,
                NewTier: customer.MemberTier,
                CurrentPoints: customer.LoyaltyPoints,
                ChangedAt: effectiveCancelTime));
        }

        return invoice;
    }

    private Customer? LoadCustomerWithinTransaction(int customerId)
    {
        return _customerRepo.GetById(customerId, _uow)
            ?? _customerRepo.GetById(customerId);
    }
}
