using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Patterns;

internal static class CheckoutValidationHelper
{
    public static int AuthorizeAndValidateSaleRequest(
        ICurrentUserContext userContext,
        ISystemConfigProvider? systemConfigProvider,
        CompleteSaleRequest request,
        out DateTime saleDate)
    {
        RoleGuard.RequireRoles(userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(userContext);
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.InvoiceCode))
        {
            throw new ValidationDomainException("Mã hóa đơn không được để trống.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Hóa đơn bán thuốc phải có ít nhất một dòng thuốc.");
        }

        saleDate = request.SaleDate ?? DateTime.Now;

        if (request.OverrideNearExpiryLock)
        {
            if (userContext.Role != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    userContext.Role,
                    "Chỉ Admin mới có quyền mở khóa xuất bán lô thuốc đang bị khóa cận hạn.");
            }

            if (systemConfigProvider is not null && !systemConfigProvider.Current.AllowAdminOverrideNearExpiryLock)
            {
                throw new BusinessRuleException("Cấu hình hệ thống hiện không cho phép mở khóa xuất bán lô cận hạn.");
            }
        }

        return actorUserId;
    }

    public static Dictionary<int, List<SaleItemRequest>> GroupAndValidateItems(
        IReadOnlyList<SaleItemRequest> items,
        out List<int> orderedDrugIds)
    {
        var groupedItems = new Dictionary<int, List<SaleItemRequest>>();
        orderedDrugIds = new List<int>();

        foreach (SaleItemRequest item in items)
        {
            if (item.DrugId <= 0) throw new ValidationDomainException("Mã thuốc cần bán phải lớn hơn 0.");
            if (item.Quantity <= 0) throw new ValidationDomainException("Số lượng bán của từng thuốc phải lớn hơn 0.");
            if (item.ConversionRate < 1) throw new ValidationDomainException("Tỷ lệ quy đổi đơn vị phải lớn hơn hoặc bằng 1.");
            if (item.OverrideUnitPrice.HasValue && item.OverrideUnitPrice.Value <= 0)
            {
                throw new ValidationDomainException("Đơn giá bán phải lớn hơn 0.");
            }

            if (!groupedItems.TryGetValue(item.DrugId, out List<SaleItemRequest>? list))
            {
                list = [];
                groupedItems[item.DrugId] = list;
                orderedDrugIds.Add(item.DrugId);
            }

            list.Add(item);
        }

        return groupedItems;
    }

    public static Dictionary<int, DrugSummaryDto> LoadActiveDrugs(
        IInventoryQueryService inventoryQueryService,
        IReadOnlyList<int> orderedDrugIds)
    {
        // ISP: chỉ đọc thông tin thuốc từ subsystem kho qua IInventoryQueryService
        var drugMap = new Dictionary<int, DrugSummaryDto>();
        foreach (int drugId in orderedDrugIds)
        {
            DrugSummaryDto drug = inventoryQueryService.GetDrugInfo(drugId)
                ?? throw new BusinessRuleException($"Không tìm thấy thông tin thuốc #{drugId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.DrugName}' đã ngừng kinh doanh, không thể xuất bán.");
            }

            drugMap[drugId] = drug;
        }

        return drugMap;
    }

    public static int ValidateCancelRequest(ICurrentUserContext userContext, int invoiceId, string reason)
    {
        RoleGuard.RequireRoles(userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(userContext);

        if (invoiceId <= 0) throw new ValidationDomainException("Mã hóa đơn cần hủy phải lớn hơn 0.");
        if (string.IsNullOrWhiteSpace(reason)) throw new ValidationDomainException("Lý do hủy hóa đơn không được để trống.");

        return actorUserId;
    }
}
