using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dòng thuốc bác sĩ kê khi tiếp nhận Đơn thuốc Rx (UC06).
/// </summary>
public sealed record PrescriptionItemInput(
    int DrugId,
    int PrescribedQuantity,
    string Dosage,
    string? UsageInstructions = null);

/// <summary>
/// Dịch vụ tiếp nhận và quản lý Đơn thuốc Bác sĩ (Rx — UC06, BR06, BR07).
/// Chỉ cho phép Admin và Pharmacist thao tác qua RoleGuard ở đầu mỗi phương thức.
/// </summary>
public sealed class PrescriptionService
{
    private readonly IPrescriptionRepository _prescriptionRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public PrescriptionService(
        IPrescriptionRepository prescriptionRepo,
        ICustomerRepository customerRepo,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(prescriptionRepo);
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _prescriptionRepo = prescriptionRepo;
        _customerRepo = customerRepo;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
    }

    public Prescription? GetById(int prescriptionId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (prescriptionId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc phải lớn hơn 0.");
        }

        return _prescriptionRepo.GetById(prescriptionId);
    }

    public IReadOnlyList<Prescription> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        PrescriptionStatus? status = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _prescriptionRepo.Search(fromDate, toDate, customerId, status, keyword);
    }

    public IReadOnlyList<Prescription> GetValidPendingForCustomer(int customerId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (customerId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        DateTime checkDate = asOfDate ?? DateTime.Now;
        IReadOnlyList<Prescription> pending = _prescriptionRepo.Search(
            customerId: customerId,
            status: PrescriptionStatus.Pending);

        return pending
            .Where(rx => rx.IsValidForDispensing(checkDate))
            .ToList()
            .AsReadOnly();
    }

    public Prescription CreatePrescription(
        string prescriptionCode,
        int customerId,
        string prescribingDoctor,
        string medicalFacility,
        string diagnosis,
        DateTime prescriptionDate,
        IReadOnlyList<PrescriptionItemInput> items,
        string? notes = null,
        DateTime? documentDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (items is null || items.Count == 0)
        {
            throw new ValidationDomainException("Đơn thuốc Rx phải có ít nhất một dòng thuốc kê đơn.");
        }

        if (!string.IsNullOrWhiteSpace(prescriptionCode) && _prescriptionRepo.GetByCode(prescriptionCode.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã đơn thuốc '{prescriptionCode.Trim()}' đã tồn tại.");
        }

        Customer customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        if (!customer.IsActive)
        {
            throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ngừng hoạt động.");
        }

        DateTime createdAt = documentDate ?? DateTime.Now;
        var prescription = new Prescription(
            prescriptionCode: prescriptionCode,
            customerId: customerId,
            createdByUserId: actorUserId,
            prescribingDoctor: prescribingDoctor,
            medicalFacility: medicalFacility,
            diagnosis: diagnosis,
            prescriptionDate: prescriptionDate,
            expiryDate: prescriptionDate.Date.AddDays(Prescription.DefaultValidityDays),
            documentDate: createdAt,
            prescriptionStatus: PrescriptionStatus.Pending,
            notes: notes,
            createdAt: createdAt);

        foreach (PrescriptionItemInput item in items)
        {
            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(item.DrugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{item.DrugId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh.");
            }

            // BR07: Cảnh báo/chặn ngay nếu đơn Rx có thuốc chứa hoạt chất khách hàng dị ứng
            customer.EnsureNoAllergyConflict(drug.ActiveIngredient);

            prescription.AddPrescribedDrug(
                drugId: item.DrugId,
                prescribedQuantity: item.PrescribedQuantity,
                dosage: item.Dosage,
                usageInstructions: item.UsageInstructions,
                now: createdAt);
        }

        prescription.ValidateBusinessInvariants();
        _prescriptionRepo.Insert(prescription);
        return prescription;
    }

    /// <summary>
    /// Cập nhật đơn thuốc bác sĩ khi đang ở trạng thái Pending (BFD 4.1, BR06, BR07+).
    /// Kiểm tra dị ứng hoạt chất, trạng thái thuốc và lưu nguyên tử đầu đơn + chi tiết đơn.
    /// </summary>
    public Prescription UpdatePrescription(
        int prescriptionId,
        string prescribingDoctor,
        string medicalFacility,
        string diagnosis,
        DateTime prescriptionDate,
        IReadOnlyList<PrescriptionItemInput> items,
        string? notes = null,
        DateTime? updatedAt = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (prescriptionId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc phải lớn hơn 0.");
        }

        if (items is null || items.Count == 0)
        {
            throw new ValidationDomainException("Đơn thuốc Rx phải có ít nhất một dòng thuốc kê đơn.");
        }

        Prescription prescription = _prescriptionRepo.GetById(prescriptionId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{prescriptionId}.");

        if (prescription.PrescriptionStatus != PrescriptionStatus.Pending)
        {
            throw new InvalidStateTransitionException(
                prescription.PrescriptionStatus.ToString(),
                "cập nhật đơn thuốc",
                $"Chỉ được phép chỉnh sửa đơn thuốc đang ở trạng thái Pending (đơn {prescription.PrescriptionCode} đang ở trạng thái {prescription.PrescriptionStatus}).");
        }

        Customer customer = _customerRepo.GetById(prescription.CustomerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{prescription.CustomerId}.");

        if (!customer.IsActive)
        {
            throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ngừng hoạt động.");
        }

        var seenDrugIds = new HashSet<int>();
        foreach (PrescriptionItemInput item in items)
        {
            if (!seenDrugIds.Add(item.DrugId))
            {
                throw new BusinessRuleException($"Thuốc #{item.DrugId} bị trùng lặp trong đơn thuốc {prescription.PrescriptionCode}.");
            }

            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(item.DrugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{item.DrugId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh.");
            }

            // BR07+: Chặn ngay nếu dòng thuốc cập nhật chứa hoạt chất khách hàng dị ứng
            customer.EnsureNoAllergyConflict(drug.ActiveIngredient);
        }

        DateTime effectiveTime = updatedAt ?? DateTime.Now;
        prescription.UpdatePrescriptionInfo(
            prescribingDoctor: prescribingDoctor,
            medicalFacility: medicalFacility,
            diagnosis: diagnosis,
            prescriptionDate: prescriptionDate,
            expiryDate: prescriptionDate.Date.AddDays(Prescription.DefaultValidityDays),
            now: effectiveTime);
        prescription.UpdateNote(notes, effectiveTime);
        prescription.ClearPrescribedDrugs(effectiveTime);

        foreach (PrescriptionItemInput item in items)
        {
            prescription.AddPrescribedDrug(
                drugId: item.DrugId,
                prescribedQuantity: item.PrescribedQuantity,
                dosage: item.Dosage,
                usageInstructions: item.UsageInstructions,
                now: effectiveTime);
        }

        prescription.ValidateBusinessInvariants();
        _prescriptionRepo.Update(prescription);
        return prescription;
    }

    public Prescription CancelPrescription(int prescriptionId, string reason)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        Prescription prescription = _prescriptionRepo.GetById(prescriptionId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{prescriptionId}.");

        DateTime now = DateTime.Now;
        prescription.Cancel(reason, now);
        _prescriptionRepo.UpdateStatus(prescription.Id, prescription.PrescriptionStatus, prescription.Notes, now);
        return prescription;
    }

    public Prescription MarkExpiredIfOverdue(int prescriptionId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        Prescription prescription = _prescriptionRepo.GetById(prescriptionId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{prescriptionId}.");

        DateTime checkDate = asOfDate ?? DateTime.Now;
        if (!prescription.IsExpired(checkDate))
        {
            throw new BusinessRuleException(
                $"Đơn thuốc {prescription.PrescriptionCode} vẫn còn hạn đến ngày {prescription.ExpiryDate:dd/MM/yyyy}.");
        }

        prescription.MarkExpired(checkDate);
        _prescriptionRepo.UpdateStatus(prescription.Id, prescription.PrescriptionStatus, prescription.Notes, checkDate);
        return prescription;
    }
}
