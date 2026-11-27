using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Dòng chi tiết thuốc trong Phiếu Đổi Trả (Bảng n–n #5: PhieuDoiTra ↔ Thuoc/LoThuoc, BR15).
/// Lưu snapshot DonGiaHoanLichSu và cờ CoHoanKho (quyết định có gọi hoàn lô FEFO sang TV1 hay không).
/// </summary>
public sealed class ChiTietDoiTra : BaseEntity
{
    public int PhieuDoiTraId { get; private set; }
    public int ThuocId { get; private set; }
    public int LoThuocId { get; private set; }
    public int SoLuongTra { get; private set; }
    public decimal DonGiaHoanLichSu { get; private set; }
    public bool CoHoanKho { get; private set; }

    public decimal ThanhTienHoan => SoLuongTra * DonGiaHoanLichSu;

    public ChiTietDoiTra(
        int thuocId,
        int loThuocId,
        int soLuongTra,
        decimal donGiaHoanLichSu,
        bool coHoanKho = true,
        int phieuDoiTraId = 0,
        int id = 0)
        : base(id)
    {
        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc đổi trả phải lớn hơn 0.");
        }

        if (loThuocId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc đổi trả phải lớn hơn 0.");
        }

        if (soLuongTra <= 0)
        {
            throw new ValidationDomainException("Số lượng đổi trả phải lớn hơn 0 (BR15).");
        }

        if (donGiaHoanLichSu <= 0m)
        {
            throw new ValidationDomainException("Đơn giá hoàn lịch sử phải lớn hơn 0.");
        }

        if (phieuDoiTraId < 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả không hợp lệ.");
        }

        PhieuDoiTraId = phieuDoiTraId;
        ThuocId = thuocId;
        LoThuocId = loThuocId;
        SoLuongTra = soLuongTra;
        DonGiaHoanLichSu = donGiaHoanLichSu;
        CoHoanKho = coHoanKho;
    }

    public void AttachToReturn(int phieuDoiTraId)
    {
        if (phieuDoiTraId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả gắn kết phải lớn hơn 0.");
        }

        PhieuDoiTraId = phieuDoiTraId;
    }
}
