using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết dòng thuốc bán trong Hóa đơn (bảng n-n #4: HoaDon &lt;-&gt; Thuoc/LoThuoc).
/// Lưu cứng snapshot HistoricalUnitPrice &amp; HistoricalCostPrice theo từng lô FEFO để bảo toàn lịch sử tài chính (BR08).
/// </summary>
public sealed class ChiTietHoaDon : BaseEntity
{
    public int InvoiceId { get; private set; }
    public int DrugId { get; private set; }
    public int BatchId { get; private set; }
    public int Quantity { get; private set; }
    public decimal HistoricalUnitPrice { get; private set; }
    public decimal HistoricalCostPrice { get; private set; }

    public decimal LineTotal => Quantity * HistoricalUnitPrice;
    public decimal TotalCost => Quantity * HistoricalCostPrice;

    public ChiTietHoaDon(
        int invoiceId,
        int drugId,
        int batchId,
        int quantity,
        decimal historicalUnitPrice,
        decimal historicalCostPrice,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (invoiceId < 0)
        {
            throw new ValidationDomainException("Mã hóa đơn không được âm.");
        }

        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (batchId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc FEFO trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng bán trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (historicalUnitPrice <= 0m)
        {
            throw new ValidationDomainException("Đơn giá bán lịch sử phải lớn hơn 0 (BR08).");
        }

        if (historicalCostPrice < 0m)
        {
            throw new ValidationDomainException("Đơn giá vốn lịch sử không được âm (BR08).");
        }

        InvoiceId = invoiceId;
        DrugId = drugId;
        BatchId = batchId;
        Quantity = quantity;
        HistoricalUnitPrice = historicalUnitPrice;
        HistoricalCostPrice = historicalCostPrice;
    }

    /// <summary>
    /// Tính lợi nhuận gộp trước giảm giá trên từng dòng theo snapshot giá bán và giá vốn lô FEFO.
    /// </summary>
    public decimal CalculateGrossProfit()
    {
        return (HistoricalUnitPrice - HistoricalCostPrice) * Quantity;
    }

    public void AttachToInvoice(int invoiceId)
    {
        if (invoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (InvoiceId > 0 && InvoiceId != invoiceId)
        {
            throw new BusinessRuleException($"Dòng chi tiết đã thuộc hóa đơn #{InvoiceId}, không thể chuyển sang #{invoiceId}.");
        }

        InvoiceId = invoiceId;
    }
}
