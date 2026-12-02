using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Rich Domain Entity đại diện Đơn thuốc mẫu (BFD 2.6, bảng dbo.PrescriptionTemplate).
/// </summary>
public sealed class PrescriptionTemplate : BaseEntity
{
    public const int MaxTemplateCodeLength = 30;
    public const int MaxTemplateNameLength = 150;
    public const int MaxDiagnosisLength = 300;
    public const int MaxNotesLength = 400;

    private readonly List<PrescriptionTemplateItem> _items = new();

    public string TemplateCode { get; private set; }
    public string TemplateName { get; private set; }
    public string? Diagnosis { get; private set; }
    public string? Notes { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyList<PrescriptionTemplateItem> Items => _items.AsReadOnly();

    public PrescriptionTemplate(
        string templateCode,
        string templateName,
        string? diagnosis = null,
        string? notes = null,
        bool isActive = true,
        IEnumerable<PrescriptionTemplateItem>? items = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(templateCode))
        {
            throw new ValidationDomainException("Mã đơn thuốc mẫu không được để trống.");
        }

        string normalizedCode = templateCode.Trim().ToUpperInvariant();
        if (normalizedCode.Length > MaxTemplateCodeLength)
        {
            throw new ValidationDomainException(
                $"Mã đơn thuốc mẫu không được vượt quá {MaxTemplateCodeLength} ký tự.");
        }

        ValidateInfo(templateName, diagnosis, notes, out string normalizedName, out string? normalizedDiagnosis, out string? normalizedNotes);

        TemplateCode = normalizedCode;
        TemplateName = normalizedName;
        Diagnosis = normalizedDiagnosis;
        Notes = normalizedNotes;
        IsActive = isActive;

        if (items is not null)
        {
            SetItemsInternal(items);
        }
    }

    public void UpdateInfo(
        string templateName,
        string? diagnosis = null,
        string? notes = null,
        DateTime? now = null)
    {
        ValidateInfo(templateName, diagnosis, notes, out string normalizedName, out string? normalizedDiagnosis, out string? normalizedNotes);

        TemplateName = normalizedName;
        Diagnosis = normalizedDiagnosis;
        Notes = normalizedNotes;
        MarkUpdated(now);
    }

    public void ReplaceItems(IEnumerable<PrescriptionTemplateItem> items, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        SetItemsInternal(items);
        MarkUpdated(now);
    }

    public void LoadExistingItem(PrescriptionTemplateItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.Any(existing => existing.DrugId == item.DrugId))
        {
            throw new ValidationDomainException($"Thuốc #{item.DrugId} bị trùng lặp trong đơn thuốc mẫu.");
        }

        _items.Add(item);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
        MarkUpdated(now);
    }

    private void SetItemsInternal(IEnumerable<PrescriptionTemplateItem> items)
    {
        var itemList = items.ToList();
        var seenDrugIds = new HashSet<int>();

        foreach (PrescriptionTemplateItem item in itemList)
        {
            if (item is null)
            {
                throw new ValidationDomainException("Danh sách thuốc trong đơn mẫu không được chứa phần tử rỗng.");
            }

            if (!seenDrugIds.Add(item.DrugId))
            {
                throw new ValidationDomainException($"Thuốc #{item.DrugId} bị trùng lặp trong đơn thuốc mẫu.");
            }

            if (Id > 0 && item.PrescriptionTemplateId == 0)
            {
                item.AttachToTemplate(Id);
            }
        }

        _items.Clear();
        _items.AddRange(itemList);
    }

    private static void ValidateInfo(
        string templateName,
        string? diagnosis,
        string? notes,
        out string normalizedName,
        out string? normalizedDiagnosis,
        out string? normalizedNotes)
    {
        if (string.IsNullOrWhiteSpace(templateName))
        {
            throw new ValidationDomainException("Tên đơn thuốc mẫu không được để trống.");
        }

        normalizedName = templateName.Trim();
        if (normalizedName.Length > MaxTemplateNameLength)
        {
            throw new ValidationDomainException(
                $"Tên đơn thuốc mẫu không được vượt quá {MaxTemplateNameLength} ký tự.");
        }

        normalizedDiagnosis = string.IsNullOrWhiteSpace(diagnosis) ? null : diagnosis.Trim();
        if (normalizedDiagnosis is not null && normalizedDiagnosis.Length > MaxDiagnosisLength)
        {
            throw new ValidationDomainException(
                $"Chẩn đoán không được vượt quá {MaxDiagnosisLength} ký tự.");
        }

        normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is not null && normalizedNotes.Length > MaxNotesLength)
        {
            throw new ValidationDomainException(
                $"Ghi chú không được vượt quá {MaxNotesLength} ký tự.");
        }
    }
}
