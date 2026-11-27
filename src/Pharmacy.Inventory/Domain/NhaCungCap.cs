using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Nhà cung cấp kế thừa PersonBase (cây kế thừa LSP #2) và quản lý công nợ.
/// </summary>
public sealed class NhaCungCap : PersonBase
{
    public string SupplierCode => Code;
    public string SupplierName => FullName;
    public string? TaxCode { get; private set; }
    public decimal CurrentDebt { get; private set; }

    public NhaCungCap(
        string supplierCode,
        string supplierName,
        string? taxCode = null,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        decimal currentDebt = 0m,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(supplierCode, supplierName, phoneNumber, email, address, isActive, id, createdAt, updatedAt)
    {
        if (currentDebt < 0m)
        {
            throw new ValidationDomainException("Công nợ nhà cung cấp không được âm.");
        }

        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        CurrentDebt = currentDebt;
    }

    public void UpdateTaxCode(string? taxCode, DateTime? now = null)
    {
        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        MarkUpdated(now);
    }

    /// <summary>
    /// Tăng công nợ khi duyệt phiếu nhập kho (BR02).
    /// </summary>
    public void IncreaseDebt(decimal amount, DateTime? now = null)
    {
        if (amount <= 0m)
        {
            throw new ValidationDomainException("Số tiền tăng công nợ phải lớn hơn 0.");
        }

        CurrentDebt += amount;
        MarkUpdated(now);
    }

    /// <summary>
    /// Giảm công nợ khi thanh toán hoặc hủy phiếu nhập chưa xuất kho (BR02).
    /// </summary>
    public void DecreaseDebt(decimal amount, DateTime? now = null)
    {
        if (amount <= 0m)
        {
            throw new ValidationDomainException("Số tiền giảm công nợ phải lớn hơn 0.");
        }

        if (amount > CurrentDebt)
        {
            throw new BusinessRuleException(
                $"Số tiền giảm công nợ ({amount:#,##0} VNĐ) vượt quá công nợ hiện tại ({CurrentDebt:#,##0} VNĐ) của {SupplierName}.");
        }

        CurrentDebt -= amount;
        MarkUpdated(now);
    }

    public override string GetDisplayProfile()
    {
        var status = IsActive ? "Hoạt động" : "Ngừng hợp tác";
        return $"[Nhà cung cấp] {SupplierCode} - {SupplierName} | Công nợ: {CurrentDebt:#,##0} VNĐ | {status}";
    }

    public override string GetContactSummary()
    {
        return $"{base.GetContactSummary()} | MST: {TaxCode ?? "Chưa cập nhật"} | Công nợ: {CurrentDebt:#,##0} VNĐ";
    }
}
