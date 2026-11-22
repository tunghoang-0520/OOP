using Pharmacy.Shared.Domain;

namespace Pharmacy.Shared.Exceptions;

/// <summary>
/// Lỗi dữ liệu đầu vào không hợp lệ tại tầng Domain/Service (Validation lớp 2).
/// </summary>
public sealed class ValidationDomainException : PharmacyDomainException
{
    public ValidationDomainException(string message)
        : base("VALIDATION_ERROR", message)
    {
    }
}

/// <summary>
/// Lỗi vi phạm quy tắc nghiệp vụ chung (BR01–BR10).
/// </summary>
public sealed class BusinessRuleException : PharmacyDomainException
{
    public BusinessRuleException(string message)
        : base("BUSINESS_RULE_VIOLATION", message)
    {
    }
}

/// <summary>
/// Lỗi chuyển trạng thái chứng từ/lô không hợp lệ (State Guard).
/// </summary>
public sealed class InvalidStateTransitionException : PharmacyDomainException
{
    public string CurrentState { get; }
    public string TargetState { get; }

    public InvalidStateTransitionException(string currentState, string targetState, string message)
        : base("INVALID_STATE_TRANSITION", message)
    {
        CurrentState = currentState;
        TargetState = targetState;
    }
}

/// <summary>
/// Lỗi không đủ tồn kho khả dụng theo phân bổ FEFO (BR03).
/// </summary>
public sealed class InsufficientStockException : PharmacyDomainException
{
    public int ThuocId { get; }
    public int RequestedQuantity { get; }
    public int AvailableQuantity { get; }

    public InsufficientStockException(int thuocId, int requestedQuantity, int availableQuantity, string? message = null)
        : base(
            "INSUFFICIENT_STOCK",
            message ?? $"Thuốc mã #{thuocId} không đủ tồn kho khả dụng (yêu cầu: {requestedQuantity}, khả dụng: {availableQuantity}).")
    {
        ThuocId = thuocId;
        RequestedQuantity = requestedQuantity;
        AvailableQuantity = availableQuantity;
    }
}

/// <summary>
/// Lỗi xung đột dị ứng hoạt chất của khách hàng (BR07).
/// </summary>
public sealed class AllergyConflictException : PharmacyDomainException
{
    public int KhachHangId { get; }
    public string HoatChat { get; }

    public AllergyConflictException(int khachHangId, string hoatChat, string? message = null)
        : base(
            "ALLERGY_CONFLICT",
            message ?? $"Khách hàng #{khachHangId} có tiền sử dị ứng với hoạt chất '{hoatChat}'.")
    {
        KhachHangId = khachHangId;
        HoatChat = hoatChat;
    }
}

/// <summary>
/// Lỗi vi phạm phân quyền RBAC tại tầng Service.
/// </summary>
public sealed class UnauthorizedAccessDomainException : PharmacyDomainException
{
    public IReadOnlyList<UserRole> RequiredRoles { get; }
    public UserRole? ActualRole { get; }

    public UnauthorizedAccessDomainException(
        IReadOnlyList<UserRole> requiredRoles,
        UserRole? actualRole,
        string? message = null)
        : base(
            "UNAUTHORIZED_ACCESS",
            message ?? $"Vai trò hiện tại ({actualRole?.ToString() ?? "Chưa đăng nhập"}) không có quyền thực hiện thao tác này.")
    {
        RequiredRoles = requiredRoles ?? Array.Empty<UserRole>();
        ActualRole = actualRole;
    }
}

/// <summary>
/// Lỗi truy cập cơ sở dữ liệu hoặc hạ tầng lưu trữ.
/// </summary>
public sealed class DataAccessException : PharmacyDomainException
{
    public DataAccessException(string message, Exception? innerException = null)
        : base("DATA_ACCESS_ERROR", message, innerException)
    {
    }
}
