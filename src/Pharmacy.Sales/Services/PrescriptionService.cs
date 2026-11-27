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
    private readonly IDonThuocRepository _prescriptionRepo;
    private readonly IKhachHangRepository _customerRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public PrescriptionService(
        IDonThuocRepository prescriptionRepo,
        IKhachHangRepository customerRepo,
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

    public DonThuoc? GetById(int prescriptionId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (prescriptionId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc phải lớn hơn 0.");
        }

        return _prescriptionRepo.GetById(prescriptionId);
    }

    public IReadOnlyList<DonThuoc> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        PrescriptionStatus? status = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _prescriptionRepo.Search(fromDate, toDate, customerId, status, keyword);
    }

    public IReadOnlyList<DonThuoc> GetValidPendingForCustomer(int customerId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (customerId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        DateTime checkDate = asOfDate ?? DateTime.Now;
        IReadOnlyList<DonThuoc> pending = _prescriptionRepo.Search(
            customerId: customerId,
            status: PrescriptionStatus.Pending);

        return pending
            .Where(rx => rx.IsValidForDispensing(checkDate))
            .ToList()
            .AsReadOnly();
    }

    public DonThuoc CreatePrescription(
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

        KhachHang customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        if (!customer.IsActive)
        {
            throw new BusinessRuleException($"Khách hàng '{customer.FullName}' đang ngừng hoạt động.");
        }

        DateTime createdAt = documentDate ?? DateTime.Now;
        var prescription = new DonThuoc(
            prescriptionCode: prescriptionCode,
            customerId: customerId,
            createdByUserId: actorUserId,
            prescribingDoctor: prescribingDoctor,
            medicalFacility: medicalFacility,
            diagnosis: diagnosis,
            prescriptionDate: prescriptionDate,
            expiryDate: prescriptionDate.Date.AddDays(DonThuoc.DefaultValidityDays),
            documentDate: createdAt,
            prescriptionStatus: PrescriptionStatus.Pending,
            notes: notes,
            createdAt: createdAt);

        foreach (PrescriptionItemInput item in items)
        {
            ThuocSummaryDto drug = _inventoryQueryService.GetDrugInfo(item.DrugId)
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

    public DonThuoc CancelPrescription(int prescriptionId, string reason)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        DonThuoc prescription = _prescriptionRepo.GetById(prescriptionId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{prescriptionId}.");

        DateTime now = DateTime.Now;
        prescription.Cancel(reason, now);
        _prescriptionRepo.UpdateStatus(prescription.Id, prescription.PrescriptionStatus, prescription.Notes, now);
        return prescription;
    }

    public DonThuoc MarkExpiredIfOverdue(int prescriptionId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        DonThuoc prescription = _prescriptionRepo.GetById(prescriptionId)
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
