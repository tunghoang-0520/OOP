using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Chứng từ Phiếu nhập kho kế thừa BaseDocument (cây LSP #1), cài đặt BR01 &amp; BR02.
/// </summary>
public sealed class ImportReceipt : BaseDocument
{
    private readonly List<ImportReceiptItem> _items = new();

    public int SupplierId { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal VatPercent { get; private set; }
    public decimal VatAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal TotalImportAmount => CalculateTotalAmount();
    public decimal DebtIncreaseAmount => Math.Max(0m, CalculateTotalAmount() - PaidAmount);
    public string ImportReceiptCode => DocumentCode;
    public IReadOnlyList<ImportReceiptItem> Items => _items.AsReadOnly();
    public override string DocumentTypeCode => "PN";

    public ImportReceipt(
        string importReceiptCode,
        DateTime documentDate,
        int supplierId,
        int createdByUserId,
        DocumentStatus status = DocumentStatus.Draft,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        decimal discountAmount = 0m,
        decimal vatPercent = 0m,
        decimal vatAmount = 0m,
        decimal paidAmount = 0m)
        : base(importReceiptCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        if (discountAmount < 0m)
        {
            throw new ValidationDomainException("Chiết khấu phiếu nhập không được âm.");
        }

        if (vatPercent < 0m || vatPercent > 100m)
        {
            throw new ValidationDomainException("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        if (vatAmount < 0m)
        {
            throw new ValidationDomainException("Tiền thuế VAT không được âm.");
        }

        if (paidAmount < 0m)
        {
            throw new ValidationDomainException("Số tiền đã thanh toán không được âm.");
        }

        SupplierId = supplierId;
        DiscountAmount = discountAmount;
        VatPercent = vatPercent;
        VatAmount = vatAmount;
        PaidAmount = paidAmount;
    }

    public void SetFinancialTerms(decimal discountAmount, decimal vatPercent, decimal paidAmount, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật thông tin tài chính phiếu nhập");

        if (discountAmount < 0m)
        {
            throw new ValidationDomainException("Chiết khấu phiếu nhập không được âm.");
        }

        if (vatPercent < 0m || vatPercent > 100m)
        {
            throw new ValidationDomainException("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        if (paidAmount < 0m)
        {
            throw new ValidationDomainException("Số tiền đã thanh toán không được âm.");
        }

        DiscountAmount = discountAmount;
        VatPercent = vatPercent;
        decimal afterDiscount = Math.Max(0m, CalculateSubtotal() - discountAmount);
        VatAmount = vatPercent > 0m
            ? Math.Round(afterDiscount * (vatPercent / 100m), 0, MidpointRounding.AwayFromZero)
            : 0m;
        PaidAmount = paidAmount;
        MarkUpdated(now);
    }

    public void ChangeSupplier(int supplierId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "đổi nhà cung cấp");

        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        SupplierId = supplierId;
        MarkUpdated(now);
    }

    public ImportReceiptItem AddLineItem(
        int drugId,
        string batchNumber,
        DateTime manufactureDate,
        DateTime expiryDate,
        int quantity,
        decimal unitImportPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm chi tiết phiếu nhập");

        var item = new ImportReceiptItem(drugId, batchNumber, manufactureDate, expiryDate, quantity, unitImportPrice, Id);
        item.ValidateShelfLifeForImport(DocumentDate);

        if (_items.Any(x => x.DrugId == item.DrugId && string.Equals(x.BatchNumber, item.BatchNumber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Thuốc #{item.DrugId} với số lô '{item.BatchNumber}' đã tồn tại trong phiếu nhập {ImportReceiptCode}.");
        }

        _items.Add(item);
        RecalculateVatAmount();
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(ImportReceiptItem line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.ImportReceiptId != Id)
        {
            line.AssignImportReceiptId(Id);
        }

        _items.Add(line);
    }

    public void UpdateLineItem(
        int drugId,
        string currentBatchNumber,
        string newBatchNumber,
        DateTime manufactureDate,
        DateTime expiryDate,
        int quantity,
        decimal unitImportPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật chi tiết phiếu nhập");

        var target = _items.FirstOrDefault(x =>
            x.DrugId == drugId && string.Equals(x.BatchNumber, currentBatchNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationDomainException($"Không tìm thấy dòng thuốc #{drugId} lô '{currentBatchNumber}' trong phiếu {ImportReceiptCode}.");

        var normalizedNewBatchNumber = string.IsNullOrWhiteSpace(newBatchNumber) ? string.Empty : newBatchNumber.Trim();
        bool duplicate = _items.Any(x =>
            !ReferenceEquals(x, target)
            && x.DrugId == drugId
            && string.Equals(x.BatchNumber, normalizedNewBatchNumber, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            throw new BusinessRuleException($"Số lô '{normalizedNewBatchNumber}' của thuốc #{drugId} bị trùng trong phiếu nhập.");
        }

        target.UpdateLine(newBatchNumber, manufactureDate, expiryDate, quantity, unitImportPrice, now);
        target.ValidateShelfLifeForImport(DocumentDate);
        RecalculateVatAmount();
        MarkUpdated(now);
    }

    public void RemoveLineItem(int drugId, string batchNumber, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa chi tiết phiếu nhập");

        var target = _items.FirstOrDefault(x =>
            x.DrugId == drugId && string.Equals(x.BatchNumber, batchNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationDomainException($"Không tìm thấy dòng thuốc #{drugId} lô '{batchNumber}' để xóa.");

        _items.Remove(target);
        RecalculateVatAmount();
        MarkUpdated(now);
    }

    /// <summary>
    /// Duyệt phiếu nhập kho (BR02): chuyển Draft -> Completed và sinh danh sách Lô thuốc mới.
    /// </summary>
    public IReadOnlyList<DrugBatch> Approve(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "duyệt nhập kho");
        ValidateBusinessInvariants();

        Status = DocumentStatus.Completed;
        MarkUpdated(now);

        var batches = new List<DrugBatch>(_items.Count);
        foreach (var line in _items)
        {
            batches.Add(new DrugBatch(
                drugId: line.DrugId,
                importReceiptId: Id,
                batchNumber: line.BatchNumber,
                manufactureDate: line.ManufactureDate,
                expiryDate: line.ExpiryDate,
                initialQuantity: line.Quantity,
                quantityOnHand: line.Quantity,
                historicalCostPrice: line.UnitImportPrice,
                status: BatchStatus.Active,
                createdAt: now));
        }

        return batches.AsReadOnly();
    }

    /// <summary>
    /// Hủy phiếu nhập (BR02): cho phép hủy Draft hoặc Completed khi lô chưa từng xuất bán/hủy.
    /// </summary>
    public void Cancel(bool hasUsedBatches, string? reason = null, DateTime? now = null)
    {
        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu nhập {ImportReceiptCode} đã bị hủy trước đó.");
        }

        if (Status == DocumentStatus.Completed && hasUsedBatches)
        {
            throw new BusinessRuleException(
                $"Không thể hủy phiếu nhập {ImportReceiptCode} vì đã có lô thuốc phát sinh xuất bán hoặc xuất hủy (BR02).");
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var note = $"Hủy phiếu: {reason.Trim()}";
            UpdateNote(string.IsNullOrWhiteSpace(Notes) ? note : $"{Notes} | {note}", now);
        }

        Status = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    private void RecalculateVatAmount()
    {
        if (VatPercent > 0m)
        {
            decimal netAfterDiscount = Math.Max(0m, CalculateSubtotal() - DiscountAmount);
            VatAmount = Math.Round(netAfterDiscount * VatPercent / 100m, 2, MidpointRounding.AwayFromZero);
        }
    }

    public decimal CalculateSubtotal()
    {
        decimal subtotal = 0m;
        foreach (var item in _items)
        {
            subtotal += item.LineTotal;
        }

        return subtotal;
    }

    public override decimal CalculateTotalAmount()
    {
        decimal subtotal = CalculateSubtotal();
        decimal afterDiscount = Math.Max(0m, subtotal - DiscountAmount);
        decimal effectiveVatAmount = VatPercent > 0m
            ? Math.Round(afterDiscount * (VatPercent / 100m), 0, MidpointRounding.AwayFromZero)
            : VatAmount;
        return Math.Round(afterDiscount + effectiveVatAmount, 0, MidpointRounding.AwayFromZero);
    }

    public override void ValidateBusinessInvariants()
    {
        if (SupplierId <= 0)
        {
            throw new ValidationDomainException("Phiếu nhập chưa chọn nhà cung cấp hợp lệ.");
        }

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu nhập {ImportReceiptCode} phải có ít nhất một dòng thuốc chi tiết.");
        }

        foreach (var line in _items)
        {
            line.ValidateShelfLifeForImport(DocumentDate);
        }

        decimal subtotal = CalculateSubtotal();
        if (DiscountAmount < 0m || DiscountAmount > subtotal)
        {
            throw new BusinessRuleException("Chiết khấu phiếu nhập không được âm và không được vượt quá tạm tính.");
        }

        if (VatPercent < 0m || VatPercent > 100m)
        {
            throw new ValidationDomainException("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        decimal totalAmount = CalculateTotalAmount();
        if (PaidAmount < 0m || PaidAmount > totalAmount)
        {
            throw new BusinessRuleException("Số tiền đã thanh toán không được âm và không được vượt quá tổng tiền phiếu nhập.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            DocumentCode,
            DocumentDate,
            Status,
            CalculateTotalAmount(),
            _items.Count,
            $"Phiếu nhập NCC #{SupplierId}");
    }
}
