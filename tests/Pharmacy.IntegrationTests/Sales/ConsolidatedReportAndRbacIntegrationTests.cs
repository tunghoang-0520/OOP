using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.IntegrationTests.Sales;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (01_CreateSchema_3NF.sql + 02_SeedData_120Plus.sql)
/// kiểm chứng Báo cáo Tổng hợp liên phân hệ BC05 (IT07) và Phân quyền RBAC 3 vai trò tại tầng Service (IT10).
/// </summary>
[Collection(SalesIntegrationCollection.Name)]
public sealed class ConsolidatedReportAndRbacIntegrationTests
{
    private readonly SalesIntegrationTestDatabase _db;

    public ConsolidatedReportAndRbacIntegrationTests(SalesIntegrationTestDatabase db)
    {
        _db = db;
    }

    [Fact]
    public void IT07_ConsolidatedReport_BC05_MatchesHandCalculatedSeedNumbersAndExcludesCancelledInvoices()
    {
        // Arrange — Nạp sạch Seed Data (02_SeedData_120Plus.sql);
        // Kỳ báo cáo: 01/09/2026 – 01/12/2026 (7 HĐ Completed, 1 Cancelled, 5 PN Completed, 1 PXH Completed, 1 PDT Completed)
        _db.ResetToCleanSeed();

        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsAdmin();

        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);

        // Act — Gọi trực tiếp ConsolidatedReportService (BC05 + đối chiếu chéo BC03 & BC04)
        ConsolidatedProfitSummaryDto bc05 = scope.ConsolidatedReportService.GetGrossProfitReport(fromDate, toDate);
        IReadOnlyList<RevenueReportRow> bc03All = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate);
        PrescriptionSalesReportResult bc04Rx = scope.ConsolidatedReportService.GetPrescriptionSalesReport(fromDate, toDate, "RX");
        PrescriptionSalesReportResult bc04All = scope.ConsolidatedReportService.GetPrescriptionSalesReport(fromDate, toDate, "ALL");

        // Assert BC05 — 100% hằng số tính tay (đồng bộ trừ TH-202611-001 Completed 60,000đ, hoàn COGS 45,000đ, loại trừ Draft & Cancelled)
        Assert.Equal(7, bc05.CompletedInvoiceCount);
        Assert.Equal(1, bc05.CancelledInvoiceCount);
        Assert.Equal(1_420_000m, bc05.TotalSubtotal);
        Assert.Equal(55_000m, bc05.TotalDiscount);
        Assert.Equal(60_000m, bc05.TotalReturnRefund);       // TH-202611-001 (Completed, RestockToInventory = 1)
        Assert.Equal(1_305_000m, bc05.NetRevenue);           // 1,365,000 - 60,000
        Assert.Equal(1_017_750m, bc05.TotalCogs);            // 1,062,750 - 45,000 (RestockToInventory = 1)
        Assert.Equal(450_000m, bc05.TotalDisposalLoss);      // XH-202610-001 (Approved TV1)
        Assert.Equal(394_273_125m, bc05.TotalImportValue);   // 5 ImportReceipt Completed (TV1)
        Assert.Equal(-162_750m, bc05.GrossProfit);           // 1,305,000 - 1,017,750 - 450,000
        Assert.Equal(-12.47m, bc05.GrossProfitMarginPercent); // ROUND(-162,750 / 1,305,000 * 100, 2)
        Assert.Equal(102, bc05.DrugDetails.Count);

        // Assert đối chiếu chéo BC03 — Tổng và theo nhân viên (đã trừ hoàn đổi trả TH-202611-001 trên HD #6 / NV #3)
        Assert.Equal(7, bc03All.Sum(r => r.InvoiceCount));
        Assert.Equal(60_000m, bc03All.Sum(r => r.TotalReturnRefund));
        Assert.Equal(1_305_000m, bc03All.Sum(r => r.NetRevenue));
        Assert.Equal(1_017_750m, bc03All.Sum(r => r.TotalCogs));
        Assert.Equal(287_250m, bc03All.Sum(r => r.GrossProfit));

        Assert.Equal(200_000m, bc03All.Where(r => r.CreatedByUserId == 1).Sum(r => r.NetRevenue));
        Assert.Equal(670_000m, bc03All.Where(r => r.CreatedByUserId == 3).Sum(r => r.NetRevenue));
        Assert.Equal(435_000m, bc03All.Where(r => r.CreatedByUserId == 5).Sum(r => r.NetRevenue));

        // Assert đối chiếu chéo BC04 — Báo cáo Đơn thuốc (Rx / OTC)
        Assert.Equal(7, bc04Rx.TotalInvoiceCount);
        Assert.Equal(1, bc04Rx.PrescriptionInvoiceCount);
        Assert.Equal(6, bc04Rx.OtcOnlyInvoiceCount);
        Assert.Equal(3, bc04Rx.TotalPrescriptionUnits);
        Assert.Equal(195_000m, bc04Rx.PrescriptionRevenue);
        Assert.Equal(1_225_000m, bc04Rx.OtcRevenue);
        Assert.Equal(13.73m, bc04Rx.PrescriptionRevenueSharePercent);
        Assert.Single(bc04Rx.Items);
        Assert.Equal("HD-202610-001", bc04Rx.Items[0].InvoiceCode);
        Assert.Equal("TH101", bc04Rx.Items[0].DrugCode);
        Assert.True(bc04Rx.Items[0].IsPrescriptionDrug);
        Assert.Equal(3, bc04Rx.Items[0].Quantity);
        Assert.Equal(195_000m, bc04Rx.Items[0].LineTotal);
        Assert.Equal(7, bc04All.Items.Count);
    }

    [Fact]
    public void IT10_RbacAtServiceLayer_EnforcesAdminPharmacistAndWarehouseManagerPermissionsDirectly()
    {
        // Arrange — Nạp sạch Seed Data; kiểm chứng RBAC gọi thẳng tầng Service/Facade (vượt UI) với đủ 3 vai trò
        _db.ResetToCleanSeed();

        using SalesIntegrationScope scope = _db.CreateScope();
        var referenceTime = new DateTime(2026, 12, 1, 10, 0, 0);

        // 1. Vai trò Pharmacist (banhang01): bị CHẶN hủy hóa đơn & bị CHẶN xem BC05
        scope.SignInAsPharmacist();

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.SalesService.CancelInvoice(8, "Dược sĩ tự hủy vượt UI", referenceTime));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.ConsolidatedReportService.GetGrossProfitReport(new DateTime(2026, 9, 1), new DateTime(2026, 12, 1)));

        // Xác nhận DB không hề thay đổi khi bị chặn RBAC
        Assert.Equal(DocumentStatus.Completed, _db.GetInvoiceSnapshot(8)!.Status);
        Assert.Equal(45, _db.GetBatchSnapshot(62).QuantityOnHand);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);

        // 2. Vai trò WarehouseManager (kho01): bị CHẶN bán hàng CompleteSale & bị CHẶN hủy hóa đơn
        scope.SignInAsWarehouseManager();

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
                InvoiceCode: "HD-IT10-BLOCKED-WH",
                Items: [new SaleItemRequest(DrugId: 1, Quantity: 2)],
                CustomerId: 4,
                SaleDate: referenceTime)));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.SalesService.CancelInvoice(8, "Thủ kho tự hủy vượt UI", referenceTime));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.ConsolidatedReportService.GetPrescriptionSalesReport(new DateTime(2026, 9, 1), new DateTime(2026, 12, 1)));

        Assert.Equal(8, _db.GetInvoiceCount());
        Assert.False(_db.InvoiceCodeExists("HD-IT10-BLOCKED-WH"));
        Assert.Equal(45, _db.GetBatchSnapshot(62).QuantityOnHand);

        // 3. Vai trò Admin (admin): ĐƯỢC PHÉP chạy cả CompleteSale, CancelInvoice và xem BC05
        scope.SignInAsAdmin();

        // Bán 2 hộp TH001 (2 * 20,000 = 40,000 -> +4 điểm) cho KH004 (99đ -> 103đ thăng hạng Silver!)
        CompleteSaleResult saleResult = scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-IT10-ADMIN-OK",
            Items: [new SaleItemRequest(DrugId: 1, Quantity: 2)],
            CustomerId: 4,
            DiscountStrategyCode: NoDiscountStrategy.StrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            SaleDate: referenceTime));

        Assert.Equal(DocumentStatus.Completed, saleResult.Invoice.Status);
        Assert.Equal(40_000m, saleResult.Invoice.TotalAmount);
        Assert.Equal(4, saleResult.PointsEarned);
        Assert.Equal(CustomerTier.Standard, saleResult.PreviousTier);
        Assert.Equal(CustomerTier.Silver, saleResult.CurrentTier);

        Assert.Equal(33, _db.GetBatchSnapshot(1).QuantityOnHand);
        DbCustomerSnapshot customer4AfterSale = _db.GetCustomerSnapshot(4);
        Assert.Equal(103, customer4AfterSale.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customer4AfterSale.MemberTier);

        // Admin tiếp tục hủy chính hóa đơn vừa lập trong hạn 1 giờ -> hoàn tồn Lô #1 về 35 & hạ hạng KH004 về 99 Standard
        scope.SalesService.CancelInvoice(saleResult.Invoice.Id, "Admin hủy hóa đơn kiểm chứng RBAC IT10", referenceTime.AddHours(1));

        Assert.Equal(DocumentStatus.Cancelled, _db.GetInvoiceSnapshot(saleResult.Invoice.Id)!.Status);
        Assert.Equal(35, _db.GetBatchSnapshot(1).QuantityOnHand);
        DbCustomerSnapshot customer4AfterCancel = _db.GetCustomerSnapshot(4);
        Assert.Equal(99, customer4AfterCancel.LoyaltyPoints);
        Assert.Equal(CustomerTier.Standard, customer4AfterCancel.MemberTier);

        // Admin xem BC05 thành công (7 HĐ Completed giữ nguyên, 2 HĐ Cancelled gồm 1 seed + 1 vừa hủy)
        ConsolidatedProfitSummaryDto bc05After = scope.ConsolidatedReportService.GetGrossProfitReport(
            new DateTime(2026, 9, 1),
            new DateTime(2026, 12, 1));
        Assert.Equal(7, bc05After.CompletedInvoiceCount);
        Assert.Equal(2, bc05After.CancelledInvoiceCount);
        Assert.Equal(60_000m, bc05After.TotalReturnRefund);
        Assert.Equal(-162_750m, bc05After.GrossProfit);
    }
}
