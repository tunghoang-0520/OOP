using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu xuất hủy lô thuốc hết hạn / hỏng.
/// </summary>
public sealed class ChiTietXuatHuy : BaseEntity
{
    public int PhieuXuatHuyId { get; private set; }
    public int LoThuocId { get; private set; }
    public int SoLuongHuy { get; private set; }
    public decimal DonGiaVonLichSu { get; private set; }
    public decimal GiaTriThietHai => SoLuongHuy * DonGiaVonLichSu;

    public ChiTietXuatHuy(
        int loThuocId,
        int soLuongHuy,
        decimal donGiaVonLichSu,
        int phieuXuatHuyId = 0,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (loThuocId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc xuất hủy phải lớn hơn 0.");
        }

        if (phieuXuatHuyId < 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy không hợp lệ.");
        }

        if (soLuongHuy <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (donGiaVonLichSu <= 0m)
        {
            throw new ValidationDomainException("Đơn giá vốn lịch sử của lô hủy phải lớn hơn 0.");
        }

        PhieuXuatHuyId = phieuXuatHuyId;
        LoThuocId = loThuocId;
        SoLuongHuy = soLuongHuy;
        DonGiaVonLichSu = donGiaVonLichSu;
    }

    public void UpdateQuantity(int soLuongHuy, DateTime? now = null)
    {
        if (soLuongHuy <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        SoLuongHuy = soLuongHuy;
        MarkUpdated(now);
    }

    internal void AssignPhieuXuatHuyId(int phieuXuatHuyId)
    {
        if (phieuXuatHuyId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy gán cho chi tiết phải lớn hơn 0.");
        }

        PhieuXuatHuyId = phieuXuatHuyId;
    }
}
