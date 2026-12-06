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

    [Fact]
    public void MatchItems_DistinguishesShortTokens_NormalizesGramToMg_AndPrefersInStock()
    {
        var catalog = new List<DrugSummaryDto>
        {
            new(10, "TH010", "Vitamin B1 100mg", 1, "Thiamin", "Hộp", 20_000m, 10, 20, true),
            new(11, "TH011", "Vitamin C 500mg", 1, "Acid ascorbic", "Hộp", 25_000m, 10, 15, true),
            new(12, "TH012", "Augmentin 1000mg (Hết hàng)", 2, "Amoxicillin, Acid clavulanic", "Hộp", 180_000m, 5, 0, true),
            new(13, "TH013", "Augmentin 1000mg (Còn hàng)", 2, "Amoxicillin, Acid clavulanic", "Hộp", 185_000m, 5, 12, true)
        };

        var queryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryMock.Setup(q => q.SearchAvailableDrugs(null, null)).Returns(catalog);

        var matcher = new PrescriptionDrugMatcher(queryMock.Object);
        IReadOnlyList<MatchedPrescriptionItemDto> matched = matcher.MatchItems(
        [
            new PrescriptionScanItemInput("Vitamin C", "500mg", 2, "Ngày 1 viên", "Acid ascorbic"),
            new PrescriptionScanItemInput("Augmentin 1g", "1g", 14, "Sáng 1v, chiều 1v", "Amoxicillin")
        ]);

        Assert.Equal(2, matched.Count);
        Assert.Equal(11, matched[0].MatchedDrugId);
        Assert.Equal(2, matched[0].Quantity);
        Assert.Equal(13, matched[1].MatchedDrugId);
        Assert.Equal(14, matched[1].Quantity);
    }

    [Fact]
    public void MatchItems_ConvertsUnitBetweenVienViHop_UsingCatalogPackaging()
    {
        var catalog = new List<DrugSummaryDto>
        {
            new(1, "TH001", "CETIRIZIN 10MG TRƯỜNG THỌ 10X10", 1, "Cetirizin 10mg", "Hộp", 40_000m, 10, 50, true),
            new(2, "TH002", "HISTALONG - L 5MG 2X10", 1, "Levocetirizine 5mg", "Vỉ", 19_000m, 10, 30, true),
            new(3, "TH003", "EXOPADIN 60MG 3X10", 1, "Fexofenadin 60mg", "Hộp", 60_000m, 10, 20, true)
        };

        var queryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryMock.Setup(q => q.SearchAvailableDrugs(null, null)).Returns(catalog);

        var matcher = new PrescriptionDrugMatcher(queryMock.Object);
        IReadOnlyList<MatchedPrescriptionItemDto> matched = matcher.MatchItems(
        [
            new PrescriptionScanItemInput("Cetirizin 10mg", "10mg", 20, "Uống 1v/ngày", "Cetirizin", "Viên"),
            new PrescriptionScanItemInput("Histalong 5mg", "5mg", 15, "Uống 1v/ngày", "Levocetirizine", "Viên"),
            new PrescriptionScanItemInput("Exopadin 60mg", "60mg", 4, "Uống 1v/ngày", "Fexofenadin", "Vỉ")
        ]);

        Assert.Equal(3, matched.Count);
        // 20 viên / (10x10 = 100 viên/hộp) => ceil = 1 hộp
        Assert.Equal(1, matched[0].Quantity);
        Assert.Equal(20, matched[0].ExtractedQuantity);
        Assert.Equal("Viên", matched[0].ExtractedUnit);
        // 15 viên / (10 viên/vỉ) => ceil = 2 vỉ
        Assert.Equal(2, matched[1].Quantity);
        // 4 vỉ / (3 vỉ/hộp) => ceil = 2 hộp
        Assert.Equal(2, matched[2].Quantity);
    }
}
