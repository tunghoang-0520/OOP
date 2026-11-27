using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository báo cáo tối ưu dùng CTE &amp; JOIN (0 N+1 query, 0 nhân bản dòng, 100% SqlParameter)
/// cho BC03 (Doanh thu), BC04 (Khách hàng &amp; Đơn Rx) và BC05 (Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp TV1 ↔ TV2).
/// </summary>
public sealed class SqlConsolidatedReportRepository : IConsolidatedReportRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlConsolidatedReportRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null,
        bool? isPrescriptionOnly = null,
        IUnitOfWork? uow = null)
    {
        DateTime toDateExclusive = NormalizeExclusiveEnd(toDate);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                WITH LineCogs AS (
                    SELECT ct.HoaDonId,
                           SUM(CAST(ct.SoLuong AS DECIMAL(18,2)) * ct.DonGiaVonLichSu) AS TongGiaVon
                    FROM dbo.ChiTietHoaDon ct
                    INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = ct.HoaDonId
                    WHERE hd.TrangThai = 2
                      AND hd.NgayLap >= @FromDate
                      AND hd.NgayLap < @ToDateExclusive
                    GROUP BY ct.HoaDonId
                ),
                ReturnByInvoice AS (
                    SELECT pdt.HoaDonGocId AS HoaDonId,
                           SUM(pdt.TongTienHoan) AS TienHoanDoiTra
                    FROM dbo.PhieuDoiTra pdt
                    WHERE pdt.TrangThai = 2
                      AND pdt.NgayLap >= @FromDate
                      AND pdt.NgayLap < @ToDateExclusive
                    GROUP BY pdt.HoaDonGocId
                ),
                RestoredCogsByInvoice AS (
                    SELECT pdt.HoaDonGocId AS HoaDonId,
                           SUM(CAST(ctdt.SoLuongTra AS DECIMAL(18,2)) * cthd.DonGiaVonLichSu) AS GiaVonHoanKho
                    FROM dbo.ChiTietDoiTra ctdt
                    INNER JOIN dbo.PhieuDoiTra pdt ON pdt.PhieuDoiTraId = ctdt.PhieuDoiTraId
                    INNER JOIN dbo.ChiTietHoaDon cthd
                        ON cthd.HoaDonId = pdt.HoaDonGocId AND cthd.LoThuocId = ctdt.LoThuocId
                    WHERE pdt.TrangThai = 2
                      AND ctdt.CoHoanKho = 1
                      AND pdt.NgayLap >= @FromDate
                      AND pdt.NgayLap < @ToDateExclusive
                    GROUP BY pdt.HoaDonGocId
                )
                SELECT
                    CAST(hd.NgayLap AS DATE) AS Ngay,
                    hd.NguoiLapId,
                    nd.MaNguoiDung,
                    nd.HoTen AS TenNhanVien,
                    CAST(CASE WHEN hd.DonThuocId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS IsPrescriptionSale,
                    COUNT(hd.HoaDonId) AS SoHoaDon,
                    SUM(hd.TamTinh) AS TongTamTinh,
                    SUM(hd.TienGiamGia) AS TongGiamGia,
                    SUM(ISNULL(ret.TienHoanDoiTra, 0)) AS TienHoanDoiTra,
                    SUM(hd.TongThanhToan - ISNULL(ret.TienHoanDoiTra, 0)) AS DoanhThuThuc,
                    SUM(ISNULL(lc.TongGiaVon, 0) - ISNULL(rc.GiaVonHoanKho, 0)) AS TongGiaVon
                FROM dbo.HoaDon hd
                INNER JOIN dbo.NguoiDung nd ON nd.NguoiDungId = hd.NguoiLapId
                LEFT JOIN LineCogs lc ON lc.HoaDonId = hd.HoaDonId
                LEFT JOIN ReturnByInvoice ret ON ret.HoaDonId = hd.HoaDonId
                LEFT JOIN RestoredCogsByInvoice rc ON rc.HoaDonId = hd.HoaDonId
                WHERE hd.TrangThai = 2
                  AND hd.NgayLap >= @FromDate
                  AND hd.NgayLap < @ToDateExclusive
                  AND (@NguoiLapId IS NULL OR hd.NguoiLapId = @NguoiLapId)
                  AND (@IsPrescriptionOnly IS NULL
                       OR (@IsPrescriptionOnly = 1 AND hd.DonThuocId IS NOT NULL)
                       OR (@IsPrescriptionOnly = 0 AND hd.DonThuocId IS NULL))
                GROUP BY
                    CAST(hd.NgayLap AS DATE),
                    hd.NguoiLapId,
                    nd.MaNguoiDung,
                    nd.HoTen,
                    CASE WHEN hd.DonThuocId IS NOT NULL THEN 1 ELSE 0 END
                ORDER BY Ngay DESC, TenNhanVien ASC, IsPrescriptionSale DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, createdByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, isPrescriptionOnly);

            var rows = new List<RevenueReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                decimal totalReturnRefund = reader.GetDecimal(8);
                decimal netRevenue = reader.GetDecimal(9);
                decimal totalCogs = reader.GetDecimal(10);

                rows.Add(new RevenueReportRow(
                    Date: reader.GetDateTime(0),
                    CreatedByUserId: reader.GetInt32(1),
                    UserCode: reader.GetString(2),
                    StaffName: reader.GetString(3),
                    IsPrescriptionSale: reader.GetBoolean(4),
                    InvoiceCount: reader.GetInt32(5),
                    TotalSubtotal: reader.GetDecimal(6),
                    TotalDiscount: reader.GetDecimal(7),
                    NetRevenue: netRevenue,
                    TotalCogs: totalCogs,
                    GrossProfit: netRevenue - totalCogs,
                    TotalReturnRefund: totalReturnRefund));
            }

            return (IReadOnlyList<RevenueReportRow>)rows.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerPrescriptionReportRow> GetCustomerPrescriptionReport(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerTier? memberTier = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        DateTime? toDateExclusive = toDate.HasValue ? NormalizeExclusiveEnd(toDate.Value) : null;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                WITH RxStats AS (
                    SELECT
                        dt.KhachHangId,
                        COUNT(*) AS SoDonRxTong,
                        SUM(CASE WHEN dt.TrangThai = 2 THEN 1 ELSE 0 END) AS SoDonRxDaCapPhat,
                        SUM(CASE WHEN dt.TrangThai = 1 THEN 1 ELSE 0 END) AS SoDonRxChoCapPhat,
                        SUM(CASE WHEN dt.TrangThai = 3 THEN 1 ELSE 0 END) AS SoDonRxHetHan
                    FROM dbo.DonThuoc dt
                    WHERE (@FromDate IS NULL OR dt.NgayKeDon >= CAST(@FromDate AS DATE))
                      AND (@ToDateExclusive IS NULL OR dt.NgayKeDon < CAST(@ToDateExclusive AS DATE))
                    GROUP BY dt.KhachHangId
                ),
                SalesStats AS (
                    SELECT
                        hd.KhachHangId,
                        COUNT(*) AS SoHoaDonHoanTat,
                        SUM(hd.TongThanhToan) AS TongChiTieu
                    FROM dbo.HoaDon hd
                    WHERE hd.KhachHangId IS NOT NULL
                      AND hd.TrangThai = 2
                      AND (@FromDate IS NULL OR hd.NgayLap >= @FromDate)
                      AND (@ToDateExclusive IS NULL OR hd.NgayLap < @ToDateExclusive)
                    GROUP BY hd.KhachHangId
                )
                SELECT
                    kh.KhachHangId,
                    kh.MaKhachHang,
                    kh.HoTen,
                    kh.SoDienThoai,
                    kh.HangThanhVien,
                    kh.DiemTichLuy,
                    kh.TienSuDiUng,
                    ISNULL(rx.SoDonRxTong, 0) AS SoDonRxTong,
                    ISNULL(rx.SoDonRxDaCapPhat, 0) AS SoDonRxDaCapPhat,
                    ISNULL(rx.SoDonRxChoCapPhat, 0) AS SoDonRxChoCapPhat,
                    ISNULL(rx.SoDonRxHetHan, 0) AS SoDonRxHetHan,
                    ISNULL(ss.SoHoaDonHoanTat, 0) AS SoHoaDonHoanTat,
                    ISNULL(ss.TongChiTieu, 0) AS TongChiTieu
                FROM dbo.KhachHang kh
                LEFT JOIN RxStats rx ON rx.KhachHangId = kh.KhachHangId
                LEFT JOIN SalesStats ss ON ss.KhachHangId = kh.KhachHangId
                WHERE (@HangThanhVien IS NULL OR kh.HangThanhVien = @HangThanhVien)
                  AND (@Keyword IS NULL
                       OR kh.MaKhachHang LIKE @KeywordPattern
                       OR kh.HoTen LIKE @KeywordPattern
                       OR ISNULL(kh.SoDienThoai, N'') LIKE @KeywordPattern)
                ORDER BY TongChiTieu DESC, kh.DiemTichLuy DESC, kh.MaKhachHang ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@HangThanhVien", SqlDbType.TinyInt, memberTier.HasValue ? (byte)memberTier.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var rows = new List<CustomerPrescriptionReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CustomerPrescriptionReportRow(
                    CustomerId: reader.GetInt32(0),
                    CustomerCode: reader.GetString(1),
                    FullName: reader.GetString(2),
                    PhoneNumber: reader.IsDBNull(3) ? null : reader.GetString(3),
                    MemberTier: (CustomerTier)reader.GetByte(4),
                    LoyaltyPoints: reader.GetInt32(5),
                    AllergyHistory: reader.IsDBNull(6) ? null : reader.GetString(6),
                    TotalPrescriptions: reader.GetInt32(7),
                    FulfilledPrescriptions: reader.GetInt32(8),
                    PendingPrescriptions: reader.GetInt32(9),
                    ExpiredPrescriptions: reader.GetInt32(10),
                    CompletedInvoices: reader.GetInt32(11),
                    TotalSpent: reader.GetDecimal(12)));
            }

            return (IReadOnlyList<CustomerPrescriptionReportRow>)rows.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public ConsolidatedProfitSummaryDto GetConsolidatedProfitReport(
        DateTime fromDate,
        DateTime toDate,
        IUnitOfWork? uow = null)
    {
        DateTime toDateExclusive = NormalizeExclusiveEnd(toDate);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string summarySql = """
                WITH InvoiceSummary AS (
                    SELECT
                        SUM(CASE WHEN hd.TrangThai = 2 THEN 1 ELSE 0 END) AS SoHoaDonHoanTat,
                        SUM(CASE WHEN hd.TrangThai = 3 THEN 1 ELSE 0 END) AS SoHoaDonBiHuy,
                        ISNULL(SUM(CASE WHEN hd.TrangThai = 2 THEN hd.TamTinh ELSE 0 END), 0) AS TongTamTinh,
                        ISNULL(SUM(CASE WHEN hd.TrangThai = 2 THEN hd.TienGiamGia ELSE 0 END), 0) AS TongGiamGia,
                        ISNULL(SUM(CASE WHEN hd.TrangThai = 2 THEN hd.TongThanhToan ELSE 0 END), 0) AS DoanhThuThuc
                    FROM dbo.HoaDon hd
                    WHERE hd.NgayLap >= @FromDate
                      AND hd.NgayLap < @ToDateExclusive
                ),
                CogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(ct.SoLuong AS DECIMAL(18,2)) * ct.DonGiaVonLichSu), 0) AS TongGiaVonCogs
                    FROM dbo.ChiTietHoaDon ct
                    INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = ct.HoaDonId
                    WHERE hd.TrangThai = 2
                      AND hd.NgayLap >= @FromDate
                      AND hd.NgayLap < @ToDateExclusive
                ),
                ReturnSummary AS (
                    SELECT
                        ISNULL(SUM(pdt.TongTienHoan), 0) AS TongTienHoanDoiTra
                    FROM dbo.PhieuDoiTra pdt
                    WHERE pdt.TrangThai = 2
                      AND pdt.NgayLap >= @FromDate
                      AND pdt.NgayLap < @ToDateExclusive
                ),
                RestoredCogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(ctdt.SoLuongTra AS DECIMAL(18,2)) * cthd.DonGiaVonLichSu), 0) AS TongGiaVonHoanKho
                    FROM dbo.ChiTietDoiTra ctdt
                    INNER JOIN dbo.PhieuDoiTra pdt ON pdt.PhieuDoiTraId = ctdt.PhieuDoiTraId
                    INNER JOIN dbo.ChiTietHoaDon cthd
                        ON cthd.HoaDonId = pdt.HoaDonGocId AND cthd.LoThuocId = ctdt.LoThuocId
                    WHERE pdt.TrangThai = 2
                      AND ctdt.CoHoanKho = 1
                      AND pdt.NgayLap >= @FromDate
                      AND pdt.NgayLap < @ToDateExclusive
                ),
                DisposalSummary AS (
                    SELECT
                        ISNULL(SUM(pxh.TongGiaTriThietHai), 0) AS TongThietHaiXuatHuy
                    FROM dbo.PhieuXuatHuy pxh
                    WHERE pxh.TrangThai = 2
                      AND pxh.NgayLap >= @FromDate
                      AND pxh.NgayLap < @ToDateExclusive
                ),
                ImportSummary AS (
                    SELECT
                        ISNULL(SUM(pn.TongTienNhap), 0) AS TongGiaTriNhapKho
                    FROM dbo.PhieuNhap pn
                    WHERE pn.TrangThai = 2
                      AND pn.NgayLap >= @FromDate
                      AND pn.NgayLap < @ToDateExclusive
                )
                SELECT
                    ISNULL(inv.SoHoaDonHoanTat, 0),
                    ISNULL(inv.SoHoaDonBiHuy, 0),
                    inv.TongTamTinh,
                    inv.TongGiamGia,
                    inv.DoanhThuThuc - ret.TongTienHoanDoiTra AS DoanhThuThuanSauDoiTra,
                    cogs.TongGiaVonCogs - rc.TongGiaVonHoanKho AS TongGiaVonCogsThuan,
                    disp.TongThietHaiXuatHuy,
                    imp.TongGiaTriNhapKho,
                    ret.TongTienHoanDoiTra
                FROM InvoiceSummary inv
                CROSS JOIN CogsSummary cogs
                CROSS JOIN ReturnSummary ret
                CROSS JOIN RestoredCogsSummary rc
                CROSS JOIN DisposalSummary disp
                CROSS JOIN ImportSummary imp;
                """;

            int completedInvoiceCount = 0;
            int cancelledInvoiceCount = 0;
            decimal totalSubtotal = 0m;
            decimal totalDiscount = 0m;
            decimal netRevenue = 0m;
            decimal totalCogs = 0m;
            decimal totalDisposalLoss = 0m;
            decimal totalImportValue = 0m;
            decimal totalReturnRefund = 0m;

            using (var summaryCmd = SqlRepositoryHelper.CreateCommand(conn, tx, summarySql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(summaryCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(summaryCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);

                using var reader = summaryCmd.ExecuteReader();
                if (reader.Read())
                {
                    completedInvoiceCount = reader.GetInt32(0);
                    cancelledInvoiceCount = reader.GetInt32(1);
                    totalSubtotal = reader.GetDecimal(2);
                    totalDiscount = reader.GetDecimal(3);
                    netRevenue = reader.GetDecimal(4);
                    totalCogs = reader.GetDecimal(5);
                    totalDisposalLoss = reader.GetDecimal(6);
                    totalImportValue = reader.GetDecimal(7);
                    totalReturnRefund = reader.GetDecimal(8);
                }
            }

            const string detailSql = """
                WITH ImportAgg AS (
                    SELECT
                        ctpn.ThuocId,
                        SUM(ctpn.SoLuong) AS TongSoLuongNhap,
                        SUM(CAST(ctpn.SoLuong AS DECIMAL(18,2)) * ctpn.DonGiaNhap) AS TongGiaTriNhap
                    FROM dbo.ChiTietPhieuNhap ctpn
                    INNER JOIN dbo.PhieuNhap pn ON pn.PhieuNhapId = ctpn.PhieuNhapId
                    WHERE pn.TrangThai = 2
                      AND pn.NgayLap >= @FromDate
                      AND pn.NgayLap < @ToDateExclusive
                    GROUP BY ctpn.ThuocId
                ),
                SalesAgg AS (
                    SELECT
                        cthd.ThuocId,
                        SUM(cthd.SoLuong) AS TongSoLuongBan,
                        SUM(CAST(cthd.SoLuong AS DECIMAL(18,2)) * cthd.DonGiaBanLichSu) AS TongTienBanTruocGiam,
                        SUM(CAST(cthd.SoLuong AS DECIMAL(18,2)) * cthd.DonGiaVonLichSu) AS TongGiaVonBan
                    FROM dbo.ChiTietHoaDon cthd
                    INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = cthd.HoaDonId
                    WHERE hd.TrangThai = 2
                      AND hd.NgayLap >= @FromDate
                      AND hd.NgayLap < @ToDateExclusive
                    GROUP BY cthd.ThuocId
                ),
                RestoredCogsAgg AS (
                    SELECT
                        ctdt.ThuocId,
                        SUM(CAST(ctdt.SoLuongTra AS DECIMAL(18,2)) * cthd.DonGiaVonLichSu) AS GiaVonHoanKho
                    FROM dbo.ChiTietDoiTra ctdt
                    INNER JOIN dbo.PhieuDoiTra pdt ON pdt.PhieuDoiTraId = ctdt.PhieuDoiTraId
                    INNER JOIN dbo.ChiTietHoaDon cthd
                        ON cthd.HoaDonId = pdt.HoaDonGocId AND cthd.LoThuocId = ctdt.LoThuocId
                    WHERE pdt.TrangThai = 2
                      AND ctdt.CoHoanKho = 1
                      AND pdt.NgayLap >= @FromDate
                      AND pdt.NgayLap < @ToDateExclusive
                    GROUP BY ctdt.ThuocId
                ),
                DisposalAgg AS (
                    SELECT
                        lt.ThuocId,
                        SUM(ctxh.SoLuongHuy) AS TongSoLuongXuatHuy,
                        SUM(CAST(ctxh.SoLuongHuy AS DECIMAL(18,2)) * ctxh.DonGiaVonLichSu) AS TongThietHaiXuatHuy
                    FROM dbo.ChiTietXuatHuy ctxh
                    INNER JOIN dbo.PhieuXuatHuy pxh ON pxh.PhieuXuatHuyId = ctxh.PhieuXuatHuyId
                    INNER JOIN dbo.LoThuoc lt ON lt.LoThuocId = ctxh.LoThuocId
                    WHERE pxh.TrangThai = 2
                      AND pxh.NgayLap >= @FromDate
                      AND pxh.NgayLap < @ToDateExclusive
                    GROUP BY lt.ThuocId
                ),
                StockAgg AS (
                    SELECT
                        lt.ThuocId,
                        SUM(CASE WHEN lt.TrangThai = 1 THEN lt.SoLuongTon ELSE 0 END) AS TonKhoHienTai
                    FROM dbo.LoThuoc lt
                    GROUP BY lt.ThuocId
                )
                SELECT
                    t.ThuocId,
                    t.MaThuoc,
                    t.TenThuoc,
                    t.DonViTinh,
                    t.IsPrescriptionOnly,
                    ISNULL(i.TongSoLuongNhap, 0) AS TongSoLuongNhap,
                    ISNULL(i.TongGiaTriNhap, 0) AS TongGiaTriNhap,
                    ISNULL(s.TongSoLuongBan, 0) AS TongSoLuongBan,
                    ISNULL(s.TongTienBanTruocGiam, 0) AS TongTienBanTruocGiam,
                    ISNULL(s.TongGiaVonBan, 0) - ISNULL(rc.GiaVonHoanKho, 0) AS TongGiaVonBan,
                    ISNULL(d.TongSoLuongXuatHuy, 0) AS TongSoLuongXuatHuy,
                    ISNULL(d.TongThietHaiXuatHuy, 0) AS TongThietHaiXuatHuy,
                    ISNULL(st.TonKhoHienTai, 0) AS TonKhoHienTai
                FROM dbo.Thuoc t
                LEFT JOIN ImportAgg i ON i.ThuocId = t.ThuocId
                LEFT JOIN SalesAgg s ON s.ThuocId = t.ThuocId
                LEFT JOIN RestoredCogsAgg rc ON rc.ThuocId = t.ThuocId
                LEFT JOIN DisposalAgg d ON d.ThuocId = t.ThuocId
                LEFT JOIN StockAgg st ON st.ThuocId = t.ThuocId
                ORDER BY TongTienBanTruocGiam DESC, t.MaThuoc ASC;
                """;

            var detailRows = new List<ConsolidatedInventoryProfitRow>();
            using (var detailCmd = SqlRepositoryHelper.CreateCommand(conn, tx, detailSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(detailCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(detailCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);

                using var reader = detailCmd.ExecuteReader();
                while (reader.Read())
                {
                    detailRows.Add(new ConsolidatedInventoryProfitRow(
                        DrugId: reader.GetInt32(0),
                        DrugCode: reader.GetString(1),
                        DrugName: reader.GetString(2),
                        Unit: reader.GetString(3),
                        IsPrescriptionOnly: reader.GetBoolean(4),
                        TotalImportedQuantity: reader.GetInt32(5),
                        TotalImportValue: reader.GetDecimal(6),
                        TotalSoldQuantity: reader.GetInt32(7),
                        TotalGrossSales: reader.GetDecimal(8),
                        TotalSalesCogs: reader.GetDecimal(9),
                        TotalDisposedQuantity: reader.GetInt32(10),
                        TotalDisposalLoss: reader.GetDecimal(11),
                        CurrentStockQuantity: reader.GetInt32(12)));
                }
            }

            decimal grossProfit = netRevenue - totalCogs - totalDisposalLoss;
            decimal grossProfitMarginPercent = netRevenue > 0m
                ? Math.Round((grossProfit / netRevenue) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new ConsolidatedProfitSummaryDto(
                FromDate: fromDate,
                ToDate: toDate,
                CompletedInvoiceCount: completedInvoiceCount,
                CancelledInvoiceCount: cancelledInvoiceCount,
                TotalSubtotal: totalSubtotal,
                TotalDiscount: totalDiscount,
                NetRevenue: netRevenue,
                TotalCogs: totalCogs,
                TotalDisposalLoss: totalDisposalLoss,
                TotalImportValue: totalImportValue,
                GrossProfit: grossProfit,
                GrossProfitMarginPercent: grossProfitMarginPercent,
                DrugDetails: detailRows.AsReadOnly(),
                TotalReturnRefund: totalReturnRefund);
        });
    }

    private static DateTime NormalizeExclusiveEnd(DateTime toDate)
    {
        return toDate.TimeOfDay == TimeSpan.Zero
            ? toDate.Date.AddDays(1)
            : toDate.AddSeconds(1);
    }
}
