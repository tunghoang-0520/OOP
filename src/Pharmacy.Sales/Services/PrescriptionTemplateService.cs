using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Quản lý Đơn thuốc mẫu (BFD 2.6).
/// Kiểm soát RBAC tại tầng Service: mọi người dùng đã đăng nhập được xem/tra cứu;
/// chỉ Admin và Pharmacist được tạo, cập nhật và bật/tắt trạng thái đơn thuốc mẫu.
/// </summary>
public sealed class PrescriptionTemplateService
{
    public sealed record TemplateItemInput(
        int DrugId,
        int Quantity,
        string DosageInstruction);

    private readonly IPrescriptionTemplateRepository _templateRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public PrescriptionTemplateService(
        IPrescriptionTemplateRepository templateRepo,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(templateRepo);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _templateRepo = templateRepo;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
    }

    public IReadOnlyList<PrescriptionTemplate> Search(string? keyword = null, bool? isActive = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _templateRepo.Search(keyword, isActive);
    }

    public PrescriptionTemplate? GetById(int templateId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (templateId <= 0)
        {
            throw new ValidationDomainException("Mã định danh đơn thuốc mẫu phải lớn hơn 0.");
        }

        return _templateRepo.GetById(templateId);
    }

    public PrescriptionTemplate Create(
        string templateCode,
        string templateName,
        string? diagnosis,
        string? notes,
        IEnumerable<TemplateItemInput> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (!string.IsNullOrWhiteSpace(templateCode))
        {
            string normalizedCode = templateCode.Trim().ToUpperInvariant();
            if (_templateRepo.GetByCode(normalizedCode) is not null)
            {
                throw new BusinessRuleException($"Mã đơn thuốc mẫu '{normalizedCode}' đã tồn tại.");
            }
        }

        List<PrescriptionTemplateItem> domainItems = BuildValidatedItems(items);

        var template = new PrescriptionTemplate(
            templateCode: templateCode,
            templateName: templateName,
            diagnosis: diagnosis,
            notes: notes,
            isActive: true,
            items: domainItems,
            createdAt: DateTime.Now);

        _templateRepo.Insert(template);
        return template;
    }

    public PrescriptionTemplate Update(
        int templateId,
        string templateName,
        string? diagnosis,
        string? notes,
        IEnumerable<TemplateItemInput> items)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (templateId <= 0)
        {
            throw new ValidationDomainException("Mã định danh đơn thuốc mẫu phải lớn hơn 0.");
        }

        PrescriptionTemplate template = _templateRepo.GetById(templateId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc mẫu #{templateId}.");

        List<PrescriptionTemplateItem> domainItems = BuildValidatedItems(items, template.Id);
        DateTime now = DateTime.Now;

        template.UpdateInfo(templateName, diagnosis, notes, now);
        template.ReplaceItems(domainItems, now);

        _templateRepo.Update(template);
        return template;
    }

    public PrescriptionTemplate SetActive(int templateId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (templateId <= 0)
        {
            throw new ValidationDomainException("Mã định danh đơn thuốc mẫu phải lớn hơn 0.");
        }

        PrescriptionTemplate template = _templateRepo.GetById(templateId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc mẫu #{templateId}.");

        DateTime now = DateTime.Now;
        if (isActive)
        {
            template.Activate(now);
        }
        else
        {
            template.Deactivate(now);
        }

        _templateRepo.Update(template);
        return template;
    }

    private List<PrescriptionTemplateItem> BuildValidatedItems(
        IEnumerable<TemplateItemInput> items,
        int templateId = 0)
    {
        ArgumentNullException.ThrowIfNull(items);

        var result = new List<PrescriptionTemplateItem>();
        foreach (TemplateItemInput input in items)
        {
            if (input is null)
            {
                throw new ValidationDomainException("Dòng thuốc trong đơn mẫu không được rỗng.");
            }

            DrugSummaryDto drug = _inventoryQueryService.GetDrugInfo(input.DrugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{input.DrugId} trong danh mục.");

            result.Add(new PrescriptionTemplateItem(
                drugId: input.DrugId,
                quantity: input.Quantity,
                dosageInstruction: input.DosageInstruction,
                prescriptionTemplateId: templateId,
                drugCode: drug.DrugCode,
                drugName: drug.DrugName,
                unit: drug.Unit,
                listPrice: drug.ListPrice));
        }

        return result;
    }
}
