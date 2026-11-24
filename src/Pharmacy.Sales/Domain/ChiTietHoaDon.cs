using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết dòng thuốc bán trong Hóa đơn (bảng n-n #4: HoaDon &lt;-&gt; Thuoc/LoThuoc).
/// Lưu cứng snapshot DonGiaBanLichSu &amp; DonGiaVonLichSu theo từng lô FEFO để bảo toàn lịch sử tài chính (BR08).
/// </summary>
public sealed class ChiTietHoaDon : BaseEntity
{
    public int HoaDonId { get; private set; }
    public int ThuocId { get; private set; }
    public int LoThuocId { get; private set; }
    public int SoLuong { get; private set; }
    public decimal DonGiaBanLichSu { get; private set; }
    public decimal DonGiaVonLichSu { get; private set; }

    public decimal ThanhTien => SoLuong * DonGiaBanLichSu;
    public decimal TongGiaVon => SoLuong * DonGiaVonLichSu;

    public ChiTietHoaDon(
        int hoaDonId,
        int thuocId,
        int loThuocId,
        int soLuong,
        decimal donGiaBanLichSu,
        decimal donGiaVonLichSu,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (hoaDonId < 0)
        {
            throw new ValidationDomainException("Mã hóa đơn không được âm.");
        }

        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (loThuocId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc FEFO trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (soLuong <= 0)
        {
            throw new ValidationDomainException("Số lượng bán trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (donGiaBanLichSu <= 0m)
        {
            throw new ValidationDomainException("Đơn giá bán lịch sử phải lớn hơn 0 (BR08).");
        }

        if (donGiaVonLichSu < 0m)
        {
            throw new ValidationDomainException("Đơn giá vốn lịch sử không được âm (BR08).");
        }

        HoaDonId = hoaDonId;
        ThuocId = thuocId;
        LoThuocId = loThuocId;
        SoLuong = soLuong;
        DonGiaBanLichSu = donGiaBanLichSu;
        DonGiaVonLichSu = donGiaVonLichSu;
    }

    /// <summary>
    /// Tính lợi nhuận gộp trước giảm giá trên từng dòng theo snapshot giá bán và giá vốn lô FEFO.
    /// </summary>
    public decimal CalculateGrossProfit()
    {
        return (DonGiaBanLichSu - DonGiaVonLichSu) * SoLuong;
    }

    public void AttachToInvoice(int hoaDonId)
    {
        if (hoaDonId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (HoaDonId > 0 && HoaDonId != hoaDonId)
        {
            throw new BusinessRuleException($"Dòng chi tiết đã thuộc hóa đơn #{HoaDonId}, không thể chuyển sang #{hoaDonId}.");
        }

        HoaDonId = hoaDonId;
    }
}
