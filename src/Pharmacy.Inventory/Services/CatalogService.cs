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
    private readonly IDrugUnitConversionRepository? _unitConversionRepo;

    public CatalogService(
        IDrugRepository drugRepo,
        ISupplierRepository supplierRepo,
        ICurrentUserContext userContext,
        IDrugUnitConversionRepository? unitConversionRepo = null)
    {
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _drugRepo = drugRepo;
        _supplierRepo = supplierRepo;
        _userContext = userContext;
        _unitConversionRepo = unitConversionRepo;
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
        bool includeInactive = false,
        bool? isPrescriptionDrug = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _drugRepo.Search(keyword, drugGroupId, onlyBelowMinimum, includeInactive, isPrescriptionDrug: isPrescriptionDrug);
    }

    public Drug? GetDrugByCode(string drugCode)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        if (string.IsNullOrWhiteSpace(drugCode))
        {
            throw new ValidationDomainException("Mã thuốc không được để trống.");
        }

        return _drugRepo.GetByCode(drugCode.Trim());
    }

    public IReadOnlyList<DrugUnitConversion> GetDrugUnitConversions(int drugId)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        if (_unitConversionRepo is null)
        {
            return [];
        }

        return _unitConversionRepo.GetByDrugId(drugId);
    }

    public IReadOnlyDictionary<int, IReadOnlyList<DrugUnitConversion>> GetAllDrugUnitConversions()
    {
        RoleGuard.RequireAuthenticated(_userContext);
        if (_unitConversionRepo is null)
        {
            return new Dictionary<int, IReadOnlyList<DrugUnitConversion>>();
        }

        return _unitConversionRepo.GetAllGroupedByDrugId();
    }

    public IReadOnlyList<DrugUnitConversion> SaveDrugUnitConversions(
        int drugId,
        IReadOnlyList<DrugUnitConversion> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (_unitConversionRepo is null)
        {
            throw new BusinessRuleException("Kho lưu trữ quy đổi đơn vị chưa được cấu hình.");
        }

        Drug drug = _drugRepo.GetById(drugId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId}.");

        ArgumentNullException.ThrowIfNull(items);

        var distinctUnits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<DrugUnitConversion>(items.Count);
        int sortOrder = 0;

        foreach (DrugUnitConversion item in items)
        {
            if (!distinctUnits.Add(item.UnitName))
            {
                throw new ValidationDomainException($"Đơn vị tính '{item.UnitName}' bị trùng lặp trong bảng quy đổi.");
            }

            if (!string.IsNullOrWhiteSpace(item.Barcode))
            {
                DrugUnitConversion? existingConv = _unitConversionRepo.GetByBarcode(item.Barcode);
                if (existingConv is not null && existingConv.DrugId != drugId)
                {
                    throw new BusinessRuleException($"Mã vạch '{item.Barcode}' đã được gán cho đơn vị của một thuốc khác.");
                }

                Drug? existingDrug = _drugRepo.GetByBarcode(item.Barcode);
                if (existingDrug is not null && existingDrug.Id != drugId)
                {
                    throw new BusinessRuleException($"Mã vạch '{item.Barcode}' đã được gán cho thuốc '{existingDrug.DrugName}'.");
                }
            }

            normalized.Add(new DrugUnitConversion(
                drugId: drug.Id,
                unitName: item.UnitName,
                conversionFactor: item.ConversionFactor,
                sellingPrice: item.SellingPrice,
                barcode: item.Barcode,
                isBaseUnit: item.IsBaseUnit,
                sortOrder: sortOrder++));
        }

        _unitConversionRepo.ReplaceForDrug(drug.Id, normalized);
        return _unitConversionRepo.GetByDrugId(drug.Id);
    }

    public IReadOnlyList<Supplier> GetSuppliers(
        string? keyword = null,
        bool includeInactive = false,
        int? supplierGroupId = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _supplierRepo.GetAll(keyword, includeInactive, supplierGroupId: supplierGroupId);
    }

    public IReadOnlyList<SupplierGroup> GetSupplierGroups(bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _supplierRepo.GetAllGroups(includeInactive);
    }

    public int CreateSupplierGroup(SupplierGroup supplierGroup)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(supplierGroup);

        if (_supplierRepo.GetAllGroups(includeInactive: true)
            .Any(g => string.Equals(g.GroupCode, supplierGroup.GroupCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Mã nhóm nhà cung cấp '{supplierGroup.GroupCode}' đã tồn tại trong hệ thống.");
        }

        return _supplierRepo.AddGroup(supplierGroup);
    }

    public void UpdateSupplierGroup(int supplierGroupId, string groupName, string? description)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        SupplierGroup group = _supplierRepo.GetGroupById(supplierGroupId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhóm nhà cung cấp #{supplierGroupId}.");

        group.UpdateInfo(groupName, description);
        _supplierRepo.UpdateGroup(group);
    }

    public void SetSupplierGroupActiveState(int supplierGroupId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        SupplierGroup group = _supplierRepo.GetGroupById(supplierGroupId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhóm nhà cung cấp #{supplierGroupId}.");

        if (isActive)
        {
            group.Activate();
        }
        else
        {
            group.Deactivate();
        }

        _supplierRepo.UpdateGroup(group);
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
        string? barcode = null,
        int? maximumStockLevel = null,
        string? nationalDrugCode = null,
        string? registrationNumber = null,
        string? dosageForm = null,
        string? concentration = null,
        string? manufacturer = null,
        string? countryOfOrigin = null,
        bool? isPrescriptionDrug = null,
        string? shortName = null,
        string? storageLocation = null)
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

        drug.UpdateDetails(
            drugName,
            drugGroupId,
            activeIngredient,
            unit,
            storageCondition: storageCondition,
            isReturnable: isReturnable,
            barcode: barcode,
            nationalDrugCode: nationalDrugCode,
            registrationNumber: registrationNumber,
            dosageForm: dosageForm,
            concentration: concentration,
            manufacturer: manufacturer,
            countryOfOrigin: countryOfOrigin,
            isPrescriptionDrug: isPrescriptionDrug,
            shortName: shortName,
            storageLocation: storageLocation);
        drug.ChangeListedPrice(listPrice);
        drug.UpdateMaximumStockThreshold(null);
        drug.UpdateMinimumStockThreshold(minimumStockLevel);
        drug.UpdateMaximumStockThreshold(maximumStockLevel);
        _drugRepo.Update(drug);
    }

    public int ImportDrugUpsert(Drug drug)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(drug);

        Drug? existing = _drugRepo.GetByCode(drug.DrugCode);
        if (existing is null)
        {
            return CreateDrug(drug);
        }

        UpdateDrug(
            existing.Id,
            drug.DrugName,
            drug.DrugGroupId,
            drug.ActiveIngredient,
            drug.Unit,
            drug.ListPrice,
            drug.MinimumStockLevel,
            storageCondition: drug.StorageCondition,
            isReturnable: drug.IsReturnable,
            barcode: drug.Barcode ?? string.Empty,
            maximumStockLevel: drug.MaximumStockLevel,
            nationalDrugCode: drug.NationalDrugCode ?? string.Empty,
            registrationNumber: drug.RegistrationNumber ?? string.Empty,
            dosageForm: drug.DosageForm ?? string.Empty,
            concentration: drug.Concentration ?? string.Empty,
            manufacturer: drug.Manufacturer ?? string.Empty,
            countryOfOrigin: drug.CountryOfOrigin ?? string.Empty,
            isPrescriptionDrug: drug.IsPrescriptionDrug,
            shortName: drug.ShortName ?? string.Empty,
            storageLocation: drug.StorageLocation ?? string.Empty);

        return existing.Id;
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

        if (supplier.SupplierGroupId.HasValue)
        {
            RequireActiveSupplierGroup(supplier.SupplierGroupId.Value);
        }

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
        string? address,
        int? supplierGroupId = null,
        string? contactPerson = null,
        int paymentTermDays = 30)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Supplier supplier = _supplierRepo.GetById(supplierId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

        if (supplierGroupId.HasValue)
        {
            RequireActiveSupplierGroup(supplierGroupId.Value);
        }

        supplier.UpdateProfile(
            supplierName,
            taxCode,
            phoneNumber,
            email,
            address,
            supplierGroupId,
            contactPerson,
            paymentTermDays);
        _supplierRepo.Update(supplier);
    }

    private SupplierGroup RequireActiveSupplierGroup(int supplierGroupId)
    {
        SupplierGroup group = _supplierRepo.GetGroupById(supplierGroupId)
            ?? throw new ValidationDomainException($"Nhóm nhà cung cấp #{supplierGroupId} không tồn tại.");

        if (!group.IsActive)
        {
            throw new BusinessRuleException($"Nhóm nhà cung cấp '{group.GroupName}' đã bị khóa, không thể gắn nhà cung cấp vào nhóm này.");
        }

        return group;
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
