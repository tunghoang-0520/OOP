using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Inventory.Repositories;

/// <summary>
/// Giá gợi ý đặt hàng NCC cho từng thuốc dựa trên lịch sử nhập kho gần nhất.
/// </summary>
public sealed record SuggestedPurchasePrice(
    int DrugId,
    decimal SuggestedPrice,
    string Source);

/// <summary>
/// Hợp đồng truy xuất Đơn đặt hàng nhà cung cấp (PurchaseOrder &amp; PurchaseOrderItem).
/// </summary>
public interface IPurchaseOrderRepository
{
    PurchaseOrder? GetById(int purchaseOrderId, IUnitOfWork? uow = null);
    PurchaseOrder? GetByCode(string orderCode, IUnitOfWork? uow = null);
    IReadOnlyList<PurchaseOrder> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        PurchaseOrderStatus? status = null,
        IUnitOfWork? uow = null);

    IReadOnlyList<SuggestedPurchasePrice> GetSuggestedPrices(int? supplierId = null, IUnitOfWork? uow = null);

    int Add(PurchaseOrder purchaseOrder, IUnitOfWork? uow = null);
    void Update(PurchaseOrder purchaseOrder, IUnitOfWork? uow = null);
}
