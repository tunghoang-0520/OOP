using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ quản lý Danh mục Nhóm thuốc, Thuốc &amp; Nhà cung cấp (UC01) kèm kiểm tra RBAC.
/// </summary>
public sealed class CatalogService
{
    private readonly IDrugRepository _drugRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly ICurrentUserContext _userContext;

    public CatalogService(
        IDrugRepository drugRepo,
        ISupplierRepository supplierRepo,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _drugRepo = drugRepo;
        _supplierRepo = supplierRepo;
        _userContext = userContext;
    }

    public IReadOnlyList<DrugCategory> GetAllGroups(bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _drugRepo.GetAllGroups(includeInactive);
    }

    public IReadOnlyList<DrugSummaryDto> SearchDrugs(
        string? keyword = null,
        int? drugGroupId = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _drugRepo.Search(keyword, drugGroupId, onlyBelowMinimum, includeInactive);
    }

    public IReadOnlyList<Supplier> GetSuppliers(string? keyword = null, bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _supplierRepo.GetAll(keyword, includeInactive);
    }

    public int CreateGroup(DrugCategory drugGroup)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(drugGroup);

        if (_drugRepo.GetAllGroups(includeInactive: true)
            .Any(g => string.Equals(g.GroupCode, drugGroup.GroupCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Mã nhóm thuốc '{drugGroup.GroupCode}' đã tồn tại trong hệ thống.");
        }

        return _drugRepo.AddGroup(drugGroup);
    }

    public void UpdateGroup(int drugGroupId, string groupName, string? description)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        DrugCategory group = _drugRepo.GetGroupById(drugGroupId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhóm thuốc #{drugGroupId}.");

        group.UpdateInfo(groupName, description);
        _drugRepo.UpdateGroup(group);
    }

    public void SetGroupActiveState(int drugGroupId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        DrugCategory group = _drugRepo.GetGroupById(drugGroupId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhóm thuốc #{drugGroupId}.");

        if (isActive)
        {
            group.Activate();
        }
        else
        {
            group.Deactivate();
        }

        _drugRepo.UpdateGroup(group);
    }

    public int CreateDrug(Drug drug)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(drug);

        RequireActiveGroup(drug.DrugGroupId);

        if (_drugRepo.GetByCode(drug.DrugCode) is not null)
        {
            throw new BusinessRuleException($"Mã thuốc '{drug.DrugCode}' đã tồn tại trong hệ thống.");
        }

        if (!string.IsNullOrWhiteSpace(drug.Barcode) && _drugRepo.GetByBarcode(drug.Barcode) is not null)
        {
            throw new BusinessRuleException($"Mã vạch '{drug.Barcode}' đã được gán cho một thuốc khác.");
        }

        return _drugRepo.Add(drug);
    }

    public void UpdateDrug(
        int drugId,
        string drugName,
        int drugGroupId,
        string activeIngredient,
        string unit,
        decimal listPrice,
        int minimumStockLevel,
        string? storageCondition = null,
        bool? isReturnable = null,
        string? barcode = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Drug drug = _drugRepo.GetById(drugId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId}.");

        RequireActiveGroup(drugGroupId);

        if (!string.IsNullOrWhiteSpace(barcode))
        {
            Drug? existingByBarcode = _drugRepo.GetByBarcode(barcode.Trim());
            if (existingByBarcode is not null && existingByBarcode.Id != drugId)
            {
                throw new BusinessRuleException($"Mã vạch '{barcode.Trim()}' đã được gán cho thuốc '{existingByBarcode.DrugName}'.");
            }
        }

        drug.UpdateDetails(drugName, drugGroupId, activeIngredient, unit, storageCondition: storageCondition, isReturnable: isReturnable, barcode: barcode);
        drug.ChangeListedPrice(listPrice);
        drug.UpdateMinimumStockThreshold(minimumStockLevel);
        _drugRepo.Update(drug);
    }

    private DrugCategory RequireActiveGroup(int drugGroupId)
    {
        DrugCategory group = _drugRepo.GetGroupById(drugGroupId)
            ?? throw new ValidationDomainException($"Nhóm thuốc #{drugGroupId} không tồn tại.");

        if (!group.IsActive)
        {
            throw new BusinessRuleException($"Nhóm thuốc '{group.GroupName}' đã bị khóa, không thể gắn thuốc vào nhóm này.");
        }

        return group;
    }

    public void SetDrugActiveState(int drugId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Drug drug = _drugRepo.GetById(drugId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId}.");

        if (isActive)
        {
            drug.Activate();
        }
        else
        {
            drug.Deactivate();
        }

        _drugRepo.Update(drug);
    }

    public int CreateSupplier(Supplier supplier)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(supplier);

        if (_supplierRepo.GetByCode(supplier.SupplierCode) is not null)
        {
            throw new BusinessRuleException($"Mã nhà cung cấp '{supplier.SupplierCode}' đã tồn tại.");
        }

        return _supplierRepo.Add(supplier);
    }

    public void UpdateSupplier(
        int supplierId,
        string supplierName,
        string? taxCode,
        string? phoneNumber,
        string? email,
        string? address)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Supplier supplier = _supplierRepo.GetById(supplierId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

        supplier.UpdateContactInfo(supplierName, phoneNumber, email, address);
        supplier.UpdateTaxCode(taxCode);
        _supplierRepo.Update(supplier);
    }

    public void SetSupplierActiveState(int supplierId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Supplier supplier = _supplierRepo.GetById(supplierId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

        if (isActive)
        {
            supplier.Activate();
        }
        else
        {
            supplier.Deactivate();
        }

        _supplierRepo.Update(supplier);
    }
}
