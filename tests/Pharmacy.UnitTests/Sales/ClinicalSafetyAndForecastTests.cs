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
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng 3 tính năng mở rộng đặc sắc:
/// - UT21: BR07+ Dị ứng chéo theo nhóm dược lý (Beta-lactam &amp; NSAID).
/// - UT22: BR11 Trợ lý An toàn Lâm sàng (Dị ứng chéo, trùng hoạt chất Paracetamol, tương tác Diosmectite ↔ Amoxicillin).
/// - UT23: BR12 GoF Strategy #4 NearExpiryClearanceStrategy (BVA biên 99,999 vs 100,000, trần 150,000 &amp; OCP Resolver 4 chiến lược).
/// - UT24: F2.4.2 Dự báo Nhập hàng Thông minh (AvgDailySales, DaysOfSupply, SuggestedReorderQty &amp; RBAC chặn Pharmacist).
/// </summary>
public sealed class ClinicalSafetyAndForecastTests
{
    [Fact]
    public void UT21_KhachHang_CrossReactivityAllergy_BlocksSamePharmacologicalFamily()
    {
        // Arrange
        var penicillinCustomer = new Customer(
            customerCode: "KH003",
            fullName: "Lê Minh Cường",
            allergyHistory: "Penicillin",
            loyaltyPoints: 60,
            id: 3);

        var aspirinCustomer = new Customer(
            customerCode: "KH-NSAID",
            fullName: "Nguyễn Thị Lan",
            allergyHistory: "Aspirin",
            loyaltyPoints: 120,
            id: 9);

        // Act & Assert 1 — Dị ứng chéo họ Beta-lactam: Penicillin chặn Amoxicillin & Augmentin
        Assert.True(penicillinCustomer.HasAllergyConflict("Amoxicillin 500mg"));
        Assert.True(penicillinCustomer.HasAllergyConflict("Amoxicillin 875mg + Clavulanic Acid 125mg"));
        Assert.True(penicillinCustomer.HasAllergyConflict("Augmentin 1g"));
        Assert.False(penicillinCustomer.HasAllergyConflict("Paracetamol 500mg"));

        AllergyConflictException ex = Assert.Throws<AllergyConflictException>(() =>
            penicillinCustomer.EnsureNoAllergyConflict("Amoxicillin 500mg"));
        Assert.Equal(3, ex.CustomerId);
        Assert.Equal("Amoxicillin 500mg", ex.ActiveIngredient);

        // Act & Assert 2 — Dị ứng chéo họ NSAID: Aspirin chặn Ibuprofen & Diclofenac, cho phép Diosmectite
        Assert.True(aspirinCustomer.HasAllergyConflict("Ibuprofen 400mg"));
        Assert.True(aspirinCustomer.HasAllergyConflict("Diclofenac Sodium 50mg"));
        Assert.False(aspirinCustomer.HasAllergyConflict("Diosmectite 3g"));
    }

    [Fact]
    public void UT22_ClinicalSafetyAdvisor_DetectsCrossAllergyDuplicateIngredientAndInteraction()
    {
        // Arrange
        var customer = new Customer(
            customerCode: "KH003",
            fullName: "Lê Minh Cường",
            allergyHistory: "Penicillin",
            id: 3);

        var panadol = CreateDrug(1, "TH001", "Panadol Extra", "Paracetamol 500mg, Caffeine 65mg", false);
        var efferalgan = CreateDrug(2, "TH002", "Efferalgan 500mg", "Paracetamol 500mg", false);
        var amoxicillin = CreateDrug(4, "TH004", "Amoxicillin 500mg", "Amoxicillin", true);
        var smecta = CreateDrug(10, "TH010", "Smecta", "Diosmectite", false);

        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(1)).Returns(panadol);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(2)).Returns(efferalgan);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(4)).Returns(amoxicillin);
        inventoryQueryMock.Setup(s => s.GetDrugInfo(10)).Returns(smecta);

        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        customerRepoMock.Setup(r => r.GetById(3, null)).Returns(customer);

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Dược sĩ An", UserRole.Pharmacist);

        var advisor = new ClinicalSafetyAdvisor(inventoryQueryMock.Object, customerRepoMock.Object, userContext);

        // Act 1 — Giỏ hàng kích hoạt đồng thời cả 3 nhóm cảnh báo: Dị ứng chéo + Trùng Paracetamol + Tương tác Smecta↔Amoxicillin
        ClinicalSafetyReport riskyReport = advisor.EvaluateCart([1, 2, 4, 10], customerId: 3);

        // Assert 1 — Thứ tự giảm dần theo Severity: Critical trước Warning
        Assert.True(riskyReport.HasCritical);
        Assert.Equal(3, riskyReport.Warnings.Count);
        Assert.Equal(ClinicalWarningSeverity.Critical, riskyReport.Warnings[0].Severity);
        Assert.Equal(ClinicalWarningSeverity.Critical, riskyReport.Warnings[1].Severity);
        Assert.Equal(ClinicalWarningSeverity.Warning, riskyReport.Warnings[2].Severity);
        Assert.Contains(riskyReport.Warnings, w => w.Category.Contains("BR07+", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(riskyReport.Warnings, w => w.Category.Contains("Trùng hoạt chất", StringComparison.OrdinalIgnoreCase)
            && w.Title.Contains("Paracetamol", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(riskyReport.Warnings, w => w.Category.Contains("Tương tác thuốc", StringComparison.OrdinalIgnoreCase)
            && w.Detail.Contains("Smecta", StringComparison.OrdinalIgnoreCase)
            && w.Detail.Contains("Amoxicillin", StringComparison.OrdinalIgnoreCase));

        // Act & Assert 2 — Giỏ an toàn (Panadol + Smecta, khách lẻ) trả về 0 cảnh báo
        ClinicalSafetyReport safeReport = advisor.EvaluateCart([1, 10], customerId: null);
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

    [Fact]
    public void UT24_SmartReorderForecastService_CalculatesExactDaysOfSupplyPrioritiesAndEnforcesRbac()
    {
        // Arrange — Kỳ phân tích 30 ngày (01/11/2026 – 30/11/2026), mục tiêu phủ tồn 30 ngày
        var fromDate = new DateTime(2026, 11, 1);
        var toDate = new DateTime(2026, 11, 30);

        var activeDrugs = new List<DrugSummaryDto>
        {
            CreateDrug(1, "TH001", "Panadol Extra", "Paracetamol", false, minStock: 20, availableStock: 15),
            CreateDrug(2, "TH002", "Efferalgan 500mg", "Paracetamol", false, minStock: 10, availableStock: 40),
            CreateDrug(3, "TH003", "Berocca", "Vitamin B, C", false, minStock: 10, availableStock: 100)
        };

        var consolidatedRows = new List<ConsolidatedInventoryProfitRow>
        {
            // TH001: Tồn 15 <= Min 20, bán 60/30n = 2.00/ngày, DoS = 7.5 ngày, đề xuất = max(40, 60) - 15 = 45 -> Urgent
            new(1, "TH001", "Panadol Extra", "Hộp", false, 100, 1_500_000m, 60, 1_500_000m, 900_000m, 0, 0m, 15),
            // TH002: Tồn 40 > Min 10, bán 60/30n = 2.00/ngày, DoS = 20.0 ngày (< 30), đề xuất = 60 - 40 = 20 -> ReorderSoon
            new(2, "TH002", "Efferalgan 500mg", "Hộp", false, 100, 1_600_000m, 60, 1_800_000m, 960_000m, 0, 0m, 40),
            // TH003: Tồn 100 > Min 10, bán 60/30n = 2.00/ngày, DoS = 50.0 ngày (>= 30), đề xuất = 0 -> Stable
            new(3, "TH003", "Berocca", "Tuýp", false, 160, 3_200_000m, 60, 3_600_000m, 1_200_000m, 0, 0m, 100)
        };

        var consolidatedSummary = new ConsolidatedProfitSummaryDto(
            FromDate: fromDate,
            ToDate: toDate,
            CompletedInvoiceCount: 12,
            CancelledInvoiceCount: 0,
            TotalSubtotal: 6_900_000m,
            TotalDiscount: 0m,
            NetRevenue: 6_900_000m,
            TotalCogs: 3_060_000m,
            TotalDisposalLoss: 0m,
            TotalImportValue: 6_300_000m,
            GrossProfit: 3_840_000m,
            GrossProfitMarginPercent: 55.65m,
            DrugDetails: consolidatedRows);

        var reportRepoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        reportRepoMock.Setup(r => r.GetConsolidatedProfitReport(fromDate, toDate, null)).Returns(consolidatedSummary);

        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        inventoryQueryMock.Setup(s => s.SearchAvailableDrugs(null, null, null)).Returns(activeDrugs);

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);

        var forecastService = new SmartReorderForecastService(
            reportRepoMock.Object,
            inventoryQueryMock.Object,
            userContext);

        // Act 1 — Admin chạy dự báo thành công với số liệu khớp tính tay tuyệt đối
        SmartForecastSummary result = forecastService.GenerateReorderForecast(fromDate, toDate, targetCoverDays: 30);

        // Assert 1
        Assert.Equal(30, result.PeriodDays);
        Assert.Equal(1, result.UrgentCount);
        Assert.Equal(1, result.ReorderSoonCount);
        Assert.Equal(1, result.StableCount);
        Assert.Equal(65, result.TotalSuggestedUnits);
        Assert.Equal(3, result.Suggestions.Count);

        DrugReorderSuggestion urgent = result.Suggestions[0];
        Assert.Equal("TH001", urgent.DrugCode);
        Assert.Equal(ReorderPriority.Urgent, urgent.Priority);
        Assert.Equal(2.00m, urgent.AvgDailySales);
        Assert.Equal(7.5m, urgent.DaysOfSupply);
        Assert.Equal(45, urgent.SuggestedReorderQty);

        DrugReorderSuggestion soon = result.Suggestions[1];
        Assert.Equal("TH002", soon.DrugCode);
        Assert.Equal(ReorderPriority.ReorderSoon, soon.Priority);
        Assert.Equal(20.0m, soon.DaysOfSupply);
        Assert.Equal(20, soon.SuggestedReorderQty);

        DrugReorderSuggestion stable = result.Suggestions[2];
        Assert.Equal("TH003", stable.DrugCode);
        Assert.Equal(ReorderPriority.Stable, stable.Priority);
        Assert.Equal(50.0m, stable.DaysOfSupply);
        Assert.Equal(0, stable.SuggestedReorderQty);

        // Act & Assert 2 — RBAC chặn Pharmacist gọi thẳng Service (60% Admin / 40% User)
        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "duocsi01", "Dược sĩ An", UserRole.Pharmacist);

        var strictRepoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        var restrictedService = new SmartReorderForecastService(
            strictRepoMock.Object,
            inventoryQueryMock.Object,
            pharmacistContext);

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            restrictedService.GenerateReorderForecast(fromDate, toDate, targetCoverDays: 30));
        strictRepoMock.Verify(
            r => r.GetConsolidatedProfitReport(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork?>()),
            Times.Never);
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
            IsPrescriptionOnly: isRx,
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
