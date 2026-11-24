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

    private readonly List<ChiTietHoaDon> _chiTiet = new();

    public string MaHoaDon => MaChungTu;
    public int? KhachHangId { get; private set; }
    public int? DonThuocId { get; private set; }
    public PaymentMethod PhuongThucThanhToan { get; private set; }
    public string MaChienLuocGiamGia { get; private set; }
    public decimal TamTinh { get; private set; }
    public decimal TienGiamGia { get; private set; }
    public decimal TongThanhToan { get; private set; }
    public int DiemTichLuyCong { get; private set; }
    public string? LyDoHuy { get; private set; }
    public int? NguoiHuyId { get; private set; }
    public DateTime? NgayHuy { get; private set; }
    public IReadOnlyList<ChiTietHoaDon> ChiTiet => _chiTiet.AsReadOnly();
    public override string DocumentTypeCode => "HD";

    public HoaDon(
        string maHoaDon,
        DateTime ngayLap,
        int nguoiLapId,
        int? khachHangId = null,
        int? donThuocId = null,
        PaymentMethod phuongThucThanhToan = PaymentMethod.Cash,
        string maChienLuocGiamGia = DefaultDiscountStrategyCode,
        DocumentStatus trangThai = DocumentStatus.Draft,
        decimal tamTinh = 0m,
        decimal tienGiamGia = 0m,
        decimal? tongThanhToan = null,
        int diemTichLuyCong = 0,
        string? lyDoHuy = null,
        int? nguoiHuyId = null,
        DateTime? ngayHuy = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maHoaDon, ngayLap, nguoiLapId, trangThai, ghiChu, id, createdAt, updatedAt)
    {
        if (khachHangId.HasValue && khachHangId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng trên hóa đơn phải lớn hơn 0.");
        }

        if (donThuocId.HasValue && donThuocId.Value <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc Rx trên hóa đơn phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), phuongThucThanhToan))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{phuongThucThanhToan}' không hợp lệ.");
        }

        if (tamTinh < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn không được âm (BR08).");
        }

        if (tienGiamGia < 0m || tienGiamGia > tamTinh)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá ({tienGiamGia:#,##0} VNĐ) phải nằm trong khoảng [0, {tamTinh:#,##0} VNĐ] (BR08).");
        }

        decimal expectedPayable = tamTinh - tienGiamGia;
        if (tongThanhToan.HasValue && tongThanhToan.Value != expectedPayable)
        {
            throw new BusinessRuleException(
                $"Tổng thanh toán ({tongThanhToan.Value:#,##0} VNĐ) không khớp công thức TamTinh - TienGiamGia ({expectedPayable:#,##0} VNĐ) (BR08).");
        }

        if (diemTichLuyCong < 0)
        {
            throw new ValidationDomainException("Điểm tích lũy cộng từ hóa đơn không được âm.");
        }

        if (nguoiHuyId.HasValue && nguoiHuyId.Value <= 0)
        {
            throw new ValidationDomainException("Mã người hủy hóa đơn phải lớn hơn 0.");
        }

        if (ngayHuy.HasValue && ngayHuy.Value < ngayLap)
        {
            throw new ValidationDomainException("Ngày hủy hóa đơn không được trước ngày lập hóa đơn.");
        }

        KhachHangId = khachHangId;
        DonThuocId = donThuocId;
        PhuongThucThanhToan = phuongThucThanhToan;
        MaChienLuocGiamGia = NormalizeStrategyCode(maChienLuocGiamGia);
        TamTinh = tamTinh;
        TienGiamGia = tienGiamGia;
        TongThanhToan = expectedPayable;
        DiemTichLuyCong = diemTichLuyCong;
        LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? null : lyDoHuy.Trim();
        NguoiHuyId = nguoiHuyId;
        NgayHuy = ngayHuy;
    }

    /// <summary>
    /// Thêm dòng chi tiết thuốc kèm snapshot giá bán &amp; giá vốn theo lô FEFO và tự cập nhật tạm tính (BR08).
    /// </summary>
    public ChiTietHoaDon AddLineItem(
        int thuocId,
        int loThuocId,
        int soLuong,
        decimal donGiaBanLichSu,
        decimal donGiaVonLichSu,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm chi tiết hóa đơn");

        if (_chiTiet.Any(x => x.LoThuocId == loThuocId))
        {
            throw new BusinessRuleException($"Lô thuốc #{loThuocId} đã tồn tại trong hóa đơn {MaHoaDon}.");
        }

        var item = new ChiTietHoaDon(Id, thuocId, loThuocId, soLuong, donGiaBanLichSu, donGiaVonLichSu, createdAt: now);
        _chiTiet.Add(item);
        RecalculateFinancials();
        MarkUpdated(now);
        return item;
    }

    public void RemoveLineItem(int loThuocId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa chi tiết hóa đơn");

        var target = _chiTiet.FirstOrDefault(x => x.LoThuocId == loThuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy dòng chi tiết lô #{loThuocId} trong hóa đơn {MaHoaDon}.");

        _chiTiet.Remove(target);
        RecalculateFinancials();
        MarkUpdated(now);
    }

    /// <summary>
    /// Nạp lại dòng chi tiết đã lưu từ CSDL khi tái dựng đối tượng (Repository hydration).
    /// </summary>
    public void LoadExistingLineItem(ChiTietHoaDon item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_chiTiet.Any(x => x.LoThuocId == item.LoThuocId))
        {
            throw new BusinessRuleException($"Lô thuốc #{item.LoThuocId} bị trùng lặp khi nạp hóa đơn {MaHoaDon}.");
        }

        _chiTiet.Add(item);
    }

    public void AssignCustomer(int? khachHangId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "gắn khách hàng");

        if (khachHangId.HasValue && khachHangId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        KhachHangId = khachHangId;
        MarkUpdated(now);
    }

    public void AttachPrescription(int donThuocId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "gắn đơn thuốc Rx");

        if (donThuocId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc Rx phải lớn hơn 0.");
        }

        DonThuocId = donThuocId;
        MarkUpdated(now);
    }

    public void ChangePaymentMethod(PaymentMethod paymentMethod, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "đổi phương thức thanh toán");

        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{paymentMethod}' không hợp lệ.");
        }

        PhuongThucThanhToan = paymentMethod;
        MarkUpdated(now);
    }

    /// <summary>
    /// Áp dụng số tiền giảm giá vào hóa đơn nháp và cưỡng chế bất biến 0 &lt;= TienGiamGia &lt;= TamTinh (BR08).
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

        if (discountAmount > TamTinh)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá ({discountAmount:#,##0} VNĐ) không được vượt quá tạm tính ({TamTinh:#,##0} VNĐ) (BR08).");
        }

        TienGiamGia = discountAmount;
        MaChienLuocGiamGia = NormalizeStrategyCode(strategyCode);
        TongThanhToan = TamTinh - TienGiamGia;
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

        if (!KhachHangId.HasValue && awardedPoints > 0)
        {
            throw new BusinessRuleException("Không thể ghi nhận điểm tích lũy cho hóa đơn khách vãng lai chưa gắn khách hàng.");
        }

        DiemTichLuyCong = awardedPoints;
        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy hóa đơn theo BR09:
    /// - Cấm hủy hóa đơn đã Cancelled (ném InvalidStateTransitionException).
    /// - Hóa đơn Completed: chỉ Admin được phép hủy (ném UnauthorizedAccessDomainException) và chỉ trong vòng 24 giờ kể từ NgayLap.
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

        if (TrangThai == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                DocumentStatus.Cancelled.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Hóa đơn {MaHoaDon} đã bị hủy trước đó, không thể hủy lần thứ hai (BR09).");
        }

        if (TrangThai == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    new[] { UserRole.Admin },
                    actorRole,
                    $"Chỉ Quản trị viên (Admin) mới được phép hủy hóa đơn đã thanh toán {MaHoaDon} (BR09).");
            }

            if (cancelTime < NgayLap)
            {
                throw new ValidationDomainException(
                    $"Thời điểm hủy ({cancelTime:dd/MM/yyyy HH:mm}) không được nhỏ hơn thời điểm lập hóa đơn ({NgayLap:dd/MM/yyyy HH:mm}).");
            }

            TimeSpan elapsed = cancelTime - NgayLap;
            if (elapsed > TimeSpan.FromHours(MaxCancelWindowHours))
            {
                throw new BusinessRuleException(
                    $"Hóa đơn {MaHoaDon} đã quá thời hạn hủy {MaxCancelWindowHours} giờ kể từ thời điểm lập ({NgayLap:dd/MM/yyyy HH:mm}) (BR09).");
            }
        }
        else if (actorRole != UserRole.Admin && actorRole != UserRole.Pharmacist)
        {
            throw new UnauthorizedAccessDomainException(
                new[] { UserRole.Admin, UserRole.Pharmacist },
                actorRole,
                $"Vai trò {actorRole} không có quyền hủy hóa đơn nháp {MaHoaDon}.");
        }

        string trimmedReason = reason.Trim();
        if (trimmedReason.Length > 300)
        {
            throw new ValidationDomainException("Lý do hủy hóa đơn không được vượt quá 300 ký tự.");
        }

        TrangThai = DocumentStatus.Cancelled;
        LyDoHuy = trimmedReason;
        NguoiHuyId = actorUserId;
        NgayHuy = cancelTime;
        MarkUpdated(cancelTime);
    }

    /// <summary>
    /// Tổng giá vốn hàng bán (COGS) dựa trên snapshot DonGiaVonLichSu của từng lô FEFO.
    /// </summary>
    public decimal CalculateTotalCostOfGoods()
    {
        decimal totalCogs = 0m;
        foreach (ChiTietHoaDon line in _chiTiet)
        {
            totalCogs += line.TongGiaVon;
        }

        return totalCogs;
    }

    /// <summary>
    /// Lợi nhuận gộp của hóa đơn = Doanh thu thực (TongThanhToan) - Tổng giá vốn COGS (BC05).
    /// </summary>
    public decimal CalculateGrossProfit()
    {
        return TongThanhToan - CalculateTotalCostOfGoods();
    }

    public override decimal CalculateTotalAmount()
    {
        return TongThanhToan;
    }

    public override void ValidateBusinessInvariants()
    {
        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Hóa đơn {MaHoaDon} phải có ít nhất một dòng thuốc chi tiết.");
        }

        decimal expectedSubtotal = 0m;
        foreach (ChiTietHoaDon line in _chiTiet)
        {
            expectedSubtotal += line.ThanhTien;
        }

        if (TamTinh != expectedSubtotal)
        {
            throw new BusinessRuleException(
                $"Tạm tính của hóa đơn {MaHoaDon} ({TamTinh:#,##0} VNĐ) không khớp tổng chi tiết ({expectedSubtotal:#,##0} VNĐ) (BR08).");
        }

        if (TienGiamGia < 0m || TienGiamGia > TamTinh)
        {
            throw new BusinessRuleException(
                $"Tiền giảm giá của hóa đơn {MaHoaDon} ({TienGiamGia:#,##0} VNĐ) vi phạm bất biến 0 <= TienGiamGia <= TamTinh (BR08).");
        }

        if (TongThanhToan != TamTinh - TienGiamGia)
        {
            throw new BusinessRuleException(
                $"Tổng thanh toán của hóa đơn {MaHoaDon} ({TongThanhToan:#,##0} VNĐ) không khớp TamTinh - TienGiamGia (BR08).");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        string saleChannel = DonThuocId.HasValue ? "Rx" : "OTC";
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            MaChungTu,
            NgayLap,
            TrangThai,
            CalculateTotalAmount(),
            _chiTiet.Count,
            $"Hóa đơn {saleChannel} | Giảm: {TienGiamGia:#,##0} VNĐ | TT: {PhuongThucThanhToan}");
    }

    private void RecalculateFinancials()
    {
        decimal subtotal = 0m;
        foreach (ChiTietHoaDon line in _chiTiet)
        {
            subtotal += line.ThanhTien;
        }

        TamTinh = subtotal;
        if (TienGiamGia > TamTinh)
        {
            TienGiamGia = 0m;
            MaChienLuocGiamGia = DefaultDiscountStrategyCode;
        }

        TongThanhToan = TamTinh - TienGiamGia;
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
