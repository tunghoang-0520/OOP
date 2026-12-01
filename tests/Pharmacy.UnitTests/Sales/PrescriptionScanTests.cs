using Moq;
using Pharmacy.Sales.Contracts;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests kiểm chứng tính năng Quét đơn thuốc AI / QR nạp nhanh vào POS:
/// - Phân tích đa định dạng QR (Strategy Pattern: JSON, mã nội bộ RX:, URL).
/// - Đối chiếu tên thuốc / hoạt chất với danh mục kho (PrescriptionDrugMatcher).
/// - Kiểm soát RBAC (chỉ Admin/Pharmacist) khi gọi PrescriptionScanService.
/// </summary>
public sealed class PrescriptionScanTests
{
    [Fact]
    public async Task ScanImageAndParseQr_MatchCatalogDrugsAndEnforceRbac()
    {
        // Arrange
        var catalog = new List<DrugSummaryDto>
        {
            new(1, "TH001", "Paracetamol 500mg (Panadol Extra)", 1, "Paracetamol, Caffeine", "Hộp", 65_000m, 20, 50, true),
            new(4, "TH004", "Amoxicillin 500mg DHG", 2, "Amoxicillin", "Hộp", 55_000m, 20, 30, true)
        };

        var queryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryMock.Setup(q => q.SearchAvailableDrugs(null, null)).Returns(catalog);

        var ocrMock = new Mock<IPrescriptionOcrProvider>(MockBehavior.Strict);
        ocrMock
            .Setup(o => o.ExtractFromImageAsync(It.IsAny<byte[]>(), "image/png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrescriptionOcrExtraction(
                SourceMode: "AiVision",
                PrescribingDoctor: "BS. Trần An",
                MedicalFacility: "BV Bạch Mai",
                Diagnosis: "Cảm cúm",
                Items:
                [
                    new PrescriptionScanItemInput("Panadol Extra", "500mg", 2, "Ngày 2 lần", "Paracetamol"),
                    new PrescriptionScanItemInput("Amoxicillin 500mg", "500mg", 1, "Ngày 3 lần", "Amoxicillin")
                ]));

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);

        var service = new PrescriptionScanService(
            ocrMock.Object,
            [new JsonPrescriptionQrStrategy(), new InternalCodePrescriptionQrStrategy(), new NationalUrlPrescriptionQrStrategy()],
            new PrescriptionDrugMatcher(queryMock.Object),
            userContext);

        // Act 1 — AI Vision scan
        PrescriptionScanResult imgResult = await service.ScanImageAsync([1, 2, 3], "image/png");

        // Assert 1
        Assert.Equal("AiVision", imgResult.SourceMode);
        Assert.Equal("BS. Trần An", imgResult.PrescribingDoctor);
        Assert.Equal(2, imgResult.Items.Count);
        Assert.Equal(1, imgResult.Items[0].MatchedDrugId);
        Assert.Equal(2, imgResult.Items[0].Quantity);
        Assert.Equal(4, imgResult.Items[1].MatchedDrugId);

        // Act 2 — QR JSON & Internal Code
        PrescriptionScanResult qrResult = service.ParseQrPayload(
            """{"bac_si":"BS. Test","thong_tin_don_thuoc":[{"ten_thuoc":"Amoxicillin","so_luong":3}]}""");
        Assert.Equal("QrCode", qrResult.SourceMode);
        Assert.Single(qrResult.Items);
        Assert.Equal(4, qrResult.Items[0].MatchedDrugId);
        Assert.Equal(3, qrResult.Items[0].Quantity);

        PrescriptionScanResult internalQr = service.ParseQrPayload("RX:TH001|2|Sau an");
        Assert.Single(internalQr.Items);
        Assert.Equal(1, internalQr.Items[0].MatchedDrugId);
        Assert.Equal("Exact", internalQr.Items[0].MatchConfidence);

        // Act & Assert 3 — RBAC chặn WarehouseManager
        userContext.SetCurrentUser(2, "thukho01", "Thủ kho", UserRole.WarehouseManager);
        await Assert.ThrowsAsync<UnauthorizedAccessDomainException>(() =>
            service.ScanImageAsync([1, 2, 3], "image/png"));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.ParseQrPayload("RX:TH001|1"));
    }
}
