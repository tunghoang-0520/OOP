using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Services;

public sealed record LoginSecurityResult(
    User? User,
    bool RequiresTwoFactor,
    OtpRequestResult? TwoFactorChallenge,
    bool PasswordExpired);
