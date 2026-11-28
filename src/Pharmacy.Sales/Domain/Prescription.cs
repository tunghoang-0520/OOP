using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chứng từ Đơn thuốc Bác sĩ (Rx) kế thừa BaseDocument (Cross-Module LSP #1).
/// Cài đặt Composition (IReadOnlyList) và quy tắc nghiệp vụ BR06 (hiệu lực tối đa 5 ngày, đối chiếu SL kê).
/// </summary>
public sealed class Prescription : BaseDocument
{
    public const int DefaultValidityDays = 5;

    private readonly List<PrescriptionItem> _items = new();

    public string PrescriptionCode => DocumentCode;
    public int CustomerId { get; private set; }
    public string PrescribingDoctor { get; private set; }
    public string MedicalFacility { get; private set; }
    public string Diagnosis { get; private set; }
    public DateTime PrescriptionDate { get; private set; }
    public DateTime ExpiryDate { get; private set; }
    public PrescriptionStatus PrescriptionStatus { get; private set; }
    public IReadOnlyList<PrescriptionItem> Items => _items.AsReadOnly();
    public override string DocumentTypeCode => "DT";

    public Prescription(
        string prescriptionCode,
        int customerId,
        int createdByUserId,
        string prescribingDoctor,
        string medicalFacility,
        string diagnosis,
        DateTime prescriptionDate,
        DateTime? expiryDate = null,
        DateTime? documentDate = null,
        PrescriptionStatus prescriptionStatus = PrescriptionStatus.Pending,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(
            documentCode: prescriptionCode,
            documentDate: documentDate ?? prescriptionDate,
            createdByUserId: createdByUserId,
            status: MapToDocumentStatus(prescriptionStatus),
            notes: notes,
            id: id,
            createdAt: createdAt,
            updatedAt: updatedAt)
    {
        if (customerId <= 0)
        {
            throw new ValidationDomainException("Khách hàng của đơn thuốc phải có mã lớn hơn 0.");
        }

        if (prescriptionDate == default)
        {
            throw new ValidationDomainException("Ngày kê đơn không hợp lệ.");
        }

        if (!Enum.IsDefined(typeof(PrescriptionStatus), prescriptionStatus))
        {
            throw new ValidationDomainException($"Trạng thái đơn thuốc '{prescriptionStatus}' không hợp lệ.");
        }

        DateTime issueDate = prescriptionDate.Date;
        DateTime resolvedExpiryDate = (expiryDate ?? issueDate.AddDays(DefaultValidityDays)).Date;
        if (resolvedExpiryDate < issueDate)
        {
            throw new ValidationDomainException(
                $"Ngày hết hạn đơn ({resolvedExpiryDate:dd/MM/yyyy}) không được nhỏ hơn ngày kê đơn ({issueDate:dd/MM/yyyy}).");
        }

        CustomerId = customerId;
        PrescribingDoctor = RequireText(prescribingDoctor, "Tên bác sĩ kê đơn", 120);
        MedicalFacility = RequireText(medicalFacility, "Cơ sở y tế", 200);
        Diagnosis = RequireText(diagnosis, "Chẩn đoán", 300);
        PrescriptionDate = issueDate;
        ExpiryDate = resolvedExpiryDate;
        PrescriptionStatus = prescriptionStatus;
    }

    public PrescriptionItem AddPrescribedDrug(
        int drugId,
        int prescribedQuantity,
        string dosage,
        string? usageInstructions = null,
        DateTime? now = null)
    {
        EnsurePending("thêm thuốc vào đơn Rx");

        if (_items.Any(x => x.DrugId == drugId))
        {
            throw new BusinessRuleException($"Thuốc #{drugId} đã tồn tại trong đơn thuốc {PrescriptionCode}.");
        }

        var item = new PrescriptionItem(Id, drugId, prescribedQuantity, dosage, usageInstructions, createdAt: now);
        _items.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void RemovePrescribedDrug(int drugId, DateTime? now = null)
    {
        EnsurePending("xóa thuốc khỏi đơn Rx");

        var target = _items.FirstOrDefault(x => x.DrugId == drugId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId} trong đơn thuốc {PrescriptionCode}.");

        _items.Remove(target);
        MarkUpdated(now);
    }

    public void ClearPrescribedDrugs(DateTime? now = null)
    {
        EnsurePending("cập nhật danh sách thuốc kê đơn Rx");
        _items.Clear();
        MarkUpdated(now);
    }

    public void UpdatePrescriptionInfo(
        string prescribingDoctor,
        string medicalFacility,
        string diagnosis,
        DateTime prescriptionDate,
        DateTime? expiryDate = null,
        DateTime? now = null)
    {
        EnsurePending("cập nhật thông tin đơn thuốc");

        if (prescriptionDate == default)
        {
            throw new ValidationDomainException("Ngày kê đơn không hợp lệ.");
        }

        DateTime issueDate = prescriptionDate.Date;
        DateTime resolvedExpiryDate = (expiryDate ?? issueDate.AddDays(DefaultValidityDays)).Date;
        if (resolvedExpiryDate < issueDate)
        {
            throw new ValidationDomainException(
                $"Ngày hết hạn đơn ({resolvedExpiryDate:dd/MM/yyyy}) không được nhỏ hơn ngày kê đơn ({issueDate:dd/MM/yyyy}).");
        }

        PrescribingDoctor = RequireText(prescribingDoctor, "Tên bác sĩ kê đơn", 120);
        MedicalFacility = RequireText(medicalFacility, "Cơ sở y tế", 200);
        Diagnosis = RequireText(diagnosis, "Chẩn đoán", 300);
        PrescriptionDate = issueDate;
        ExpiryDate = resolvedExpiryDate;
        MarkUpdated(now);
    }

    /// <summary>
    /// Nạp lại dòng chi tiết đã lưu từ CSDL khi tái dựng đối tượng (Repository hydration).
    /// </summary>
    public void LoadExistingLineItem(PrescriptionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.Any(x => x.DrugId == item.DrugId))
        {
            throw new BusinessRuleException($"Thuốc #{item.DrugId} bị trùng lặp khi nạp đơn thuốc {PrescriptionCode}.");
        }

        _items.Add(item);
    }

    /// <summary>
    /// Kiểm tra đơn thuốc đã quá hạn 5 ngày kể từ PrescriptionDate (hoặc vượt ExpiryDate) hay chưa (BR06).
    /// Biên hợp lệ: ngày thứ 5 sau PrescriptionDate vẫn hợp lệ; từ ngày thứ 6 trở đi bị chặn.
    /// </summary>
    public bool IsExpired(DateTime asOfDate)
    {
        DateTime checkDate = asOfDate.Date;
        int elapsedDays = (checkDate - PrescriptionDate.Date).Days;
        return elapsedDays > DefaultValidityDays || checkDate > ExpiryDate.Date;
    }

    /// <summary>
    /// Kiểm tra đơn thuốc còn hiệu lực để cấp phát bán thuốc Rx tại thời điểm asOfDate (BR06).
    /// </summary>
    public bool IsValidForDispensing(DateTime asOfDate)
    {
        if (PrescriptionStatus != PrescriptionStatus.Pending || _items.Count == 0)
        {
            return false;
        }

        DateTime checkDate = asOfDate.Date;
        if (checkDate < PrescriptionDate.Date)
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

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Đơn thuốc {PrescriptionCode} chưa có danh mục thuốc kê đơn nào.");
        }

        DateTime checkDate = asOfDate.Date;
        if (checkDate < PrescriptionDate.Date)
        {
            throw new BusinessRuleException(
                $"Ngày bán ({checkDate:dd/MM/yyyy}) không được trước ngày bác sĩ kê đơn ({PrescriptionDate:dd/MM/yyyy}) (BR06).");
        }

        if (IsExpired(checkDate))
        {
            throw new BusinessRuleException(
                $"Đơn thuốc {PrescriptionCode} đã quá hạn hiệu lực {DefaultValidityDays} ngày kể từ ngày kê {PrescriptionDate:dd/MM/yyyy} (BR06).");
        }
    }

    /// <summary>
    /// Đối chiếu danh sách thuốc Rx bán ra với đơn thuốc bác sĩ:
    /// chặn mọi thuốc Rx không nằm trong đơn hoặc vượt quá PrescribedQuantity (BR06).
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
            int drugId = saleItem.Key;
            int requestedQty = saleItem.Value;

            if (drugId <= 0 || requestedQty <= 0)
            {
                throw new ValidationDomainException("Mã thuốc và số lượng bán cần đối chiếu đơn Rx phải lớn hơn 0.");
            }

            PrescriptionItem? prescribedLine = _items.FirstOrDefault(x => x.DrugId == drugId);
            if (prescribedLine is null)
            {
                throw new BusinessRuleException(
                    $"Thuốc kê đơn #{drugId} không có trong đơn thuốc {PrescriptionCode} (BR06).");
            }

            if (!prescribedLine.CanDispenseQuantity(requestedQty))
            {
                throw new BusinessRuleException(
                    $"Số lượng bán ({requestedQty}) của thuốc #{drugId} vượt quá số lượng bác sĩ kê ({prescribedLine.PrescribedQuantity}) trong đơn {PrescriptionCode} (BR06).");
            }
        }
    }

    /// <summary>
    /// Đánh dấu đơn thuốc đã cấp phát hoàn tất sau khi bán thành công (BR06 + State Guard).
    /// </summary>
    public void MarkFulfilled(DateTime asOfDate, DateTime? now = null)
    {
        EnsureValidForDispensing(asOfDate);

        PrescriptionStatus = PrescriptionStatus.Fulfilled;
        Status = DocumentStatus.Completed;
        MarkUpdated(now ?? asOfDate);
    }

    /// <summary>
    /// Đánh dấu đơn thuốc đã hết hạn hiệu lực (State Guard).
    /// </summary>
    public void MarkExpired(DateTime? now = null)
    {
        EnsurePending("đánh dấu đơn thuốc hết hạn");

        PrescriptionStatus = PrescriptionStatus.Expired;
        Status = DocumentStatus.Cancelled;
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
            UpdateNote(string.IsNullOrWhiteSpace(Notes) ? note : $"{Notes} | {note}", now);
        }

        PrescriptionStatus = PrescriptionStatus.Cancelled;
        Status = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        // Đơn thuốc bác sĩ là chứng từ y lệnh, không mang tổng giá trị thanh toán tài chính (tuân thủ LSP).
        return 0m;
    }

    public override void ValidateBusinessInvariants()
    {
        if (CustomerId <= 0)
        {
            throw new ValidationDomainException("Đơn thuốc chưa gắn khách hàng hợp lệ.");
        }

        if (ExpiryDate < PrescriptionDate)
        {
            throw new BusinessRuleException($"Ngày hết hạn đơn {PrescriptionCode} nhỏ hơn ngày kê đơn.");
        }

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Đơn thuốc {PrescriptionCode} phải có ít nhất một dòng thuốc kê đơn.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            DocumentCode,
            DocumentDate,
            Status,
            CalculateTotalAmount(),
            _items.Count,
            $"Đơn Rx KH #{CustomerId} | BS: {PrescribingDoctor} | TT: {PrescriptionStatus}");
    }

    private void EnsurePending(string actionName)
    {
        if (PrescriptionStatus != PrescriptionStatus.Pending)
        {
            throw new InvalidStateTransitionException(
                PrescriptionStatus.ToString(),
                actionName,
                $"Không thể thực hiện '{actionName}' khi đơn thuốc {PrescriptionCode} đang ở trạng thái {PrescriptionStatus} (yêu cầu Pending).");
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
