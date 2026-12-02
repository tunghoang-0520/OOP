using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ quản lý Đơn đặt hàng nhà cung cấp (PurchaseOrder) với RBAC Admin / WarehouseManager.
/// </summary>
public sealed class PurchaseOrderService
{
    private readonly IPurchaseOrderRepository _purchaseOrderRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly IDrugRepository _drugRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;

    public PurchaseOrderService(
        IPurchaseOrderRepository purchaseOrderRepo,
        ISupplierRepository supplierRepo,
        IDrugRepository drugRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(purchaseOrderRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _purchaseOrderRepo = purchaseOrderRepo;
        _supplierRepo = supplierRepo;
        _drugRepo = drugRepo;
        _uow = uow;
        _userContext = userContext;
    }

    public IReadOnlyList<PurchaseOrder> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        PurchaseOrderStatus? status = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _purchaseOrderRepo.GetAll(fromDate, toDate, supplierId, status);
    }

    public IReadOnlyList<SuggestedPurchasePrice> GetSuggestedPrices(int? supplierId = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _purchaseOrderRepo.GetSuggestedPrices(supplierId);
    }

    public PurchaseOrder? GetById(int id)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _purchaseOrderRepo.GetById(id);
    }

    public int CreateDraft(PurchaseOrder purchaseOrder)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(purchaseOrder);

        if (purchaseOrder.OrderStatus != PurchaseOrderStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                purchaseOrder.OrderStatus.ToString(),
                PurchaseOrderStatus.Draft.ToString(),
                "Chỉ được tạo mới đơn đặt hàng ở trạng thái Draft.");
        }

        purchaseOrder.ValidateBusinessInvariants();

        if (_purchaseOrderRepo.GetByCode(purchaseOrder.OrderCode) is not null)
        {
            throw new BusinessRuleException($"Mã đơn đặt hàng '{purchaseOrder.OrderCode}' đã tồn tại trong hệ thống.");
        }

        ValidateActiveSupplierAndDrugs(purchaseOrder);
        return _purchaseOrderRepo.Add(purchaseOrder);
    }

    public void UpdateDraft(PurchaseOrder purchaseOrder)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(purchaseOrder);

        if (purchaseOrder.Id <= 0)
        {
            throw new ValidationDomainException("Mã đơn đặt hàng cần cập nhật phải lớn hơn 0.");
        }

        if (purchaseOrder.OrderStatus != PurchaseOrderStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                purchaseOrder.OrderStatus.ToString(),
                PurchaseOrderStatus.Draft.ToString(),
                "Chỉ được chỉnh sửa đơn đặt hàng ở trạng thái Draft.");
        }

        PurchaseOrder existing = _purchaseOrderRepo.GetById(purchaseOrder.Id)
            ?? throw new ValidationDomainException($"Không tìm thấy đơn đặt hàng #{purchaseOrder.Id}.");

        if (existing.OrderStatus != PurchaseOrderStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                existing.OrderStatus.ToString(),
                PurchaseOrderStatus.Draft.ToString(),
                $"Chỉ được chỉnh sửa đơn đặt hàng ở trạng thái Draft (trạng thái hiện tại: {existing.OrderStatus}).");
        }

        purchaseOrder.ValidateBusinessInvariants();
        ValidateActiveSupplierAndDrugs(purchaseOrder);
        _purchaseOrderRepo.Update(purchaseOrder);
    }

    public PurchaseOrder Approve(int id, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (id <= 0)
        {
            throw new ValidationDomainException("Mã đơn đặt hàng cần duyệt phải lớn hơn 0.");
        }

        _uow.BeginTransaction();
        try
        {
            PurchaseOrder purchaseOrder = _purchaseOrderRepo.GetById(id, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy đơn đặt hàng #{id}.");

            ValidateActiveSupplierAndDrugs(purchaseOrder, _uow);
            purchaseOrder.Approve(userId, now ?? DateTime.Now);
            _purchaseOrderRepo.Update(purchaseOrder, _uow);

            _uow.Commit();
            return purchaseOrder;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public PurchaseOrder Cancel(int id, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (id <= 0)
        {
            throw new ValidationDomainException("Mã đơn đặt hàng cần hủy phải lớn hơn 0.");
        }

        _uow.BeginTransaction();
        try
        {
            PurchaseOrder purchaseOrder = _purchaseOrderRepo.GetById(id, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy đơn đặt hàng #{id}.");

            purchaseOrder.Cancel(now ?? DateTime.Now);
            _purchaseOrderRepo.Update(purchaseOrder, _uow);

            _uow.Commit();
            return purchaseOrder;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    private void ValidateActiveSupplierAndDrugs(PurchaseOrder purchaseOrder, IUnitOfWork? uow = null)
    {
        Supplier supplier = _supplierRepo.GetById(purchaseOrder.SupplierId, uow)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{purchaseOrder.SupplierId}.");

        if (!supplier.IsActive)
        {
            throw new BusinessRuleException($"Nhà cung cấp '{supplier.SupplierName}' đã ngừng hợp tác.");
        }

        foreach (int drugId in purchaseOrder.Items.Select(x => x.DrugId).Distinct())
        {
            Drug drug = _drugRepo.GetById(drugId, uow)
                ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId}.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể đặt hàng.");
            }
        }
    }
}
