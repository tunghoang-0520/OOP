using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

// Đổi/trả thuốc xuyên phân hệ TV2 ↔ TV1 trong 1 ACID Transaction (BR15)
public sealed class ReturnExchangeService
{
    private readonly IReturnReceiptRepository _returnRepo;
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IInventoryService _inventoryService;
    private readonly IInventoryQueryService? _inventoryQueryService;
    private readonly IUnitOfWork _uow;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;
    private readonly ISystemConfigProvider? _systemConfigProvider;
    private readonly IWorkShiftRepository? _shiftRepo;

    public ReturnExchangeService(
        IReturnReceiptRepository returnRepo,
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        IInventoryService inventoryService,
        IUnitOfWork uow,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext,
        IInventoryQueryService? inventoryQueryService = null,
        ISystemConfigProvider? systemConfigProvider = null,
        IWorkShiftRepository? shiftRepo = null)
    {
        ArgumentNullException.ThrowIfNull(returnRepo);
        ArgumentNullException.ThrowIfNull(invoiceRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(inventoryService);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _returnRepo = returnRepo;
        _invoiceRepo = invoiceRepo;
        _customerRepo = customerRepo;
        _inventoryService = inventoryService;
        _inventoryQueryService = inventoryQueryService;
        _uow = uow;
        _eventBus = eventBus;
        _userContext = userContext;
        _systemConfigProvider = systemConfigProvider;
        _shiftRepo = shiftRepo;
    }

    public ReturnReceipt? GetById(int returnDocumentId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        if (returnDocumentId <= 0) throw new ValidationDomainException("Mã phiếu đổi trả phải lớn hơn 0.");
        return _returnRepo.GetById(returnDocumentId);
    }

    public IReadOnlyList<ReturnReceipt> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? originalInvoiceId = null,
        ReturnExchangeType? transactionType = null,
        DocumentStatus? status = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày lọc phiếu đổi trả không được lớn hơn đến ngày.");
        }

        return _returnRepo.Search(fromDate, toDate, originalInvoiceId, transactionType, status, keyword);
    }

    public IReadOnlyList<ReturnableInvoiceLineDto> GetReturnableLinesForInvoice(int originalInvoiceId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        if (originalInvoiceId <= 0) throw new ValidationDomainException("Mã hóa đơn gốc phải lớn hơn 0.");

        Invoice invoice = _invoiceRepo.GetById(originalInvoiceId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn gốc #{originalInvoiceId}.");

        if (invoice.Status != DocumentStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Chỉ được lập đổi trả cho hóa đơn đang ở trạng thái Completed (hóa đơn {invoice.InvoiceCode} đang {invoice.Status}) (BR15).");
        }

        IReadOnlyDictionary<int, int> returnedByBatch = _returnRepo.GetReturnedQuantitiesByInvoiceId(originalInvoiceId);
        bool hasDiscount = invoice.Subtotal > 0m && invoice.DiscountAmount > 0m;

        var lines = new List<ReturnableInvoiceLineDto>(invoice.Items.Count);
        foreach (InvoiceItem line in invoice.Items)
        {
            int alreadyReturned = returnedByBatch.GetValueOrDefault(line.BatchId, 0);
            int remaining = Math.Max(0, line.Quantity - alreadyReturned);
            decimal effectiveUnitPrice = hasDiscount
                ? Math.Round((line.HistoricalUnitPrice * invoice.TotalAmount) / invoice.Subtotal, 0, MidpointRounding.AwayFromZero)
                : line.HistoricalUnitPrice;
            DrugSummaryDto? drug = _inventoryQueryService?.GetDrugInfo(line.DrugId);

            lines.Add(new ReturnableInvoiceLineDto(
                line.DrugId, line.BatchId, line.Quantity, alreadyReturned, remaining,
                line.HistoricalUnitPrice, effectiveUnitPrice, drug?.DrugName,
                drug?.StorageCondition ?? "Thường", drug?.IsReturnable ?? true));
        }

        return lines.AsReadOnly();
    }

    public ReturnExchangeResult CreateAndCompleteReturn(CreateReturnExchangeRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        Invoice originalInvoice = ValidateAndLoadOriginalInvoice(request);
        DateTime returnDate = request.ReturnDate ?? DateTime.Now;
        var returnDoc = new ReturnReceipt(
            returnDocumentCode: request.ReturnDocumentCode,
            originalInvoiceId: originalInvoice.Id,
            documentDate: returnDate,
            createdByUserId: actorUserId,
            transactionType: request.TransactionType,
            reason: request.Reason,
            customerId: originalInvoice.CustomerId,
            notes: request.Notes,
            createdAt: returnDate,
            shiftId: _shiftRepo?.GetCurrentOpen()?.Id);

        // BR15: kiểm tra thời hạn đổi trả theo cấu hình
        returnDoc.EnsureWithinReturnWindow(originalInvoice.DocumentDate, _systemConfigProvider?.Current.ReturnWindowDays);

        BuildReturnLineItems(request.Items, originalInvoice, returnDoc, returnDate, out List<BatchRestoreRequest> restoreRequests, out List<BatchRestoreRequest> defectiveRequests);

        ExecuteReturnTransaction(returnDoc, originalInvoice, restoreRequests, defectiveRequests, actorUserId, returnDate, out int pointsDeducted, out Customer? updatedCustomer, out CustomerTier? previousTier);

        // Observer: chỉ phát sự kiện sau khi Commit thành công
        _eventBus.Publish(new ReturnExchangeCompletedEvent(
            returnDoc.Id, returnDoc.ReturnDocumentCode, returnDoc.OriginalInvoiceId,
            returnDoc.CustomerId, returnDoc.TotalRefundAmount, restoreRequests.Count > 0, returnDate));
        PublishCustomerTierChangedIfNeeded(updatedCustomer, previousTier, returnDate);

        return new ReturnExchangeResult(returnDoc, pointsDeducted, restoreRequests.Count);
    }

    public ReturnReceipt CancelReturn(int returnDocumentId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (returnDocumentId <= 0) throw new ValidationDomainException("Mã phiếu đổi trả cần hủy phải lớn hơn 0.");

        ReturnReceipt returnDoc = _returnRepo.GetById(returnDocumentId)
            ?? throw new BusinessRuleException($"Không tìm thấy phiếu đổi trả #{returnDocumentId}.");

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;
        bool wasCompleted = returnDoc.Status == DocumentStatus.Completed;
        returnDoc.Cancel(_userContext.Role!.Value, effectiveCancelTime, reason, _systemConfigProvider?.Current.InvoiceCancelWindowHours);

        List<BatchDeductRequest> deductRequests = wasCompleted
            ? returnDoc.Items.Where(i => i.RestockToInventory).Select(i => new BatchDeductRequest(i.BatchId, i.ReturnedQuantity)).ToList()
            : [];

        Customer? updatedCustomer = null;
        CustomerTier? previousTier = null;

        _uow.BeginTransaction();
        try
        {
            _returnRepo.UpdateStatus(returnDoc, _uow);
            if (deductRequests.Count > 0)
            {
                _inventoryService.DeductSpecificBatchStock(deductRequests.AsReadOnly(), effectiveCancelTime, _uow);
            }

            if (wasCompleted && returnDoc.CustomerId.HasValue && returnDoc.TotalRefundAmount > 0m)
            {
                Customer? customer = _customerRepo.GetById(returnDoc.CustomerId.Value, _uow);
                if (customer is not null)
                {
                    CustomerTier tierBeforeEarn = customer.MemberTier;
                    if (customer.EarnPoints(returnDoc.TotalRefundAmount, effectiveCancelTime) > 0)
                    {
                        _customerRepo.UpdateLoyalty(customer.Id, customer.LoyaltyPoints, customer.MemberTier, effectiveCancelTime, _uow);
                        previousTier = tierBeforeEarn;
                        updatedCustomer = customer;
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

        _eventBus.Publish(new ReturnExchangeCancelledEvent(
            returnDoc.Id, returnDoc.ReturnDocumentCode, returnDoc.OriginalInvoiceId,
            returnDoc.TotalRefundAmount, effectiveCancelTime, wasCompleted));
        PublishCustomerTierChangedIfNeeded(updatedCustomer, previousTier, effectiveCancelTime);

        return returnDoc;
    }

    private Invoice ValidateAndLoadOriginalInvoice(CreateReturnExchangeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ReturnDocumentCode))
        {
            throw new ValidationDomainException("Mã phiếu đổi trả không được để trống.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu đổi trả phải có ít nhất một dòng thuốc cần đổi trả.");
        }

        bool requireOriginalInvoice = _systemConfigProvider?.Current.RequireOriginalInvoiceForReturn ?? true;
        if (requireOriginalInvoice && request.OriginalInvoiceId <= 0)
        {
            throw new BusinessRuleException("Theo cấu hình hệ thống, giao dịch đổi/trả thuốc bắt buộc phải kèm hóa đơn gốc (BR15).");
        }

        if (_returnRepo.GetByCode(request.ReturnDocumentCode.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu đổi trả '{request.ReturnDocumentCode.Trim()}' đã tồn tại.");
        }

        Invoice originalInvoice = _invoiceRepo.GetById(request.OriginalInvoiceId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn gốc #{request.OriginalInvoiceId} (BR15).");

        if (originalInvoice.Status != DocumentStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Chỉ cho phép đổi trả hóa đơn ở trạng thái Completed (hóa đơn {originalInvoice.InvoiceCode} đang {originalInvoice.Status}) (BR15).");
        }

        return originalInvoice;
    }

    private void BuildReturnLineItems(
        IReadOnlyList<ReturnExchangeItemRequest> items,
        Invoice originalInvoice,
        ReturnReceipt returnDoc,
        DateTime returnDate,
        out List<BatchRestoreRequest> restoreRequests,
        out List<BatchRestoreRequest> defectiveRequests)
    {
        IReadOnlyDictionary<int, int> alreadyReturnedByBatch = _returnRepo.GetReturnedQuantitiesByInvoiceId(originalInvoice.Id);
        Dictionary<int, InvoiceItem> originalLinesByBatch = originalInvoice.Items.ToDictionary(x => x.BatchId);

        bool hasDiscount = originalInvoice.Subtotal > 0m && originalInvoice.DiscountAmount > 0m;
        decimal previousRefunded = hasDiscount && alreadyReturnedByBatch.Values.Any(qty => qty > 0)
            ? _returnRepo.GetByOriginalInvoiceId(originalInvoice.Id).Where(r => r.Status == DocumentStatus.Completed).Sum(r => r.TotalRefundAmount)
            : 0m;

        decimal remainingRefundCap = Math.Max(0m, originalInvoice.TotalAmount - previousRefunded);
        decimal currentDocRefundSoFar = 0m;
        restoreRequests = [];
        defectiveRequests = [];

        foreach (ReturnExchangeItemRequest item in items)
        {
            if (item.ReturnedQuantity <= 0) throw new ValidationDomainException("Số lượng đổi trả của từng dòng phải lớn hơn 0.");

            if (!originalLinesByBatch.TryGetValue(item.BatchId, out InvoiceItem? origLine) || origLine.DrugId != item.DrugId)
            {
                throw new BusinessRuleException($"Lô thuốc #{item.BatchId} (Thuốc #{item.DrugId}) không tồn tại trên hóa đơn gốc {originalInvoice.InvoiceCode} (BR15).");
            }

            DrugSummaryDto? drugInfo = _inventoryQueryService?.GetDrugInfo(origLine.DrugId);
            if (drugInfo is not null && !drugInfo.IsReturnable)
            {
                throw new BusinessRuleException($"Thuốc '{drugInfo.DrugName}' ({drugInfo.StorageCondition}) thuộc danh mục không được phép đổi trả (BR15).");
            }

            int alreadyReturned = alreadyReturnedByBatch.GetValueOrDefault(item.BatchId, 0);
            int remainingQty = origLine.Quantity - alreadyReturned;
            if (item.ReturnedQuantity > remainingQty)
            {
                throw new BusinessRuleException($"Số lượng đổi trả ({item.ReturnedQuantity}) cho lô #{item.BatchId} vượt quá số lượng còn được phép trả ({remainingQty}, đã mua {origLine.Quantity}, đã trả trước đó {alreadyReturned}) (BR15).");
            }

            // BR15: hoàn tiền theo tỷ lệ thực trả sau giảm giá và không vượt quá tổng tiền hóa đơn gốc
            decimal refundUnitPrice = hasDiscount
                ? Math.Round((origLine.HistoricalUnitPrice * originalInvoice.TotalAmount) / originalInvoice.Subtotal, 0, MidpointRounding.AwayFromZero)
                : origLine.HistoricalUnitPrice;

            if (hasDiscount)
            {
                decimal remainingForThisLine = remainingRefundCap - currentDocRefundSoFar;
                if (remainingForThisLine <= 0m)
                {
                    throw new BusinessRuleException($"Tổng tiền hoàn tích lũy cho hóa đơn {originalInvoice.InvoiceCode} đã đạt giới hạn thanh toán thực tế ({originalInvoice.TotalAmount:N0} VNĐ) (BR15).");
                }

                if (item.ReturnedQuantity * refundUnitPrice > remainingForThisLine)
                {
                    decimal clampedUnitPrice = Math.Floor(remainingForThisLine / item.ReturnedQuantity);
                    if (clampedUnitPrice <= 0m)
                    {
                        throw new BusinessRuleException($"Số tiền hoàn còn lại ({remainingForThisLine:N0} VNĐ) của hóa đơn {originalInvoice.InvoiceCode} không đủ để hoàn cho {item.ReturnedQuantity} sản phẩm (BR15).");
                    }
                    refundUnitPrice = clampedUnitPrice;
                }

                currentDocRefundSoFar += item.ReturnedQuantity * refundUnitPrice;
            }

            returnDoc.AddLineItem(origLine.DrugId, origLine.BatchId, item.ReturnedQuantity, refundUnitPrice, item.RestockToInventory, returnDate);
            (item.RestockToInventory ? restoreRequests : defectiveRequests).Add(new BatchRestoreRequest(origLine.BatchId, item.ReturnedQuantity));
        }
    }

    private void ExecuteReturnTransaction(
        ReturnReceipt returnDoc,
        Invoice originalInvoice,
        List<BatchRestoreRequest> restoreRequests,
        List<BatchRestoreRequest> defectiveRequests,
        int actorUserId,
        DateTime returnDate,
        out int pointsDeducted,
        out Customer? updatedCustomer,
        out CustomerTier? previousTier)
    {
        pointsDeducted = 0;
        updatedCustomer = null;
        previousTier = null;

        _uow.BeginTransaction();
        try
        {
            returnDoc.Complete(returnDate);
            _returnRepo.Insert(returnDoc, _uow);

            if (restoreRequests.Count > 0) _inventoryService.RestoreBatchStock(restoreRequests.AsReadOnly(), _uow);
            if (defectiveRequests.Count > 0)
            {
                _inventoryService.RecordDefectiveReturnForDisposal(returnDoc.ReturnDocumentCode, defectiveRequests.AsReadOnly(), actorUserId, returnDate, _uow);
            }

            if (originalInvoice.CustomerId.HasValue && returnDoc.TotalRefundAmount > 0m)
            {
                Customer? customer = _customerRepo.GetById(originalInvoice.CustomerId.Value, _uow);
                if (customer is not null)
                {
                    int pointsToDeduct = Customer.CalculatePointsFromAmount(returnDoc.TotalRefundAmount);
                    if (pointsToDeduct > 0)
                    {
                        previousTier = customer.MemberTier;
                        pointsDeducted = customer.DeductPoints(pointsToDeduct, returnDate);
                        _customerRepo.UpdateLoyalty(customer.Id, customer.LoyaltyPoints, customer.MemberTier, returnDate, _uow);
                        updatedCustomer = customer;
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

    private void PublishCustomerTierChangedIfNeeded(Customer? updatedCustomer, CustomerTier? previousTier, DateTime changedAt)
    {
        if (updatedCustomer is null || !previousTier.HasValue || previousTier.Value == updatedCustomer.MemberTier) return;

        _eventBus.Publish(new CustomerTierChangedEvent(
            updatedCustomer.Id, updatedCustomer.CustomerCode, updatedCustomer.FullName,
            previousTier.Value, updatedCustomer.MemberTier, updatedCustomer.LoyaltyPoints, changedAt));
    }
}
