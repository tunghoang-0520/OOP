using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu xuất trả hàng Nhà cung cấp (SupplierReturnReceipt).
/// </summary>
public sealed class SupplierReturnReceiptItem : BaseEntity
{
    public int SupplierReturnReceiptId { get; private set; }
    public int DrugId { get; private set; }
    public int DrugBatchId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitReturnPrice { get; private set; }
    public decimal LineTotal => Quantity * UnitReturnPrice;

    public string? DrugCode { get; private set; }
    public string? DrugName { get; private set; }
    public string? BatchNumber { get; private set; }
    public DateTime? ExpiryDate { get; private set; }

    public SupplierReturnReceiptItem(
        int drugId,
        int drugBatchId,
        int quantity,
        decimal unitReturnPrice,
        int supplierReturnReceiptId = 0,
        int id = 0,
        string? drugCode = null,
        string? drugName = null,
        string? batchNumber = null,
        DateTime? expiryDate = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trả nhà cung cấp phải lớn hơn 0.");
        }

        if (drugBatchId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc trả nhà cung cấp phải lớn hơn 0.");
        }

        if (supplierReturnReceiptId < 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất trả nhà cung cấp không hợp lệ.");
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất trả phải lớn hơn 0.");
        }

        if (unitReturnPrice <= 0m)
        {
            throw new ValidationDomainException("Đơn giá xuất trả phải lớn hơn 0.");
        }

        SupplierReturnReceiptId = supplierReturnReceiptId;
        DrugId = drugId;
        DrugBatchId = drugBatchId;
        Quantity = quantity;
        UnitReturnPrice = unitReturnPrice;
        DrugCode = string.IsNullOrWhiteSpace(drugCode) ? null : drugCode.Trim();
        DrugName = string.IsNullOrWhiteSpace(drugName) ? null : drugName.Trim();
        BatchNumber = string.IsNullOrWhiteSpace(batchNumber) ? null : batchNumber.Trim();
        ExpiryDate = expiryDate?.Date;
    }

    internal void AssignSupplierReturnReceiptId(int supplierReturnReceiptId)
    {
        if (supplierReturnReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất trả gán cho chi tiết phải lớn hơn 0.");
        }

        SupplierReturnReceiptId = supplierReturnReceiptId;
    }
}
