using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.KhuyenMai (BFD 2.4, BR14).
/// </summary>
public interface IKhuyenMaiRepository
{
    KhuyenMai? GetById(int promotionId, IUnitOfWork? uow = null);
    KhuyenMai? GetByCode(string promotionCode, IUnitOfWork? uow = null);

    IReadOnlyList<KhuyenMai> Search(
        string? keyword = null,
        PromotionDiscountType? discountType = null,
        bool? isActive = null,
        DateTime? effectiveDate = null,
        IUnitOfWork? uow = null);

    int Insert(KhuyenMai promotion, IUnitOfWork? uow = null);
    void Update(KhuyenMai promotion, IUnitOfWork? uow = null);
}
