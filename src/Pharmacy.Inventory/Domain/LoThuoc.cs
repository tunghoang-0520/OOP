using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Lô thuốc theo dõi hạn sử dụng (FEFO), tồn kho thực tế và giá nhập lịch sử.
/// </summary>
public sealed class LoThuoc : BaseEntity
{
    public int ThuocId { get; private set; }
    public int PhieuNhapId { get; private set; }
    public string SoLo { get; private set; }
    public DateTime NgaySanXuat { get; private set; }
    public DateTime HanSuDung { get; private set; }
    public int SoLuongNhapBanDau { get; private set; }
    public int SoLuongTon { get; private set; }
    public decimal GiaNhapLichSu { get; private set; }
    public BatchStatus TrangThai { get; private set; }

    public LoThuoc(
        int thuocId,
        int phieuNhapId,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuongNhapBanDau,
        int soLuongTon,
        decimal giaNhapLichSu,
        BatchStatus trangThai = BatchStatus.Active,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc của lô phải lớn hơn 0.");
        }

        if (phieuNhapId < 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập của lô không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(soLo))
        {
            throw new ValidationDomainException("Số lô thuốc không được để trống.");
        }

        if (ngaySanXuat == default || hanSuDung == default || hanSuDung.Date <= ngaySanXuat.Date)
        {
            throw new ValidationDomainException("Hạn sử dụng phải lớn hơn ngày sản xuất.");
        }

        if (soLuongNhapBanDau <= 0)
        {
            throw new ValidationDomainException("Số lượng nhập ban đầu của lô phải lớn hơn 0.");
        }

        if (soLuongTon < 0 || soLuongTon > soLuongNhapBanDau)
        {
            throw new ValidationDomainException(
                $"Số lượng tồn ({soLuongTon}) phải nằm trong khoảng [0, {soLuongNhapBanDau}].");
        }

        if (giaNhapLichSu <= 0m)
        {
            throw new ValidationDomainException("Giá nhập lịch sử của lô phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(BatchStatus), trangThai))
        {
            throw new ValidationDomainException($"Trạng thái lô '{trangThai}' không hợp lệ.");
        }

        ThuocId = thuocId;
        PhieuNhapId = phieuNhapId;
        SoLo = soLo.Trim();
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuongNhapBanDau = soLuongNhapBanDau;
        SoLuongTon = soLuongTon;
        GiaNhapLichSu = giaNhapLichSu;
        TrangThai = trangThai;
    }

    public bool IsExpiredAt(DateTime referenceDate) => HanSuDung.Date <= referenceDate.Date;

    public bool IsNearExpiryAt(DateTime referenceDate, int warningDays = 30)
    {
        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Số ngày cảnh báo cận date phải lớn hơn 0.");
        }

        return TrangThai == BatchStatus.Active
            && SoLuongTon > 0
            && HanSuDung.Date > referenceDate.Date
            && HanSuDung.Date <= referenceDate.Date.AddDays(warningDays);
    }

    public bool IsSellableAt(DateTime saleDate)
    {
        return TrangThai == BatchStatus.Active
            && SoLuongTon > 0
            && !IsExpiredAt(saleDate);
    }

    public bool CanCancelImport() => TrangThai == BatchStatus.Active && SoLuongTon == SoLuongNhapBanDau;

    public decimal CalculateRemainingStockValue() => SoLuongTon * GiaNhapLichSu;

    /// <summary>
    /// Xuất trừ tồn kho lô theo quy tắc FEFO (BR03).
    /// </summary>
    public void DeductStock(int quantity, DateTime saleDate, DateTime? now = null)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất kho phải lớn hơn 0.");
        }

        if (TrangThai == BatchStatus.Disposed || TrangThai == BatchStatus.Expired)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                "Deduct",
                $"Lô thuốc {SoLo} đang ở trạng thái {TrangThai}, không thể xuất bán.");
        }

        if (IsExpiredAt(saleDate))
        {
            TrangThai = BatchStatus.Expired;
            MarkUpdated(now);
            throw new BusinessRuleException(
                $"Lô thuốc {SoLo} đã hết hạn sử dụng ({HanSuDung:dd/MM/yyyy}), bị chặn xuất bán theo BR03.");
        }

        if (TrangThai != BatchStatus.Active)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                "Deduct",
                $"Lô thuốc {SoLo} đang ở trạng thái {TrangThai}, không đủ điều kiện xuất.");
        }

        if (SoLuongTon < quantity)
        {
            throw new InsufficientStockException(ThuocId, quantity, SoLuongTon);
        }

        SoLuongTon -= quantity;
        if (SoLuongTon == 0)
        {
            TrangThai = BatchStatus.Depleted;
        }

        MarkUpdated(now);
    }

    /// <summary>
    /// Hoàn trả tồn kho về đúng lô ban đầu khi hủy hóa đơn (BR05).
    /// </summary>
    public void RestoreStock(int quantity, DateTime? now = null)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng hoàn kho phải lớn hơn 0.");
        }

        if (TrangThai == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                BatchStatus.Active.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy (Disposed), không thể hoàn tồn kho (BR05).");
        }

        if (SoLuongTon + quantity > SoLuongNhapBanDau)
        {
            throw new BusinessRuleException(
                $"Không thể hoàn {quantity} đơn vị vào lô {SoLo}: vượt quá số lượng nhập ban đầu ({SoLuongNhapBanDau}) (BR05).");
        }

        SoLuongTon += quantity;
        if (TrangThai == BatchStatus.Depleted && SoLuongTon > 0)
        {
            TrangThai = BatchStatus.Active;
        }

        MarkUpdated(now);
    }

    public void MarkExpired(DateTime referenceDate, DateTime? now = null)
    {
        if (TrangThai == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                BatchStatus.Expired.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy, không thể đánh dấu hết hạn.");
        }

        if (!IsExpiredAt(referenceDate))
        {
            throw new BusinessRuleException(
                $"Lô thuốc {SoLo} có hạn sử dụng {HanSuDung:dd/MM/yyyy}, chưa quá hạn tại ngày {referenceDate:dd/MM/yyyy}.");
        }

        TrangThai = BatchStatus.Expired;
        MarkUpdated(now);
    }

    /// <summary>
    /// Xuất hủy tồn kho lô quá hạn/hỏng (BR04).
    /// </summary>
    public void DisposeStock(int disposeQuantity, DateTime? now = null)
    {
        if (disposeQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (TrangThai == BatchStatus.Disposed)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                BatchStatus.Disposed.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy trước đó.");
        }

        if (disposeQuantity > SoLuongTon)
        {
            throw new InsufficientStockException(
                ThuocId,
                disposeQuantity,
                SoLuongTon,
                $"Số lượng hủy ({disposeQuantity}) vượt quá tồn hiện tại ({SoLuongTon}) của lô {SoLo}.");
        }

        SoLuongTon -= disposeQuantity;
        if (SoLuongTon == 0)
        {
            TrangThai = BatchStatus.Disposed;
        }

        MarkUpdated(now);
    }

    internal void MarkCancelledByImport(DateTime? now = null)
    {
        if (!CanCancelImport())
        {
            throw new BusinessRuleException(
                $"Lô thuốc {SoLo} đã phát sinh giao dịch xuất/hủy nên không thể hủy phiếu nhập (BR02).");
        }

        SoLuongTon = 0;
        TrangThai = BatchStatus.Disposed;
        MarkUpdated(now);
    }
}
