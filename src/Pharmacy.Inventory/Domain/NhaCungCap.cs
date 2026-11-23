using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Nhà cung cấp kế thừa PersonBase (cây kế thừa LSP #2) và quản lý công nợ.
/// </summary>
public sealed class NhaCungCap : PersonBase
{
    public string MaNCC => MaDoiTuong;
    public string TenNCC => HoTen;
    public string? MaSoThue { get; private set; }
    public decimal CongNoHienTai { get; private set; }

    public NhaCungCap(
        string maNCC,
        string tenNCC,
        string? maSoThue = null,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        decimal congNoHienTai = 0m,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maNCC, tenNCC, soDienThoai, email, diaChi, isActive, id, createdAt, updatedAt)
    {
        if (congNoHienTai < 0m)
        {
            throw new ValidationDomainException("Công nợ nhà cung cấp không được âm.");
        }

        MaSoThue = string.IsNullOrWhiteSpace(maSoThue) ? null : maSoThue.Trim();
        CongNoHienTai = congNoHienTai;
    }

    public void UpdateTaxCode(string? maSoThue, DateTime? now = null)
    {
        MaSoThue = string.IsNullOrWhiteSpace(maSoThue) ? null : maSoThue.Trim();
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

        CongNoHienTai += amount;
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

        if (amount > CongNoHienTai)
        {
            throw new BusinessRuleException(
                $"Số tiền giảm công nợ ({amount:#,##0} VNĐ) vượt quá công nợ hiện tại ({CongNoHienTai:#,##0} VNĐ) của {TenNCC}.");
        }

        CongNoHienTai -= amount;
        MarkUpdated(now);
    }

    public override string GetDisplayProfile()
    {
        var status = IsActive ? "Hoạt động" : "Ngừng hợp tác";
        return $"[Nhà cung cấp] {MaNCC} - {TenNCC} | Công nợ: {CongNoHienTai:#,##0} VNĐ | {status}";
    }

    public override string GetContactSummary()
    {
        return $"{base.GetContactSummary()} | MST: {MaSoThue ?? "Chưa cập nhật"} | Công nợ: {CongNoHienTai:#,##0} VNĐ";
    }
}
