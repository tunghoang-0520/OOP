using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng các tính năng lâm sàng và xả kho:
/// - UT22: BR11 Trợ lý An toàn Lâm sàng (trùng hoạt chất Paracetamol, tương tác Diosmectite ↔ Amoxicillin).
/// - UT23: BR12 GoF Strategy #4 NearExpiryClearanceStrategy (BVA biên 99,999 vs 100,000, trần 150,000 &amp; OCP Resolver 4 chiến lược).
/// </summary>
public sealed class ClinicalSafetyAndForecastTests
{
    [Fact]
    public void UT22_ClinicalSafetyAdvisor_DetectsDuplicateIngredientAndInteraction()
    {
        // Arrange
        var panadol = CreateDrug(1, "TH001", "Panadol Extra", "Paracetamol 500mg, Caffeine 65mg", false);
        var efferalgan = CreateDrug(2, "TH002", "Efferalgan 500mg", "Paracetamol 500mg", false);
        var amoxicillin = CreateDrug(4, "TH004", "Amoxicillin 500mg", "Amoxicillin", true);
        var smecta = CreateDrug(10, "TH010", "Smecta", "Diosmectite", false);

        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(1)).Returns(panadol);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(2)).Returns(efferalgan);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(4)).Returns(amoxicillin);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(10)).Returns(smecta);

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Dược sĩ An", UserRole.Pharmacist);

        var advisor = new ClinicalSafetyAdvisor(inventoryQueryMock.Object, userContext);

        // Act 1 — Giỏ hàng kích hoạt đồng thời 2 nhóm cảnh báo: Trùng Paracetamol + Tương tác Smecta↔Amoxicillin
        ClinicalSafetyReport riskyReport = advisor.EvaluateCart([1, 2, 4, 10]);

        // Assert 1 — Thứ tự giảm dần theo Severity: Critical trước Warning
        Assert.True(riskyReport.HasCritical);
        Assert.Equal(2, riskyReport.Warnings.Count);
        Assert.Equal(ClinicalWarningSeverity.Critical, riskyReport.Warnings[0].Severity);
        Assert.Equal(ClinicalWarningSeverity.Warning, riskyReport.Warnings[1].Severity);
        Assert.Contains(riskyReport.Warnings, w => w.Category.Contains("Trùng hoạt chất", StringComparison.OrdinalIgnoreCase)
            && w.Title.Contains("Paracetamol", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(riskyReport.Warnings, w => w.Category.Contains("Tương tác thuốc", StringComparison.OrdinalIgnoreCase)
            && w.Detail.Contains("Smecta", StringComparison.OrdinalIgnoreCase)
            && w.Detail.Contains("Amoxicillin", StringComparison.OrdinalIgnoreCase));

        // Act & Assert 2 — Giỏ an toàn (Panadol + Smecta) trả về 0 cảnh báo
        ClinicalSafetyReport safeReport = advisor.EvaluateCart([1, 10]);
        Assert.False(safeReport.HasWarnings);
        Assert.False(safeReport.HasCritical);
        Assert.Empty(safeReport.Warnings);
    }

    [Fact]
    public void UT23_NearExpiryClearanceStrategy_EnforcesBoundariesPrecisionAndOcpResolver()
    {
        // Arrange
        var noDiscount = new NoDiscountStrategy();
        var memberTier = new MemberTierDiscountStrategy();
        var bulkOrder = new BulkOrderDiscountStrategy();
        var nearExpiry = new NearExpiryClearanceStrategy();
        var resolver = new DiscountStrategyResolver([noDiscount, memberTier, bulkOrder, nearExpiry]);

        Invoice belowMin = CreateDraftInvoice("HD-UT23-99999", 99_999m);
        Invoice atMin = CreateDraftInvoice("HD-UT23-100K", 100_000m);
        Invoice midpoint = CreateDraftInvoice("HD-UT23-MID", 123_455m);     // 12,345.5 -> 12,346m
        Invoice atCap = CreateDraftInvoice("HD-UT23-1M5", 1_500_000m);      // 150,000m
        Invoice aboveCap = CreateDraftInvoice("HD-UT23-2M", 2_000_000m);    // 200,000m -> trần 150,000m

        // Act & Assert 1 — BVA & làm tròn decimal MidpointRounding.AwayFromZero
        Assert.Equal("NEAR_EXPIRY_10", nearExpiry.Code);
        Assert.Equal(0m, nearExpiry.CalculateDiscount(belowMin, customer: null));
        Assert.Equal(10_000m, nearExpiry.CalculateDiscount(atMin, customer: null));
        Assert.Equal(12_346m, nearExpiry.CalculateDiscount(midpoint, customer: null));
        Assert.Equal(150_000m, nearExpiry.CalculateDiscount(atCap, customer: null));
        Assert.Equal(150_000m, nearExpiry.CalculateDiscount(aboveCap, customer: null));

        // Act & Assert 2 — OCP Resolver tự nhận 4 chiến lược không cần sửa Resolver
        Assert.Equal(4, resolver.GetAllStrategies().Count);
        Assert.Same(nearExpiry, resolver.Resolve("near_expiry_10"));
        Assert.Same(nearExpiry, resolver.Resolve("NEAR_EXPIRY_10"));
    }

    private static DrugSummaryDto CreateDrug(
        int id,
        string code,
        string name,
        string activeIngredient,
        bool isRx,
        int minStock = 10,
        int availableStock = 50)
    {
        return new DrugSummaryDto(
            DrugId: id,
            DrugCode: code,
            DrugName: name,
            DrugGroupId: 1,
            ActiveIngredient: activeIngredient,
            Unit: "Hộp",
            ListPrice: 25_000m,
            MinimumStockLevel: minStock,
            TotalAvailableStock: availableStock,
            IsActive: true);
    }

    private static Invoice CreateDraftInvoice(string code, decimal subtotal)
    {
        var saleDate = new DateTime(2026, 11, 25, 10, 0, 0);
        var invoice = new Invoice(code, saleDate, createdByUserId: 3);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 1, historicalUnitPrice: subtotal, historicalCostPrice: 0m, now: saleDate);
        return invoice;
    }
}
