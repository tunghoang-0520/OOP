namespace Pharmacy.Shared.Domain;

/// <summary>
/// Vai trò người dùng phục vụ phân quyền RBAC tại tầng Service.
/// </summary>
public enum UserRole
{
    Admin = 1,
    WarehouseManager = 2,
    Pharmacist = 3
}

/// <summary>
/// Trạng thái vòng đời chứng từ chung cho cả phân hệ Kho và Bán hàng.
/// </summary>
public enum DocumentStatus
{
    Draft = 1,
    Completed = 2,
    Cancelled = 3
}

/// <summary>
/// Trạng thái lô thuốc trong kho theo hạn sử dụng và tồn thực tế.
/// </summary>
public enum BatchStatus
{
    Active = 1,
    Depleted = 2,
    Expired = 3,
    Disposed = 4
}

/// <summary>
/// Trạng thái đơn thuốc bác sĩ (Rx).
/// </summary>
public enum PrescriptionStatus
{
    Pending = 1,
    Fulfilled = 2,
    Expired = 3,
    Cancelled = 4
}

/// <summary>
/// Hạng khách hàng thân thiết theo điểm tích lũy.
/// </summary>
public enum CustomerTier
{
    Standard = 1,
    Silver = 2,
    Gold = 3,
    VIP = 4
}

/// <summary>
/// Phương thức thanh toán hóa đơn bán lẻ.
/// </summary>
public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    Card = 3
}
