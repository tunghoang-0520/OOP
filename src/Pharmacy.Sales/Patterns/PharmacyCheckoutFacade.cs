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
/// Yêu cầu thanh toán hóa đơn bán lẻ OTC/Rx đi qua GoF Facade.
/// </summary>
public sealed record CompleteSaleRequest(
    string InvoiceCode,
    IReadOnlyList<SaleItemRequest> Items,
    int? CustomerId = null,
    int? PrescriptionId = null,
    string? DiscountStrategyCode = null,
    PaymentMethod PaymentMethod = PaymentMethod.Cash,
    string? Notes = null,
    DateTime? SaleDate = null);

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
    private readonly IPrescriptionRepository _prescriptionRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly IUnitOfWork _uow;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;

    public PharmacyCheckoutFacade(
        IInventoryService inventoryService,
        IInventoryQueryService inventoryQueryService,
        IInvoiceRepository invoiceRepo,
        IPrescriptionRepository prescriptionRepo,
        ICustomerRepository customerRepo,
        DiscountStrategyResolver discountStrategyResolver,
        IUnitOfWork uow,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(inventoryService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(invoiceRepo);
        ArgumentNullException.ThrowIfNull(prescriptionRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _inventoryService = inventoryService;
        _inventoryQueryService = inventoryQueryService;
        _invoiceRepo = invoiceRepo;
        _prescriptionRepo = prescriptionRepo;
        _customerRepo = customerRepo;
        _discountStrategyResolver = discountStrategyResolver;
        _uow = uow;
        _eventBus = eventBus;
        _userContext = userContext;
    }

    /// <summary>
    /// UC07: Bán thuốc OTC/Rx xuyên phân hệ TV2 → TV1:
    /// RBAC (Admin/Pharmacist) → BR07 (dị ứng) → BR06 (đơn Rx ≤ 5 ngày, ≤ SL kê) →
    /// BeginTransaction → AllocateAndDeductFefo (TV1) → Snapshot giá &amp; Strategy (BR08) →
    /// Insert Invoice + Fulfill Prescription + EarnPoints Customer (BR10) → Commit → Publish Events.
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
        if (discountStrategy is CatalogPromotionDiscountStrategy catalogPromotion
            && !catalogPromotion.Promotion.IsEffectiveOn(saleDate))
        {
            throw new BusinessRuleException(
                $"Chương trình khuyến mãi '{catalogPromotion.Promotion.PromotionCode}' đang bị khóa hoặc đã hết hiệu lực tại ngày {saleDate:dd/MM/yyyy} (BR14).");
        }

        Customer? customer = null;
        if (request.CustomerId.HasValue)
        {
            customer = _customerRepo.GetById(request.CustomerId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{request.CustomerId.Value}.");

            if (!customer.IsActive)
            {
                throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ở trạng thái ngừng hoạt động.");
            }
        }

        // Tra cứu thuốc qua IInventoryQueryService (ISP — chỉ đọc TV1), kiểm BR07 dị ứng & lọc thuốc Rx
        var drugMap = new Dictionary<int, DrugSummaryDto>();
        var rxQuantitiesByDrug = new Dictionary<int, int>();
        foreach (int drugId in orderedDrugIds)
        {
            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(drugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thông tin thuốc #{drugId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể xuất bán.");
            }

            // BR07: Chặn bán nếu khách hàng dị ứng với hoạt chất của thuốc
            customer?.EnsureNoAllergyConflict(drug.ActiveIngredient);

            drugMap[drugId] = drug;
            if (drug.IsPrescriptionOnly)
            {
                rxQuantitiesByDrug[drugId] = mergedItems[drugId];
            }
        }

        // BR06: Kiểm tra bắt buộc đơn thuốc Rx hợp lệ (Pending, ≤ 5 ngày, SL bán ≤ SL kê)
        Prescription? prescription = null;
        if (rxQuantitiesByDrug.Count > 0)
        {
            if (!request.PrescriptionId.HasValue)
            {
                throw new BusinessRuleException(
                    "Hóa đơn chứa thuốc kê đơn (Rx), bắt buộc phải gắn đơn thuốc bác sĩ hợp lệ (BR06).");
            }

            prescription = _prescriptionRepo.GetById(request.PrescriptionId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc Rx #{request.PrescriptionId.Value} (BR06).");

            if (customer is not null && prescription.CustomerId != customer.Id)
            {
                throw new BusinessRuleException(
                    $"Đơn thuốc {prescription.PrescriptionCode} thuộc khách hàng #{prescription.CustomerId}, không khớp khách hàng đang mua #{customer.Id} (BR06).");
            }

            prescription.ValidateMatchesSaleItems(rxQuantitiesByDrug, saleDate);
        }
        else if (request.PrescriptionId.HasValue)
        {
            prescription = _prescriptionRepo.GetById(request.PrescriptionId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{request.PrescriptionId.Value}.");

            if (customer is not null && prescription.CustomerId != customer.Id)
            {
                throw new BusinessRuleException(
                    $"Đơn thuốc {prescription.PrescriptionCode} không thuộc khách hàng #{customer.Id}.");
            }

            prescription.EnsureValidForDispensing(saleDate);
        }

        CustomerTier? previousTier = customer?.MemberTier;
        int pointsEarned = 0;
        Invoice invoice;

        _uow.BeginTransaction();
        try
        {
            invoice = new Invoice(
                invoiceCode: request.InvoiceCode,
                documentDate: saleDate,
                createdByUserId: actorUserId,
                customerId: customer?.Id,
                prescriptionId: prescription?.Id,
                paymentMethod: request.PaymentMethod,
                notes: request.Notes,
                createdAt: saleDate);

            // Gọi TV1 phân bổ và trừ kho theo FEFO trong CÙNG IUnitOfWork Transaction
            foreach (int drugId in orderedDrugIds)
            {
                DrugSummaryDto drug = drugMap[drugId];
                int quantity = mergedItems[drugId];

                IReadOnlyList<BatchAllocationResult> allocations =
                    _inventoryService.AllocateAndDeductFefo(drugId, quantity, saleDate, _uow);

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
                pointsEarned = customer.EarnPoints(invoice.TotalAmount, saleDate);
            }

            invoice.Complete(pointsEarned, saleDate);

            // Lưu Hóa đơn + Chi tiết trong cùng Transaction
            _invoiceRepo.Insert(invoice, _uow);

            // Đánh dấu Đơn thuốc Rx đã cấp phát
            if (prescription is not null)
            {
                prescription.MarkFulfilled(saleDate, saleDate);
                _prescriptionRepo.UpdateStatus(
                    prescription.Id,
                    prescription.PrescriptionStatus,
                    prescription.Notes,
                    saleDate,
                    _uow);
            }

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

        if (prescription is not null)
        {
            _eventBus.Publish(new PrescriptionFulfilledEvent(
                PrescriptionId: prescription.Id,
                PrescriptionCode: prescription.PrescriptionCode,
                InvoiceId: invoice.Id,
                CustomerId: prescription.CustomerId,
                FulfilledAt: saleDate));
        }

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

        // BR09 State Guard: cấm hủy lần 2, kiểm tra Admin & thời hạn 24 giờ
        invoice.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason);

        IReadOnlyList<BatchRestoreRequest> restoreRequests = wasCompleted
            ? invoice.Items
                .Select(line => new BatchRestoreRequest(line.BatchId, line.Quantity))
                .ToList()
                .AsReadOnly()
            : Array.Empty<BatchRestoreRequest>();

        Customer? customer = null;
        CustomerTier? previousTier = null;
        if (wasCompleted && invoice.CustomerId.HasValue && invoice.EarnedPoints > 0)
        {
            customer = _customerRepo.GetById(invoice.CustomerId.Value);
            previousTier = customer?.MemberTier;
        }

        _uow.BeginTransaction();
        try
        {
            _invoiceRepo.UpdateStatusAndCancellation(invoice, _uow);

            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests, _uow);
            }

            if (customer is not null && invoice.EarnedPoints > 0)
            {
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
            Reason: invoice.CancelReason ?? reason.Trim()));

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
}
