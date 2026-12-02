using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Quản lý Bảng giá đa tầng &amp; Chi tiết giá thuốc.
/// Kiểm soát RBAC tại tầng Service: mọi người dùng đã đăng nhập được xem/tra cứu/resolve giá;
/// chỉ Admin và WarehouseManager được tạo, cập nhật và bật/tắt trạng thái bảng giá.
/// </summary>
public sealed class PriceBookService
{
    public sealed record PriceBookItemInput(
        int DrugId,
        decimal CustomPrice);

    private readonly IPriceBookRepository _priceBookRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public PriceBookService(
        IPriceBookRepository priceBookRepo,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(priceBookRepo);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _priceBookRepo = priceBookRepo;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
    }

    public IReadOnlyList<PriceBook> Search(string? keyword = null, bool? isActive = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _priceBookRepo.Search(keyword, isActive);
    }

    public PriceBook? GetById(int priceBookId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (priceBookId <= 0)
        {
            throw new ValidationDomainException("Mã định danh bảng giá phải lớn hơn 0.");
        }

        return _priceBookRepo.GetById(priceBookId);
    }

    public Dictionary<int, decimal> ResolveDrugPrices(int priceBookId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (priceBookId <= 0)
        {
            throw new ValidationDomainException("Mã định danh bảng giá phải lớn hơn 0.");
        }

        PriceBook priceBook = _priceBookRepo.GetById(priceBookId)
            ?? throw new BusinessRuleException($"Không tìm thấy bảng giá #{priceBookId}.");

        return priceBook.Items.ToDictionary(item => item.DrugId, item => item.CustomPrice);
    }

    public PriceBook Create(
        string priceBookCode,
        string priceBookName,
        int? customerGroupId,
        CustomerTier? minMemberTier,
        DateTime? startDate,
        DateTime? endDate,
        bool isDefault,
        string? description,
        IEnumerable<PriceBookItemInput> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (!string.IsNullOrWhiteSpace(priceBookCode))
        {
            string normalizedCode = priceBookCode.Trim().ToUpperInvariant();
            if (_priceBookRepo.GetByCode(normalizedCode) is not null)
            {
                throw new BusinessRuleException($"Mã bảng giá '{normalizedCode}' đã tồn tại.");
            }
        }

        List<PriceBookItem> domainItems = BuildValidatedItems(items);

        var priceBook = new PriceBook(
            priceBookCode: priceBookCode,
            priceBookName: priceBookName,
            customerGroupId: customerGroupId,
            minMemberTier: minMemberTier,
            startDate: startDate,
            endDate: endDate,
            isDefault: isDefault,
            isActive: true,
            description: description,
            items: domainItems,
            createdAt: DateTime.Now);

        _priceBookRepo.Insert(priceBook);
        return priceBook;
    }

    public PriceBook Update(
        int priceBookId,
        string priceBookName,
        int? customerGroupId,
        CustomerTier? minMemberTier,
        DateTime? startDate,
        DateTime? endDate,
        bool isDefault,
        string? description,
        IEnumerable<PriceBookItemInput> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (priceBookId <= 0)
        {
            throw new ValidationDomainException("Mã định danh bảng giá phải lớn hơn 0.");
        }

        PriceBook priceBook = _priceBookRepo.GetById(priceBookId)
            ?? throw new BusinessRuleException($"Không tìm thấy bảng giá #{priceBookId}.");

        List<PriceBookItem> domainItems = BuildValidatedItems(items, priceBook.Id);
        DateTime now = DateTime.Now;

        priceBook.UpdateInfo(
            priceBookName,
            customerGroupId,
            minMemberTier,
            startDate,
            endDate,
            isDefault,
            description,
            now);
        priceBook.ReplaceItems(domainItems, now);

        _priceBookRepo.Update(priceBook);
        return priceBook;
    }

    public PriceBook SetActive(int priceBookId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (priceBookId <= 0)
        {
            throw new ValidationDomainException("Mã định danh bảng giá phải lớn hơn 0.");
        }

        PriceBook priceBook = _priceBookRepo.GetById(priceBookId)
            ?? throw new BusinessRuleException($"Không tìm thấy bảng giá #{priceBookId}.");

        DateTime now = DateTime.Now;
        if (isActive)
        {
            priceBook.Activate(now);
        }
        else
        {
            priceBook.Deactivate(now);
        }

        _priceBookRepo.Update(priceBook);
        return priceBook;
    }

    private List<PriceBookItem> BuildValidatedItems(
        IEnumerable<PriceBookItemInput> items,
        int priceBookId = 0)
    {
        ArgumentNullException.ThrowIfNull(items);

        var result = new List<PriceBookItem>();
        foreach (PriceBookItemInput input in items)
        {
            if (input is null)
            {
                throw new ValidationDomainException("Dòng thuốc trong bảng giá không được rỗng.");
            }

            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(input.DrugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{input.DrugId} trong danh mục.");

            result.Add(new PriceBookItem(
                drugId: drug.DrugId,
                customPrice: input.CustomPrice,
                priceBookId: priceBookId,
                drugCode: drug.DrugCode,
                drugName: drug.DrugName,
                unit: drug.Unit,
                listPrice: drug.ListPrice));
        }

        return result;
    }
}
