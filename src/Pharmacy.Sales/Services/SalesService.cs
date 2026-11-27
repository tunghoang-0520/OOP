using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Bản xem trước tính tiền động trên giao diện POS theo chiến lược giảm giá (IDiscountStrategy).
/// </summary>
public sealed record DiscountPreviewResult(
    string StrategyCode,
    string StrategyDisplayName,
    decimal TamTinh,
    decimal TienGiamGia,
    decimal TongThanhToan,
    int DuKienDiemCong);

/// <summary>
/// Dịch vụ tra cứu, xem trước giảm giá và điều phối hủy hóa đơn (RBAC chặt tại tầng Service).
/// </summary>
public sealed class SalesService
{
    private readonly IHoaDonRepository _hoaDonRepo;
    private readonly IKhachHangRepository _khachHangRepo;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly ICurrentUserContext _userContext;

    public SalesService(
        IHoaDonRepository hoaDonRepo,
        IKhachHangRepository khachHangRepo,
        DiscountStrategyResolver discountStrategyResolver,
        PharmacyCheckoutFacade checkoutFacade,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(hoaDonRepo);
        ArgumentNullException.ThrowIfNull(khachHangRepo);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(checkoutFacade);
        ArgumentNullException.ThrowIfNull(userContext);

        _hoaDonRepo = hoaDonRepo;
        _khachHangRepo = khachHangRepo;
        _discountStrategyResolver = discountStrategyResolver;
        _checkoutFacade = checkoutFacade;
        _userContext = userContext;
    }

    public HoaDon? GetById(int hoaDonId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (hoaDonId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn phải lớn hơn 0.");
        }

        return _hoaDonRepo.GetById(hoaDonId);
    }

    public HoaDon? GetByCode(string maHoaDon)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (string.IsNullOrWhiteSpace(maHoaDon))
        {
            throw new ValidationDomainException("Mã hóa đơn cần tìm không được để trống.");
        }

        return _hoaDonRepo.GetByCode(maHoaDon.Trim());
    }

    public IReadOnlyList<HoaDon> SearchInvoices(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        int? nguoiLapId = null,
        DocumentStatus? trangThai = null,
        bool? isPrescriptionSale = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày không được lớn hơn đến ngày.");
        }

        return _hoaDonRepo.Search(fromDate, toDate, khachHangId, nguoiLapId, trangThai, isPrescriptionSale, keyword);
    }

    public IReadOnlyList<IDiscountStrategy> GetAvailableDiscountStrategies(DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _discountStrategyResolver.GetAllStrategiesWithCatalogPromotions(asOfDate);
    }

    /// <summary>
    /// Xem trước số tiền giảm giá và điểm dự kiến ngay khi người dùng thay đổi giỏ hàng hoặc chọn Strategy/CTKM trên POS.
    /// </summary>
    public DiscountPreviewResult PreviewDiscount(
        decimal subtotal,
        string? strategyCode,
        int? khachHangId = null,
        DateTime? saleDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (subtotal < 0m)
        {
            throw new ValidationDomainException("Tạm tính không được âm.");
        }

        IDiscountStrategy strategy = _discountStrategyResolver.Resolve(strategyCode);
        KhachHang? customer = khachHangId.HasValue ? _khachHangRepo.GetById(khachHangId.Value) : null;
        DateTime effectiveTime = saleDate ?? DateTime.Now;

        var previewInvoice = new HoaDon(
            maHoaDon: "PREVIEW",
            ngayLap: effectiveTime,
            nguoiLapId: actorUserId,
            khachHangId: customer?.Id,
            tamTinh: subtotal,
            tienGiamGia: 0m);

        decimal discount = strategy.CalculateDiscount(previewInvoice, customer);
        if (discount < 0m)
        {
            discount = 0m;
        }
        else if (discount > subtotal)
        {
            discount = subtotal;
        }

        decimal payable = subtotal - discount;
        int estimatedPoints = customer is not null ? KhachHang.CalculatePointsFromAmount(payable) : 0;

        return new DiscountPreviewResult(
            StrategyCode: strategy.Code,
            StrategyDisplayName: strategy.DisplayName,
            TamTinh: subtotal,
            TienGiamGia: discount,
            TongThanhToan: payable,
            DuKienDiemCong: estimatedPoints);
    }

    /// <summary>
    /// Hủy hóa đơn (UC08, BR09): chặn RBAC chỉ Admin ở dòng đầu tiên, ủy quyền Facade chạy ACID hoàn kho TV1 &amp; trừ điểm KH.
    /// </summary>
    public HoaDon CancelInvoice(int hoaDonId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return _checkoutFacade.CancelInvoice(hoaDonId, reason, cancelTime);
    }
}
