using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Hợp đồng GoF Strategy cho các chính sách giảm giá hóa đơn bán thuốc (điểm mở Live OCP của TV2).
/// Thêm chính sách mới chỉ cần tạo lớp mới cài đặt interface này và đăng ký tại CompositionRoot (0 sửa code cũ).
/// </summary>
public interface IDiscountStrategy
{
    string Code { get; }
    string DisplayName { get; }

    /// <summary>
    /// Cho biết chiến lược có cần thông tin chi tiết danh mục thuốc khi tính giảm giá hay không.
    /// </summary>
    bool RequiresDrugDetails => false;

    /// <summary>
    /// Trả về chương trình khuyến mãi danh mục gắn kèm nếu có; mặc định null.
    /// </summary>
    Promotion? AssociatedPromotion => null;

    /// <summary>
    /// Tính số tiền giảm giá (VNĐ, kiểu decimal chính xác) cho hóa đơn và khách hàng tương ứng.
    /// </summary>
    decimal CalculateDiscount(Invoice invoice, Customer? customer);

    /// <summary>
    /// Tính số tiền giảm giá có xét thông tin danh mục thuốc của từng dòng hàng.
    /// Mặc định ủy quyền sang <see cref="CalculateDiscount(Invoice, Customer?)"/>.
    /// </summary>
    decimal CalculateDiscountForDrugs(
        Invoice invoice,
        Customer? customer,
        IReadOnlyDictionary<int, DrugSummaryDto> drugMap) => CalculateDiscount(invoice, customer);
}
