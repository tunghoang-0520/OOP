using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ quản lý Danh mục Thuốc &amp; Nhà cung cấp (UC01) kèm kiểm tra RBAC.
/// </summary>
public sealed class CatalogService
{
    private readonly IDrugRepository _drugRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly ICurrentUserContext _userContext;
    private readonly IDrugUnitConversionRepository? _unitConversionRepo;
    private readonly IUnitOfWork? _uow;

    public CatalogService(
        IDrugRepository drugRepo,
        ISupplierRepository supplierRepo,
        ICurrentUserContext userContext,
        IDrugUnitConversionRepository? unitConversionRepo = null,
        IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drugRepo);
        ArgumentNullException.ThrowIfNull(supplierRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _drugRepo = drugRepo;
        _supplierRepo = supplierRepo;
        _userContext = userContext;
        _unitConversionRepo = unitConversionRepo;
        _uow = uow;
    }

    public IReadOnlyList<DrugSummaryDto> SearchDrugs(
        string? keyword = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        bool? isPrescriptionDrug = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _drugRepo.Search(keyword, onlyBelowMinimum, includeInactive, isPrescriptionDrug: isPrescriptionDrug);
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
        var distinctBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                string trimmedBarcode = item.Barcode.Trim();
                if (!distinctBarcodes.Add(trimmedBarcode))
                {
                    throw new ValidationDomainException($"Mã vạch '{trimmedBarcode}' bị trùng lặp trong danh sách quy đổi gửi lên.");
                }

                DrugUnitConversion? existingConv = _unitConversionRepo.GetByBarcode(trimmedBarcode);
                if (existingConv is not null && existingConv.DrugId != drugId)
                {
                    throw new BusinessRuleException($"Mã vạch '{trimmedBarcode}' đã được gán cho đơn vị của một thuốc khác.");
                }

                Drug? existingDrug = _drugRepo.GetByBarcode(trimmedBarcode);
                if (existingDrug is not null && existingDrug.Id != drugId)
                {
                    throw new BusinessRuleException($"Mã vạch '{trimmedBarcode}' đã được gán cho thuốc '{existingDrug.DrugName}'.");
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

        if (_uow is not null)
        {
            _uow.BeginTransaction();
            try
            {
                _unitConversionRepo.ReplaceForDrug(drug.Id, normalized, _uow);
                _uow.Commit();
            }
            catch
            {
                _uow.Rollback();
                throw;
            }
        }
        else
        {
            _unitConversionRepo.ReplaceForDrug(drug.Id, normalized);
        }

        return _unitConversionRepo.GetByDrugId(drug.Id);
    }

    public IReadOnlyList<Supplier> GetSuppliers(
        string? keyword = null,
        bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _supplierRepo.GetAll(keyword, includeInactive);
    }

    public int CreateDrug(Drug drug)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(drug);

        if (_drugRepo.GetByCode(drug.DrugCode) is not null)
        {
            throw new BusinessRuleException($"Mã thuốc '{drug.DrugCode}' đã tồn tại trong hệ thống.");
        }

        if (!string.IsNullOrWhiteSpace(drug.Barcode))
        {
            if (_drugRepo.GetByBarcode(drug.Barcode) is not null)
            {
                throw new BusinessRuleException($"Mã vạch '{drug.Barcode}' đã được gán cho một thuốc khác.");
            }

            DrugUnitConversion? existingConv = _unitConversionRepo?.GetByBarcode(drug.Barcode);
            if (existingConv is not null && existingConv.DrugId != drug.Id)
            {
                throw new BusinessRuleException($"Mã vạch '{drug.Barcode}' đã được gán cho đơn vị quy đổi của một thuốc khác.");
            }
        }

        return _drugRepo.Add(drug);
    }

    public void UpdateDrug(
        int drugId,
        string drugName,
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

        if (!string.IsNullOrWhiteSpace(barcode))
        {
            string trimmedBarcode = barcode.Trim();
            Drug? existingByBarcode = _drugRepo.GetByBarcode(trimmedBarcode);
            if (existingByBarcode is not null && existingByBarcode.Id != drugId)
            {
                throw new BusinessRuleException($"Mã vạch '{trimmedBarcode}' đã được gán cho thuốc '{existingByBarcode.DrugName}'.");
            }

            DrugUnitConversion? existingConv = _unitConversionRepo?.GetByBarcode(trimmedBarcode);
            if (existingConv is not null && existingConv.DrugId != drugId)
            {
                throw new BusinessRuleException($"Mã vạch '{trimmedBarcode}' đã được gán cho đơn vị quy đổi của một thuốc khác.");
            }
        }

        drug.UpdateDetails(
            drugName,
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
        int? preservedMaxStock = maximumStockLevel
            ?? (drug.MaximumStockLevel.HasValue && drug.MaximumStockLevel.Value > minimumStockLevel
                ? drug.MaximumStockLevel
                : null);
        drug.UpdateMaximumStockThreshold(null);
        drug.UpdateMinimumStockThreshold(minimumStockLevel);
        drug.UpdateMaximumStockThreshold(preservedMaxStock);
        _drugRepo.Update(drug);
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
        string? address,
        string? contactPerson = null,
        int paymentTermDays = 30)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Supplier supplier = _supplierRepo.GetById(supplierId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{supplierId}.");

        supplier.UpdateProfile(
            supplierName,
            taxCode,
            phoneNumber,
            email,
            address,
            contactPerson,
            paymentTermDays);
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
