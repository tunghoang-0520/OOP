using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.IntegrationTests.Sales;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (18 bảng 3NF + 190 dòng Seed Data)
/// kiểm chứng đầu–cuối Đổi trả liên phân hệ + ACID Rollback + RBAC (IT13)
/// và Danh mục Khuyến mãi + BC03/BC05 sau đổi trả + xuất Excel/PDF Dự báo &amp; Xả kho (IT14).
/// </summary>
[Collection(SalesIntegrationCollection.Name)]
public sealed class SalesReturnAndPromotionIntegrationTests
{
    private readonly SalesIntegrationTestDatabase _db;

    public SalesReturnAndPromotionIntegrationTests(SalesIntegrationTestDatabase db)
    {
        _db = db;
    }

    [Fact]
    public void IT13_ReturnExchange_EndToEndRestoreTv1StockFaultRollbackAndRbacEnforcedOnRealDb()
    {
        // Arrange — Nạp sạch Seed Data 190 dòng; chọn HD #18 (HD-202611-007, Completed, 2026-11-30 22:00)
        // gồm Lô #1 (TH001, SL 6, giá bán 65,000đ, tồn seed 65) & Lô #2 (TH002, SL 4, tồn seed 22),
        // KH #2 (KH002, 240 điểm Silver). Seed có sẵn 2 phiếu đổi trả + 2 dòng chi tiết.
        _db.ResetToCleanSeed();

        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(22, _db.GetBatchSnapshot(2).QuantityOnHand);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);
        Assert.Equal(2, _db.GetReturnDocCount());
        Assert.Equal(2, _db.GetReturnLineCount());

        var returnTime = new DateTime(2026, 12, 1, 10, 0, 0); // Trong hạn <= 7 ngày (BR15)

        // 1. RBAC: WarehouseManager (kho01) bị chặn lập phiếu đổi trả ngay tại Service
        using (SalesIntegrationScope rbacScope = _db.CreateScope())
        {
            rbacScope.SignInAsWarehouseManager();

            Assert.Throws<UnauthorizedAccessDomainException>(() =>
                rbacScope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                    ReturnDocumentCode: "PDT-IT13-BLOCKED-WH",
                    OriginalInvoiceId: 18,
                    TransactionType: ReturnExchangeType.Return,
                    Reason: "Thủ kho thử lập đổi trả vượt UI",
                    Items: [new ReturnExchangeItemRequest(DrugId: 1, BatchId: 1, ReturnedQuantity: 2, RestockToInventory: true)],
                    ReturnDate: returnTime)));
        }

        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);
        Assert.Equal(2, _db.GetReturnDocCount());

        // 2. Fault-Injection ACID Rollback: tiêm lỗi ở bước trừ điểm KH sau khi TV1 đã hoàn tồn Lô #1
        FaultInjectingCustomerRepository? faultDecorator = null;
        using (SalesIntegrationScope faultScope = _db.CreateScope(inner =>
        {
            faultDecorator = new FaultInjectingCustomerRepository(inner, failOnUpdateLoyalty: true);
            return faultDecorator;
        }))
        {
            faultScope.SignInAsPharmacist();

            var rollbackObserver = new RecordingObserver<ReturnExchangeCompletedEvent>();
            faultScope.EventBus.Subscribe(rollbackObserver);

            DataAccessException ex;
            try
            {
                ex = Assert.Throws<DataAccessException>(() =>
                    faultScope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                        ReturnDocumentCode: "PDT-IT13-ROLLBACK",
                        OriginalInvoiceId: 18,
                        TransactionType: ReturnExchangeType.Return,
                        Reason: "Kiểm chứng Fault-Injection ACID Rollback IT13",
                        Items: [new ReturnExchangeItemRequest(DrugId: 1, BatchId: 1, ReturnedQuantity: 2, RestockToInventory: true)],
                        ReturnDate: returnTime)));
            }
            finally
            {
                faultScope.EventBus.Unsubscribe(rollbackObserver);
            }

            Assert.Contains("FAULT_INJECTION", ex.Message);
            Assert.NotNull(faultDecorator);
            Assert.Equal(1, faultDecorator.InjectedFailureCount);
            Assert.False(faultScope.UnitOfWork.HasActiveTransaction);
            Assert.Empty(rollbackObserver.Events);
        }

        // Xác nhận từ kết nối SQL độc lập: Rollback 100%, không cộng đúp tồn kho TV1, không có phiếu mồ côi
        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);
        Assert.Equal(2, _db.GetReturnDocCount());
        Assert.Equal(2, _db.GetReturnLineCount());
        Assert.False(_db.ReturnCodeExists("PDT-IT13-ROLLBACK"));

        // 3. Luồng chuẩn đầu–cuối: Pharmacist trả một phần 2 hộp TH001 (Lô #1, RestockToInventory = true) trên HD #18
        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsPharmacist();

        var completedObserver = new RecordingObserver<ReturnExchangeCompletedEvent>();
        scope.EventBus.Subscribe(completedObserver);

        ReturnExchangeResult result;
        try
        {
            result = scope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                ReturnDocumentCode: "PDT-IT13-OK",
                OriginalInvoiceId: 18,
                TransactionType: ReturnExchangeType.Return,
                Reason: "Khách trả lại 2 hộp nguyên tem trong vòng 24 giờ (IT13)",
                Items: [new ReturnExchangeItemRequest(DrugId: 1, BatchId: 1, ReturnedQuantity: 2, RestockToInventory: true)],
                Notes: "Hoàn tiền mặt + hoàn tồn kho Lô #1",
                ReturnDate: returnTime));
        }
        finally
        {
            scope.EventBus.Unsubscribe(completedObserver);
        }

        // Assert kết quả đầu–cuối bằng hằng số tính tay: 2 * 65,000 = 130,000đ -> trừ 13 điểm (240 -> 227)
        Assert.Equal(DocumentStatus.Completed, result.ReturnDocument.Status);
        Assert.Equal(130_000m, result.ReturnDocument.TotalRefundAmount);
        Assert.Equal(13, result.PointsDeducted);
        Assert.Equal(1, result.RestoredBatchCount);

        DbReturnDocSnapshot? persistedReturn = _db.GetReturnDocSnapshot(result.ReturnDocument.Id);
        Assert.NotNull(persistedReturn);
        Assert.Equal("PDT-IT13-OK", persistedReturn.ReturnDocumentCode);
        Assert.Equal(18, persistedReturn.OriginalInvoiceId);
        Assert.Equal(2, persistedReturn.CustomerId);
        Assert.Equal(130_000m, persistedReturn.TotalRefundAmount);
        Assert.Equal(DocumentStatus.Completed, persistedReturn.Status);

        Assert.Equal(3, _db.GetReturnDocCount());
        Assert.Equal(3, _db.GetReturnLineCount());

        // Tồn kho Lô #1 bên TV1 tăng chính xác 65 + 2 = 67; Lô #2 giữ nguyên 22
        DbBatchSnapshot batch1After = _db.GetBatchSnapshot(1);
        Assert.Equal(67, batch1After.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch1After.Status);
        Assert.Equal(22, _db.GetBatchSnapshot(2).QuantityOnHand);

        // Điểm tích lũy KH002 giảm chính xác 240 - 13 = 227 (vẫn Silver >= 100)
        DbCustomerSnapshot customerAfterReturn = _db.GetCustomerSnapshot(2);
        Assert.Equal(227, customerAfterReturn.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerAfterReturn.MemberTier);

        // Kiểm tra SL còn được phép trả cập nhật đúng (đã mua 6, đã trả 2 -> còn 4)
        IReadOnlyList<ReturnableInvoiceLineDto> remainingLines = scope.ReturnExchangeService.GetReturnableLinesForInvoice(18);
        ReturnableInvoiceLineDto batch1Line = Assert.Single(remainingLines, x => x.BatchId == 1);
        Assert.Equal(6, batch1Line.PurchasedQuantity);
        Assert.Equal(2, batch1Line.AlreadyReturnedQuantity);
        Assert.Equal(4, batch1Line.RemainingReturnableQuantity);

        // Observer phát sự kiện đúng 1 lần sau Commit
        ReturnExchangeCompletedEvent evt = Assert.Single(completedObserver.Events);
        Assert.Equal("PDT-IT13-OK", evt.ReturnDocumentCode);
        Assert.Equal(130_000m, evt.TotalRefundAmount);
        Assert.True(evt.HasRestoredStock);

        // 4. RBAC khi hủy phiếu đổi trả Completed: Pharmacist bị chặn; Admin hủy thành công trong 24h & hoàn lại điểm KH
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.ReturnExchangeService.CancelReturn(result.ReturnDocument.Id, "Dược sĩ tự hủy phiếu đổi trả", returnTime.AddHours(1)));
        Assert.Equal(DocumentStatus.Completed, _db.GetReturnDocSnapshot(result.ReturnDocument.Id)!.Status);

        scope.SignInAsAdmin();
        ReturnReceipt cancelledDoc = scope.ReturnExchangeService.CancelReturn(
            result.ReturnDocument.Id,
            "Admin hủy phiếu đổi trả nhầm trong hạn 24h (IT13)",
            returnTime.AddHours(2));

        Assert.Equal(DocumentStatus.Cancelled, cancelledDoc.Status);
        Assert.Equal(DocumentStatus.Cancelled, _db.GetReturnDocSnapshot(result.ReturnDocument.Id)!.Status);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);
        // Quan trọng (BR15): Hủy phiếu đổi trả Completed phải trừ ngược lại đúng 2 hộp đã hoàn kho về Lô #1 (67 -> 65)
        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
    }

    [Fact]
    public void IT14_PromotionCrudCheckout_Bc03Bc05AfterReturnAndForecastClearanceExports_PassEndToEnd()
    {
        // Arrange — Nạp sạch Seed Data 190 dòng (4 CTKM + 2 phiếu đổi trả mẫu)
        _db.ResetToCleanSeed();

        using SalesIntegrationScope scope = _db.CreateScope();
        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);
        var saleTime = new DateTime(2026, 12, 1, 11, 0, 0);

        // 1. PromotionService CRUD + RBAC trên SQL Server thật
        scope.SignInAsPharmacist();
        Assert.Equal(4, scope.PromotionService.Search().Count);
        Assert.Equal(2, scope.PromotionService.GetEffectivePromotions(saleTime.Date).Count);

        // Pharmacist bị chặn tạo mới CTKM (BR14 RBAC)
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.PromotionService.CreatePromotion(
                promotionCode: "KM-BLOCKED-PHARM",
                programName: "Dược sĩ không được tạo CTKM",
                discountType: PromotionDiscountType.Percentage,
                discountValue: 10m,
                maxDiscountAmount: 50_000m,
                minOrderAmount: 100_000m,
                startDate: new DateTime(2026, 11, 25),
                endDate: new DateTime(2026, 12, 10)));

        scope.SignInAsAdmin();
        Promotion createdPromo = scope.PromotionService.CreatePromotion(
            promotionCode: "KM-IT14-DEC15",
            programName: "Ưu đãi tháng 12 (-15%, trần 80k)",
            discountType: PromotionDiscountType.Percentage,
            discountValue: 15m,
            maxDiscountAmount: 80_000m,
            minOrderAmount: 200_000m,
            startDate: new DateTime(2026, 11, 25),
            endDate: new DateTime(2026, 12, 10),
            description: "Kiểm thử tích hợp CRUD Promotion IT14");

        // Cập nhật sang -20% trần 50,000đ và kiểm tra khóa mềm / mở lại
        scope.PromotionService.UpdatePromotion(
            promotionId: createdPromo.Id,
            programName: "Ưu đãi tháng 12 (-20%, trần 50k)",
            discountType: PromotionDiscountType.Percentage,
            discountValue: 20m,
            maxDiscountAmount: 50_000m,
            minOrderAmount: 200_000m,
            startDate: new DateTime(2026, 11, 25),
            endDate: new DateTime(2026, 12, 10),
            description: "Cập nhật mức giảm tối đa 50,000đ");

        scope.PromotionService.SetPromotionActive(createdPromo.Id, isActive: false);
        Assert.False(scope.PromotionService.GetById(createdPromo.Id)!.IsActive);
        scope.PromotionService.SetPromotionActive(createdPromo.Id, isActive: true);

        Promotion? reloadedPromo = scope.PromotionService.GetByCode("KM-IT14-DEC15");
        Assert.NotNull(reloadedPromo);
        Assert.Equal(20m, reloadedPromo.DiscountValue);
        Assert.Equal(50_000m, reloadedPromo.MaxDiscountAmount);
        Assert.True(reloadedPromo.IsActive);

        // 2. Áp CatalogPromotionDiscountStrategy (KM:KM-IT14-DEC15) vào CompleteSale
        // Bán 5 hộp TH001 (65,000đ, vốn Lô #1 = 45,000đ): Subtotal = 325,000đ -> 20% = 65,000đ bị chặn trần 50,000đ
        // => TotalAmount = 275,000đ, COGS = 225,000đ, Lô #1 còn 65 - 5 = 60
        scope.SignInAsPharmacist();
        string promoStrategyCode = $"{CatalogPromotionDiscountStrategy.CodePrefix}KM-IT14-DEC15";
        CompleteSaleResult saleResult = scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-IT14-PROMO",
            Items: [new SaleItemRequest(DrugId: 1, Quantity: 5)],
            CustomerId: null,
            DiscountStrategyCode: promoStrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            Notes: "Áp dụng KM-IT14-DEC15 từ danh mục Promotion",
            SaleDate: saleTime));

        Assert.Equal(DocumentStatus.Completed, saleResult.Invoice.Status);
        Assert.Equal(325_000m, saleResult.Invoice.Subtotal);
        Assert.Equal(50_000m, saleResult.Invoice.DiscountAmount);
        Assert.Equal(275_000m, saleResult.Invoice.TotalAmount);
        Assert.Equal(60, _db.GetBatchSnapshot(1).QuantityOnHand);

        // 3. Lập phiếu đổi trả có hoàn kho (RestockToInventory = true) cho 2 hộp TH001 của hóa đơn vừa lập:
        // TotalRefundAmount = 2 * 65,000 = 130,000đ; Giá vốn hoàn kho = 2 * 45,000 = 90,000đ; Lô #1 hoàn về 62
        ReturnExchangeResult returnResult = scope.ReturnExchangeService.CreateAndCompleteReturn(
            new CreateReturnExchangeRequest(
                ReturnDocumentCode: "PDT-IT14-COGS",
                OriginalInvoiceId: saleResult.Invoice.Id,
                TransactionType: ReturnExchangeType.Return,
                Reason: "Trả 2 hộp nguyên tem để kiểm chứng BC03 & BC05 trừ doanh thu + trừ COGS",
                Items: [new ReturnExchangeItemRequest(DrugId: 1, BatchId: 1, ReturnedQuantity: 2, RestockToInventory: true)],
                ReturnDate: saleTime.AddMinutes(30)));

        Assert.Equal(130_000m, returnResult.ReturnDocument.TotalRefundAmount);
        Assert.Equal(62, _db.GetBatchSnapshot(1).QuantityOnHand);

        // 4. Đối chứng 100% số liệu tính tay BC03 & BC05 sau khi có khuyến mãi + đổi trả hoàn kho
        scope.SignInAsAdmin();
        ConsolidatedProfitSummaryDto bc05 = scope.ConsolidatedReportService.GetGrossProfitReport(fromDate, toDate);
        IReadOnlyList<RevenueReportRow> bc03 = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate);

        Assert.Equal(15, bc05.CompletedInvoiceCount);
        Assert.Equal(21_231_000m, bc05.TotalSubtotal);
        Assert.Equal(906_280m, bc05.TotalDiscount);
        Assert.Equal(175_000m, bc05.TotalReturnRefund);
        Assert.Equal(20_149_720m, bc05.NetRevenue);
        Assert.Equal(14_612_000m, bc05.TotalCogs);
        Assert.Equal(1_380_000m, bc05.TotalDisposalLoss);
        Assert.Equal(4_157_720m, bc05.GrossProfit);
        Assert.Equal(20.63m, bc05.GrossProfitMarginPercent);
        Assert.Equal(bc05.TotalCogs, bc05.DrugDetails.Sum(x => x.TotalSalesCogs));

        // Đối chiếu chéo BC03 khớp 100% BC05
        Assert.Equal(15, bc03.Sum(r => r.InvoiceCount));
        Assert.Equal(175_000m, bc03.Sum(r => r.TotalReturnRefund));
        Assert.Equal(20_149_720m, bc03.Sum(r => r.NetRevenue));
        Assert.Equal(14_612_000m, bc03.Sum(r => r.TotalCogs));
        Assert.Equal(5_537_720m, bc03.Sum(r => r.GrossProfit));

        // 5. Kiểm tra xuất file .xlsx và .pdf sạch cho Dự báo nhập hàng & Kịch bản xả kho cận date (Mục 5.4)
        SmartForecastSummary forecast = scope.SmartReorderForecastService.GenerateReorderForecast(fromDate, toDate, targetCoverDays: 30);
        Assert.NotEmpty(forecast.Suggestions);
        ReportExportRequest forecastRequest = scope.SmartReorderForecastService.BuildForecastExportRequest(forecast);

        StockExpiryReportResult expiryReport = scope.InventoryReportService.GetStockAndNearExpiryReport(
            referenceDate: toDate,
            warningDays: 30,
            onlyNearExpiryOrExpired: true);
        decimal discountFactor = 1m - NearExpiryClearanceStrategy.DiscountRate;
        List<NearExpiryClearanceExportItem> clearanceItems = expiryReport.Items
            .Where(i => i.IsNearExpiry)
            .Select(i =>
            {
                decimal clearancePrice = Math.Round(i.Row.ListPrice * discountFactor, 0, MidpointRounding.AwayFromZero);
                return new NearExpiryClearanceExportItem(
                    DrugCode: i.Row.DrugCode,
                    DrugName: i.Row.DrugName,
                    BatchNumber: i.Row.BatchNumber,
                    ExpiryDate: i.Row.ExpiryDate,
                    DaysRemaining: i.DaysRemaining,
                    QuantityOnHand: i.Row.QuantityOnHand,
                    HistoricalCostPrice: i.Row.HistoricalCostPrice,
                    ListPrice: i.Row.ListPrice,
                    ClearancePrice: clearancePrice,
                    AtRiskCapital: i.StockValue,
                    ProjectedRevenue: i.Row.QuantityOnHand * clearancePrice,
                    Recommendation: $"Bật mã {NearExpiryClearanceStrategy.StrategyCode} (-10%) tại POS");
            })
            .ToList();
        Assert.Equal(3, clearanceItems.Count);
        ReportExportRequest clearanceRequest = scope.SmartReorderForecastService.BuildNearExpiryClearanceExportRequest(
            referenceDate: toDate,
            warningDays: 30,
            items: clearanceItems);

        string tempDir = Path.Combine(Path.GetTempPath(), $"Pharmacy_IT14_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            IReportExporter excelExporter = scope.ReportExporterFactory.Create("EXCEL");
            IReportExporter pdfExporter = scope.ReportExporterFactory.Create("PDF");

            string forecastXlsx = Path.Combine(tempDir, "DuBao_NhapHang.xlsx");
            string forecastPdf = Path.Combine(tempDir, "DuBao_NhapHang.pdf");
            string clearanceXlsx = Path.Combine(tempDir, "XaKho_CanDate.xlsx");
            string clearancePdf = Path.Combine(tempDir, "XaKho_CanDate.pdf");

            excelExporter.Export(forecastRequest, forecastXlsx);
            pdfExporter.Export(forecastRequest, forecastPdf);
            excelExporter.Export(clearanceRequest, clearanceXlsx);
            pdfExporter.Export(clearanceRequest, clearancePdf);

            AssertValidZipOfficeFile(forecastXlsx);
            AssertValidPdfFile(forecastPdf);
            AssertValidZipOfficeFile(clearanceXlsx);
            AssertValidPdfFile(clearancePdf);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void IT15_CancelReturnRollbackAndStockGuard_ChangeOwnPassword_UpdatePrescription_AndCrossModuleAudit_PassOnRealDb()
    {
        // Arrange — Nạp sạch 190 dòng Seed Data
        _db.ResetToCleanSeed();
        var opTime = new DateTime(2026, 12, 1, 10, 0, 0);

        // 1. Lập phiếu đổi trả có hoàn kho 2 hộp Lô #1 (65 -> 67) trên HD #18 (KH #2: 240 -> 227)
        int createdReturnId;
        using (SalesIntegrationScope setupScope = _db.CreateScope())
        {
            setupScope.SignInAsPharmacist();
            ReturnExchangeResult res = setupScope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                ReturnDocumentCode: "PDT-IT15-REV",
                OriginalInvoiceId: 18,
                TransactionType: ReturnExchangeType.Return,
                Reason: "Hoàn kho 2 hộp Lô #1 kiểm chứng hủy hoàn ngược (IT15)",
                Items: [new ReturnExchangeItemRequest(DrugId: 1, BatchId: 1, ReturnedQuantity: 2, RestockToInventory: true)],
                ReturnDate: opTime));
            createdReturnId = res.ReturnDocument.Id;
        }

        Assert.Equal(67, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(227, _db.GetCustomerSnapshot(2).LoyaltyPoints);

        // 2. Fault-Injection ACID Rollback khi Admin hủy phiếu đổi trả:
        //    DeductSpecificBatchStock đã trừ Lô #1 (67 -> 65), sau đó UpdateLoyalty ném lỗi -> Rollback 100%!
        FaultInjectingCustomerRepository? cancelFaultDecorator = null;
        using (SalesIntegrationScope faultScope = _db.CreateScope(inner =>
        {
            cancelFaultDecorator = new FaultInjectingCustomerRepository(inner, failOnUpdateLoyalty: true);
            return cancelFaultDecorator;
        }))
        {
            faultScope.SignInAsAdmin();
            Assert.Throws<DataAccessException>(() =>
                faultScope.ReturnExchangeService.CancelReturn(createdReturnId, "Tiêm lỗi khi hủy đổi trả", opTime.AddHours(1)));
            Assert.Equal(1, cancelFaultDecorator!.InjectedFailureCount);
            Assert.False(faultScope.UnitOfWork.HasActiveTransaction);
        }

        // Xác nhận Rollback sạch trên SQL Server độc lập: tồn Lô #1 vẫn 67, phiếu vẫn Completed, điểm vẫn 227
        Assert.Equal(67, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(DocumentStatus.Completed, _db.GetReturnDocSnapshot(createdReturnId)!.Status);
        Assert.Equal(227, _db.GetCustomerSnapshot(2).LoyaltyPoints);

        // 3. Chặn hủy đổi trả khi tồn Lô #1 không còn đủ để trừ ngược (bán 66 hộp -> Lô #1 còn 1 < 2)
        using (SalesIntegrationScope guardScope = _db.CreateScope())
        {
            guardScope.SignInAsPharmacist();
            guardScope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
                InvoiceCode: "HD-IT15-DRAIN",
                Items: [new SaleItemRequest(DrugId: 1, Quantity: 66)],
                SaleDate: opTime.AddMinutes(30)));

            Assert.Equal(1, _db.GetBatchSnapshot(1).QuantityOnHand);

            guardScope.SignInAsAdmin();
            Assert.Throws<InsufficientStockException>(() =>
                guardScope.ReturnExchangeService.CancelReturn(createdReturnId, "Hủy khi lô không đủ tồn", opTime.AddHours(2)));
        }

        Assert.Equal(1, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(DocumentStatus.Completed, _db.GetReturnDocSnapshot(createdReturnId)!.Status);

        // 4. AuthUserService.ChangeOwnPassword + Logout roundtrip trên SQL Server thật
        using (SalesIntegrationScope authScope = _db.CreateScope())
        {
            User loggedIn = authScope.AuthUserService.Login("banhang01", "BanHang@123");
            Assert.Equal(UserRole.Pharmacist, loggedIn.Role);

            authScope.AuthUserService.ChangeOwnPassword("BanHang@123", "BanHangNew@2026");
            authScope.AuthUserService.Logout();
            Assert.False(authScope.UserContext.IsAuthenticated);

            Assert.Throws<BusinessRuleException>(() => authScope.AuthUserService.Login("banhang01", "BanHang@123"));
            User relogged = authScope.AuthUserService.Login("banhang01", "BanHangNew@2026");
            Assert.Equal("banhang01", relogged.Username);
        }

        // 5. PrescriptionService.UpdatePrescription trên SQL Server thật (Pending được sửa, Fulfilled bị chặn)
        using (SalesIntegrationScope rxScope = _db.CreateScope())
        {
            rxScope.SignInAsPharmacist();
            Prescription createdRx = rxScope.PrescriptionService.CreatePrescription(
                prescriptionCode: "DT-IT15-EDIT",
                customerId: 2,
                prescribingDoctor: "BS. Ban Đầu",
                medicalFacility: "BV Bạch Mai",
                diagnosis: "Chẩn đoán ban đầu",
                prescriptionDate: opTime.Date,
                items: [new PrescriptionItemInput(7, 2, "Sáng 1 viên")]);

            Prescription updatedRx = rxScope.PrescriptionService.UpdatePrescription(
                prescriptionId: createdRx.Id,
                prescribingDoctor: "BS. Đã Cập Nhật",
                medicalFacility: "BV Đại học Y Hà Nội",
                diagnosis: "Tăng huyết áp đã hiệu chỉnh liều",
                prescriptionDate: opTime.Date,
                items:
                [
                    new PrescriptionItemInput(7, 4, "Sáng 1 viên, tối 1 viên", "Sau ăn"),
                    new PrescriptionItemInput(8, 3, "Sáng 1 viên", "Uống đủ nước")
                ],
                notes: "Cập nhật đơn Pending (IT15)");

            Prescription? reloadedRx = rxScope.PrescriptionService.GetById(createdRx.Id);
            Assert.NotNull(reloadedRx);
            Assert.Equal("BS. Đã Cập Nhật", reloadedRx.PrescribingDoctor);
            Assert.Equal("BV Đại học Y Hà Nội", reloadedRx.MedicalFacility);
            Assert.Equal(2, reloadedRx.Items.Count);
            Assert.Equal(4, reloadedRx.Items.Single(i => i.DrugId == 7).PrescribedQuantity);

            // Seed Prescription #1 đang Fulfilled -> cấm sửa
            Assert.Throws<InvalidStateTransitionException>(() =>
                rxScope.PrescriptionService.UpdatePrescription(
                    prescriptionId: 1,
                    prescribingDoctor: "BS. Trái phép",
                    medicalFacility: "BV X",
                    diagnosis: "Sửa đơn đã cấp",
                    prescriptionDate: opTime.Date,
                    items: [new PrescriptionItemInput(7, 1, "1v")]));
        }

        // 6. DocumentAuditEngine chạy Cross-Module LSP trên cả 6 loại BaseDocument thực nạp từ SQL Server
        using (SalesIntegrationScope auditScope = _db.CreateScope())
        {
            auditScope.SignInAsAdmin();
            var from = new DateTime(2026, 9, 1);
            var to = new DateTime(2026, 12, 31, 23, 59, 59);

            var allDocs = new List<BaseDocument>();
            allDocs.AddRange(auditScope.ProcurementService.GetImports(from, to));
            allDocs.AddRange(auditScope.StockDisposalService.GetDisposals(from, to));
            allDocs.AddRange(auditScope.SupplierDebtPaymentService.GetPayments(from, to));
            allDocs.AddRange(auditScope.PrescriptionService.Search(from, to));
            allDocs.AddRange(auditScope.SalesService.SearchInvoices(from, to));
            allDocs.AddRange(auditScope.ReturnExchangeService.Search(from, to));

            DocumentAuditReport report = auditScope.DocumentAuditEngine.GenerateAuditSummary(allDocs);

            Assert.Equal(allDocs.Count, report.TotalDocumentCount);
            Assert.True(report.CompletedCount > 0);
            Assert.True(report.CompletedTotalAmount > 0m);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "PN" && b.Count > 0);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "PXH" && b.Count > 0);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "PCN" && b.Count > 0);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "DT" && b.Count > 0);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "HD" && b.Count > 0);
            Assert.Contains(report.BreakdownByType, b => b.DocumentTypeCode == "RETURN_EXCHANGE" && b.Count > 0);
        }
    }

    private static void AssertValidZipOfficeFile(string filePath)
    {
        Assert.True(File.Exists(filePath), $"Không tìm thấy tệp Excel đã xuất: {filePath}");
        byte[] bytes = File.ReadAllBytes(filePath);
        Assert.True(bytes.Length > 1024, $"Tệp Excel quá nhỏ ({bytes.Length} bytes).");
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
    }

    private static void AssertValidPdfFile(string filePath)
    {
        Assert.True(File.Exists(filePath), $"Không tìm thấy tệp PDF đã xuất: {filePath}");
        byte[] bytes = File.ReadAllBytes(filePath);
        Assert.True(bytes.Length > 1024, $"Tệp PDF quá nhỏ ({bytes.Length} bytes).");
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'D', bytes[2]);
        Assert.Equal((byte)'F', bytes[3]);
        Assert.Equal((byte)'-', bytes[4]);
    }

    private sealed class RecordingObserver<TEvent> : IPharmacyEventObserver<TEvent>
    {
        public List<TEvent> Events { get; } = [];

        public void Handle(TEvent domainEvent) => Events.Add(domainEvent);
    }
}
