using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu nhập kho thuốc (BR01).
/// </summary>
public sealed class ChiTietPhieuNhap : BaseEntity
{
    public const int MinimumImportShelfLifeDays = 30;

    public int PhieuNhapId { get; private set; }
    public int ThuocId { get; private set; }
    public string SoLo { get; private set; }
    public DateTime NgaySanXuat { get; private set; }
    public DateTime HanSuDung { get; private set; }
    public int SoLuong { get; private set; }
    public decimal DonGiaNhap { get; private set; }
    public decimal ThanhTien => SoLuong * DonGiaNhap;

    public ChiTietPhieuNhap(
        int thuocId,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        int phieuNhapId = 0,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trong chi tiết phiếu nhập phải lớn hơn 0.");
        }

        if (phieuNhapId < 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập không hợp lệ.");
        }

        ThuocId = thuocId;
        PhieuNhapId = phieuNhapId;
        SoLo = ValidateBatchCode(soLo);
        ValidateProductionAndExpiryDates(ngaySanXuat, hanSuDung);
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuong = ValidateQuantity(soLuong);
        DonGiaNhap = ValidateUnitPrice(donGiaNhap);
    }

    public void ValidateShelfLifeForImport(DateTime ngayNhap)
    {
        if (HanSuDung.Date <= ngayNhap.Date.AddDays(MinimumImportShelfLifeDays))
        {
            throw new BusinessRuleException(
                $"Lô thuốc '{SoLo}' có hạn sử dụng ({HanSuDung:dd/MM/yyyy}) phải lớn hơn ngày nhập tối thiểu {MinimumImportShelfLifeDays} ngày (BR01).");
        }
    }

    public void UpdateLine(
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? now = null)
    {
        SoLo = ValidateBatchCode(soLo);
        ValidateProductionAndExpiryDates(ngaySanXuat, hanSuDung);
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuong = ValidateQuantity(soLuong);
        DonGiaNhap = ValidateUnitPrice(donGiaNhap);
        MarkUpdated(now);
    }

    internal void AssignPhieuNhapId(int phieuNhapId)
    {
        if (phieuNhapId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập gán cho chi tiết phải lớn hơn 0.");
        }

        PhieuNhapId = phieuNhapId;
    }

    private static string ValidateBatchCode(string soLo)
    {
        if (string.IsNullOrWhiteSpace(soLo))
        {
            throw new ValidationDomainException("Số lô trong chi tiết nhập không được để trống.");
        }

        return soLo.Trim();
    }

    private static void ValidateProductionAndExpiryDates(DateTime ngaySanXuat, DateTime hanSuDung)
    {
        if (ngaySanXuat == default || hanSuDung == default || hanSuDung.Date <= ngaySanXuat.Date)
        {
            throw new ValidationDomainException("Hạn sử dụng phải lớn hơn ngày sản xuất (BR01).");
        }
    }

    private static int ValidateQuantity(int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new ValidationDomainException("Số lượng nhập phải lớn hơn 0 (BR01).");
        }

        return soLuong;
    }

    private static decimal ValidateUnitPrice(decimal donGiaNhap)
    {
        if (donGiaNhap <= 0m)
        {
            throw new ValidationDomainException("Đơn giá nhập phải lớn hơn 0 (BR01).");
        }

        return donGiaNhap;
    }
}
