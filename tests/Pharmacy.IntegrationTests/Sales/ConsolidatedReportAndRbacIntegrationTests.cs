using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts.Dtos;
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
        // Arrange — Nạp sạch Seed Data 178 dòng; đối chiếu hằng số tính tay trong docs/SeedData_ExpectedReports.md
        // Kỳ báo cáo: 01/09/2026 – 01/12/2026 (14 HĐ Completed, 2 Draft, 2 Cancelled, 6 PN Completed, 1 PXH Completed)
        _db.ResetToCleanSeed();

        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsAdmin();

        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);

        // Act — Gọi trực tiếp ConsolidatedReportService (BC05 + đối chiếu chéo BC03 & BC04)
        ConsolidatedProfitSummaryDto bc05 = scope.ConsolidatedReportService.GetGrossProfitReport(fromDate, toDate);
        IReadOnlyList<RevenueReportRow> bc03All = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate);
        IReadOnlyList<RevenueReportRow> bc03Otc = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate, isPrescriptionOnly: false);
        IReadOnlyList<RevenueReportRow> bc03Rx = scope.ConsolidatedReportService.GetRevenueReport(fromDate, toDate, isPrescriptionOnly: true);
        IReadOnlyList<CustomerPrescriptionReportRow> bc04 = scope.ConsolidatedReportService.GetCustomerPrescriptionReport(fromDate, toDate);

        // Assert BC05 — 100% hằng số tính tay (đồng bộ trừ PDT-202611-001 Completed 45,000đ, loại trừ Draft & Cancelled)
        Assert.Equal(14, bc05.SoHoaDonHoanTat);
        Assert.Equal(2, bc05.SoHoaDonBiHuy);
        Assert.Equal(20_906_000m, bc05.TongTamTinh);
        Assert.Equal(856_280m, bc05.TongGiamGia);
        Assert.Equal(45_000m, bc05.TongTienHoanDoiTra);       // PDT-202611-001 (Completed, CoHoanKho = 0)
        Assert.Equal(20_004_720m, bc05.DoanhThuThuc);         // 20,049,720 - 45,000
        Assert.Equal(14_477_000m, bc05.TongGiaVonCogs);       // Không giảm COGS vì CoHoanKho = 0
        Assert.Equal(1_380_000m, bc05.TongThietHaiXuatHuy);   // PXH-202611-001 (Approved TV1)
        Assert.Equal(51_593_000m, bc05.TongGiaTriNhapKho);    // 6 PhieuNhap Completed (TV1)
        Assert.Equal(4_147_720m, bc05.LoiNhuanGop);           // 20,004,720 - 14,477,000 - 1,380,000
        Assert.Equal(20.73m, bc05.TySuatLoiNhuanPhanTram);    // ROUND(4,147,720 / 20,004,720 * 100, 2)
        Assert.Equal(14, bc05.ChiTietTheoThuoc.Count);

        // Assert đối chiếu chéo BC03 — Tổng, OTC vs Rx và theo nhân viên (đã trừ hoàn đổi trả PDT-202611-001 trên HD #15 OTC/NV #3)
        Assert.Equal(14, bc03All.Sum(r => r.SoHoaDon));
        Assert.Equal(45_000m, bc03All.Sum(r => r.TienHoanDoiTra));
        Assert.Equal(20_004_720m, bc03All.Sum(r => r.DoanhThuThuc));
        Assert.Equal(14_477_000m, bc03All.Sum(r => r.TongGiaVon));
        Assert.Equal(5_527_720m, bc03All.Sum(r => r.LoiNhuanGop));

        Assert.Equal(11, bc03Otc.Sum(r => r.SoHoaDon));
        Assert.Equal(45_000m, bc03Otc.Sum(r => r.TienHoanDoiTra));
        Assert.Equal(12_461_520m, bc03Otc.Sum(r => r.DoanhThuThuc));

        Assert.Equal(3, bc03Rx.Sum(r => r.SoHoaDon));
        Assert.Equal(0m, bc03Rx.Sum(r => r.TienHoanDoiTra));
        Assert.Equal(7_543_200m, bc03Rx.Sum(r => r.DoanhThuThuc));

        Assert.Equal(1_236_900m, bc03All.Where(r => r.NguoiLapId == 1).Sum(r => r.DoanhThuThuc));
        Assert.Equal(12_734_000m, bc03All.Where(r => r.NguoiLapId == 3).Sum(r => r.DoanhThuThuc));
        Assert.Equal(6_033_820m, bc03All.Where(r => r.NguoiLapId == 5).Sum(r => r.DoanhThuThuc));

        // Assert đối chiếu chéo BC04 — 12 khách hàng, 6 đơn Rx (3 Fulfilled, 2 Pending, 1 Expired), top KH002
        Assert.Equal(12, bc04.Count);
        Assert.Equal(6, bc04.Sum(r => r.SoDonRxTong));
        Assert.Equal(3, bc04.Sum(r => r.SoDonRxDaCapPhat));
        Assert.Equal(2, bc04.Sum(r => r.SoDonRxChoCapPhat));
        Assert.Equal(1, bc04.Sum(r => r.SoDonRxHetHan));
        Assert.Equal(18_572_720m, bc04.Sum(r => r.TongChiTieu));
        Assert.Equal("KH002", bc04[0].MaKhachHang);
        Assert.Equal(3_532_740m, bc04[0].TongChiTieu);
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
            scope.SalesService.CancelInvoice(18, "Dược sĩ tự hủy vượt UI", referenceTime));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.ConsolidatedReportService.GetGrossProfitReport(new DateTime(2026, 9, 1), new DateTime(2026, 12, 1)));

        // Xác nhận DB không hề thay đổi khi bị chặn RBAC
        Assert.Equal(DocumentStatus.Completed, _db.GetInvoiceSnapshot(18)!.TrangThai);
        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).DiemTichLuy);

        // 2. Vai trò WarehouseManager (kho01): bị CHẶN bán hàng CompleteSale & bị CHẶN hủy hóa đơn
        scope.SignInAsWarehouseManager();

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
                MaHoaDon: "HD-IT10-BLOCKED-WH",
                Items: [new SaleItemRequest(ThuocId: 1, Quantity: 2)],
                KhachHangId: 4,
                SaleDate: referenceTime)));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            scope.SalesService.CancelInvoice(18, "Thủ kho tự hủy vượt UI", referenceTime));

        Assert.Equal(18, _db.GetInvoiceCount());
        Assert.False(_db.InvoiceCodeExists("HD-IT10-BLOCKED-WH"));
        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);

        // 3. Vai trò Admin (admin): ĐƯỢC PHÉP chạy cả CompleteSale, CancelInvoice và xem BC05
        scope.SignInAsAdmin();

        // Bán 2 hộp TH001 (2 * 65,000 = 130,000 -> +13 điểm) cho KH004 (99đ -> 112đ thăng hạng Silver!)
        CompleteSaleResult saleResult = scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
            MaHoaDon: "HD-IT10-ADMIN-OK",
            Items: [new SaleItemRequest(ThuocId: 1, Quantity: 2)],
            KhachHangId: 4,
            DiscountStrategyCode: NoDiscountStrategy.StrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            SaleDate: referenceTime));

        Assert.Equal(DocumentStatus.Completed, saleResult.Invoice.TrangThai);
        Assert.Equal(130_000m, saleResult.Invoice.TongThanhToan);
        Assert.Equal(13, saleResult.PointsEarned);
        Assert.Equal(CustomerTier.Standard, saleResult.PreviousTier);
        Assert.Equal(CustomerTier.Silver, saleResult.CurrentTier);

        Assert.Equal(63, _db.GetBatchSnapshot(1).SoLuongTon);
        DbCustomerSnapshot kh4AfterSale = _db.GetCustomerSnapshot(4);
        Assert.Equal(112, kh4AfterSale.DiemTichLuy);
        Assert.Equal(CustomerTier.Silver, kh4AfterSale.HangThanhVien);

        // Admin tiếp tục hủy chính hóa đơn vừa lập trong hạn 1 giờ -> hoàn tồn Lô #1 về 65 & hạ hạng KH004 về 99 Standard
        scope.SalesService.CancelInvoice(saleResult.Invoice.Id, "Admin hủy hóa đơn kiểm chứng RBAC IT10", referenceTime.AddHours(1));

        Assert.Equal(DocumentStatus.Cancelled, _db.GetInvoiceSnapshot(saleResult.Invoice.Id)!.TrangThai);
        Assert.Equal(65, _db.GetBatchSnapshot(1).SoLuongTon);
        DbCustomerSnapshot kh4AfterCancel = _db.GetCustomerSnapshot(4);
        Assert.Equal(99, kh4AfterCancel.DiemTichLuy);
        Assert.Equal(CustomerTier.Standard, kh4AfterCancel.HangThanhVien);

        // Admin xem BC05 thành công (14 HĐ Completed giữ nguyên, 3 HĐ Cancelled gồm 2 seed + 1 vừa hủy)
        ConsolidatedProfitSummaryDto bc05After = scope.ConsolidatedReportService.GetGrossProfitReport(
            new DateTime(2026, 9, 1),
            new DateTime(2026, 12, 1));
        Assert.Equal(14, bc05After.SoHoaDonHoanTat);
        Assert.Equal(3, bc05After.SoHoaDonBiHuy);
        Assert.Equal(45_000m, bc05After.TongTienHoanDoiTra);
        Assert.Equal(4_147_720m, bc05After.LoiNhuanGop);
    }
}
