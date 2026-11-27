using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.KhuyenMai (BFD 2.4, BR14).
/// </summary>
public interface IPromotionRepository
{
    Promotion? GetById(int promotionId, IUnitOfWork? uow = null);
    Promotion? GetByCode(string promotionCode, IUnitOfWork? uow = null);

    IReadOnlyList<Promotion> Search(
        string? keyword = null,
        PromotionDiscountType? discountType = null,
        bool? isActive = null,
        DateTime? effectiveDate = null,
        IUnitOfWork? uow = null);

    int Insert(Promotion promotion, IUnitOfWork? uow = null);
    void Update(Promotion promotion, IUnitOfWork? uow = null);
}
