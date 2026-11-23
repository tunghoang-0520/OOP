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
    private readonly IThuocRepo _thuocRepo;
    private readonly INhaCungCapRepo _nhaCungCapRepo;
    private readonly ICurrentUserContext _userContext;

    public CatalogService(
        IThuocRepo thuocRepo,
        INhaCungCapRepo nhaCungCapRepo,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(thuocRepo);
        ArgumentNullException.ThrowIfNull(nhaCungCapRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _thuocRepo = thuocRepo;
        _nhaCungCapRepo = nhaCungCapRepo;
        _userContext = userContext;
    }

    public IReadOnlyList<NhomThuoc> GetAllGroups(bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _thuocRepo.GetAllGroups(includeInactive);
    }

    public IReadOnlyList<ThuocSummaryDto> SearchDrugs(
        string? keyword = null,
        int? nhomThuocId = null,
        bool? isPrescriptionOnly = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _thuocRepo.Search(keyword, nhomThuocId, isPrescriptionOnly, onlyBelowMinimum, includeInactive);
    }

    public Thuoc? GetDrugById(int thuocId)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _thuocRepo.GetById(thuocId);
    }

    public IReadOnlyList<NhaCungCap> GetSuppliers(string? keyword = null, bool includeInactive = false)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _nhaCungCapRepo.GetAll(keyword, includeInactive);
    }

    public NhaCungCap? GetSupplierById(int nhaCungCapId)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _nhaCungCapRepo.GetById(nhaCungCapId);
    }

    public int CreateGroup(NhomThuoc nhomThuoc)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(nhomThuoc);
        return _thuocRepo.AddGroup(nhomThuoc);
    }

    public void UpdateGroup(int nhomThuocId, string tenNhom, string? moTa)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        NhomThuoc group = _thuocRepo.GetGroupById(nhomThuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhóm thuốc #{nhomThuocId}.");

        group.UpdateInfo(tenNhom, moTa);
        _thuocRepo.UpdateGroup(group);
    }

    public int CreateDrug(Thuoc thuoc)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(thuoc);

        if (_thuocRepo.GetGroupById(thuoc.NhomThuocId) is null)
        {
            throw new ValidationDomainException($"Nhóm thuốc #{thuoc.NhomThuocId} không tồn tại.");
        }

        if (_thuocRepo.GetByCode(thuoc.MaThuoc) is not null)
        {
            throw new BusinessRuleException($"Mã thuốc '{thuoc.MaThuoc}' đã tồn tại trong hệ thống.");
        }

        return _thuocRepo.Add(thuoc);
    }

    public void UpdateDrug(
        int thuocId,
        string tenThuoc,
        int nhomThuocId,
        string hoatChat,
        string donViTinh,
        decimal giaBanNiemYet,
        int dinhMucTonToiThieu,
        bool isPrescriptionOnly)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Thuoc drug = _thuocRepo.GetById(thuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{thuocId}.");

        if (_thuocRepo.GetGroupById(nhomThuocId) is null)
        {
            throw new ValidationDomainException($"Nhóm thuốc #{nhomThuocId} không tồn tại.");
        }

        drug.UpdateDetails(tenThuoc, nhomThuocId, hoatChat, donViTinh, isPrescriptionOnly);
        drug.ChangeListedPrice(giaBanNiemYet);
        drug.UpdateMinimumStockThreshold(dinhMucTonToiThieu);
        _thuocRepo.Update(drug);
    }

    public void SetDrugActiveState(int thuocId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        Thuoc drug = _thuocRepo.GetById(thuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{thuocId}.");

        if (isActive)
        {
            drug.Activate();
        }
        else
        {
            drug.Deactivate();
        }

        _thuocRepo.Update(drug);
    }

    public int CreateSupplier(NhaCungCap supplier)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(supplier);

        if (_nhaCungCapRepo.GetByCode(supplier.MaNCC) is not null)
        {
            throw new BusinessRuleException($"Mã nhà cung cấp '{supplier.MaNCC}' đã tồn tại.");
        }

        return _nhaCungCapRepo.Add(supplier);
    }

    public void UpdateSupplier(
        int nhaCungCapId,
        string tenNCC,
        string? maSoThue,
        string? soDienThoai,
        string? email,
        string? diaChi)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        NhaCungCap supplier = _nhaCungCapRepo.GetById(nhaCungCapId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{nhaCungCapId}.");

        supplier.UpdateContactInfo(tenNCC, soDienThoai, email, diaChi);
        supplier.UpdateTaxCode(maSoThue);
        _nhaCungCapRepo.Update(supplier);
    }

    public void SetSupplierActiveState(int nhaCungCapId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        NhaCungCap supplier = _nhaCungCapRepo.GetById(nhaCungCapId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{nhaCungCapId}.");

        if (isActive)
        {
            supplier.Activate();
        }
        else
        {
            supplier.Deactivate();
        }

        _nhaCungCapRepo.Update(supplier);
    }
}
