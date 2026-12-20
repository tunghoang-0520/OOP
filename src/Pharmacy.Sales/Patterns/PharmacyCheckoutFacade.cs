using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Patterns;

// Facade điều phối giao dịch bán thuốc (UC07) và hủy hóa đơn (UC08) trong 1 ACID Transaction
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
        ISystemConfigProvider? systemConfigProvider = null)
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
    }

    public CompleteSaleResult CompleteSale(CompleteSaleRequest request)
    {
        int actorUserId = CheckoutValidationHelper.AuthorizeAndValidateSaleRequest(_userContext, _systemConfigProvider, request, out DateTime saleDate);
        Dictionary<int, List<SaleItemRequest>> groupedItems = CheckoutValidationHelper.GroupAndValidateItems(request.Items, out List<int> orderedDrugIds);
        IDiscountStrategy discountStrategy = _discountStrategyResolver.Resolve(request.DiscountStrategyCode);
        Dictionary<int, DrugSummaryDto> drugMap = CheckoutValidationHelper.LoadActiveDrugs(_inventoryQueryService, orderedDrugIds);

        Invoice invoice = ExecuteSaleTransaction(
            request, actorUserId, saleDate, groupedItems, orderedDrugIds,
            discountStrategy, drugMap,
            out Customer? customer, out CustomerTier? previousTier, out int pointsEarned);

        // Observer: chỉ phát sự kiện sau khi Transaction Commit thành công
        _eventBus.Publish(new InvoiceCompletedEvent(invoice.Id, invoice.InvoiceCode, invoice.CustomerId, invoice.TotalAmount, saleDate));

        return new CompleteSaleResult(invoice, pointsEarned, previousTier, customer?.MemberTier);
    }

    public Invoice CancelInvoice(int invoiceId, string reason, DateTime? cancelTime = null)
    {
        int actorUserId = CheckoutValidationHelper.ValidateCancelRequest(_userContext, invoiceId, reason);
        Invoice invoice = _invoiceRepo.GetById(invoiceId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn #{invoiceId}.");

        bool wasCompleted = invoice.Status == DocumentStatus.Completed;
        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        // BR09: cấm hủy lần 2 và kiểm tra thời hạn hủy cho phép
        invoice.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason, _systemConfigProvider?.Current.InvoiceCancelWindowHours);
        EnsureNoActiveReturnReceipts(invoiceId);

        ExecuteCancelTransaction(invoice, wasCompleted, effectiveCancelTime);

        _eventBus.Publish(new InvoiceCancelledEvent(
            invoice.Id, invoice.InvoiceCode, invoice.CustomerId, invoice.TotalAmount,
            effectiveCancelTime, invoice.CancelReason ?? reason.Trim(), wasCompleted));

        return invoice;
    }

    private Invoice ExecuteSaleTransaction(
        CompleteSaleRequest request,
        int actorUserId,
        DateTime saleDate,
        Dictionary<int, List<SaleItemRequest>> groupedItems,
        List<int> orderedDrugIds,
        IDiscountStrategy discountStrategy,
        Dictionary<int, DrugSummaryDto> drugMap,
        out Customer? customer,
        out CustomerTier? previousTier,
        out int pointsEarned)
    {
        customer = null;
        previousTier = null;
        pointsEarned = 0;

        // ACID Transaction: trừ kho FEFO + lưu hóa đơn + cập nhật điểm trong 1 Unit of Work
        _uow.BeginTransaction();
        try
        {
            customer = LoadAndValidateCustomerInTransaction(request.CustomerId, out previousTier);

            var invoice = new Invoice(
                invoiceCode: request.InvoiceCode,
                documentDate: saleDate,
                createdByUserId: actorUserId,
                customerId: customer?.Id,
                paymentMethod: request.PaymentMethod,
                notes: request.Notes,
                createdAt: saleDate);

            AllocateAndAddInvoiceLines(invoice, orderedDrugIds, groupedItems, drugMap, saleDate, request.OverrideNearExpiryLock);
            CheckoutDiscountApplier.ApplyInvoiceDiscount(request, invoice, customer, discountStrategy, _userContext, _systemConfigProvider, saleDate);

            // BR10: tích điểm & thăng hạng thành viên
            if (customer is not null)
            {
                pointsEarned = customer.EarnPoints(invoice.TotalAmount, saleDate, _systemConfigProvider?.Current.LoyaltyEarnAmountPerPoint);
            }

            invoice.Complete(pointsEarned, saleDate);
            _invoiceRepo.Insert(invoice, _uow);

            if (customer is not null && (pointsEarned > 0 || request.RedeemedPoints > 0))
            {
                _customerRepo.UpdateLoyalty(customer.Id, customer.LoyaltyPoints, customer.MemberTier, saleDate, _uow);
            }

            _uow.Commit();
            return invoice;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    private void AllocateAndAddInvoiceLines(
        Invoice invoice,
        List<int> orderedDrugIds,
        Dictionary<int, List<SaleItemRequest>> groupedItems,
        Dictionary<int, DrugSummaryDto> drugMap,
        DateTime saleDate,
        bool overrideNearExpiryLock)
    {
        foreach (int drugId in orderedDrugIds)
        {
            DrugSummaryDto drug = drugMap[drugId];
            int quantity = 0;
            bool hasCustomPrice = false;
            decimal totalRevenue = 0m;

            foreach (SaleItemRequest line in groupedItems[drugId])
            {
                decimal? authoritativeUnitPrice = null;
                if (line.OverrideUnitPrice.HasValue && line.OverrideUnitPrice.Value > 0m && _systemConfigProvider?.Current.AllowStaffManualDiscount == true)
                {
                    authoritativeUnitPrice = line.OverrideUnitPrice.Value;
                }

                quantity = checked(quantity + line.Quantity);
                if (authoritativeUnitPrice.HasValue)
                {
                    hasCustomPrice = true;
                    totalRevenue += line.Quantity * authoritativeUnitPrice.Value;
                }
                else
                {
                    totalRevenue += line.Quantity * drug.ListPrice;
                }
            }

            decimal effectiveBaseUnitPrice = hasCustomPrice
                ? Math.Round(totalRevenue / quantity, 2, MidpointRounding.AwayFromZero)
                : drug.ListPrice;

            // FEFO: ưu tiên xuất lô có hạn sử dụng gần nhất
            IReadOnlyList<BatchAllocationResult> allocations = overrideNearExpiryLock
                ? _inventoryService.AllocateAndDeductFefo(drugId, quantity, saleDate, _uow, overrideNearExpiryLock: true)
                : _inventoryService.AllocateAndDeductFefo(drugId, quantity, saleDate, _uow);

            if (allocations is null || allocations.Count == 0)
            {
                throw new InsufficientStockException(drugId, quantity, 0);
            }

            foreach (BatchAllocationResult batchAlloc in allocations)
            {
                invoice.AddLineItem(batchAlloc.DrugId, batchAlloc.BatchId, batchAlloc.AllocatedQuantity, effectiveBaseUnitPrice, batchAlloc.HistoricalCostPrice, saleDate);
            }
        }
    }

    private void ExecuteCancelTransaction(
        Invoice invoice,
        bool wasCompleted,
        DateTime effectiveCancelTime)
    {
        IReadOnlyList<BatchRestoreRequest> restoreRequests = wasCompleted
            ? invoice.Items.Select(line => new BatchRestoreRequest(line.BatchId, line.Quantity)).ToList().AsReadOnly()
            : Array.Empty<BatchRestoreRequest>();

        _uow.BeginTransaction();
        try
        {
            _invoiceRepo.UpdateStatusAndCancellation(invoice, _uow);

            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests, _uow);
            }

            if (wasCompleted && invoice.CustomerId.HasValue)
            {
                int earnedToDeduct = invoice.EarnedPoints;
                int redeemedToRestore = CheckoutDiscountApplier.TryExtractRedeemedPoints(invoice.DiscountStrategyCode, out int parsedRedeemed)
                    ? parsedRedeemed
                    : 0;

                if (earnedToDeduct > 0 || redeemedToRestore > 0)
                {
                    Customer? customer = LoadCustomerWithinTransaction(invoice.CustomerId.Value);
                    if (customer is not null)
                    {
                        int pointsBefore = customer.LoyaltyPoints;
                        if (earnedToDeduct > 0)
                        {
                            customer.DeductPoints(earnedToDeduct, effectiveCancelTime);
                        }

                        if (redeemedToRestore > 0)
                        {
                            customer.RestorePoints(redeemedToRestore, effectiveCancelTime);
                        }

                        if (customer.LoyaltyPoints != pointsBefore)
                        {
                            _customerRepo.UpdateLoyalty(customer.Id, customer.LoyaltyPoints, customer.MemberTier, effectiveCancelTime, _uow);
                        }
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
    }

    private Customer? LoadAndValidateCustomerInTransaction(int? customerId, out CustomerTier? previousTier)
    {
        previousTier = null;
        if (!customerId.HasValue) return null;

        Customer customer = LoadCustomerWithinTransaction(customerId.Value)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId.Value}.");

        if (!customer.IsActive)
        {
            throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ở trạng thái ngừng hoạt động.");
        }

        previousTier = customer.MemberTier;
        return customer;
    }

    private Customer? LoadCustomerWithinTransaction(int customerId)
        => _customerRepo.GetById(customerId, _uow) ?? _customerRepo.GetById(customerId);

    private void EnsureNoActiveReturnReceipts(int invoiceId)
    {
        if (_returnReceiptRepo is null) return;

        IReadOnlyList<ReturnReceipt> existingReturns = _returnReceiptRepo.GetByOriginalInvoiceId(invoiceId);
        if (existingReturns.Any(r => r.Status == DocumentStatus.Completed || r.Status == DocumentStatus.Draft))
        {
            throw new BusinessRuleException("Không thể hủy hóa đơn đã phát sinh phiếu đổi trả hàng (BR09/BR15).");
        }
    }
}
