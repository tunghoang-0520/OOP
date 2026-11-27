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
        DateTime? updatedAt = null)
        : base(importReceiptCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        SupplierId = supplierId;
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
        MarkUpdated(now);
    }

    public void RemoveLineItem(int drugId, string batchNumber, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa chi tiết phiếu nhập");

        var target = _items.FirstOrDefault(x =>
            x.DrugId == drugId && string.Equals(x.BatchNumber, batchNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationDomainException($"Không tìm thấy dòng thuốc #{drugId} lô '{batchNumber}' để xóa.");

        _items.Remove(target);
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

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (var item in _items)
        {
            total += item.LineTotal;
        }

        return total;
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
