using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Bảng giá &amp; Chi tiết giá thuốc (dbo.PriceBook &amp; dbo.PriceBookItem).
/// </summary>
public interface IPriceBookRepository
{
    PriceBook? GetById(int id, IUnitOfWork? uow = null);
    PriceBook? GetByCode(string code, IUnitOfWork? uow = null);

    IReadOnlyList<PriceBook> Search(
        string? keyword = null,
        bool? isActive = null,
        IUnitOfWork? uow = null);

    int Insert(PriceBook priceBook, IUnitOfWork? uow = null);
    void Update(PriceBook priceBook, IUnitOfWork? uow = null);
}
