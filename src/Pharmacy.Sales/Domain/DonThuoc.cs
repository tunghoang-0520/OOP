using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chứng từ Đơn thuốc Bác sĩ (Rx) kế thừa BaseDocument (Cross-Module LSP #1).
/// Cài đặt Composition (IReadOnlyList) và quy tắc nghiệp vụ BR06 (hiệu lực tối đa 5 ngày, đối chiếu SL kê).
/// </summary>
public sealed class DonThuoc : BaseDocument
{
    public const int DefaultValidityDays = 5;

    private readonly List<ChiTietDonThuoc> _chiTiet = new();

    public string MaDonThuoc => MaChungTu;
    public int KhachHangId { get; private set; }
    public string BacSiKeDon { get; private set; }
    public string CoSoYTe { get; private set; }
    public string ChanDoan { get; private set; }
    public DateTime NgayKeDon { get; private set; }
    public DateTime NgayHetHanDon { get; private set; }
    public PrescriptionStatus TrangThaiDon { get; private set; }
    public IReadOnlyList<ChiTietDonThuoc> ChiTiet => _chiTiet.AsReadOnly();
    public override string DocumentTypeCode => "DT";

    public DonThuoc(
        string maDonThuoc,
        int khachHangId,
        int nguoiLapId,
        string bacSiKeDon,
        string coSoYTe,
        string chanDoan,
        DateTime ngayKeDon,
        DateTime? ngayHetHanDon = null,
        DateTime? ngayLap = null,
        PrescriptionStatus trangThaiDon = PrescriptionStatus.Pending,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(
            maChungTu: maDonThuoc,
            ngayLap: ngayLap ?? ngayKeDon,
            nguoiLapId: nguoiLapId,
            trangThai: MapToDocumentStatus(trangThaiDon),
            ghiChu: ghiChu,
            id: id,
            createdAt: createdAt,
            updatedAt: updatedAt)
    {
        if (khachHangId <= 0)
        {
            throw new ValidationDomainException("Khách hàng của đơn thuốc phải có mã lớn hơn 0.");
        }

        if (ngayKeDon == default)
        {
            throw new ValidationDomainException("Ngày kê đơn không hợp lệ.");
        }

        if (!Enum.IsDefined(typeof(PrescriptionStatus), trangThaiDon))
        {
            throw new ValidationDomainException($"Trạng thái đơn thuốc '{trangThaiDon}' không hợp lệ.");
        }

        DateTime issueDate = ngayKeDon.Date;
        DateTime expiryDate = (ngayHetHanDon ?? issueDate.AddDays(DefaultValidityDays)).Date;
        if (expiryDate < issueDate)
        {
            throw new ValidationDomainException(
                $"Ngày hết hạn đơn ({expiryDate:dd/MM/yyyy}) không được nhỏ hơn ngày kê đơn ({issueDate:dd/MM/yyyy}).");
        }

        KhachHangId = khachHangId;
        BacSiKeDon = RequireText(bacSiKeDon, "Tên bác sĩ kê đơn", 120);
        CoSoYTe = RequireText(coSoYTe, "Cơ sở y tế", 200);
        ChanDoan = RequireText(chanDoan, "Chẩn đoán", 300);
        NgayKeDon = issueDate;
        NgayHetHanDon = expiryDate;
        TrangThaiDon = trangThaiDon;
    }

    public ChiTietDonThuoc AddPrescribedDrug(
        int thuocId,
        int soLuongKe,
        string lieuDung,
        string? ghiChuCachDung = null,
        DateTime? now = null)
    {
        EnsurePending("thêm thuốc vào đơn Rx");

        if (_chiTiet.Any(x => x.ThuocId == thuocId))
        {
            throw new BusinessRuleException($"Thuốc #{thuocId} đã tồn tại trong đơn thuốc {MaDonThuoc}.");
        }

        var item = new ChiTietDonThuoc(Id, thuocId, soLuongKe, lieuDung, ghiChuCachDung, createdAt: now);
        _chiTiet.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void RemovePrescribedDrug(int thuocId, DateTime? now = null)
    {
        EnsurePending("xóa thuốc khỏi đơn Rx");

        var target = _chiTiet.FirstOrDefault(x => x.ThuocId == thuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{thuocId} trong đơn thuốc {MaDonThuoc}.");

        _chiTiet.Remove(target);
        MarkUpdated(now);
    }

    public void UpdatePrescriptionInfo(
        string bacSiKeDon,
        string coSoYTe,
        string chanDoan,
        DateTime ngayKeDon,
        DateTime? ngayHetHanDon = null,
        DateTime? now = null)
    {
        EnsurePending("cập nhật thông tin đơn thuốc");

        if (ngayKeDon == default)
        {
            throw new ValidationDomainException("Ngày kê đơn không hợp lệ.");
        }

        DateTime issueDate = ngayKeDon.Date;
        DateTime expiryDate = (ngayHetHanDon ?? issueDate.AddDays(DefaultValidityDays)).Date;
        if (expiryDate < issueDate)
        {
            throw new ValidationDomainException(
                $"Ngày hết hạn đơn ({expiryDate:dd/MM/yyyy}) không được nhỏ hơn ngày kê đơn ({issueDate:dd/MM/yyyy}).");
        }

        BacSiKeDon = RequireText(bacSiKeDon, "Tên bác sĩ kê đơn", 120);
        CoSoYTe = RequireText(coSoYTe, "Cơ sở y tế", 200);
        ChanDoan = RequireText(chanDoan, "Chẩn đoán", 300);
        NgayKeDon = issueDate;
        NgayHetHanDon = expiryDate;
        MarkUpdated(now);
    }

    /// <summary>
    /// Nạp lại dòng chi tiết đã lưu từ CSDL khi tái dựng đối tượng (Repository hydration).
    /// </summary>
    public void LoadExistingLineItem(ChiTietDonThuoc item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_chiTiet.Any(x => x.ThuocId == item.ThuocId))
        {
            throw new BusinessRuleException($"Thuốc #{item.ThuocId} bị trùng lặp khi nạp đơn thuốc {MaDonThuoc}.");
        }

        _chiTiet.Add(item);
    }

    /// <summary>
    /// Kiểm tra đơn thuốc đã quá hạn 5 ngày kể từ NgayKeDon (hoặc vượt NgayHetHanDon) hay chưa (BR06).
    /// Biên hợp lệ: ngày thứ 5 sau NgayKeDon vẫn hợp lệ; từ ngày thứ 6 trở đi bị chặn.
    /// </summary>
    public bool IsExpired(DateTime asOfDate)
    {
        DateTime checkDate = asOfDate.Date;
        int elapsedDays = (checkDate - NgayKeDon.Date).Days;
        return elapsedDays > DefaultValidityDays || checkDate > NgayHetHanDon.Date;
    }

    /// <summary>
    /// Kiểm tra đơn thuốc còn hiệu lực để cấp phát bán thuốc Rx tại thời điểm asOfDate (BR06).
    /// </summary>
    public bool IsValidForDispensing(DateTime asOfDate)
    {
        if (TrangThaiDon != PrescriptionStatus.Pending || _chiTiet.Count == 0)
        {
            return false;
        }

        DateTime checkDate = asOfDate.Date;
        if (checkDate < NgayKeDon.Date)
        {
            return false;
        }

        return !IsExpired(checkDate);
    }

    /// <summary>
    /// Cưỡng chế điều kiện hiệu lực đơn Rx trước khi cấp phát, ném ngoại lệ cụ thể nếu vi phạm (BR06).
    /// </summary>
    public void EnsureValidForDispensing(DateTime asOfDate)
    {
        EnsurePending("cấp phát theo đơn Rx");

        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Đơn thuốc {MaDonThuoc} chưa có danh mục thuốc kê đơn nào.");
        }

        DateTime checkDate = asOfDate.Date;
        if (checkDate < NgayKeDon.Date)
        {
            throw new BusinessRuleException(
                $"Ngày bán ({checkDate:dd/MM/yyyy}) không được trước ngày bác sĩ kê đơn ({NgayKeDon:dd/MM/yyyy}) (BR06).");
        }

        if (IsExpired(checkDate))
        {
            throw new BusinessRuleException(
                $"Đơn thuốc {MaDonThuoc} đã quá hạn hiệu lực {DefaultValidityDays} ngày kể từ ngày kê {NgayKeDon:dd/MM/yyyy} (BR06).");
        }
    }

    /// <summary>
    /// Đối chiếu danh sách thuốc Rx bán ra với đơn thuốc bác sĩ:
    /// chặn mọi thuốc Rx không nằm trong đơn hoặc vượt quá SoLuongKe (BR06).
    /// </summary>
    public void ValidateMatchesSaleItems(IReadOnlyDictionary<int, int> rxSaleQuantitiesByDrug, DateTime asOfDate)
    {
        ArgumentNullException.ThrowIfNull(rxSaleQuantitiesByDrug);
        EnsureValidForDispensing(asOfDate);

        if (rxSaleQuantitiesByDrug.Count == 0)
        {
            throw new ValidationDomainException("Danh sách thuốc Rx cần đối chiếu không được để trống.");
        }

        foreach (KeyValuePair<int, int> saleItem in rxSaleQuantitiesByDrug)
        {
            int thuocId = saleItem.Key;
            int requestedQty = saleItem.Value;

            if (thuocId <= 0 || requestedQty <= 0)
            {
                throw new ValidationDomainException("Mã thuốc và số lượng bán cần đối chiếu đơn Rx phải lớn hơn 0.");
            }

            ChiTietDonThuoc? prescribedLine = _chiTiet.FirstOrDefault(x => x.ThuocId == thuocId);
            if (prescribedLine is null)
            {
                throw new BusinessRuleException(
                    $"Thuốc kê đơn #{thuocId} không có trong đơn thuốc {MaDonThuoc} (BR06).");
            }

            if (!prescribedLine.CanDispenseQuantity(requestedQty))
            {
                throw new BusinessRuleException(
                    $"Số lượng bán ({requestedQty}) của thuốc #{thuocId} vượt quá số lượng bác sĩ kê ({prescribedLine.SoLuongKe}) trong đơn {MaDonThuoc} (BR06).");
            }
        }
    }

    /// <summary>
    /// Đánh dấu đơn thuốc đã cấp phát hoàn tất sau khi bán thành công (BR06 + State Guard).
    /// </summary>
    public void MarkFulfilled(DateTime asOfDate, DateTime? now = null)
    {
        EnsureValidForDispensing(asOfDate);

        TrangThaiDon = PrescriptionStatus.Fulfilled;
        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now ?? asOfDate);
    }

    /// <summary>
    /// Đánh dấu đơn thuốc đã hết hạn hiệu lực (State Guard).
    /// </summary>
    public void MarkExpired(DateTime? now = null)
    {
        EnsurePending("đánh dấu đơn thuốc hết hạn");

        TrangThaiDon = PrescriptionStatus.Expired;
        TrangThai = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy đơn thuốc chưa cấp phát (State Guard).
    /// </summary>
    public void Cancel(string? reason = null, DateTime? now = null)
    {
        EnsurePending("hủy đơn thuốc");

        if (!string.IsNullOrWhiteSpace(reason))
        {
            string note = $"Hủy đơn: {reason.Trim()}";
            UpdateNote(string.IsNullOrWhiteSpace(GhiChu) ? note : $"{GhiChu} | {note}", now);
        }

        TrangThaiDon = PrescriptionStatus.Cancelled;
        TrangThai = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        // Đơn thuốc bác sĩ là chứng từ y lệnh, không mang tổng giá trị thanh toán tài chính (tuân thủ LSP).
        return 0m;
    }

    public override void ValidateBusinessInvariants()
    {
        if (KhachHangId <= 0)
        {
            throw new ValidationDomainException("Đơn thuốc chưa gắn khách hàng hợp lệ.");
        }

        if (NgayHetHanDon < NgayKeDon)
        {
            throw new BusinessRuleException($"Ngày hết hạn đơn {MaDonThuoc} nhỏ hơn ngày kê đơn.");
        }

        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Đơn thuốc {MaDonThuoc} phải có ít nhất một dòng thuốc kê đơn.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            MaChungTu,
            NgayLap,
            TrangThai,
            CalculateTotalAmount(),
            _chiTiet.Count,
            $"Đơn Rx KH #{KhachHangId} | BS: {BacSiKeDon} | TT: {TrangThaiDon}");
    }

    private void EnsurePending(string actionName)
    {
        if (TrangThaiDon != PrescriptionStatus.Pending)
        {
            throw new InvalidStateTransitionException(
                TrangThaiDon.ToString(),
                actionName,
                $"Không thể thực hiện '{actionName}' khi đơn thuốc {MaDonThuoc} đang ở trạng thái {TrangThaiDon} (yêu cầu Pending).");
        }
    }

    private static DocumentStatus MapToDocumentStatus(PrescriptionStatus status)
    {
        return status switch
        {
            PrescriptionStatus.Pending => DocumentStatus.Draft,
            PrescriptionStatus.Fulfilled => DocumentStatus.Completed,
            PrescriptionStatus.Expired => DocumentStatus.Cancelled,
            PrescriptionStatus.Cancelled => DocumentStatus.Cancelled,
            _ => DocumentStatus.Draft
        };
    }

    private static string RequireText(string value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException($"{fieldName} không được để trống.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }
}
