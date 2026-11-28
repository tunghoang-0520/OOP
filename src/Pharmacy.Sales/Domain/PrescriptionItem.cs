using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết thuốc kê đơn trong Đơn thuốc bác sĩ (bảng n-n #3: Prescription &lt;-&gt; Drug).
/// Đóng gói bất biến với private set, không phụ thuộc SQL/UI.
/// </summary>
public sealed class PrescriptionItem : BaseEntity
{
    public int PrescriptionId { get; private set; }
    public int DrugId { get; private set; }
    public int PrescribedQuantity { get; private set; }
    public string Dosage { get; private set; }
    public string? UsageInstructions { get; private set; }

    public PrescriptionItem(
        int prescriptionId,
        int drugId,
        int prescribedQuantity,
        string dosage,
        string? usageInstructions = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (prescriptionId < 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc không được âm.");
        }

        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc kê đơn phải lớn hơn 0.");
        }

        PrescriptionId = prescriptionId;
        DrugId = drugId;
        PrescribedQuantity = ValidateQuantity(prescribedQuantity);
        Dosage = ValidateDosage(dosage);
        UsageInstructions = NormalizeUsageNote(usageInstructions);
    }

    public void UpdatePrescriptionLine(
        int prescribedQuantity,
        string dosage,
        string? usageInstructions = null,
        DateTime? now = null)
    {
        PrescribedQuantity = ValidateQuantity(prescribedQuantity);
        Dosage = ValidateDosage(dosage);
        UsageInstructions = NormalizeUsageNote(usageInstructions);
        MarkUpdated(now);
    }

    public void AttachToPrescription(int prescriptionId)
    {
        if (prescriptionId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (PrescriptionId > 0 && PrescriptionId != prescriptionId)
        {
            throw new BusinessRuleException($"Dòng chi tiết đã thuộc đơn thuốc #{PrescriptionId}, không thể chuyển sang #{prescriptionId}.");
        }

        PrescriptionId = prescriptionId;
    }

    public bool CanDispenseQuantity(int requestedQuantity)
    {
        return requestedQuantity > 0 && requestedQuantity <= PrescribedQuantity;
    }

    private static int ValidateQuantity(int prescribedQuantity)
    {
        if (prescribedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng thuốc kê trên đơn phải lớn hơn 0.");
        }

        return prescribedQuantity;
    }

    private static string ValidateDosage(string dosage)
    {
        if (string.IsNullOrWhiteSpace(dosage))
        {
            throw new ValidationDomainException("Liều dùng thuốc kê đơn không được để trống.");
        }

        string trimmed = dosage.Trim();
        if (trimmed.Length > 200)
        {
            throw new ValidationDomainException("Liều dùng không được vượt quá 200 ký tự.");
        }

        return trimmed;
    }

    private static string? NormalizeUsageNote(string? usageInstructions)
    {
        if (string.IsNullOrWhiteSpace(usageInstructions))
        {
            return null;
        }

        string trimmed = usageInstructions.Trim();
        if (trimmed.Length > 300)
        {
            throw new ValidationDomainException("Ghi chú cách dùng không được vượt quá 300 ký tự.");
        }

        return trimmed;
    }
}
