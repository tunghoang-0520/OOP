using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Rich Domain Entity đại diện Bảng giá đa tầng / theo nhóm khách hàng (dbo.PriceBook).
/// </summary>
public sealed class PriceBook : BaseEntity
{
    public const int MaxPriceBookCodeLength = 30;
    public const int MaxPriceBookNameLength = 150;
    public const int MaxDescriptionLength = 300;

    private readonly List<PriceBookItem> _items = new();

    public string PriceBookCode { get; private set; }
    public string PriceBookName { get; private set; }
    public int? CustomerGroupId { get; private set; }
    public CustomerTier? MinMemberTier { get; private set; }
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; }
    public string? Description { get; private set; }
    public IReadOnlyList<PriceBookItem> Items => _items.AsReadOnly();

    public PriceBook(
        string priceBookCode,
        string priceBookName,
        int? customerGroupId = null,
        CustomerTier? minMemberTier = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        bool isDefault = false,
        bool isActive = true,
        string? description = null,
        IEnumerable<PriceBookItem>? items = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(priceBookCode))
        {
            throw new ValidationDomainException("Mã bảng giá không được để trống.");
        }

        string normalizedCode = priceBookCode.Trim().ToUpperInvariant();
        if (normalizedCode.Length > MaxPriceBookCodeLength)
        {
            throw new ValidationDomainException(
                $"Mã bảng giá không được vượt quá {MaxPriceBookCodeLength} ký tự.");
        }

        ValidateDetails(
            priceBookName,
            customerGroupId,
            minMemberTier,
            startDate,
            endDate,
            description,
            out string normalizedName,
            out string? normalizedDescription);

        PriceBookCode = normalizedCode;
        PriceBookName = normalizedName;
        CustomerGroupId = customerGroupId;
        MinMemberTier = minMemberTier;
        StartDate = startDate;
        EndDate = endDate;
        IsDefault = isDefault;
        IsActive = isActive;
        Description = normalizedDescription;

        if (items is not null)
        {
            SetItemsInternal(items);
        }
    }

    public void UpdateInfo(
        string priceBookName,
        int? customerGroupId = null,
        CustomerTier? minMemberTier = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        bool isDefault = false,
        string? description = null,
        DateTime? now = null)
    {
        ValidateDetails(
            priceBookName,
            customerGroupId,
            minMemberTier,
            startDate,
            endDate,
            description,
            out string normalizedName,
            out string? normalizedDescription);

        PriceBookName = normalizedName;
        CustomerGroupId = customerGroupId;
        MinMemberTier = minMemberTier;
        StartDate = startDate;
        EndDate = endDate;
        IsDefault = isDefault;
        Description = normalizedDescription;
        MarkUpdated(now);
    }

    public void ReplaceItems(IEnumerable<PriceBookItem> items, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        SetItemsInternal(items);
        MarkUpdated(now);
    }

    public void LoadExistingItem(PriceBookItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.Any(existing => existing.DrugId == item.DrugId))
        {
            throw new ValidationDomainException($"Thuốc #{item.DrugId} bị trùng lặp trong bảng giá.");
        }

        _items.Add(item);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
        MarkUpdated(now);
    }

    private void SetItemsInternal(IEnumerable<PriceBookItem> items)
    {
        var itemList = items.ToList();
        var seenDrugIds = new HashSet<int>();

        foreach (PriceBookItem item in itemList)
        {
            if (item is null)
            {
                throw new ValidationDomainException("Danh sách thuốc trong bảng giá không được chứa phần tử rỗng.");
            }

            if (!seenDrugIds.Add(item.DrugId))
            {
                throw new ValidationDomainException($"Thuốc #{item.DrugId} bị trùng lặp trong bảng giá.");
            }

            if (Id > 0 && item.PriceBookId == 0)
            {
                item.AttachToPriceBook(Id);
            }
        }

        _items.Clear();
        _items.AddRange(itemList);
    }

    private static void ValidateDetails(
        string priceBookName,
        int? customerGroupId,
        CustomerTier? minMemberTier,
        DateTime? startDate,
        DateTime? endDate,
        string? description,
        out string normalizedName,
        out string? normalizedDescription)
    {
        if (string.IsNullOrWhiteSpace(priceBookName))
        {
            throw new ValidationDomainException("Tên bảng giá không được để trống.");
        }

        normalizedName = priceBookName.Trim();
        if (normalizedName.Length > MaxPriceBookNameLength)
        {
            throw new ValidationDomainException(
                $"Tên bảng giá không được vượt quá {MaxPriceBookNameLength} ký tự.");
        }

        if (customerGroupId.HasValue && customerGroupId.Value <= 0)
        {
            throw new ValidationDomainException("Mã nhóm khách hàng phải lớn hơn 0.");
        }

        if (minMemberTier.HasValue && !Enum.IsDefined(typeof(CustomerTier), minMemberTier.Value))
        {
            throw new ValidationDomainException("Hạng thành viên tối thiểu không hợp lệ.");
        }

        if (startDate.HasValue && endDate.HasValue && endDate.Value.Date < startDate.Value.Date)
        {
            throw new ValidationDomainException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (normalizedDescription is not null && normalizedDescription.Length > MaxDescriptionLength)
        {
            throw new ValidationDomainException(
                $"Mô tả bảng giá không được vượt quá {MaxDescriptionLength} ký tự.");
        }
    }
}
