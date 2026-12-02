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
    private readonly IPromotionRepository _promotionRepo;
    private readonly ICurrentUserContext _userContext;

    public PromotionService(IPromotionRepository promotionRepo, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(promotionRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _promotionRepo = promotionRepo;
        _userContext = userContext;
    }

    public Promotion? GetById(int promotionId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (promotionId <= 0)
        {
            throw new ValidationDomainException("Mã định danh khuyến mãi phải lớn hơn 0.");
        }

        return _promotionRepo.GetById(promotionId);
    }

    public Promotion? GetByCode(string promotionCode)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (string.IsNullOrWhiteSpace(promotionCode))
        {
            throw new ValidationDomainException("Mã khuyến mãi cần tìm không được để trống.");
        }

        return _promotionRepo.GetByCode(promotionCode.Trim());
    }

    public IReadOnlyList<Promotion> Search(
        string? keyword = null,
        PromotionDiscountType? discountType = null,
        bool? isActive = null,
        DateTime? effectiveDate = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _promotionRepo.Search(keyword, discountType, isActive, effectiveDate);
    }

    public IReadOnlyList<Promotion> GetEffectivePromotions(DateTime? asOfDate = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _promotionRepo.Search(isActive: true, effectiveDate: (asOfDate ?? DateTime.Now).Date);
    }

    public Promotion CreatePromotion(
        string promotionCode,
        string programName,
        PromotionDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        DateTime startDate,
        DateTime endDate,
        string? description = null,
        PromotionApplicableScope applicableScope = PromotionApplicableScope.All,
        int? targetCategoryId = null,
        int? targetDrugId = null,
        CustomerTier? minMemberTier = null,
        int? usageLimit = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (!string.IsNullOrWhiteSpace(promotionCode)
            && _promotionRepo.GetByCode(promotionCode.Trim().ToUpperInvariant()) is not null)
        {
            throw new BusinessRuleException($"Mã khuyến mãi '{promotionCode.Trim().ToUpperInvariant()}' đã tồn tại.");
        }

        var promotion = new Promotion(
            promotionCode: promotionCode,
            programName: programName,
            discountType: discountType,
            discountValue: discountValue,
            maxDiscountAmount: maxDiscountAmount,
            minOrderAmount: minOrderAmount,
            startDate: startDate,
            endDate: endDate,
            isActive: true,
            description: description,
            createdAt: DateTime.Now,
            applicableScope: applicableScope,
            targetCategoryId: targetCategoryId,
            targetDrugId: targetDrugId,
            minMemberTier: minMemberTier,
            usageLimit: usageLimit);

        _promotionRepo.Insert(promotion);
        return promotion;
    }

    public Promotion UpdatePromotion(
        int promotionId,
        string programName,
        PromotionDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        DateTime startDate,
        DateTime endDate,
        string? description = null,
        PromotionApplicableScope applicableScope = PromotionApplicableScope.All,
        int? targetCategoryId = null,
        int? targetDrugId = null,
        CustomerTier? minMemberTier = null,
        int? usageLimit = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        Promotion promotion = _promotionRepo.GetById(promotionId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình khuyến mãi #{promotionId}.");

        promotion.UpdateInfo(
            programName: programName,
            discountType: discountType,
            discountValue: discountValue,
            maxDiscountAmount: maxDiscountAmount,
            minOrderAmount: minOrderAmount,
            startDate: startDate,
            endDate: endDate,
            description: description,
            now: DateTime.Now,
            applicableScope: applicableScope,
            targetCategoryId: targetCategoryId,
            targetDrugId: targetDrugId,
            minMemberTier: minMemberTier,
            usageLimit: usageLimit);

        _promotionRepo.Update(promotion);
        return promotion;
    }

    public Promotion SetPromotionActive(int promotionId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        Promotion promotion = _promotionRepo.GetById(promotionId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình khuyến mãi #{promotionId}.");

        if (isActive)
        {
            promotion.Activate(DateTime.Now);
        }
        else
        {
            promotion.Deactivate(DateTime.Now);
        }

        _promotionRepo.Update(promotion);
        return promotion;
    }

    public void DeletePromotion(int promotionId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        Promotion promotion = _promotionRepo.GetById(promotionId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình khuyến mãi #{promotionId}.");

        if (promotion.UsedCount > 0)
        {
            throw new BusinessRuleException("Không thể xóa chương trình khuyến mãi đã có lượt sử dụng. Vui lòng tạm ngưng thay vì xóa.");
        }

        _promotionRepo.Delete(promotionId);
    }
}
