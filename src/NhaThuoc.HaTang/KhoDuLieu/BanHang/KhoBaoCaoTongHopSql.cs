using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository báo cáo tối ưu dùng CTE &amp; JOIN (0 N+1 query, 0 nhân bản dòng, 100% SqlParameter)
/// cho BC03 (Doanh thu), BC04 (Đơn thuốc) và BC05 (Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp TV1 ↔ TV2).
/// </summary>
public sealed class KhoBaoCaoTongHopSql : IKhoBaoCaoTongHop
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoBaoCaoTongHopSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    /// <inheritdoc />
    public IReadOnlyList<DongBaoCaoDoanhThu> LayBaoCaoDoanhThu(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNguoiLap = null,
        IDonViCongViec? donViCongViec = null)
    {
        DateTime denNgayLoaiTru = ChuanHoaNgayKetThucLoaiTru(denNgay);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                WITH LineCogs AS (
                    SELECT item.IdHoaDon,
                           SUM(CAST(item.SoLuong AS DECIMAL(18,2)) * item.GiaVonLichSu) AS TotalCogs
                    FROM dbo.ChiTietHoaDon item
                    INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = item.IdHoaDon
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                    GROUP BY item.IdHoaDon
                ),
                RestoredCogsByReturn AS (
                    SELECT rri.IdPhieuDoiTra,
                           SUM(CAST(rri.SoLuongTra AS DECIMAL(18,2)) * ii.GiaVonLichSu) AS RestoredCogs
                    FROM dbo.ChiTietPhieuDoiTra rri
                    INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = rri.IdPhieuDoiTra
                    INNER JOIN dbo.ChiTietHoaDon ii
                        ON ii.IdHoaDon = rr.IdHoaDonGoc AND ii.IdLoThuoc = rri.IdLoThuoc
                    WHERE rr.TrangThai = 2
                      AND rri.HoanTonVeKho = 1
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                    GROUP BY rri.IdPhieuDoiTra
                ),
                RevenueEntries AS (
                    SELECT
                        CAST(inv.NgayLap AS DATE) AS ReportDate,
                        inv.IdNguoiLap,
                        1 AS InvoiceCount,
                        inv.TamTinh AS TotalSubtotal,
                        inv.SoTienGiam AS TotalDiscount,
                        CAST(0 AS DECIMAL(18,2)) AS ReturnRefundAmount,
                        inv.TongThanhToan AS NetRevenue,
                        ISNULL(lc.TotalCogs, 0) AS TotalCogs
                    FROM dbo.HoaDon inv
                    LEFT JOIN LineCogs lc ON lc.IdHoaDon = inv.IdHoaDon
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru

                    UNION ALL

                    SELECT
                        CAST(rr.NgayLap AS DATE) AS ReportDate,
                        origInv.IdNguoiLap,
                        0 AS InvoiceCount,
                        CAST(0 AS DECIMAL(18,2)) AS TotalSubtotal,
                        CAST(0 AS DECIMAL(18,2)) AS TotalDiscount,
                        rr.TongTienHoan AS ReturnRefundAmount,
                        -rr.TongTienHoan AS NetRevenue,
                        -ISNULL(rc.RestoredCogs, 0) AS TotalCogs
                    FROM dbo.PhieuDoiTra rr
                    INNER JOIN dbo.HoaDon origInv ON origInv.IdHoaDon = rr.IdHoaDonGoc
                    LEFT JOIN RestoredCogsByReturn rc ON rc.IdPhieuDoiTra = rr.IdPhieuDoiTra
                    WHERE rr.TrangThai = 2
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                )
                SELECT
                    x.ReportDate,
                    x.IdNguoiLap,
                    u.MaNguoiDung,
                    u.HoTen AS StaffName,
                    SUM(x.InvoiceCount) AS InvoiceCount,
                    SUM(x.TotalSubtotal) AS TotalSubtotal,
                    SUM(x.TotalDiscount) AS TotalDiscount,
                    SUM(x.ReturnRefundAmount) AS TotalReturnRefund,
                    SUM(x.NetRevenue) AS NetRevenue,
                    SUM(x.TotalCogs) AS TotalCogs
                FROM RevenueEntries x
                INNER JOIN dbo.NguoiDung u ON u.IdNguoiDung = x.IdNguoiLap
                WHERE (@IdNguoiLap IS NULL OR x.IdNguoiLap = @IdNguoiLap)
                GROUP BY
                    x.ReportDate,
                    x.IdNguoiLap,
                    u.MaNguoiDung,
                    u.HoTen
                ORDER BY x.ReportDate DESC, StaffName ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, idNguoiLap);

            var danhSachDong = new List<DongBaoCaoDoanhThu>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                decimal tongTienHoanDoiTra = boDoc.GetDecimal(7);
                decimal doanhThuThuan = boDoc.GetDecimal(8);
                decimal tongGiaVon = boDoc.GetDecimal(9);

                danhSachDong.Add(new DongBaoCaoDoanhThu(
                    Ngay: boDoc.GetDateTime(0),
                    IdNguoiLap: boDoc.GetInt32(1),
                    MaNguoiDung: boDoc.GetString(2),
                    TenNhanVien: boDoc.GetString(3),
                    SoHoaDon: boDoc.GetInt32(4),
                    TongTamTinh: boDoc.GetDecimal(5),
                    TongGiamGia: boDoc.GetDecimal(6),
                    DoanhThuThuan: doanhThuThuan,
                    TongGiaVon: tongGiaVon,
                    LoiNhuanGop: doanhThuThuan - tongGiaVon,
                    TongTienHoanDoiTra: tongTienHoanDoiTra));
            }

            return (IReadOnlyList<DongBaoCaoDoanhThu>)danhSachDong.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public KetQuaBaoCaoDonThuoc LayBaoCaoDonThuoc(
        DateTime tuNgay,
        DateTime denNgay,
        string boLocRx = "RX",
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null)
    {
        DateTime denNgayLoaiTru = ChuanHoaNgayKetThucLoaiTru(denNgay);
        string boLocChuanHoa = string.IsNullOrWhiteSpace(boLocRx) ? "RX" : boLocRx.Trim().ToUpperInvariant();
        string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
        string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string summarySql = """
                WITH InvoiceRxFlag AS (
                    SELECT
                        inv.IdHoaDon,
                        MAX(CASE WHEN d.LaThuocKeDon = 1 THEN 1 ELSE 0 END) AS HasRx
                    FROM dbo.HoaDon inv
                    INNER JOIN dbo.ChiTietHoaDon ii ON ii.IdHoaDon = inv.IdHoaDon
                    INNER JOIN dbo.Thuoc d ON d.IdThuoc = ii.IdThuoc
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                    GROUP BY inv.IdHoaDon
                ),
                ItemAgg AS (
                    SELECT
                        ISNULL(SUM(CASE WHEN d.LaThuocKeDon = 1 THEN ii.SoLuong ELSE 0 END), 0) AS TotalPrescriptionUnits,
                        ISNULL(SUM(CASE WHEN d.LaThuocKeDon = 1 THEN CAST(ii.SoLuong AS DECIMAL(18,2)) * ii.DonGiaBanLichSu ELSE 0 END), 0) AS PrescriptionRevenue,
                        ISNULL(SUM(CASE WHEN d.LaThuocKeDon = 0 THEN CAST(ii.SoLuong AS DECIMAL(18,2)) * ii.DonGiaBanLichSu ELSE 0 END), 0) AS OtcRevenue
                    FROM dbo.HoaDon inv
                    INNER JOIN dbo.ChiTietHoaDon ii ON ii.IdHoaDon = inv.IdHoaDon
                    INNER JOIN dbo.Thuoc d ON d.IdThuoc = ii.IdThuoc
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                )
                SELECT
                    (SELECT COUNT(*) FROM InvoiceRxFlag) AS TotalInvoiceCount,
                    (SELECT ISNULL(SUM(HasRx), 0) FROM InvoiceRxFlag) AS PrescriptionInvoiceCount,
                    ia.TotalPrescriptionUnits,
                    ia.PrescriptionRevenue,
                    ia.OtcRevenue
                FROM ItemAgg ia;
                """;

            int tongSoHoaDon = 0;
            int soHoaDonKeDon = 0;
            int tongSoLuongThuocKeDon = 0;
            decimal doanhThuThuocKeDon = 0m;
            decimal doanhThuThuocOtc = 0m;

            using (var lenhTomTat = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, summarySql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhTomTat, "@TuNgay", SqlDbType.DateTime2, tuNgay);
                TroGiupKhoSql.ThemThamSo(lenhTomTat, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);

                using var boDoc = lenhTomTat.ExecuteReader();
                if (boDoc.Read())
                {
                    tongSoHoaDon = boDoc.GetInt32(0);
                    soHoaDonKeDon = boDoc.GetInt32(1);
                    tongSoLuongThuocKeDon = boDoc.GetInt32(2);
                    doanhThuThuocKeDon = boDoc.GetDecimal(3);
                    doanhThuThuocOtc = boDoc.GetDecimal(4);
                }
            }

            const string detailSql = """
                SELECT
                    inv.IdHoaDon,
                    inv.MaHoaDon,
                    inv.NgayLap,
                    c.MaKhachHang,
                    ISNULL(c.HoTen, N'Khách vãng lai') AS CustomerName,
                    u.MaNguoiDung AS StaffCode,
                    u.HoTen AS StaffName,
                    d.IdThuoc,
                    d.MaThuoc,
                    d.TenThuoc,
                    d.HoatChat,
                    d.DonViTinh,
                    db.SoLo,
                    d.LaThuocKeDon,
                    ii.SoLuong,
                    ii.DonGiaBanLichSu,
                    CAST(ii.SoLuong AS DECIMAL(18,2)) * ii.DonGiaBanLichSu AS LineTotal
                FROM dbo.HoaDon inv
                INNER JOIN dbo.ChiTietHoaDon ii ON ii.IdHoaDon = inv.IdHoaDon
                INNER JOIN dbo.Thuoc d ON d.IdThuoc = ii.IdThuoc
                INNER JOIN dbo.LoThuoc db ON db.IdLoThuoc = ii.IdLoThuoc
                INNER JOIN dbo.NguoiDung u ON u.IdNguoiDung = inv.IdNguoiLap
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = inv.IdKhachHang
                WHERE inv.TrangThai = 2
                  AND inv.NgayLap >= @TuNgay
                  AND inv.NgayLap < @DenNgayLoaiTru
                  AND (
                        @BoLocKeDon = 'ALL'
                        OR (@BoLocKeDon = 'RX' AND d.LaThuocKeDon = 1)
                        OR (@BoLocKeDon = 'OTC' AND d.LaThuocKeDon = 0)
                  )
                  AND (
                        @TuKhoa IS NULL
                        OR inv.MaHoaDon LIKE @MauTuKhoa
                        OR d.MaThuoc LIKE @MauTuKhoa
                        OR d.TenThuoc LIKE @MauTuKhoa
                        OR d.HoatChat LIKE @MauTuKhoa
                        OR db.SoLo LIKE @MauTuKhoa
                        OR ISNULL(c.MaKhachHang, N'') LIKE @MauTuKhoa
                        OR ISNULL(c.HoTen, N'Khách vãng lai') LIKE @MauTuKhoa
                        OR u.HoTen LIKE @MauTuKhoa
                  )
                ORDER BY inv.NgayLap DESC, inv.MaHoaDon DESC, d.MaThuoc ASC;
                """;

            var chiTiet = new List<DongBaoCaoDonThuoc>();
            using (var lenhChiTiet = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, detailSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@TuNgay", SqlDbType.DateTime2, tuNgay);
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@BoLocKeDon", SqlDbType.VarChar, boLocChuanHoa);
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);

                using var boDoc = lenhChiTiet.ExecuteReader();
                while (boDoc.Read())
                {
                    chiTiet.Add(new DongBaoCaoDonThuoc(
                        IdHoaDon: boDoc.GetInt32(0),
                        MaHoaDon: boDoc.GetString(1),
                        NgayLap: boDoc.GetDateTime(2),
                        MaKhachHang: boDoc.IsDBNull(3) ? null : boDoc.GetString(3),
                        TenKhachHang: boDoc.GetString(4),
                        MaNhanVien: boDoc.GetString(5),
                        TenNhanVien: boDoc.GetString(6),
                        IdThuoc: boDoc.GetInt32(7),
                        MaThuoc: boDoc.GetString(8),
                        TenThuoc: boDoc.GetString(9),
                        HoatChat: boDoc.GetString(10),
                        DonViTinh: boDoc.GetString(11),
                        SoLo: boDoc.GetString(12),
                        LaThuocKeDon: boDoc.GetBoolean(13),
                        SoLuong: boDoc.GetInt32(14),
                        DonGiaBanLichSu: boDoc.GetDecimal(15),
                        ThanhTien: boDoc.GetDecimal(16)));
                }
            }

            int soHoaDonChiOtc = tongSoHoaDon - soHoaDonKeDon;
            decimal tongDoanhSoGop = doanhThuThuocKeDon + doanhThuThuocOtc;
            decimal tyTrongDoanhThuRxPhanTram = tongDoanhSoGop > 0m
                ? Math.Round((doanhThuThuocKeDon / tongDoanhSoGop) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new KetQuaBaoCaoDonThuoc(
                TuNgay: tuNgay,
                DenNgay: denNgay,
                CheDoLoc: boLocChuanHoa,
                TongSoHoaDon: tongSoHoaDon,
                SoHoaDonKeDon: soHoaDonKeDon,
                SoHoaDonChiOtc: soHoaDonChiOtc,
                TongSoLuongThuocKeDon: tongSoLuongThuocKeDon,
                DoanhThuThuocKeDon: doanhThuThuocKeDon,
                DoanhThuThuocOtc: doanhThuThuocOtc,
                TyTrongDoanhThuRxPhanTram: tyTrongDoanhThuRxPhanTram,
                ChiTiet: chiTiet.AsReadOnly());
        });
    }

    /// <inheritdoc />
    public TomTatLoiNhuanTongHopDto LayBaoCaoLoiNhuanTongHop(
        DateTime tuNgay,
        DateTime denNgay,
        IDonViCongViec? donViCongViec = null)
    {
        DateTime denNgayLoaiTru = ChuanHoaNgayKetThucLoaiTru(denNgay);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string summarySql = """
                WITH InvoiceSummary AS (
                    SELECT
                        SUM(CASE WHEN inv.TrangThai = 2 THEN 1 ELSE 0 END) AS CompletedInvoiceCount,
                        SUM(CASE WHEN inv.TrangThai = 3 THEN 1 ELSE 0 END) AS CancelledInvoiceCount,
                        ISNULL(SUM(CASE WHEN inv.TrangThai = 2 THEN inv.TamTinh ELSE 0 END), 0) AS TotalSubtotal,
                        ISNULL(SUM(CASE WHEN inv.TrangThai = 2 THEN inv.SoTienGiam ELSE 0 END), 0) AS TotalDiscount,
                        ISNULL(SUM(CASE WHEN inv.TrangThai = 2 THEN inv.TongThanhToan ELSE 0 END), 0) AS GrossRevenue
                    FROM dbo.HoaDon inv
                    WHERE inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                ),
                CogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(item.SoLuong AS DECIMAL(18,2)) * item.GiaVonLichSu), 0) AS TotalCogs
                    FROM dbo.ChiTietHoaDon item
                    INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = item.IdHoaDon
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                ),
                ReturnSummary AS (
                    SELECT
                        ISNULL(SUM(rr.TongTienHoan), 0) AS TotalReturnRefund
                    FROM dbo.PhieuDoiTra rr
                    WHERE rr.TrangThai = 2
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                ),
                RestoredCogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(rri.SoLuongTra AS DECIMAL(18,2)) * ii.GiaVonLichSu), 0) AS TotalRestoredCogs
                    FROM dbo.ChiTietPhieuDoiTra rri
                    INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = rri.IdPhieuDoiTra
                    INNER JOIN dbo.ChiTietHoaDon ii
                        ON ii.IdHoaDon = rr.IdHoaDonGoc AND ii.IdLoThuoc = rri.IdLoThuoc
                    WHERE rr.TrangThai = 2
                      AND rri.HoanTonVeKho = 1
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                ),
                DisposalSummary AS (
                    SELECT
                        ISNULL(SUM(dr.TongGiaTriThietHai), 0) AS TotalDisposalLoss
                    FROM dbo.PhieuXuatHuy dr
                    WHERE dr.TrangThai = 2
                      AND dr.NgayLap >= @TuNgay
                      AND dr.NgayLap < @DenNgayLoaiTru
                ),
                ImportSummary AS (
                    SELECT
                        ISNULL(SUM(ir.TongTienNhap), 0) AS TotalImportValue
                    FROM dbo.PhieuNhap ir
                    WHERE ir.TrangThai = 2
                      AND ir.NgayLap >= @TuNgay
                      AND ir.NgayLap < @DenNgayLoaiTru
                )
                SELECT
                    ISNULL(inv.CompletedInvoiceCount, 0),
                    ISNULL(inv.CancelledInvoiceCount, 0),
                    inv.TotalSubtotal,
                    inv.TotalDiscount,
                    inv.GrossRevenue - ret.TotalReturnRefund AS NetRevenueAfterReturns,
                    cogs.TotalCogs - rc.TotalRestoredCogs AS NetCogs,
                    disp.TotalDisposalLoss,
                    imp.TotalImportValue,
                    ret.TotalReturnRefund
                FROM InvoiceSummary inv
                CROSS JOIN CogsSummary cogs
                CROSS JOIN ReturnSummary ret
                CROSS JOIN RestoredCogsSummary rc
                CROSS JOIN DisposalSummary disp
                CROSS JOIN ImportSummary imp;
                """;

            int soHoaDonHoanTat = 0;
            int soHoaDonDaHuy = 0;
            decimal tongTamTinh = 0m;
            decimal tongGiamGia = 0m;
            decimal doanhThuThuan = 0m;
            decimal tongGiaVon = 0m;
            decimal tongThietHaiXuatHuy = 0m;
            decimal tongGiaTriNhap = 0m;
            decimal tongTienHoanDoiTra = 0m;

            using (var lenhTomTat = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, summarySql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhTomTat, "@TuNgay", SqlDbType.DateTime2, tuNgay);
                TroGiupKhoSql.ThemThamSo(lenhTomTat, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);

                using var boDoc = lenhTomTat.ExecuteReader();
                if (boDoc.Read())
                {
                    soHoaDonHoanTat = boDoc.GetInt32(0);
                    soHoaDonDaHuy = boDoc.GetInt32(1);
                    tongTamTinh = boDoc.GetDecimal(2);
                    tongGiamGia = boDoc.GetDecimal(3);
                    doanhThuThuan = boDoc.GetDecimal(4);
                    tongGiaVon = boDoc.GetDecimal(5);
                    tongThietHaiXuatHuy = boDoc.GetDecimal(6);
                    tongGiaTriNhap = boDoc.GetDecimal(7);
                    tongTienHoanDoiTra = boDoc.GetDecimal(8);
                }
            }

            const string detailSql = """
                WITH ImportAgg AS (
                    SELECT
                        iri.IdThuoc,
                        SUM(iri.SoLuong) AS TotalImportedQuantity,
                        SUM(CAST(iri.SoLuong AS DECIMAL(18,2)) * iri.DonGiaNhap) AS TotalImportValue
                    FROM dbo.ChiTietPhieuNhap iri
                    INNER JOIN dbo.PhieuNhap ir ON ir.IdPhieuNhap = iri.IdPhieuNhap
                    WHERE ir.TrangThai = 2
                      AND ir.NgayLap >= @TuNgay
                      AND ir.NgayLap < @DenNgayLoaiTru
                    GROUP BY iri.IdThuoc
                ),
                SalesAgg AS (
                    SELECT
                        ii.IdThuoc,
                        SUM(ii.SoLuong) AS TotalSoldQuantity,
                        SUM(CAST(ii.SoLuong AS DECIMAL(18,2)) * ii.DonGiaBanLichSu) AS TotalGrossSales,
                        SUM(CAST(ii.SoLuong AS DECIMAL(18,2)) * ii.GiaVonLichSu) AS TotalSalesCogs
                    FROM dbo.ChiTietHoaDon ii
                    INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = ii.IdHoaDon
                    WHERE inv.TrangThai = 2
                      AND inv.NgayLap >= @TuNgay
                      AND inv.NgayLap < @DenNgayLoaiTru
                    GROUP BY ii.IdThuoc
                ),
                ReturnQtyAgg AS (
                    SELECT
                        rri.IdThuoc,
                        SUM(rri.SoLuongTra) AS TotalReturnedQuantity
                    FROM dbo.ChiTietPhieuDoiTra rri
                    INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = rri.IdPhieuDoiTra
                    WHERE rr.TrangThai = 2
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                    GROUP BY rri.IdThuoc
                ),
                RestoredCogsAgg AS (
                    SELECT
                        rri.IdThuoc,
                        SUM(CAST(rri.SoLuongTra AS DECIMAL(18,2)) * ii.GiaVonLichSu) AS RestoredCogs
                    FROM dbo.ChiTietPhieuDoiTra rri
                    INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = rri.IdPhieuDoiTra
                    INNER JOIN dbo.ChiTietHoaDon ii
                        ON ii.IdHoaDon = rr.IdHoaDonGoc AND ii.IdLoThuoc = rri.IdLoThuoc
                    WHERE rr.TrangThai = 2
                      AND rri.HoanTonVeKho = 1
                      AND rr.NgayLap >= @TuNgay
                      AND rr.NgayLap < @DenNgayLoaiTru
                    GROUP BY rri.IdThuoc
                ),
                DisposalAgg AS (
                    SELECT
                        db.IdThuoc,
                        SUM(dri.SoLuongXuatHuy) AS TotalDisposedQuantity,
                        SUM(CAST(dri.SoLuongXuatHuy AS DECIMAL(18,2)) * dri.GiaVonLichSu) AS TotalDisposalLoss
                    FROM dbo.ChiTietPhieuXuatHuy dri
                    INNER JOIN dbo.PhieuXuatHuy dr ON dr.IdPhieuXuatHuy = dri.IdPhieuXuatHuy
                    INNER JOIN dbo.LoThuoc db ON db.IdLoThuoc = dri.IdLoThuoc
                    WHERE dr.TrangThai = 2
                      AND dr.NgayLap >= @TuNgay
                      AND dr.NgayLap < @DenNgayLoaiTru
                    GROUP BY db.IdThuoc
                ),
                StockAgg AS (
                    SELECT
                        db.IdThuoc,
                        SUM(CASE WHEN db.TrangThai = 1 AND db.HanSuDung > CAST(GETDATE() AS DATE) THEN db.SoLuongTon ELSE 0 END) AS CurrentStockQuantity
                    FROM dbo.LoThuoc db
                    GROUP BY db.IdThuoc
                )
                SELECT
                    d.IdThuoc,
                    d.MaThuoc,
                    d.TenThuoc,
                    d.DonViTinh,
                    ISNULL(i.TotalImportedQuantity, 0) AS TotalImportedQuantity,
                    ISNULL(i.TotalImportValue, 0) AS TotalImportValue,
                    CASE
                        WHEN ISNULL(s.TotalSoldQuantity, 0) - ISNULL(rq.TotalReturnedQuantity, 0) < 0 THEN 0
                        ELSE ISNULL(s.TotalSoldQuantity, 0) - ISNULL(rq.TotalReturnedQuantity, 0)
                    END AS TotalSoldQuantity,
                    ISNULL(s.TotalGrossSales, 0) AS TotalGrossSales,
                    ISNULL(s.TotalSalesCogs, 0) - ISNULL(rc.RestoredCogs, 0) AS TotalSalesCogs,
                    ISNULL(disp.TotalDisposedQuantity, 0) AS TotalDisposedQuantity,
                    ISNULL(disp.TotalDisposalLoss, 0) AS TotalDisposalLoss,
                    ISNULL(st.CurrentStockQuantity, 0) AS CurrentStockQuantity
                FROM dbo.Thuoc d
                LEFT JOIN ImportAgg i ON i.IdThuoc = d.IdThuoc
                LEFT JOIN SalesAgg s ON s.IdThuoc = d.IdThuoc
                LEFT JOIN ReturnQtyAgg rq ON rq.IdThuoc = d.IdThuoc
                LEFT JOIN RestoredCogsAgg rc ON rc.IdThuoc = d.IdThuoc
                LEFT JOIN DisposalAgg disp ON disp.IdThuoc = d.IdThuoc
                LEFT JOIN StockAgg st ON st.IdThuoc = d.IdThuoc
                ORDER BY TotalGrossSales DESC, d.MaThuoc ASC;
                """;

            var chiTietThuoc = new List<DongLoiNhuanKhoTongHop>();
            using (var lenhChiTiet = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, detailSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@TuNgay", SqlDbType.DateTime2, tuNgay);
                TroGiupKhoSql.ThemThamSo(lenhChiTiet, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);

                using var boDoc = lenhChiTiet.ExecuteReader();
                while (boDoc.Read())
                {
                    chiTietThuoc.Add(new DongLoiNhuanKhoTongHop(
                        IdThuoc: boDoc.GetInt32(0),
                        MaThuoc: boDoc.GetString(1),
                        TenThuoc: boDoc.GetString(2),
                        DonViTinh: boDoc.GetString(3),
                        TongSoLuongNhap: boDoc.GetInt32(4),
                        TongGiaTriNhap: boDoc.GetDecimal(5),
                        TongSoLuongBan: boDoc.GetInt32(6),
                        TongDoanhSoGop: boDoc.GetDecimal(7),
                        TongGiaVonBan: boDoc.GetDecimal(8),
                        TongSoLuongXuatHuy: boDoc.GetInt32(9),
                        TongThietHaiXuatHuy: boDoc.GetDecimal(10),
                        SoLuongTonHienTai: boDoc.GetInt32(11)));
                }
            }

            decimal loiNhuanGop = doanhThuThuan - tongGiaVon - tongThietHaiXuatHuy;
            decimal bienLoiNhuanGopPhanTram = doanhThuThuan > 0m
                ? Math.Round((loiNhuanGop / doanhThuThuan) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new TomTatLoiNhuanTongHopDto(
                TuNgay: tuNgay,
                DenNgay: denNgay,
                SoHoaDonHoanTat: soHoaDonHoanTat,
                SoHoaDonDaHuy: soHoaDonDaHuy,
                TongTamTinh: tongTamTinh,
                TongGiamGia: tongGiamGia,
                DoanhThuThuan: doanhThuThuan,
                TongGiaVon: tongGiaVon,
                TongThietHaiXuatHuy: tongThietHaiXuatHuy,
                TongGiaTriNhap: tongGiaTriNhap,
                LoiNhuanGop: loiNhuanGop,
                BienLoiNhuanGopPhanTram: bienLoiNhuanGopPhanTram,
                ChiTietThuoc: chiTietThuoc.AsReadOnly(),
                TongTienHoanDoiTra: tongTienHoanDoiTra);
        });
    }

    private static DateTime ChuanHoaNgayKetThucLoaiTru(DateTime denNgay)
    {
        return denNgay.TimeOfDay == TimeSpan.Zero
            ? denNgay.Date.AddDays(1)
            : denNgay.AddSeconds(1);
    }
}
