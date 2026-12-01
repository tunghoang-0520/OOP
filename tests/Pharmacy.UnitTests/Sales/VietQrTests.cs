using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

public sealed class VietQrTests
{
    [Fact]
    public void ComputeCrc16CcittFalse_MatchesStandardVector()
    {
        ushort crc = VietQrPayloadBuilder.ComputeCrc16CcittFalse("123456789");
        Assert.Equal(0x29B1, crc);
    }

    [Fact]
    public void NormalizeTransferContent_StripsVietnameseDiacriticsAndTruncates()
    {
        string normalized = VietQrPayloadBuilder.NormalizeTransferContent("Thanh toán Đỗ", "HD-123456");
        Assert.Equal("Thanh toan Do HD-123456", normalized);

        string longNormalized = VietQrPayloadBuilder.NormalizeTransferContent(
            "PHARMCARE-LONG-PREFIX",
            "HD-1234567890123456789012345678901234567890");
        Assert.True(longNormalized.Length <= VietQrPayloadBuilder.MaxTransferContentLength);
    }

    [Fact]
    public void Build_GeneratesValidEmvCoVietQrPayloadWithExactAmountAndInvoiceCode()
    {
        var setting = new VietQrSetting(
            bankBin: "970436",
            bankShortName: "Vietcombank",
            accountNumber: "0123456789",
            accountName: "NHA THUOC PHARMCARE PRO",
            transferPrefix: "PHARMCARE");

        VietQrPayloadResult result = VietQrPayloadBuilder.Build(setting, "HD-998877", 155_000m);

        Assert.Equal(155_000m, result.Amount);
        Assert.Equal("HD-998877", result.InvoiceCode);
        Assert.Equal("PHARMCARE HD-998877", result.TransferContent);
        Assert.StartsWith("000201010212", result.QrPayload);
        Assert.Contains("A000000727", result.QrPayload);
        Assert.Contains("970436", result.QrPayload);
        Assert.Contains("0123456789", result.QrPayload);
        Assert.Contains("QRIBFTTA", result.QrPayload);
        Assert.Contains("5303704", result.QrPayload);
        Assert.Contains("5406155000", result.QrPayload);
        Assert.Contains("5802VN", result.QrPayload);
        Assert.Contains("PHARMCARE HD-998877", result.QrPayload);

        string payloadWithoutCrc = result.QrPayload[..^4];
        string actualCrc = result.QrPayload[^4..];
        ushort expectedCrc = VietQrPayloadBuilder.ComputeCrc16CcittFalse(payloadWithoutCrc);
        Assert.Equal(expectedCrc.ToString("X4"), actualCrc);
    }

    [Fact]
    public void VietQrSetting_ValidatesBankBinAndAccountNumber()
    {
        Assert.Throws<ValidationDomainException>(() =>
            new VietQrSetting("97043", "VCB", "0123456789", "NHA THUOC"));

        Assert.Throws<ValidationDomainException>(() =>
            new VietQrSetting("97043A", "VCB", "0123456789", "NHA THUOC"));

        Assert.Throws<ValidationDomainException>(() =>
            new VietQrSetting("970436", "VCB", "123", "NHA THUOC"));

        Assert.Throws<ValidationDomainException>(() =>
            new VietQrSetting("970436", "VCB", "0123 4567", "NHA THUOC"));

        Assert.Throws<ValidationDomainException>(() =>
            new VietQrSetting("970436", "VCB", "0123456789", ""));
    }

    [Fact]
    public void VietQrService_EnforcesRbacAndUnconfiguredRule()
    {
        var repo = new Mock<IVietQrSettingRepository>();
        VietQrSetting? stored = null;
        repo.Setup(r => r.GetCurrent(null)).Returns(() => stored);
        repo.Setup(r => r.Upsert(It.IsAny<VietQrSetting>(), null))
            .Returns((VietQrSetting s, Pharmacy.Shared.Contracts.IUnitOfWork? _) =>
            {
                stored = s;
                return s;
            });

        var pharmacistContext = new Mock<ICurrentUserContext>();
        pharmacistContext.SetupGet(c => c.IsAuthenticated).Returns(true);
        pharmacistContext.SetupGet(c => c.UserId).Returns(3);
        pharmacistContext.SetupGet(c => c.Role).Returns(UserRole.Pharmacist);

        var pharmacistSvc = new VietQrService(repo.Object, pharmacistContext.Object);

        // Pharmacist cannot save bank settings
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistSvc.SaveSetting("970436", "Vietcombank", "0123456789", "NHA THUOC", "PHARMCARE"));

        // Unconfigured setting throws BusinessRuleException on generate
        Assert.Throws<BusinessRuleException>(() =>
            pharmacistSvc.GenerateDynamicQr("HD-100001", 50_000m));

        // Admin can save settings
        var adminContext = new Mock<ICurrentUserContext>();
        adminContext.SetupGet(c => c.IsAuthenticated).Returns(true);
        adminContext.SetupGet(c => c.UserId).Returns(1);
        adminContext.SetupGet(c => c.Role).Returns(UserRole.Admin);

        var adminSvc = new VietQrService(repo.Object, adminContext.Object);
        VietQrSetting saved = adminSvc.SaveSetting("970422", "MBBank", "9988776655", "NHA THUOC A", "PM");
        Assert.Equal("970422", saved.BankBin);
        Assert.Equal(1, saved.UpdatedByUserId);

        // Pharmacist can now generate dynamic QR
        VietQrPayloadResult qr = pharmacistSvc.GenerateDynamicQr("HD-100001", 50_000m);
        Assert.Equal("970422", qr.BankBin);
        Assert.Equal("PM HD-100001", qr.TransferContent);
    }
}
