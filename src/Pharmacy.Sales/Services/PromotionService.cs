using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Quản lý Danh mục Khuyến mãi (BFD 2.4, BR14).
/// Kiểm soát RBAC tại tầng Service: chỉ Admin được thêm/sửa/khóa mềm CTKM;
/// Pharmacist và WarehouseManager chỉ được xem và tra cứu CTKM hiệu lực.
/// </summary>
public sealed class PromotionService
{
    private readonly IKhuyenMaiRepository _khuyenMaiRepo;
    private readonly ICurrentUserContext _userContext;

    public PromotionService(IKhuyenMaiRepository khuyenMaiRepo, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(khuyenMaiRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _khuyenMaiRepo = khuyenMaiRepo;
        _userContext = userContext;
    }

    public KhuyenMai? GetById(int khuyenMaiId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (khuyenMaiId <= 0)
        {
            throw new ValidationDomainException("Mã định danh khuyến mãi phải lớn hơn 0.");
        }

        return _khuyenMaiRepo.GetById(khuyenMaiId);
    }

    public KhuyenMai? GetByCode(string maKhuyenMai)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (string.IsNullOrWhiteSpace(maKhuyenMai))
        {
            throw new ValidationDomainException("Mã khuyến mãi cần tìm không được để trống.");
        }

        return _khuyenMaiRepo.GetByCode(maKhuyenMai.Trim());
    }

    public IReadOnlyList<KhuyenMai> Search(
        string? keyword = null,
        PromotionDiscountType? loaiGiamGia = null,
        bool? isActive = null,
        DateTime? effectiveDate = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _khuyenMaiRepo.Search(keyword, loaiGiamGia, isActive, effectiveDate);
    }

    public IReadOnlyList<KhuyenMai> GetEffectivePromotions(DateTime? asOfDate = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _khuyenMaiRepo.Search(isActive: true, effectiveDate: (asOfDate ?? DateTime.Now).Date);
    }

    public KhuyenMai CreatePromotion(
        string maKhuyenMai,
        string tenChuongTrinh,
        PromotionDiscountType loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (!string.IsNullOrWhiteSpace(maKhuyenMai)
            && _khuyenMaiRepo.GetByCode(maKhuyenMai.Trim().ToUpperInvariant()) is not null)
        {
            throw new BusinessRuleException($"Mã khuyến mãi '{maKhuyenMai.Trim().ToUpperInvariant()}' đã tồn tại.");
        }

        var promotion = new KhuyenMai(
            maKhuyenMai: maKhuyenMai,
            tenChuongTrinh: tenChuongTrinh,
            loaiGiamGia: loaiGiamGia,
            giaTriGiam: giaTriGiam,
            giamToiDa: giamToiDa,
            donToiThieu: donToiThieu,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            isActive: true,
            moTa: moTa,
            createdAt: DateTime.Now);

        _khuyenMaiRepo.Insert(promotion);
        return promotion;
    }

    public KhuyenMai UpdatePromotion(
        int khuyenMaiId,
        string tenChuongTrinh,
        PromotionDiscountType loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        KhuyenMai promotion = _khuyenMaiRepo.GetById(khuyenMaiId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình khuyến mãi #{khuyenMaiId}.");

        promotion.UpdateInfo(
            tenChuongTrinh: tenChuongTrinh,
            loaiGiamGia: loaiGiamGia,
            giaTriGiam: giaTriGiam,
            giamToiDa: giamToiDa,
            donToiThieu: donToiThieu,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            moTa: moTa,
            now: DateTime.Now);

        _khuyenMaiRepo.Update(promotion);
        return promotion;
    }

    public KhuyenMai SetPromotionActive(int khuyenMaiId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        KhuyenMai promotion = _khuyenMaiRepo.GetById(khuyenMaiId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình khuyến mãi #{khuyenMaiId}.");

        if (isActive)
        {
            promotion.Activate(DateTime.Now);
        }
        else
        {
            promotion.Deactivate(DateTime.Now);
        }

        _khuyenMaiRepo.Update(promotion);
        return promotion;
    }
}
