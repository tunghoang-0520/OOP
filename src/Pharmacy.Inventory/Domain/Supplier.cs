using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Nhà cung cấp kế thừa PersonBase (cây kế thừa LSP #2) và quản lý công nợ.
/// </summary>
public sealed class Supplier : PersonBase
{
    public string SupplierCode => Code;
    public string SupplierName => FullName;
    public int? SupplierGroupId { get; private set; }
    public string? TaxCode { get; private set; }
    public string? ContactPerson { get; private set; }
    public int PaymentTermDays { get; private set; }
    public decimal CurrentDebt { get; private set; }

    public Supplier(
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
        DateTime? updatedAt = null,
        int? supplierGroupId = null,
        string? contactPerson = null,
        int paymentTermDays = 30)
        : base(supplierCode, supplierName, phoneNumber, email, address, isActive, id, createdAt, updatedAt)
    {
        if (currentDebt < 0m)
        {
            throw new ValidationDomainException("Công nợ nhà cung cấp không được âm.");
        }

        if (supplierGroupId is <= 0)
        {
            throw new ValidationDomainException("Nhóm nhà cung cấp không hợp lệ.");
        }

        if (paymentTermDays < 0)
        {
            throw new ValidationDomainException("Số ngày công nợ không được âm.");
        }

        SupplierGroupId = supplierGroupId;
        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        ContactPerson = string.IsNullOrWhiteSpace(contactPerson) ? null : contactPerson.Trim();
        PaymentTermDays = paymentTermDays;
        CurrentDebt = currentDebt;
    }

    public void UpdateProfile(
        string supplierName,
        string? taxCode,
        string? phoneNumber,
        string? email,
        string? address,
        int? supplierGroupId = null,
        string? contactPerson = null,
        int paymentTermDays = 30,
        DateTime? now = null)
    {
        if (supplierGroupId is <= 0)
        {
            throw new ValidationDomainException("Nhóm nhà cung cấp không hợp lệ.");
        }

        if (paymentTermDays < 0)
        {
            throw new ValidationDomainException("Số ngày công nợ không được âm.");
        }

        UpdateContactInfo(supplierName, phoneNumber, email, address, now);
        SupplierGroupId = supplierGroupId;
        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        ContactPerson = string.IsNullOrWhiteSpace(contactPerson) ? null : contactPerson.Trim();
        PaymentTermDays = paymentTermDays;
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
