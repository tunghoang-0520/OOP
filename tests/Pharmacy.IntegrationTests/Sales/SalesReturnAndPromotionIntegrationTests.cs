using Pharmacy.Inventory.Domain;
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

        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);
        Assert.Equal(22, _db.GetBatchSnapshot(2).SoLuongTon);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).DiemTichLuy);
        Assert.Equal(2, _db.GetReturnDocCount());
        Assert.Equal(2, _db.GetReturnLineCount());

        var returnTime = new DateTime(2026, 12, 1, 10, 0, 0); // Trong hạn <= 7 ngày (BR15)

        // 1. RBAC: WarehouseManager (kho01) bị chặn lập phiếu đổi trả ngay tại Service
        using (SalesIntegrationScope rbacScope = _db.CreateScope())
        {
            rbacScope.SignInAsWarehouseManager();

            Assert.Throws<UnauthorizedAccessDomainException>(() =>
                rbacScope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                    MaPhieuDoiTra: "PDT-IT13-BLOCKED-WH",
                    HoaDonGocId: 18,
                    LoaiGiaoDich: ReturnExchangeType.TraHang,
                    LyDo: "Thủ kho thử lập đổi trả vượt UI",
                    Items: [new ReturnExchangeItemRequest(ThuocId: 1, LoThuocId: 1, SoLuongTra: 2, CoHoanKho: true)],
                    ReturnDate: returnTime)));
        }

        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).DiemTichLuy);
        Assert.Equal(2, _db.GetReturnDocCount());

        // 2. Fault-Injection ACID Rollback: tiêm lỗi ở bước trừ điểm KH sau khi TV1 đã hoàn tồn Lô #1
        FaultInjectingKhachHangRepository? faultDecorator = null;
        using (SalesIntegrationScope faultScope = _db.CreateScope(inner =>
        {
            faultDecorator = new FaultInjectingKhachHangRepository(inner, failOnUpdateLoyalty: true);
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
                        MaPhieuDoiTra: "PDT-IT13-ROLLBACK",
                        HoaDonGocId: 18,
                        LoaiGiaoDich: ReturnExchangeType.TraHang,
                        LyDo: "Kiểm chứng Fault-Injection ACID Rollback IT13",
                        Items: [new ReturnExchangeItemRequest(ThuocId: 1, LoThuocId: 1, SoLuongTra: 2, CoHoanKho: true)],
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
        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).DiemTichLuy);
        Assert.Equal(2, _db.GetReturnDocCount());
        Assert.Equal(2, _db.GetReturnLineCount());
        Assert.False(_db.ReturnCodeExists("PDT-IT13-ROLLBACK"));

        // 3. Luồng chuẩn đầu–cuối: Pharmacist trả một phần 2 hộp TH001 (Lô #1, CoHoanKho = true) trên HD #18
        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsPharmacist();

        var completedObserver = new RecordingObserver<ReturnExchangeCompletedEvent>();
        scope.EventBus.Subscribe(completedObserver);

        ReturnExchangeResult result;
        try
        {
            result = scope.ReturnExchangeService.CreateAndCompleteReturn(new CreateReturnExchangeRequest(
                MaPhieuDoiTra: "PDT-IT13-OK",
                HoaDonGocId: 18,
                LoaiGiaoDich: ReturnExchangeType.TraHang,
                LyDo: "Khách trả lại 2 hộp nguyên tem trong vòng 24 giờ (IT13)",
                Items: [new ReturnExchangeItemRequest(ThuocId: 1, LoThuocId: 1, SoLuongTra: 2, CoHoanKho: true)],
                GhiChu: "Hoàn tiền mặt + hoàn tồn kho Lô #1",
                ReturnDate: returnTime));
        }
        finally
        {
            scope.EventBus.Unsubscribe(completedObserver);
        }

        // Assert kết quả đầu–cuối bằng hằng số tính tay: 2 * 65,000 = 130,000đ -> trừ 13 điểm (240 -> 227)
        Assert.Equal(DocumentStatus.Completed, result.ReturnDocument.TrangThai);
        Assert.Equal(130_000m, result.ReturnDocument.TongTienHoan);
        Assert.Equal(13, result.PointsDeducted);
        Assert.Equal(1, result.RestoredBatchCount);

        DbReturnDocSnapshot? persistedReturn = _db.GetReturnDocSnapshot(result.ReturnDocument.Id);
        Assert.NotNull(persistedReturn);
        Assert.Equal("PDT-IT13-OK", persistedReturn.MaPhieuDoiTra);
        Assert.Equal(18, persistedReturn.HoaDonGocId);
        Assert.Equal(2, persistedReturn.KhachHangId);
        Assert.Equal(130_000m, persistedReturn.TongTienHoan);
        Assert.Equal(DocumentStatus.Completed, persistedReturn.TrangThai);

        Assert.Equal(3, _db.GetReturnDocCount());
        Assert.Equal(3, _db.GetReturnLineCount());

        // Tồn kho Lô #1 bên TV1 tăng chính xác 65 + 2 = 67; Lô #2 giữ nguyên 22
        DbBatchSnapshot lot1After = _db.GetBatchSnapshot(1);
        Assert.Equal(67, lot1After.SoLuongTon);
        Assert.Equal(BatchStatus.Active, lot1After.TrangThai);
        Assert.Equal(22, _db.GetBatchSnapshot(2).SoLuongTon);

        // Điểm tích lũy KH002 giảm chính xác 240 - 13 = 227 (vẫn Silver >= 100)
        DbCustomerSnapshot khAfterReturn = _db.GetCustomerSnapshot(2);
        Assert.Equal(227, khAfterReturn.DiemTichLuy);
        Assert.Equal(CustomerTier.Silver, khAfterReturn.HangThanhVien);

        // Kiểm tra SL còn được phép trả cập nhật đúng (đã mua 6, đã trả 2 -> còn 4)
        IReadOnlyList<ReturnableInvoiceLineDto> remainingLines = scope.ReturnExchangeService.GetReturnableLinesForInvoice(18);
        ReturnableInvoiceLineDto lot1Line = Assert.Single(remainingLines, x => x.LoThuocId == 1);
        Assert.Equal(6, lot1Line.SoLuongMua);
        Assert.Equal(2, lot1Line.SoLuongDaTra);
        Assert.Equal(4, lot1Line.SoLuongConDuocTra);

        // Observer phát sự kiện đúng 1 lần sau Commit
        ReturnExchangeCompletedEvent evt = Assert.Single(completedObserver.Events);
        Assert.Equal("PDT-IT13-OK", evt.MaPhieuDoiTra);
        Assert.Equal(130_000m, evt.TongTienHoan);
        Assert.True(evt.HasRestoredStock);

        // 4. RBAC khi hủy phiếu đổi trả Completed: Pharmacist bị chặn; Admin hủy thành công trong 24h & hoàn lại điểm KH
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.ReturnExchangeService.CancelReturn(result.ReturnDocument.Id, "Dược sĩ tự hủy phiếu đổi trả", returnTime.AddHours(1)));
        Assert.Equal(DocumentStatus.Completed, _db.GetReturnDocSnapshot(result.ReturnDocument.Id)!.TrangThai);

        scope.SignInAsAdmin();
        PhieuDoiTra cancelledDoc = scope.ReturnExchangeService.CancelReturn(
            result.ReturnDocument.Id,
            "Admin hủy phiếu đổi trả nhầm trong hạn 24h (IT13)",
            returnTime.AddHours(2));

        Assert.Equal(DocumentStatus.Cancelled, cancelledDoc.TrangThai);
        Assert.Equal(DocumentStatus.Cancelled, _db.GetReturnDocSnapshot(result.ReturnDocument.Id)!.TrangThai);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).DiemTichLuy);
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
                maKhuyenMai: "KM-BLOCKED-PHARM",
                tenChuongTrinh: "Dược sĩ không được tạo CTKM",
                loaiGiamGia: PromotionDiscountType.Percentage,
                giaTriGiam: 10m,
                giamToiDa: 50_000m,
                donToiThieu: 100_000m,
                ngayBatDau: new DateTime(2026, 11, 25),
                ngayKetThuc: new DateTime(2026, 12, 10)));

        scope.SignInAsAdmin();
        KhuyenMai createdPromo = scope.PromotionService.CreatePromotion(
            maKhuyenMai: "KM-IT14-DEC15",
            tenChuongTrinh: "Ưu đãi tháng 12 (-15%, trần 80k)",
            loaiGiamGia: PromotionDiscountType.Percentage,
            giaTriGiam: 15m,
            giamToiDa: 80_000m,
            donToiThieu: 200_000m,
            ngayBatDau: new DateTime(2026, 11, 25),
            ngayKetThuc: new DateTime(2026, 12, 10),
            moTa: "Kiểm thử tích hợp CRUD KhuyenMai IT14");

        // Cập nhật sang -20% trần 50,000đ và kiểm tra khóa mềm / mở lại
        scope.PromotionService.UpdatePromotion(
            khuyenMaiId: createdPromo.Id,
            tenChuongTrinh: "Ưu đãi tháng 12 (-20%, trần 50k)",
            loaiGiamGia: PromotionDiscountType.Percentage,
            giaTriGiam: 20m,
            giamToiDa: 50_000m,
            donToiThieu: 200_000m,
            ngayBatDau: new DateTime(2026, 11, 25),
            ngayKetThuc: new DateTime(2026, 12, 10),
            moTa: "Cập nhật mức giảm tối đa 50,000đ");

        scope.PromotionService.SetPromotionActive(createdPromo.Id, isActive: false);
        Assert.False(scope.PromotionService.GetById(createdPromo.Id)!.IsActive);
        scope.PromotionService.SetPromotionActive(createdPromo.Id, isActive: true);

        KhuyenMai? reloadedPromo = scope.PromotionService.GetByCode("KM-IT14-DEC15");
        Assert.NotNull(reloadedPromo);
        Assert.Equal(20m, reloadedPromo.GiaTriGiam);
        Assert.Equal(50_000m, reloadedPromo.GiamToiDa);
        Assert.True(reloadedPromo.IsActive);

        // 2. Áp CatalogPromotionDiscountStrategy (PROMO:KM-IT14-DEC15) vào CompleteSale
        // Bán 5 hộp TH001 (65,000đ, vốn Lô #1 = 45,000đ): TamTinh = 325,000đ -> 20% = 65,000đ bị chặn trần 50,000đ
        // => TongThanhToan = 275,000đ, COGS = 225,000đ, Lô #1 còn 65 - 5 = 60
        scope.SignInAsPharmacist();
        string promoStrategyCode = $"{CatalogPromotionDiscountStrategy.CodePrefix}KM-IT14-DEC15";
        CompleteSaleResult saleResult = scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
            MaHoaDon: "HD-IT14-PROMO",
            Items: [new SaleItemRequest(ThuocId: 1, Quantity: 5)],
            KhachHangId: null,
            DiscountStrategyCode: promoStrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            GhiChu: "Áp dụng KM-IT14-DEC15 từ danh mục KhuyenMai",
            SaleDate: saleTime));

        Assert.Equal(DocumentStatus.Completed, saleResult.Invoice.TrangThai);
        Assert.Equal(325_000m, saleResult.Invoice.TamTinh);
        Assert.Equal(50_000m, saleResult.Invoice.TienGiamGia);
        Assert.Equal(275_000m, saleResult.Invoice.TongThanhToan);
        Assert.Equal(60, _db.GetBatchSnapshot(1).SoLuongTon);

        // 3. Lập phiếu đổi trả có hoàn kho (CoHoanKho = true) cho 2 hộp TH001 của hóa đơn vừa lập:
        // TongTienHoan = 2 * 65,000 = 130,000đ; Giá vốn hoàn kho = 2 * 45,000 = 90,000đ; Lô #1 hoàn về 62
        ReturnExchangeResult returnResult = scope.ReturnExchangeService.CreateAndCompleteReturn(
            new CreateReturnExchangeRequest(
                MaPhieuDoiTra: "PDT-IT14-COGS",
                HoaDonGocId: saleResult.Invoice.Id,
                LoaiGiaoDich: ReturnExchangeType.TraHang,
                LyDo: "Trả 2 hộp nguyên tem để kiểm chứng BC03 & BC05 trừ doanh thu + trừ COGS",
                Items: [new ReturnExchangeItemRequest(ThuocId: 1, LoThuocId: 1, SoLuongTra: 2, CoHoanKho: true)],
                ReturnDate: saleTime.AddMinutes(30)));

        Assert.Equal(130_000m, returnResult.ReturnDocument.TongTienHoan);
        Assert.Equal(62, _db.GetBatchSnapshot(1).SoLuongTon);

        // 4. Đối chứng 100% số liệu tính tay BC03 & BC05 sau khi có khuyến mãi + đổi trả hoàn kho
        scope.SignInAsAdmin();
        ConsolidatedProfitSummaryDto bc05 = scope.ConsolidatedReportService.GetGrossProfitReport(fromDate, toDate);
        IReadOnlyList<RevenueReportRow> bc03 = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate);

        // Hằng số tính tay BC05:
        // - TamTinh: 20,906,000 + 325,000 = 21,231,000
        // - GiamGia: 856,280 + 50,000 = 906,280
        // - TienHoanDoiTra: 45,000 (seed PDT #1) + 130,000 (PDT-IT14-COGS) = 175,000
        // - DoanhThuThuc: 21,231,000 - 906,280 - 175,000 = 20,149,720
        // - COGS thuần: 14,477,000 + 225,000 - 90,000 (CoHoanKho = 1) = 14,612,000
        // - LoiNhuanGop: 20,149,720 - 14,612,000 - 1,380,000 = 4,157,720 (20.63%)
        Assert.Equal(15, bc05.SoHoaDonHoanTat);
        Assert.Equal(21_231_000m, bc05.TongTamTinh);
        Assert.Equal(906_280m, bc05.TongGiamGia);
        Assert.Equal(175_000m, bc05.TongTienHoanDoiTra);
        Assert.Equal(20_149_720m, bc05.DoanhThuThuc);
        Assert.Equal(14_612_000m, bc05.TongGiaVonCogs);
        Assert.Equal(1_380_000m, bc05.TongThietHaiXuatHuy);
        Assert.Equal(4_157_720m, bc05.LoiNhuanGop);
        Assert.Equal(20.63m, bc05.TySuatLoiNhuanPhanTram);
        Assert.Equal(bc05.TongGiaVonCogs, bc05.ChiTietTheoThuoc.Sum(x => x.TongGiaVonBan));

        // Đối chiếu chéo BC03 khớp 100% BC05
        Assert.Equal(15, bc03.Sum(r => r.SoHoaDon));
        Assert.Equal(175_000m, bc03.Sum(r => r.TienHoanDoiTra));
        Assert.Equal(20_149_720m, bc03.Sum(r => r.DoanhThuThuc));
        Assert.Equal(14_612_000m, bc03.Sum(r => r.TongGiaVon));
        Assert.Equal(5_537_720m, bc03.Sum(r => r.LoiNhuanGop));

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
                decimal clearancePrice = Math.Round(i.Row.GiaBanNiemYet * discountFactor, 0, MidpointRounding.AwayFromZero);
                return new NearExpiryClearanceExportItem(
                    MaThuoc: i.Row.MaThuoc,
                    TenThuoc: i.Row.TenThuoc,
                    SoLo: i.Row.SoLo,
                    HanSuDung: i.Row.HanSuDung,
                    SoNgayConLai: i.DaysRemaining,
                    SoLuongTon: i.Row.SoLuongTon,
                    GiaNhapLichSu: i.Row.GiaNhapLichSu,
                    GiaBanNiemYet: i.Row.GiaBanNiemYet,
                    GiaBanXaKho: clearancePrice,
                    VonNguyCo: i.StockValue,
                    DoanhThuDuKien: i.Row.SoLuongTon * clearancePrice,
                    KhuyenNghi: $"Bật mã {NearExpiryClearanceStrategy.StrategyCode} (-10%) tại POS");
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
