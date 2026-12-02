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
public sealed record SaleItemRequest(
    int DrugId,
    int Quantity,
    int? UnitConversionId = null,
    int ConversionRate = 1,
    decimal? OverrideUnitPrice = null);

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
    bool OverrideNearExpiryLock = false,
    int RedeemedPoints = 0,
    decimal ManualDiscountAmount = 0m);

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
    private readonly IPromotionRepository? _promotionRepo;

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
        IWorkShiftRepository? shiftRepo = null,
        IPromotionRepository? promotionRepo = null)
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
        _promotionRepo = promotionRepo;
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
        var groupedItems = new Dictionary<int, List<SaleItemRequest>>();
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

            if (item.ConversionRate < 1)
            {
                throw new ValidationDomainException("Tỷ lệ quy đổi đơn vị phải lớn hơn hoặc bằng 1.");
            }

            if (item.OverrideUnitPrice.HasValue && item.OverrideUnitPrice.Value < 0)
            {
                throw new ValidationDomainException("Đơn giá bán không được âm.");
            }

            if (!groupedItems.TryGetValue(item.DrugId, out List<SaleItemRequest>? list))
            {
                list = [];
                groupedItems[item.DrugId] = list;
                orderedDrugIds.Add(item.DrugId);
            }

            list.Add(item);
        }

        IDiscountStrategy discountStrategy = _discountStrategyResolver.Resolve(request.DiscountStrategyCode);
        Promotion? appliedPromotion = discountStrategy switch
        {
            CatalogPromotionDiscountStrategy catalogPromotion => catalogPromotion.Promotion,
            MemberTierAndPromotionDiscountStrategy stackedPromotion => stackedPromotion.Promotion,
            _ => null
        };
        if (appliedPromotion is not null)
        {
            if (!appliedPromotion.HasRemainingUsage())
            {
                throw new BusinessRuleException(
                    $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' đã hết lượt sử dụng (BR14).");
            }

            if (!appliedPromotion.IsEffectiveOn(saleDate))
            {
                throw new BusinessRuleException(
                    $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' đang bị khóa hoặc đã hết hiệu lực tại ngày {saleDate:dd/MM/yyyy} (BR14).");
            }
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

            if (appliedPromotion is not null)
            {
                if (!appliedPromotion.IsEligibleForCustomer(customer))
                {
                    throw new BusinessRuleException(
                        $"Khách hàng không đạt hạng thành viên tối thiểu ({appliedPromotion.MinMemberTier}) để áp dụng khuyến mãi '{appliedPromotion.PromotionCode}' (BR14).");
                }

                if (appliedPromotion.ApplicableScope != PromotionApplicableScope.All)
                {
                    bool hasAnyMatchingDrug = drugMap.Values.Any(drug =>
                        appliedPromotion.ApplicableScope switch
                        {
                            PromotionApplicableScope.Category => drug.DrugGroupId == appliedPromotion.TargetCategoryId,
                            PromotionApplicableScope.Drug => drug.DrugId == appliedPromotion.TargetDrugId,
                            _ => false
                        });

                    bool hasEligibleNonRxDrug = drugMap.Values.Any(drug =>
                        !drug.IsPrescriptionDrug &&
                        (appliedPromotion.ApplicableScope switch
                        {
                            PromotionApplicableScope.Category => drug.DrugGroupId == appliedPromotion.TargetCategoryId,
                            PromotionApplicableScope.Drug => drug.DrugId == appliedPromotion.TargetDrugId,
                            _ => false
                        }));

                    if (!hasEligibleNonRxDrug)
                    {
                        string scopeError = hasAnyMatchingDrug
                            ? $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' không áp dụng cho thuốc kê đơn (Rx)."
                            : $"Giỏ hàng không có thuốc không kê đơn phù hợp phạm vi áp dụng của khuyến mãi '{appliedPromotion.PromotionCode}'.";
                        throw new BusinessRuleException(scopeError);
                    }
                }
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
                List<SaleItemRequest> lines = groupedItems[drugId];
                int quantity = 0;
                bool hasCustomPrice = false;
                decimal totalRevenue = 0m;

                foreach (SaleItemRequest line in lines)
                {
                    int rate = Math.Max(1, line.ConversionRate);
                    int lineBaseQty = checked(line.Quantity * rate);
                    quantity = checked(quantity + lineBaseQty);
                    if (line.OverrideUnitPrice.HasValue)
                    {
                        hasCustomPrice = true;
                        totalRevenue += line.Quantity * line.OverrideUnitPrice.Value;
                    }
                    else
                    {
                        totalRevenue += lineBaseQty * drug.ListPrice;
                    }
                }

                decimal effectiveBaseUnitPrice = hasCustomPrice
                    ? Math.Round(totalRevenue / quantity, 2, MidpointRounding.AwayFromZero)
                    : drug.ListPrice;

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
                        historicalUnitPrice: effectiveBaseUnitPrice,
                        historicalCostPrice: batchAlloc.HistoricalCostPrice,
                        now: saleDate);
                }
            }

            // Kiểm tra tính độc quyền giữa 3 hình thức giảm giá: Chiến lược/CTKM, Đổi điểm, Giảm giá tay
            bool hasStrategyDiscount = !string.IsNullOrWhiteSpace(request.DiscountStrategyCode)
                && !string.Equals(request.DiscountStrategyCode.Trim(), Invoice.DefaultDiscountStrategyCode, StringComparison.OrdinalIgnoreCase);

            if (request.RedeemedPoints < 0)
            {
                throw new ValidationDomainException("Số điểm tích lũy quy đổi không được âm.");
            }

            if (request.ManualDiscountAmount < 0m)
            {
                throw new ValidationDomainException("Số tiền giảm giá tay không được âm.");
            }

            int activeDiscountModes = (hasStrategyDiscount ? 1 : 0)
                + (request.RedeemedPoints > 0 ? 1 : 0)
                + (request.ManualDiscountAmount > 0m ? 1 : 0);

            if (activeDiscountModes > 1)
            {
                throw new BusinessRuleException(
                    "Chỉ được áp dụng 1 hình thức giảm giá trên mỗi hóa đơn (CTKM/Hạng thẻ, Đổi điểm tích lũy, hoặc Giảm giá tay).");
            }

            if (request.RedeemedPoints > 0)
            {
                if (customer is null)
                {
                    throw new BusinessRuleException("Vui lòng chọn khách hàng thành viên để sử dụng điểm tích lũy.");
                }

                if (request.RedeemedPoints > customer.LoyaltyPoints)
                {
                    throw new BusinessRuleException(
                        $"Khách hàng chỉ có {customer.LoyaltyPoints:#,##0} điểm, không đủ để đổi {request.RedeemedPoints:#,##0} điểm.");
                }

                decimal pointValue = _systemConfigProvider?.Current.LoyaltyPointRedemptionValue
                    ?? SystemBusinessConfig.DefaultLoyaltyPointRedemptionValue;
                int maxRedeemPercent = _systemConfigProvider?.Current.MaxLoyaltyRedeemPercent
                    ?? SystemBusinessConfig.DefaultMaxLoyaltyRedeemPercent;

                decimal redeemAmount = request.RedeemedPoints * pointValue;
                decimal maxAllowedAmount = decimal.Floor(invoice.Subtotal * maxRedeemPercent / 100m);

                if (redeemAmount > maxAllowedAmount)
                {
                    throw new BusinessRuleException(
                        $"Số tiền quy đổi điểm ({redeemAmount:#,##0} đ) vượt quá hạn mức tối đa {maxRedeemPercent}% giá trị đơn hàng ({maxAllowedAmount:#,##0} đ).");
                }

                if (redeemAmount > invoice.Subtotal)
                {
                    throw new BusinessRuleException("Số tiền quy đổi điểm không được vượt quá tạm tính hóa đơn.");
                }

                customer.DeductPoints(request.RedeemedPoints, saleDate);
                invoice.ApplyDiscountAmount(redeemAmount, $"POINTS:{request.RedeemedPoints}", saleDate);
            }
            else if (request.ManualDiscountAmount > 0m)
            {
                bool allowStaffManualDiscount = _systemConfigProvider?.Current.AllowStaffManualDiscount
                    ?? SystemBusinessConfig.DefaultAllowStaffManualDiscount;

                if (_userContext.Role != UserRole.Admin && !allowStaffManualDiscount)
                {
                    throw new UnauthorizedAccessDomainException(
                        [UserRole.Admin],
                        _userContext.Role,
                        "Cấu hình hệ thống hiện không cho phép nhân viên tự giảm giá tay tại quầy POS.");
                }

                if (request.ManualDiscountAmount > invoice.Subtotal)
                {
                    throw new BusinessRuleException(
                        $"Số tiền giảm giá tay ({request.ManualDiscountAmount:#,##0} đ) không được vượt quá tạm tính ({invoice.Subtotal:#,##0} đ).");
                }

                invoice.ApplyDiscountAmount(request.ManualDiscountAmount, "MANUAL", saleDate);
            }
            // Áp dụng GoF Strategy giảm giá & bảo toàn bất biến BR08
            else if (discountStrategy is CatalogPromotionDiscountStrategy catalogPromoStrategy)
            {
                decimal promoDiscount = catalogPromoStrategy.CalculateDiscountForDrugs(invoice, customer, drugMap);
                invoice.ApplyDiscountAmount(promoDiscount, catalogPromoStrategy.Code, saleDate);
            }
            else if (discountStrategy is MemberTierAndPromotionDiscountStrategy stackedPromoStrategy)
            {
                decimal stackedDiscount = stackedPromoStrategy.CalculateDiscountForDrugs(invoice, customer, drugMap);
                invoice.ApplyDiscountAmount(stackedDiscount, stackedPromoStrategy.Code, saleDate);
            }
            else
            {
                invoice.ApplyDiscount(discountStrategy, customer, saleDate);
            }

            // BR10: Tích điểm & tự động thăng hạng nếu có khách hàng thành viên
            if (customer is not null)
            {
                decimal? amountPerPoint = _systemConfigProvider?.Current.LoyaltyEarnAmountPerPoint;
                pointsEarned = customer.EarnPoints(invoice.TotalAmount, saleDate, amountPerPoint);
            }

            invoice.Complete(pointsEarned, saleDate);

            // Lưu Hóa đơn + Chi tiết trong cùng Transaction
            _invoiceRepo.Insert(invoice, _uow);

            if (appliedPromotion is not null)
            {
                _promotionRepo?.IncrementUsage(appliedPromotion.Id, saleDate, _uow);
            }

            // Cập nhật điểm & hạng khách hàng trong cùng Transaction
            if (customer is not null && (pointsEarned > 0 || request.RedeemedPoints > 0))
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

            if (wasCompleted && _promotionRepo is not null && TryExtractPromotionCode(invoice.DiscountStrategyCode, out string promoCode))
            {
                Promotion? promo = _promotionRepo.GetByCode(promoCode, _uow);
                if (promo is not null)
                {
                    _promotionRepo.DecrementUsage(promo.Id, effectiveCancelTime, _uow);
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

    private static bool TryExtractPromotionCode(string? strategyCode, out string promoCode)
    {
        promoCode = string.Empty;
        if (string.IsNullOrWhiteSpace(strategyCode))
        {
            return false;
        }

        string trimmed = strategyCode.Trim();
        if (MemberTierAndPromotionDiscountStrategy.HasPrefix(trimmed))
        {
            promoCode = MemberTierAndPromotionDiscountStrategy.ExtractPromotionCode(trimmed);
            return !string.IsNullOrWhiteSpace(promoCode);
        }

        if (trimmed.StartsWith(CatalogPromotionDiscountStrategy.CodePrefix, StringComparison.OrdinalIgnoreCase))
        {
            promoCode = CatalogPromotionDiscountStrategy.ExtractPromotionCode(trimmed);
            return !string.IsNullOrWhiteSpace(promoCode);
        }

        return false;
    }
}
