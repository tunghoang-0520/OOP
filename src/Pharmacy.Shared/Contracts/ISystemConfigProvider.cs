namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Tập tham số cấu hình lõi toàn hệ thống đọc từ tệp cấu hình ngoài appsettings.json.
/// </summary>
public sealed record SystemBusinessConfig(
    int NearExpiryWarningDays,
    int InvoiceCancelWindowHours,
    int ReturnWindowDays,
    int BulkOrderMinimumSubtotal = SystemBusinessConfig.DefaultBulkOrderMinimumSubtotal,
    int BulkOrderDiscountPercent = SystemBusinessConfig.DefaultBulkOrderDiscountPercent,
    int BulkOrderMaxDiscountCap = SystemBusinessConfig.DefaultBulkOrderMaxDiscountCap,
    int CommandTimeoutSeconds = SystemBusinessConfig.DefaultCommandTimeoutSeconds,
    string LogDirectory = SystemBusinessConfig.DefaultLogDirectory,
    string PharmacyName = SystemBusinessConfig.DefaultPharmacyName,
    string PharmacyAddress = SystemBusinessConfig.DefaultPharmacyAddress,
    string PharmacyHotline = SystemBusinessConfig.DefaultPharmacyHotline,
    string PharmacyTaxCode = "",
    string GppCertificateNumber = "",
    string ChiefPharmacistName = "",
    int NearExpiryLockDays = SystemBusinessConfig.DefaultNearExpiryLockDays,
    bool AllowAdminOverrideNearExpiryLock = true,
    int DefaultMinStockThreshold = SystemBusinessConfig.DefaultMinStockThresholdValue,
    int DefaultMaxStockThreshold = SystemBusinessConfig.DefaultMaxStockThresholdValue,
    string DefaultStockOutStrategy = SystemBusinessConfig.DefaultStockOutStrategyValue,
    string StandardUnits = SystemBusinessConfig.DefaultStandardUnitsValue,
    string DoseRoundingMode = SystemBusinessConfig.DefaultDoseRoundingModeValue,
    int RxProfitMarginPercent = SystemBusinessConfig.DefaultRxProfitMarginPercent,
    int OtcProfitMarginPercent = SystemBusinessConfig.DefaultOtcProfitMarginPercent,
    int SupplementProfitMarginPercent = SystemBusinessConfig.DefaultSupplementProfitMarginPercent,
    int CosmeticProfitMarginPercent = SystemBusinessConfig.DefaultCosmeticProfitMarginPercent,
    bool AllowStaffManualDiscount = SystemBusinessConfig.DefaultAllowStaffManualDiscount,
    int DrugVatRatePercent = SystemBusinessConfig.DefaultDrugVatRatePercent,
    int MedicalSupplyCosmeticVatRatePercent = SystemBusinessConfig.DefaultMedicalSupplyCosmeticVatRatePercent,
    bool RequireOriginalInvoiceForReturn = SystemBusinessConfig.DefaultRequireOriginalInvoiceForReturn,
    int LoyaltyEarnAmountPerPoint = SystemBusinessConfig.DefaultLoyaltyEarnAmountPerPoint,
    int LoyaltyPointRedemptionValue = SystemBusinessConfig.DefaultLoyaltyPointRedemptionValue,
    int MaxLoyaltyRedeemPercent = SystemBusinessConfig.DefaultMaxLoyaltyRedeemPercent,
    string VietQrBankBin = "",
    string VietQrBankShortName = "",
    string VietQrAccountNumber = "",
    string VietQrAccountName = "",
    string? VietQrTransferPrefix = null)
{
    public const int DefaultNearExpiryWarningDays = 30;
    public const int DefaultInvoiceCancelWindowHours = 24;
    public const int DefaultReturnWindowDays = 7;
    public const int DefaultBulkOrderMinimumSubtotal = 1_000_000;
    public const int DefaultBulkOrderDiscountPercent = 5;
    public const int DefaultBulkOrderMaxDiscountCap = 200_000;
    public const int DefaultCommandTimeoutSeconds = 30;
    public const string DefaultLogDirectory = "logs";
    public const string DefaultPharmacyName = "PharmCare Pro — Nhà thuốc GPP";
    public const string DefaultPharmacyAddress = "Chi nhánh Trung tâm - Hà Nội";
    public const string DefaultPharmacyHotline = "1900 1234";
    public const int DefaultNearExpiryLockDays = 0;
    public const int DefaultMinStockThresholdValue = 20;
    public const int DefaultMaxStockThresholdValue = 500;
    public const string DefaultStockOutStrategyValue = "FEFO";
    public const string DefaultStandardUnitsValue = "Hộp,Vỉ,Viên,Chai,Tuýp,Gói,Ống,Lọ";
    public const string DefaultDoseRoundingModeValue = "ROUND_UP";
    public const int DefaultRxProfitMarginPercent = 15;
    public const int DefaultOtcProfitMarginPercent = 20;
    public const int DefaultSupplementProfitMarginPercent = 25;
    public const int DefaultCosmeticProfitMarginPercent = 30;
    public const bool DefaultAllowStaffManualDiscount = false;
    public const int DefaultDrugVatRatePercent = 5;
    public const int DefaultMedicalSupplyCosmeticVatRatePercent = 8;
    public const bool DefaultRequireOriginalInvoiceForReturn = true;
    public const int DefaultLoyaltyEarnAmountPerPoint = 10_000;
    public const int DefaultLoyaltyPointRedemptionValue = 1_000;
    public const int DefaultMaxLoyaltyRedeemPercent = 50;

    public static SystemBusinessConfig Default { get; } = new(
        DefaultNearExpiryWarningDays,
        DefaultInvoiceCancelWindowHours,
        DefaultReturnWindowDays);
}

/// <summary>
/// Nguồn cung cấp cấu hình hệ thống bất biến nạp từ appsettings.json.
/// </summary>
public interface ISystemConfigProvider
{
    SystemBusinessConfig Current { get; }
}
