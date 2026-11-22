using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Lớp cơ sở cho mọi thực thể miền có định danh và dấu thời gian.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; protected set; }
    public DateTime CreatedAt { get; protected set; }
    public DateTime? UpdatedAt { get; protected set; }

    protected BaseEntity(int id = 0, DateTime? createdAt = null, DateTime? updatedAt = null)
    {
        if (id < 0)
        {
            throw new ValidationDomainException("Mã định danh thực thể không được âm.");
        }

        Id = id;
        CreatedAt = createdAt ?? DateTime.Now;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Gán Id sau khi lưu mới vào CSDL.
    /// </summary>
    public void SetId(int id)
    {
        if (id <= 0)
        {
            throw new ValidationDomainException("Id gán cho thực thể phải lớn hơn 0.");
        }

        if (Id > 0 && Id != id)
        {
            throw new BusinessRuleException($"Không thể ghi đè Id hiện tại ({Id}) bằng Id mới ({id}).");
        }

        Id = id;
    }

    public void MarkUpdated(DateTime? now = null)
    {
        UpdatedAt = now ?? DateTime.Now;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not BaseEntity other || GetType() != other.GetType())
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Id > 0 && other.Id > 0 && Id == other.Id;
    }

    public override int GetHashCode()
    {
        return Id > 0 ? HashCode.Combine(GetType(), Id) : base.GetHashCode();
    }
}
