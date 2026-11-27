using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chứng từ Hóa đơn bán thuốc kế thừa BaseDocument (Cross-Module LSP #1).
/// Cài đặt Composition (IReadOnlyList), BR08 (bất biến tài chính &amp; snapshot giá) và BR09 (State Guard hủy 24h + RBAC Admin).
/// </summary>
public sealed class HoaDon : BaseDocument
{
    public const int MaxCancelWindowHours = 24;
    public const string DefaultDiscountStrategyCode = "NONE";

    private readonly List<ChiTietHoaDon> _items = new();

    public string InvoiceCode => DocumentCode;
    public int? CustomerId { get; private set; }
    public int? PrescriptionId { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string DiscountStrategyCode { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public int EarnedPoints { get; private set; }
    public string? CancelReason { get; private set; }
    public int? CancelledByUserId { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public IReadOnlyList<ChiTietHoaDon> Items => _items.AsReadOnly();
    public override string DocumentTypeCode => "HD";

    public HoaDon(
        string invoiceCode,
        DateTime documentDate,
        int createdByUserId,
        int? customerId = null,
        int? prescriptionId = null,
        PaymentMethod paymentMethod = PaymentMethod.Cash,
        string discountStrategyCode = DefaultDiscountStrategyCode,
        DocumentStatus status = DocumentStatus.Draft,
        decimal subtotal = 0m,
        decimal discountAmount = 0m,
        decimal? totalAmount = null,
        int earnedPoints = 0,
        string? cancelReason = null,
        int? cancelledByUserId = null,
        DateTime? cancelledAt = null,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(invoiceCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (customerId.HasValue && customerId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng trên hóa đơn phải lớn hơn 0.");
        }

        if (prescriptionId.HasValue && prescriptionId.Value <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc Rx trên hóa đơn phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{paymentMethod}' không hợp lệ.");
        }

        if (subtotal < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn không được âm (BR08).");
        }

        if (discountAmount < 0m || discountAmount > subtotal)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá ({discountAmount:#,##0} VNĐ) phải nằm trong khoảng [0, {subtotal:#,##0} VNĐ] (BR08).");
        }

        decimal expectedPayable = subtotal - discountAmount;
        if (totalAmount.HasValue && totalAmount.Value != expectedPayable)
        {
            throw new BusinessRuleException(
                $"Tổng thanh toán ({totalAmount.Value:#,##0} VNĐ) không khớp công thức TamTinh - TienGiamGia ({expectedPayable:#,##0} VNĐ) (BR08).");
        }

        if (earnedPoints < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy cộng từ hóa đơn không được âm.");
        }

        if (cancelledByUserId.HasValue && cancelledByUserId.Value <= 0)
        {
            throw new ValidationDomainException("Mã người hủy hóa đơn phải lớn hơn 0.");
        }

        if (cancelledAt.HasValue && cancelledAt.Value < documentDate)
        {
            throw new ValidationDomainException("Ngày hủy hóa đơn không được trước ngày lập hóa đơn.");
        }

        CustomerId = customerId;
        PrescriptionId = prescriptionId;
        PaymentMethod = paymentMethod;
        DiscountStrategyCode = NormalizeStrategyCode(discountStrategyCode);
        Subtotal = subtotal;
        DiscountAmount = discountAmount;
        TotalAmount = expectedPayable;
        EarnedPoints = earnedPoints;
        CancelReason = string.IsNullOrWhiteSpace(cancelReason) ? null : cancelReason.Trim();
        CancelledByUserId = cancelledByUserId;
        CancelledAt = cancelledAt;
    }

    /// <summary>
    /// Thêm dòng chi tiết thuốc kèm snapshot giá bán &amp; giá vốn theo lô FEFO và tự cập nhật tạm tính (BR08).
    /// </summary>
    public ChiTietHoaDon AddLineItem(
        int drugId,
        int batchId,
        int quantity,
        decimal historicalUnitPrice,
        decimal historicalCostPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm chi tiết hóa đơn");

        if (_items.Any(x => x.BatchId == batchId))
        {
            throw new BusinessRuleException($"Lô thuốc #{batchId} đã tồn tại trong hóa đơn {InvoiceCode}.");
        }

        var item = new ChiTietHoaDon(Id, drugId, batchId, quantity, historicalUnitPrice, historicalCostPrice, createdAt: now);
        _items.Add(item);
        RecalculateFinancials();
        MarkUpdated(now);
        return item;
    }

    public void RemoveLineItem(int batchId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa chi tiết hóa đơn");

        var target = _items.FirstOrDefault(x => x.BatchId == batchId)
            ?? throw new ValidationDomainException($"Không tìm thấy dòng chi tiết lô #{batchId} trong hóa đơn {InvoiceCode}.");

        _items.Remove(target);
        RecalculateFinancials();
        MarkUpdated(now);
    }

    /// <summary>
    /// Nạp lại dòng chi tiết đã lưu từ CSDL khi tái dựng đối tượng (Repository hydration).
    /// </summary>
    public void LoadExistingLineItem(ChiTietHoaDon item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.Any(x => x.BatchId == item.BatchId))
        {
            throw new BusinessRuleException($"Lô thuốc #{item.BatchId} bị trùng lặp khi nạp hóa đơn {InvoiceCode}.");
        }

        _items.Add(item);
    }

    public void AssignCustomer(int? customerId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "gắn khách hàng");

        if (customerId.HasValue && customerId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        CustomerId = customerId;
        MarkUpdated(now);
    }

    public void AttachPrescription(int prescriptionId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "gắn đơn thuốc Rx");

        if (prescriptionId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc Rx phải lớn hơn 0.");
        }

        PrescriptionId = prescriptionId;
        MarkUpdated(now);
    }

    public void ChangePaymentMethod(PaymentMethod paymentMethod, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "đổi phương thức thanh toán");

        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{paymentMethod}' không hợp lệ.");
        }

        PaymentMethod = paymentMethod;
        MarkUpdated(now);
    }

    /// <summary>
    /// Áp dụng số tiền giảm giá vào hóa đơn nháp và cưỡng chế bất biến 0 &lt;= DiscountAmount &lt;= Subtotal (BR08).
    /// </summary>
    public void ApplyDiscountAmount(
        decimal discountAmount,
        string strategyCode = DefaultDiscountStrategyCode,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "áp dụng giảm giá");

        if (discountAmount < 0m)
        {
            throw new ValidationDomainException("Tiền giảm giá không được âm (BR08).");
        }

        if (discountAmount > Subtotal)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá ({discountAmount:#,##0} VNĐ) không được vượt quá tạm tính ({Subtotal:#,##0} VNĐ) (BR08).");
        }

        DiscountAmount = discountAmount;
        DiscountStrategyCode = NormalizeStrategyCode(strategyCode);
        TotalAmount = Subtotal - DiscountAmount;
        MarkUpdated(now);
    }

    /// <summary>
    /// Áp dụng chính sách giảm giá đa hình qua GoF Strategy (IDiscountStrategy) và bảo toàn bất biến BR08.
    /// </summary>
    public decimal ApplyDiscount(IDiscountStrategy strategy, KhachHang? customer, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        EnsureStatus(DocumentStatus.Draft, "áp dụng chiến lược giảm giá");

        decimal computedDiscount = strategy.CalculateDiscount(this, customer);
        ApplyDiscountAmount(computedDiscount, strategy.Code, now);
        return computedDiscount;
    }

    /// <summary>
    /// Hoàn tất thanh toán hóa đơn: chỉ cho phép chuyển Draft -&gt; Completed khi thỏa mọi bất biến BR08.
    /// </summary>
    public void Complete(int awardedPoints = 0, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "hoàn tất thanh toán hóa đơn");
        ValidateBusinessInvariants();

        if (awardedPoints < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy cộng cho hóa đơn không được âm.");
        }

        if (!CustomerId.HasValue && awardedPoints > 0)
        {
            throw new BusinessRuleException("Không thể ghi nhận điểm tích lũy cho hóa đơn khách vãng lai chưa gắn khách hàng.");
        }

        EarnedPoints = awardedPoints;
        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy hóa đơn theo BR09:
    /// - Cấm hủy hóa đơn đã Cancelled (ném InvalidStateTransitionException).
    /// - Hóa đơn Completed: chỉ Admin được phép hủy (ném UnauthorizedAccessDomainException) và chỉ trong vòng 24 giờ kể từ DocumentDate.
    /// </summary>
    public void Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason)
    {
        if (actorUserId <= 0)
        {
            throw new ValidationDomainException("Mã người thực hiện hủy hóa đơn phải lớn hơn 0.");
        }

        if (cancelTime == default)
        {
            throw new ValidationDomainException("Thời điểm hủy hóa đơn không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy hóa đơn không được để trống.");
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                DocumentStatus.Cancelled.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Hóa đơn {InvoiceCode} đã bị hủy trước đó, không thể hủy lần thứ hai (BR09).");
        }

        if (Status == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    new[] { UserRole.Admin },
                    actorRole,
                    $"Chỉ Quản trị viên (Admin) mới được phép hủy hóa đơn đã thanh toán {InvoiceCode} (BR09).");
            }

            if (cancelTime < DocumentDate)
            {
                throw new ValidationDomainException(
                    $"Thời điểm hủy ({cancelTime:dd/MM/yyyy HH:mm}) không được nhỏ hơn thời điểm lập hóa đơn ({DocumentDate:dd/MM/yyyy HH:mm}).");
            }

            TimeSpan elapsed = cancelTime - DocumentDate;
            if (elapsed > TimeSpan.FromHours(MaxCancelWindowHours))
            {
                throw new BusinessRuleException(
                    $"Hóa đơn {InvoiceCode} đã quá thời hạn hủy {MaxCancelWindowHours} giờ kể từ thời điểm lập ({DocumentDate:dd/MM/yyyy HH:mm}) (BR09).");
            }
        }
        else if (actorRole != UserRole.Admin && actorRole != UserRole.Pharmacist)
        {
            throw new UnauthorizedAccessDomainException(
                new[] { UserRole.Admin, UserRole.Pharmacist },
                actorRole,
                $"Vai trò {actorRole} không có quyền hủy hóa đơn nháp {InvoiceCode}.");
        }

        string trimmedReason = reason.Trim();
        if (trimmedReason.Length > 300)
        {
            throw new ValidationDomainException("Lý do hủy hóa đơn không được vượt quá 300 ký tự.");
        }

        Status = DocumentStatus.Cancelled;
        CancelReason = trimmedReason;
        CancelledByUserId = actorUserId;
        CancelledAt = cancelTime;
        MarkUpdated(cancelTime);
    }

    /// <summary>
    /// Tổng giá vốn hàng bán (COGS) dựa trên snapshot HistoricalCostPrice của từng lô FEFO.
    /// </summary>
    public decimal CalculateTotalCostOfGoods()
    {
        decimal totalCogs = 0m;
        foreach (ChiTietHoaDon line in _items)
        {
            totalCogs += line.TotalCost;
        }

        return totalCogs;
    }

    /// <summary>
    /// Lợi nhuận gộp của hóa đơn = Doanh thu thực (TotalAmount) - Tổng giá vốn COGS (BC05).
    /// </summary>
    public decimal CalculateGrossProfit()
    {
        return TotalAmount - CalculateTotalCostOfGoods();
    }

    public override decimal CalculateTotalAmount()
    {
        return TotalAmount;
    }

    public override void ValidateBusinessInvariants()
    {
        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Hóa đơn {InvoiceCode} phải có ít nhất một dòng thuốc chi tiết.");
        }

        decimal expectedSubtotal = 0m;
        foreach (ChiTietHoaDon line in _items)
        {
            expectedSubtotal += line.LineTotal;
        }

        if (Subtotal != expectedSubtotal)
        {
            throw new BusinessRuleException(
                $"Tạm tính của hóa đơn {InvoiceCode} ({Subtotal:#,##0} VNĐ) không khớp tổng chi tiết ({expectedSubtotal:#,##0} VNĐ) (BR08).");
        }

        if (DiscountAmount < 0m || DiscountAmount > Subtotal)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá của hóa đơn {InvoiceCode} ({DiscountAmount:#,##0} VNĐ) vi phạm bất biến 0 <= TienGiamGia <= TamTinh (BR08).");
        }

        if (TotalAmount != Subtotal - DiscountAmount)
        {
            throw new BusinessRuleException(
                $"Tổng thanh toán của hóa đơn {InvoiceCode} ({TotalAmount:#,##0} VNĐ) không khớp TamTinh - TienGiamGia (BR08).");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        string saleChannel = PrescriptionId.HasValue ? "Rx" : "OTC";
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            DocumentCode,
            DocumentDate,
            Status,
            CalculateTotalAmount(),
            _items.Count,
            $"Hóa đơn {saleChannel} | Giảm: {DiscountAmount:#,##0} VNĐ | TT: {PaymentMethod}");
    }

    private void RecalculateFinancials()
    {
        decimal subtotal = 0m;
        foreach (ChiTietHoaDon line in _items)
        {
            subtotal += line.LineTotal;
        }

        Subtotal = subtotal;
        if (DiscountAmount > Subtotal)
        {
            DiscountAmount = 0m;
            DiscountStrategyCode = DefaultDiscountStrategyCode;
        }

        TotalAmount = Subtotal - DiscountAmount;
    }

    private static string NormalizeStrategyCode(string? strategyCode)
    {
        if (string.IsNullOrWhiteSpace(strategyCode))
        {
            return DefaultDiscountStrategyCode;
        }

        string trimmed = strategyCode.Trim();
        if (trimmed.Length > 40)
        {
            throw new ValidationDomainException("Mã chiến lược giảm giá không được vượt quá 40 ký tự.");
        }

        return trimmed;
    }
}
