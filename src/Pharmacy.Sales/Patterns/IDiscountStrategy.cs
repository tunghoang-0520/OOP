using Pharmacy.Sales.Domain;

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
    /// Tính số tiền giảm giá (VNĐ, kiểu decimal chính xác) cho hóa đơn và khách hàng tương ứng.
    /// </summary>
    decimal CalculateDiscount(Invoice invoice, Customer? customer);
}
