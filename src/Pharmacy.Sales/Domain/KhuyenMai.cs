using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Hình thức giảm giá của chương trình khuyến mãi danh mục (BR14).
/// </summary>
public enum PromotionDiscountType : byte
{
    Percentage = 1,
    FixedAmount = 2
}

/// <summary>
/// Rich Domain Entity đại diện Chương trình Khuyến mãi trong Danh mục (BFD 2.4, BR14).
/// Đóng gói hoàn toàn (0 public set mutable), cưỡng chế toàn bộ bất biến hiệu lực &amp; công thức decimal.
/// </summary>
public sealed class KhuyenMai : BaseEntity
{
    public string MaKhuyenMai { get; private set; }
    public string TenChuongTrinh { get; private set; }
    public PromotionDiscountType LoaiGiamGia { get; private set; }
    public decimal GiaTriGiam { get; private set; }
    public decimal? GiamToiDa { get; private set; }
    public decimal DonToiThieu { get; private set; }
    public DateTime NgayBatDau { get; private set; }
    public DateTime NgayKetThuc { get; private set; }
    public bool IsActive { get; private set; }
    public string? MoTa { get; private set; }

    public KhuyenMai(
        string maKhuyenMai,
        string tenChuongTrinh,
        PromotionDiscountType loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        bool isActive = true,
        string? moTa = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(maKhuyenMai))
        {
            throw new ValidationDomainException("Mã khuyến mãi không được để trống.");
        }

        string normalizedCode = maKhuyenMai.Trim().ToUpperInvariant();
        if (normalizedCode.Length > 30)
        {
            throw new ValidationDomainException("Mã khuyến mãi không được vượt quá 30 ký tự.");
        }

        ValidatePromotionValues(
            tenChuongTrinh,
            loaiGiamGia,
            giaTriGiam,
            giamToiDa,
            donToiThieu,
            ngayBatDau,
            ngayKetThuc);

        MaKhuyenMai = normalizedCode;
        TenChuongTrinh = tenChuongTrinh.Trim();
        LoaiGiamGia = loaiGiamGia;
        GiaTriGiam = giaTriGiam;
        GiamToiDa = giamToiDa;
        DonToiThieu = donToiThieu;
        NgayBatDau = ngayBatDau.Date;
        NgayKetThuc = ngayKetThuc.Date;
        IsActive = isActive;
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
    }

    public void UpdateInfo(
        string tenChuongTrinh,
        PromotionDiscountType loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null,
        DateTime? now = null)
    {
        ValidatePromotionValues(
            tenChuongTrinh,
            loaiGiamGia,
            giaTriGiam,
            giamToiDa,
            donToiThieu,
            ngayBatDau,
            ngayKetThuc);

        TenChuongTrinh = tenChuongTrinh.Trim();
        LoaiGiamGia = loaiGiamGia;
        GiaTriGiam = giaTriGiam;
        GiamToiDa = giamToiDa;
        DonToiThieu = donToiThieu;
        NgayBatDau = ngayBatDau.Date;
        NgayKetThuc = ngayKetThuc.Date;
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        MarkUpdated(now);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
        MarkUpdated(now);
    }

    /// <summary>
    /// BR14: Kiểm tra chương trình đang kích hoạt và nằm trong [NgayBatDau, NgayKetThuc] theo ngày bán.
    /// </summary>
    public bool IsEffectiveOn(DateTime saleDate)
    {
        DateTime day = saleDate.Date;
        return IsActive && day >= NgayBatDau.Date && day <= NgayKetThuc.Date;
    }

    /// <summary>
    /// BR14: Kiểm tra đủ điều kiện áp dụng tại ngày bán và mức tạm tính hóa đơn.
    /// </summary>
    public bool IsEligibleAt(DateTime saleDate, decimal subtotal)
    {
        return IsEffectiveOn(saleDate) && subtotal >= DonToiThieu;
    }

    /// <summary>
    /// BR14: Tính tiền giảm giá chính xác bằng kiểu decimal (MidpointRounding.AwayFromZero),
    /// chặn trần GiamToiDa (nếu có) và không bao giờ vượt quá TamTinh hóa đơn.
    /// </summary>
    public decimal CalculateDiscountAmount(DateTime saleDate, decimal subtotal)
    {
        if (subtotal < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn không được âm.");
        }

        if (!IsEligibleAt(saleDate, subtotal))
        {
            return 0m;
        }

        decimal rawDiscount = LoaiGiamGia switch
        {
            PromotionDiscountType.Percentage => Math.Round(subtotal * (GiaTriGiam / 100m), 0, MidpointRounding.AwayFromZero),
            PromotionDiscountType.FixedAmount => Math.Round(GiaTriGiam, 0, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (GiamToiDa.HasValue)
        {
            rawDiscount = Math.Min(rawDiscount, GiamToiDa.Value);
        }

        return Math.Min(rawDiscount, subtotal);
    }

    public string GetDiscountSummary()
    {
        string valueText = LoaiGiamGia == PromotionDiscountType.Percentage
            ? $"-{GiaTriGiam:0.##}%"
            : $"-{GiaTriGiam:#,##0}đ";

        string capText = GiamToiDa.HasValue ? $", tối đa {GiamToiDa.Value:#,##0}đ" : string.Empty;
        string minText = DonToiThieu > 0m ? $", đơn ≥ {DonToiThieu:#,##0}đ" : string.Empty;
        return $"{valueText}{capText}{minText}";
    }

    private static void ValidatePromotionValues(
        string tenChuongTrinh,
        PromotionDiscountType loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc)
    {
        if (string.IsNullOrWhiteSpace(tenChuongTrinh))
        {
            throw new ValidationDomainException("Tên chương trình khuyến mãi không được để trống.");
        }

        if (tenChuongTrinh.Trim().Length > 150)
        {
            throw new ValidationDomainException("Tên chương trình khuyến mãi không được vượt quá 150 ký tự.");
        }

        if (!Enum.IsDefined(loaiGiamGia))
        {
            throw new ValidationDomainException("Loại giảm giá khuyến mãi không hợp lệ.");
        }

        if (giaTriGiam <= 0m)
        {
            throw new ValidationDomainException("Giá trị giảm của chương trình khuyến mãi phải lớn hơn 0 (BR14).");
        }

        if (loaiGiamGia == PromotionDiscountType.Percentage && giaTriGiam > 100m)
        {
            throw new BusinessRuleException("Tỷ lệ giảm theo phần trăm phải nằm trong khoảng (0, 100]% (BR14).");
        }

        if (giamToiDa.HasValue && giamToiDa.Value <= 0m)
        {
            throw new ValidationDomainException("Mức giảm tối đa (nếu thiết lập) phải lớn hơn 0.");
        }

        if (donToiThieu < 0m)
        {
            throw new ValidationDomainException("Giá trị đơn tối thiểu không được âm.");
        }

        if (ngayBatDau == default || ngayKetThuc == default)
        {
            throw new ValidationDomainException("Ngày bắt đầu và ngày kết thúc khuyến mãi phải hợp lệ.");
        }

        if (ngayKetThuc.Date < ngayBatDau.Date)
        {
            throw new BusinessRuleException("Ngày kết thúc khuyến mãi phải lớn hơn hoặc bằng ngày bắt đầu (BR14).");
        }
    }
}
