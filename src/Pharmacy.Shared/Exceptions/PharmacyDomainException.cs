namespace Pharmacy.Shared.Exceptions;

/// <summary>
/// Lớp gốc thống nhất cho toàn bộ ngoại lệ nghiệp vụ và hạ tầng trong hệ thống.
/// </summary>
public abstract class PharmacyDomainException : Exception
{
    public string ErrorCode { get; }

    protected PharmacyDomainException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = string.IsNullOrWhiteSpace(errorCode) ? "PHARMACY_ERROR" : errorCode;
    }
}
