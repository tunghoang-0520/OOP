using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed record ReturnExchangeItemRequest(
    int DrugId,
    int BatchId,
    int ReturnedQuantity,
    bool RestockToInventory = true);

public sealed record CreateReturnExchangeRequest(
    string ReturnDocumentCode,
    int OriginalInvoiceId,
    ReturnExchangeType TransactionType,
    string Reason,
    IReadOnlyList<ReturnExchangeItemRequest> Items,
    string? Notes = null,
    DateTime? ReturnDate = null);

public sealed record ReturnExchangeResult(
    ReturnReceipt ReturnDocument,
    int PointsDeducted,
    int RestoredBatchCount);

public sealed record ReturnableInvoiceLineDto(
    int DrugId,
    int BatchId,
    int PurchasedQuantity,
    int AlreadyReturnedQuantity,
    int RemainingReturnableQuantity,
    decimal HistoricalUnitPrice,
    decimal EffectiveRefundUnitPrice = 0m,
    string? DrugName = null,
    string StorageCondition = "Thường",
    bool IsReturnable = true);

/// <summary>
/// Dịch vụ Quản lý Đổi Trả Thuốc liên phân hệ TV2 ↔ TV1 (BFD 4.3, BR15).
/// Giao tiếp 100% qua Interface trong Pharmacy.Shared (IInventoryService, IInventoryQueryService, IUnitOfWork, IPharmacyEventBus),
/// tuyệt đối không tham chiếu trực tiếp Pharmacy.Inventory / SqlClient / WinForms.
/// </summary>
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

        if (returnDocumentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả phải lớn hơn 0.");
        }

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

    /// <summary>
    /// Nạp danh sách các dòng thuốc trên hóa đơn gốc kèm SL đã trả trước đó và SL tối đa còn được phép trả (BR15).
    /// </summary>
    public IReadOnlyList<ReturnableInvoiceLineDto> GetReturnableLinesForInvoice(int originalInvoiceId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (originalInvoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gốc phải lớn hơn 0.");
        }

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
                DrugId: line.DrugId,
                BatchId: line.BatchId,
                PurchasedQuantity: line.Quantity,
                AlreadyReturnedQuantity: alreadyReturned,
                RemainingReturnableQuantity: remaining,
                HistoricalUnitPrice: line.HistoricalUnitPrice,
                EffectiveRefundUnitPrice: effectiveUnitPrice,
                DrugName: drug?.DrugName,
                StorageCondition: drug?.StorageCondition ?? "Thường",
                IsReturnable: drug?.IsReturnable ?? true));
        }

        return lines.AsReadOnly();
    }

    /// <summary>
    /// Lập và hoàn tất phiếu đổi trả trong 1 ACID Transaction xuyên phân hệ (BR15):
    /// RBAC (Admin/Pharmacist) → Kiểm tra hóa đơn Completed &amp; hạn &lt;= 7 ngày →
    /// Kiểm tra tổng SL trả cộng dồn &lt;= SL đã mua → BeginTransaction → Insert ReturnReceipt + ReturnReceiptItem →
    /// Nếu RestockToInventory = true gọi IInventoryService.RestoreBatchStock (TV1) → Trừ điểm KH → Commit → Publish Events.
    /// </summary>
    public ReturnExchangeResult CreateAndCompleteReturn(CreateReturnExchangeRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        ArgumentNullException.ThrowIfNull(request);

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

        DateTime returnDate = request.ReturnDate ?? DateTime.Now;
        int? activeShiftId = _shiftRepo?.GetCurrentOpen()?.Id;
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
            shiftId: activeShiftId);

        // BR15: Kiểm tra hạn đổi trả theo cấu hình hệ thống
        returnDoc.EnsureWithinReturnWindow(
            originalInvoice.DocumentDate,
            _systemConfigProvider?.Current.ReturnWindowDays);

        IReadOnlyDictionary<int, int> alreadyReturnedByBatch = _returnRepo.GetReturnedQuantitiesByInvoiceId(originalInvoice.Id);
        Dictionary<int, InvoiceItem> originalLinesByBatch = originalInvoice.Items.ToDictionary(x => x.BatchId);

        bool hasDiscount = originalInvoice.Subtotal > 0m && originalInvoice.DiscountAmount > 0m;
        decimal previousRefunded = 0m;
        if (hasDiscount && alreadyReturnedByBatch.Values.Any(qty => qty > 0))
        {
            previousRefunded = _returnRepo.GetByOriginalInvoiceId(originalInvoice.Id)
                .Where(r => r.Status == DocumentStatus.Completed)
                .Sum(r => r.TotalRefundAmount);
        }

        decimal remainingRefundCap = Math.Max(0m, originalInvoice.TotalAmount - previousRefunded);
        decimal currentDocRefundSoFar = 0m;

        var restoreRequests = new List<BatchRestoreRequest>();
        var defectiveRequests = new List<BatchRestoreRequest>();
        foreach (ReturnExchangeItemRequest item in request.Items)
        {
            if (item.ReturnedQuantity <= 0)
            {
                throw new ValidationDomainException("Số lượng đổi trả của từng dòng phải lớn hơn 0.");
            }

            if (!originalLinesByBatch.TryGetValue(item.BatchId, out InvoiceItem? origLine)
                || origLine.DrugId != item.DrugId)
            {
                throw new BusinessRuleException(
                    $"Lô thuốc #{item.BatchId} (Thuốc #{item.DrugId}) không tồn tại trên hóa đơn gốc {originalInvoice.InvoiceCode} (BR15).");
            }

            DrugSummaryDto? drugInfo = _inventoryQueryService?.GetDrugInfo(origLine.DrugId);
            if (drugInfo is not null && !drugInfo.IsReturnable)
            {
                throw new BusinessRuleException(
                    $"Thuốc '{drugInfo.DrugName}' ({drugInfo.StorageCondition}) thuộc danh mục không được phép đổi trả (BR15).");
            }

            int alreadyReturned = alreadyReturnedByBatch.GetValueOrDefault(item.BatchId, 0);
            int remainingQty = origLine.Quantity - alreadyReturned;
            if (item.ReturnedQuantity > remainingQty)
            {
                throw new BusinessRuleException(
                    $"Số lượng đổi trả ({item.ReturnedQuantity}) cho lô #{item.BatchId} vượt quá số lượng còn được phép trả ({remainingQty}, đã mua {origLine.Quantity}, đã trả trước đó {alreadyReturned}) (BR15).");
            }

            // BR15: Tính đơn giá hoàn trả theo tỷ lệ thực trả sau giảm giá của hóa đơn gốc
            // và kẹp tổng tiền hoàn tích lũy không vượt quá originalInvoice.TotalAmount
            decimal refundUnitPrice = hasDiscount
                ? Math.Round(
                    (origLine.HistoricalUnitPrice * originalInvoice.TotalAmount) / originalInvoice.Subtotal,
                    0,
                    MidpointRounding.AwayFromZero)
                : origLine.HistoricalUnitPrice;

            if (hasDiscount)
            {
                decimal remainingForThisLine = remainingRefundCap - currentDocRefundSoFar;
                if (remainingForThisLine <= 0m)
                {
                    throw new BusinessRuleException(
                        $"Tổng tiền hoàn tích lũy cho hóa đơn {originalInvoice.InvoiceCode} đã đạt giới hạn thanh toán thực tế ({originalInvoice.TotalAmount:N0} VNĐ) (BR15).");
                }

                decimal proposedLineTotal = item.ReturnedQuantity * refundUnitPrice;
                if (proposedLineTotal > remainingForThisLine)
                {
                    decimal clampedUnitPrice = Math.Floor(remainingForThisLine / item.ReturnedQuantity);
                    if (clampedUnitPrice <= 0m)
                    {
                        throw new BusinessRuleException(
                            $"Số tiền hoàn còn lại ({remainingForThisLine:N0} VNĐ) của hóa đơn {originalInvoice.InvoiceCode} không đủ để hoàn cho {item.ReturnedQuantity} sản phẩm (BR15).");
                    }

                    refundUnitPrice = clampedUnitPrice;
                }

                currentDocRefundSoFar += item.ReturnedQuantity * refundUnitPrice;
            }

            returnDoc.AddLineItem(
                drugId: origLine.DrugId,
                batchId: origLine.BatchId,
                returnedQuantity: item.ReturnedQuantity,
                historicalRefundUnitPrice: refundUnitPrice,
                restockToInventory: item.RestockToInventory,
                now: returnDate);

            if (item.RestockToInventory)
            {
                restoreRequests.Add(new BatchRestoreRequest(origLine.BatchId, item.ReturnedQuantity));
            }
            else
            {
                defectiveRequests.Add(new BatchRestoreRequest(origLine.BatchId, item.ReturnedQuantity));
            }
        }

        int pointsDeducted = 0;
        Customer? updatedCustomer = null;
        CustomerTier? previousTier = null;

        _uow.BeginTransaction();
        try
        {
            returnDoc.Complete(returnDate);
            _returnRepo.Insert(returnDoc, _uow);

            // Gọi TV1 hoàn tồn kho đúng từng BatchId nếu có dòng RestockToInventory = true
            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests.AsReadOnly(), _uow);
            }

            // Hàng lỗi/hư hỏng (RestockToInventory = false): không cộng kho bán lẻ, ghi nhận phiếu chờ xuất hủy
            if (defectiveRequests.Count > 0)
            {
                _inventoryService.RecordDefectiveReturnForDisposal(
                    returnDoc.ReturnDocumentCode,
                    defectiveRequests.AsReadOnly(),
                    actorUserId,
                    returnDate,
                    _uow);
            }

            // Trừ điểm tích lũy khách hàng tương ứng với số tiền hoàn trả (BR10 + BR15)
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
                        _customerRepo.UpdateLoyalty(
                            customer.Id,
                            customer.LoyaltyPoints,
                            customer.MemberTier,
                            returnDate,
                            _uow);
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

        // Chỉ publish sự kiện sau khi ACID Transaction đã Commit thành công
        _eventBus.Publish(new ReturnExchangeCompletedEvent(
            ReturnDocumentId: returnDoc.Id,
            ReturnDocumentCode: returnDoc.ReturnDocumentCode,
            OriginalInvoiceId: returnDoc.OriginalInvoiceId,
            CustomerId: returnDoc.CustomerId,
            TotalRefundAmount: returnDoc.TotalRefundAmount,
            HasRestoredStock: restoreRequests.Count > 0,
            CompletedAt: returnDate));

        if (updatedCustomer is not null && previousTier.HasValue && previousTier.Value != updatedCustomer.MemberTier)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                CustomerId: updatedCustomer.Id,
                CustomerCode: updatedCustomer.CustomerCode,
                FullName: updatedCustomer.FullName,
                PreviousTier: previousTier.Value,
                NewTier: updatedCustomer.MemberTier,
                CurrentPoints: updatedCustomer.LoyaltyPoints,
                ChangedAt: returnDate));
        }

        return new ReturnExchangeResult(
            ReturnDocument: returnDoc,
            PointsDeducted: pointsDeducted,
            RestoredBatchCount: restoreRequests.Count);
    }

    /// <summary>
    /// Hủy phiếu đổi trả (BR15): chỉ Admin được phép hủy (trong vòng 24 giờ đối với phiếu Completed).
    /// </summary>
    public ReturnReceipt CancelReturn(int returnDocumentId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (returnDocumentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả cần hủy phải lớn hơn 0.");
        }

        ReturnReceipt returnDoc = _returnRepo.GetById(returnDocumentId)
            ?? throw new BusinessRuleException($"Không tìm thấy phiếu đổi trả #{returnDocumentId}.");

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;
        bool wasCompleted = returnDoc.Status == DocumentStatus.Completed;
        returnDoc.Cancel(
            UserRole.Admin,
            effectiveCancelTime,
            reason,
            _systemConfigProvider?.Current.InvoiceCancelWindowHours);

        List<BatchDeductRequest> deductRequests = wasCompleted
            ? returnDoc.Items
                .Where(item => item.RestockToInventory)
                .Select(item => new BatchDeductRequest(item.BatchId, item.ReturnedQuantity))
                .ToList()
            : [];

        Customer? updatedCustomer = null;
        CustomerTier? previousTier = null;

        _uow.BeginTransaction();
        try
        {
            _returnRepo.UpdateStatus(returnDoc, _uow);

            // BR15: Nếu phiếu đổi trả Completed trước đó đã hoàn kho về lô TV1 thì phải trừ ngược đúng từng DrugBatchId
            if (deductRequests.Count > 0)
            {
                _inventoryService.DeductSpecificBatchStock(deductRequests.AsReadOnly(), effectiveCancelTime, _uow);
            }

            // Nếu hủy phiếu đã Completed của khách hàng thành viên, cộng hoàn lại điểm đã bị trừ trước đó
            if (wasCompleted && returnDoc.CustomerId.HasValue && returnDoc.TotalRefundAmount > 0m)
            {
                Customer? customer = _customerRepo.GetById(returnDoc.CustomerId.Value, _uow);
                if (customer is not null)
                {
                    CustomerTier tierBeforeEarn = customer.MemberTier;
                    int earnedBack = customer.EarnPoints(returnDoc.TotalRefundAmount, effectiveCancelTime);
                    if (earnedBack > 0)
                    {
                        _customerRepo.UpdateLoyalty(
                            customer.Id,
                            customer.LoyaltyPoints,
                            customer.MemberTier,
                            effectiveCancelTime,
                            _uow);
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
            ReturnDocumentId: returnDoc.Id,
            ReturnDocumentCode: returnDoc.ReturnDocumentCode,
            OriginalInvoiceId: returnDoc.OriginalInvoiceId,
            TotalRefundAmount: returnDoc.TotalRefundAmount,
            CancelledAt: effectiveCancelTime,
            WasCompleted: wasCompleted));

        if (updatedCustomer is not null && previousTier.HasValue && previousTier.Value != updatedCustomer.MemberTier)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                CustomerId: updatedCustomer.Id,
                CustomerCode: updatedCustomer.CustomerCode,
                FullName: updatedCustomer.FullName,
                PreviousTier: previousTier.Value,
                NewTier: updatedCustomer.MemberTier,
                CurrentPoints: updatedCustomer.LoyaltyPoints,
                ChangedAt: effectiveCancelTime));
        }

        return returnDoc;
    }
}
