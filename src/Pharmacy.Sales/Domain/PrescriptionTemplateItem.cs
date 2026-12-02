using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết thuốc trong Đơn thuốc mẫu (BFD 2.6, bảng dbo.PrescriptionTemplateItem).
/// </summary>
public sealed class PrescriptionTemplateItem
{
    public const int MaxDosageInstructionLength = 200;

    public int Id { get; private set; }
    public int PrescriptionTemplateId { get; private set; }
    public int DrugId { get; private set; }
    public int Quantity { get; private set; }
    public string DosageInstruction { get; private set; }

    // Các trường hiển thị tùy chọn khi JOIN với dbo.Drug
    public string? DrugCode { get; private set; }
    public string? DrugName { get; private set; }
    public string? Unit { get; private set; }
    public decimal? ListPrice { get; private set; }

    public PrescriptionTemplateItem(
        int drugId,
        int quantity,
        string dosageInstruction,
        int prescriptionTemplateId = 0,
        int id = 0,
        string? drugCode = null,
        string? drugName = null,
        string? unit = null,
        decimal? listPrice = null)
    {
        if (id < 0)
        {
            throw new ValidationDomainException("Mã định danh dòng đơn thuốc mẫu không được âm.");
        }

        if (prescriptionTemplateId < 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc mẫu không được âm.");
        }

        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trên đơn mẫu phải lớn hơn 0.");
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng thuốc trên đơn mẫu phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(dosageInstruction))
        {
            throw new ValidationDomainException("Hướng dẫn liều dùng không được để trống.");
        }

        string normalizedInstruction = dosageInstruction.Trim();
        if (normalizedInstruction.Length > MaxDosageInstructionLength)
        {
            throw new ValidationDomainException(
                $"Hướng dẫn liều dùng không được vượt quá {MaxDosageInstructionLength} ký tự.");
        }

        Id = id;
        PrescriptionTemplateId = prescriptionTemplateId;
        DrugId = drugId;
        Quantity = quantity;
        DosageInstruction = normalizedInstruction;
        DrugCode = string.IsNullOrWhiteSpace(drugCode) ? null : drugCode.Trim();
        DrugName = string.IsNullOrWhiteSpace(drugName) ? null : drugName.Trim();
        Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
        ListPrice = listPrice;
    }

    public void SetId(int id)
    {
        if (id <= 0)
        {
            throw new ValidationDomainException("Id gán cho dòng đơn thuốc mẫu phải lớn hơn 0.");
        }

        if (Id > 0 && Id != id)
        {
            throw new BusinessRuleException($"Không thể ghi đè Id hiện tại ({Id}) bằng Id mới ({id}).");
        }

        Id = id;
    }

    public void AttachToTemplate(int prescriptionTemplateId)
    {
        if (prescriptionTemplateId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc mẫu gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (PrescriptionTemplateId > 0 && PrescriptionTemplateId != prescriptionTemplateId)
        {
            throw new BusinessRuleException(
                $"Dòng chi tiết đã thuộc đơn thuốc mẫu #{PrescriptionTemplateId}, không thể chuyển sang #{prescriptionTemplateId}.");
        }

        PrescriptionTemplateId = prescriptionTemplateId;
    }
}
