using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Lô thuốc theo dõi hạn sử dụng (FEFO), tồn kho thực tế và giá nhập lịch sử.
/// </summary>
public sealed class DrugBatch : BaseEntity
{
    public int DrugId { get; private set; }
    public int ImportReceiptId { get; private set; }
    public string BatchNumber { get; private set; }
    public DateTime ManufactureDate { get; private set; }
    public DateTime ExpiryDate { get; private set; }
    public int InitialQuantity { get; private set; }
    public int QuantityOnHand { get; private set; }
    public decimal HistoricalCostPrice { get; private set; }
    public BatchStatus Status { get; private set; }

    public DrugBatch(
        int drugId,
        int importReceiptId,
        string batchNumber,
        DateTime manufactureDate,
        DateTime expiryDate,
        int initialQuantity,
        int quantityOnHand,
        decimal historicalCostPrice,
        BatchStatus status = BatchStatus.Active,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc của lô phải lớn hơn 0.");
        }

        if (importReceiptId < 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập của lô không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(batchNumber))
        {
            throw new ValidationDomainException("Số lô thuốc không được để trống.");
        }

        if (manufactureDate == default || expiryDate == default || expiryDate.Date <= manufactureDate.Date)
        {
            throw new ValidationDomainException("Hạn sử dụng phải lớn hơn ngày sản xuất.");
        }

        if (initialQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng nhập ban đầu của lô phải lớn hơn 0.");
        }

        if (quantityOnHand < 0 || quantityOnHand > initialQuantity)
        {
            throw new ValidationDomainException(
                $"Số lượng tồn ({quantityOnHand}) phải nằm trong khoảng [0, {initialQuantity}].");
        }

        if (historicalCostPrice <= 0m)
        {
            throw new ValidationDomainException("Giá nhập lịch sử của lô phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(BatchStatus), status))
        {
            throw new ValidationDomainException($"Trạng thái lô '{status}' không hợp lệ.");
        }

        DrugId = drugId;
        ImportReceiptId = importReceiptId;
        BatchNumber = batchNumber.Trim();
        ManufactureDate = manufactureDate.Date;
        ExpiryDate = expiryDate.Date;
        InitialQuantity = initialQuantity;
        QuantityOnHand = quantityOnHand;
        HistoricalCostPrice = historicalCostPrice;
        Status = status;
    }

    public bool IsExpiredAt(DateTime referenceDate) => ExpiryDate.Date <= referenceDate.Date;

    public bool IsNearExpiryAt(DateTime referenceDate, int warningDays = 30)
    {
        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Số ngày cảnh báo cận date phải lớn hơn 0.");
        }

        return Status == BatchStatus.Active
            && QuantityOnHand > 0
            && ExpiryDate.Date > referenceDate.Date
            && ExpiryDate.Date <= referenceDate.Date.AddDays(warningDays);
    }

    public bool IsSellableAt(DateTime saleDate)
    {
        return Status == BatchStatus.Active
            && QuantityOnHand > 0
            && !IsExpiredAt(saleDate);
    }

    public bool CanCancelImport() => Status == BatchStatus.Active && QuantityOnHand == InitialQuantity;

    public decimal CalculateRemainingStockValue() => QuantityOnHand * HistoricalCostPrice;

    /// <summary>
    /// Xuất trừ tồn kho lô theo quy tắc FEFO (BR03).
    /// </summary>
    public void DeductStock(int quantity, DateTime saleDate, DateTime? now = null)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất kho phải lớn hơn 0.");
        }

        if (Status == BatchStatus.Disposed || Status == BatchStatus.Expired)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                "Deduct",
                $"Lô thuốc {BatchNumber} đang ở trạng thái {Status}, không thể xuất bán.");
        }

        if (IsExpiredAt(saleDate))
        {
            Status = BatchStatus.Expired;
            MarkUpdated(now);
            throw new BusinessRuleException(
                $"Lô thuốc {BatchNumber} đã hết hạn sử dụng ({ExpiryDate:dd/MM/yyyy}), bị chặn xuất bán theo BR03.");
        }

        if (Status != BatchStatus.Active)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                "Deduct",
                $"Lô thuốc {BatchNumber} đang ở trạng thái {Status}, không đủ điều kiện xuất.");
        }

        if (QuantityOnHand < quantity)
        {
            throw new InsufficientStockException(DrugId, quantity, QuantityOnHand);
        }

        QuantityOnHand -= quantity;
        if (QuantityOnHand == 0)
        {
            Status = BatchStatus.Depleted;
        }

        MarkUpdated(now);
    }

    /// <summary>
    /// Hoàn trả tồn kho về đúng lô ban đầu khi hủy hóa đơn (BR05).
    /// </summary>
    public void RestoreStock(int quantity, DateTime? now = null)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng hoàn kho phải lớn hơn 0.");
        }

        if (Status == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                BatchStatus.Active.ToString(),
                $"Lô thuốc {BatchNumber} đã xuất hủy (Disposed), không thể hoàn tồn kho (BR05).");
        }

        if (QuantityOnHand + quantity > InitialQuantity)
        {
            throw new BusinessRuleException(
                $"Không thể hoàn {quantity} đơn vị vào lô {BatchNumber}: vượt quá số lượng nhập ban đầu ({InitialQuantity}) (BR05).");
        }

        QuantityOnHand += quantity;
        if (Status == BatchStatus.Depleted && QuantityOnHand > 0)
        {
            Status = BatchStatus.Active;
        }

        MarkUpdated(now);
    }

    /// <summary>
    /// Trừ ngược tồn kho trên đúng lô đã hoàn trước đó khi Admin hủy phiếu đổi trả (BR15).
    /// Chặn bằng InvalidStateTransitionException nếu lô đã Disposed hoặc InsufficientStockException nếu tồn không đủ.
    /// </summary>
    public void ReverseRestoredStock(int quantity, DateTime? now = null)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng trừ ngược tồn kho phải lớn hơn 0.");
        }

        if (Status == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                "ReverseRestock",
                $"Lô thuốc {BatchNumber} đã xuất hủy (Disposed), không thể trừ ngược tồn kho khi hủy phiếu đổi trả (BR15).");
        }

        if (QuantityOnHand < quantity)
        {
            throw new InsufficientStockException(
                DrugId,
                quantity,
                QuantityOnHand,
                $"Không đủ tồn kho tại lô {BatchNumber} (còn {QuantityOnHand}, cần trừ ngược {quantity}) để hủy phiếu đổi trả (BR15).");
        }

        QuantityOnHand -= quantity;
        if (QuantityOnHand == 0 && Status == BatchStatus.Active)
        {
            Status = BatchStatus.Depleted;
        }

        MarkUpdated(now);
    }

    public void MarkExpired(DateTime referenceDate, DateTime? now = null)
    {
        if (Status == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                BatchStatus.Expired.ToString(),
                $"Lô thuốc {BatchNumber} đã xuất hủy, không thể đánh dấu hết hạn.");
        }

        if (!IsExpiredAt(referenceDate))
        {
            throw new BusinessRuleException(
                $"Lô thuốc {BatchNumber} có hạn sử dụng {ExpiryDate:dd/MM/yyyy}, chưa quá hạn tại ngày {referenceDate:dd/MM/yyyy}.");
        }

        Status = BatchStatus.Expired;
        MarkUpdated(now);
    }

    /// <summary>
    /// Xuất hủy tồn kho lô quá hạn/hỏng (BR04).
    /// </summary>
    public void DisposeStock(int disposeQuantity, DateTime? now = null)
    {
        if (disposeQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (Status == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                BatchStatus.Disposed.ToString(),
                $"Lô thuốc {BatchNumber} đã xuất hủy trước đó.");
        }

        if (disposeQuantity > QuantityOnHand)
        {
            throw new InsufficientStockException(
                DrugId,
                disposeQuantity,
                QuantityOnHand,
                $"Số lượng hủy ({disposeQuantity}) vượt quá tồn hiện tại ({QuantityOnHand}) của lô {BatchNumber}.");
        }

        QuantityOnHand -= disposeQuantity;
        if (QuantityOnHand == 0)
        {
            Status = BatchStatus.Disposed;
        }

        MarkUpdated(now);
    }

    /// <summary>
    /// Điều chỉnh tồn kho thực tế sau kiểm kê (BFD 3.3).
    /// </summary>
    public void AdjustStockQuantity(int actualQuantity, DateTime? now = null)
    {
        if (actualQuantity < 0)
        {
            throw new ValidationDomainException("Số lượng tồn thực tế sau kiểm kê không được âm.");
        }

        if (Status == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                "AdjustStockQuantity",
                $"Lô thuốc {BatchNumber} đã xuất hủy (Disposed), không thể cân bằng tồn kho.");
        }

        QuantityOnHand = actualQuantity;
        if (Status != BatchStatus.Expired)
        {
            Status = actualQuantity == 0 ? BatchStatus.Depleted : BatchStatus.Active;
        }

        MarkUpdated(now);
    }

    internal void MarkCancelledByImport(DateTime? now = null)
    {
        if (!CanCancelImport())
        {
            throw new BusinessRuleException(
                $"Lô thuốc {BatchNumber} đã phát sinh giao dịch xuất/hủy nên không thể hủy phiếu nhập (BR02).");
        }

        QuantityOnHand = 0;
        Status = BatchStatus.Disposed;
        MarkUpdated(now);
    }
}
