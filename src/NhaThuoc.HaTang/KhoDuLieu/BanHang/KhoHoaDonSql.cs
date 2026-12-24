using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho HoaDon &amp; ChiTietHoaDon.
/// Tham gia chung DonViCongViecSql ACID Transaction với phân hệ Kho (TV1) khi bán và hủy hóa đơn.
/// </summary>
public sealed class KhoHoaDonSql : IKhoHoaDon
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoHoaDonSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public HoaDon? LayTheoId(int idHoaDon, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdHoaDon, MaHoaDon, NgayLap, IdKhachHang, IdNguoiLap,
                       PhuongThucThanhToan, MaChienLuocGiamGia, TamTinh, SoTienGiam, TongThanhToan,
                       DiemTichLuyNhanDuoc, TrangThai, LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.HoaDon
                WHERE IdHoaDon = @IdHoaDon;
                """;

            HoaDon? hoaDon;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDon", SqlDbType.Int, idHoaDon);
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                hoaDon = AnhXaTieuDe(boDoc);
            }

            NapChiTietChoMotHoaDon(ketNoi, giaoDich, hoaDon);
            return hoaDon;
        });
    }

    public HoaDon? LayTheoMa(string maHoaDon, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdHoaDon, MaHoaDon, NgayLap, IdKhachHang, IdNguoiLap,
                       PhuongThucThanhToan, MaChienLuocGiamGia, TamTinh, SoTienGiam, TongThanhToan,
                       DiemTichLuyNhanDuoc, TrangThai, LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.HoaDon
                WHERE MaHoaDon = @MaHoaDon;
                """;

            HoaDon? hoaDon;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaHoaDon", SqlDbType.NVarChar, maHoaDon.Trim());
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                hoaDon = AnhXaTieuDe(boDoc);
            }

            NapChiTietChoMotHoaDon(ketNoi, giaoDich, hoaDon);
            return hoaDon;
        });
    }

    public IReadOnlyList<HoaDon> TimKiem(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idKhachHang = null,
        int? idNguoiLap = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT inv.IdHoaDon, inv.MaHoaDon, inv.NgayLap, inv.IdKhachHang, inv.IdNguoiLap,
                       inv.PhuongThucThanhToan, inv.MaChienLuocGiamGia, inv.TamTinh, inv.SoTienGiam, inv.TongThanhToan,
                       inv.DiemTichLuyNhanDuoc, inv.TrangThai, inv.LyDoHuy, inv.IdNguoiHuy, inv.ThoiDiemHuy, inv.GhiChu,
                       inv.NgayTao, inv.NgayCapNhat
                FROM dbo.HoaDon inv
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = inv.IdKhachHang
                WHERE (@TuNgay IS NULL OR inv.NgayLap >= @TuNgay)
                  AND (@DenNgayLoaiTru IS NULL OR inv.NgayLap < @DenNgayLoaiTru)
                  AND (@IdKhachHang IS NULL OR inv.IdKhachHang = @IdKhachHang)
                  AND (@IdNguoiLap IS NULL OR inv.IdNguoiLap = @IdNguoiLap)
                  AND (@TrangThai IS NULL OR inv.TrangThai = @TrangThai)
                  AND (@TuKhoa IS NULL
                       OR inv.MaHoaDon LIKE @MauTuKhoa
                       OR ISNULL(c.HoTen, N'') LIKE @MauTuKhoa
                       OR ISNULL(c.SoDienThoai, N'') LIKE @MauTuKhoa)
                ORDER BY inv.NgayLap DESC, inv.IdHoaDon DESC;
                """;

            var theoId = new Dictionary<int, HoaDon>();
            var danhSach = new List<HoaDon>();

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoTimKiem(lenhSql, tuNgay, denNgay, idKhachHang, idNguoiLap, trangThai, tuKhoa);
                using var boDoc = lenhSql.ExecuteReader();
                while (boDoc.Read())
                {
                    var hoaDon = AnhXaTieuDe(boDoc);
                    theoId[hoaDon.Id] = hoaDon;
                    danhSach.Add(hoaDon);
                }
            }

            if (danhSach.Count == 0)
            {
                return (IReadOnlyList<HoaDon>)danhSach.AsReadOnly();
            }

            const string linesSql = """
                SELECT item.IdChiTietHoaDon, item.IdHoaDon, item.IdThuoc, item.IdLoThuoc,
                       item.SoLuong, item.DonGiaBanLichSu, item.GiaVonLichSu
                FROM dbo.ChiTietHoaDon item
                INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = item.IdHoaDon
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = inv.IdKhachHang
                WHERE (@TuNgay IS NULL OR inv.NgayLap >= @TuNgay)
                  AND (@DenNgayLoaiTru IS NULL OR inv.NgayLap < @DenNgayLoaiTru)
                  AND (@IdKhachHang IS NULL OR inv.IdKhachHang = @IdKhachHang)
                  AND (@IdNguoiLap IS NULL OR inv.IdNguoiLap = @IdNguoiLap)
                  AND (@TrangThai IS NULL OR inv.TrangThai = @TrangThai)
                  AND (@TuKhoa IS NULL
                       OR inv.MaHoaDon LIKE @MauTuKhoa
                       OR ISNULL(c.HoTen, N'') LIKE @MauTuKhoa
                       OR ISNULL(c.SoDienThoai, N'') LIKE @MauTuKhoa)
                ORDER BY item.IdChiTietHoaDon ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoTimKiem(lenhDong, tuNgay, denNgay, idKhachHang, idNguoiLap, trangThai, tuKhoa);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    var dong = AnhXaDong(docDong);
                    if (theoId.TryGetValue(dong.IdHoaDon, out var hoaDonCha))
                    {
                        hoaDonCha.NapDongChiTietDaCo(dong);
                    }
                }
            }

            return (IReadOnlyList<HoaDon>)danhSach.AsReadOnly();
        });
    }

    public IReadOnlyList<TomTatQuanLyHoaDonDto> TimKiemTomTatQuanLy(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null,
        PhuongThucThanhToan? phuongThucThanhToan = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT
                    inv.IdHoaDon,
                    inv.MaHoaDon,
                    inv.NgayLap,
                    inv.IdKhachHang,
                    ISNULL(c.HoTen, N'Khách lẻ') AS CustomerName,
                    c.SoDienThoai AS CustomerPhone,
                    inv.IdNguoiLap,
                    CASE WHEN cu.IdNguoiDung IS NULL THEN CONCAT(N'User #', inv.IdNguoiLap)
                         ELSE CONCAT(cu.HoTen, N' (', cu.TenDangNhap, N')') END AS CreatedByUserName,
                    inv.PhuongThucThanhToan,
                    inv.MaChienLuocGiamGia,
                    inv.TamTinh,
                    inv.SoTienGiam,
                    inv.TongThanhToan,
                    inv.DiemTichLuyNhanDuoc,
                    inv.TrangThai,
                    inv.LyDoHuy,
                    CASE WHEN xu.IdNguoiDung IS NULL THEN NULL
                         ELSE CONCAT(xu.HoTen, N' (', xu.TenDangNhap, N')') END AS CancelledByUserName,
                    inv.ThoiDiemHuy,
                    inv.GhiChu,
                    ISNULL(cnt.ItemCount, 0) AS ItemCount
                FROM dbo.HoaDon inv
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = inv.IdKhachHang
                LEFT JOIN dbo.NguoiDung cu ON cu.IdNguoiDung = inv.IdNguoiLap
                LEFT JOIN dbo.NguoiDung xu ON xu.IdNguoiDung = inv.IdNguoiHuy
                LEFT JOIN (
                    SELECT IdHoaDon, COUNT(*) AS ItemCount
                    FROM dbo.ChiTietHoaDon
                    GROUP BY IdHoaDon
                ) cnt ON cnt.IdHoaDon = inv.IdHoaDon
                WHERE (@TuNgay IS NULL OR inv.NgayLap >= @TuNgay)
                  AND (@DenNgayLoaiTru IS NULL OR inv.NgayLap < @DenNgayLoaiTru)
                  AND (@TrangThai IS NULL OR inv.TrangThai = @TrangThai)
                  AND (@PhuongThucThanhToan IS NULL OR inv.PhuongThucThanhToan = @PhuongThucThanhToan)
                  AND (@TuKhoa IS NULL
                       OR inv.MaHoaDon LIKE @MauTuKhoa
                       OR ISNULL(c.HoTen, N'') LIKE @MauTuKhoa
                       OR ISNULL(c.SoDienThoai, N'') LIKE @MauTuKhoa)
                ORDER BY inv.NgayLap DESC, inv.IdHoaDon DESC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            ThemThamSoTimKiem(lenhSql, tuNgay, denNgay, idKhachHang: null, idNguoiLap: null, trangThai, tuKhoa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@PhuongThucThanhToan", SqlDbType.TinyInt, phuongThucThanhToan.HasValue ? (byte)phuongThucThanhToan.Value : null);

            var danhSach = new List<TomTatQuanLyHoaDonDto>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                danhSach.Add(AnhXaTomTatQuanLy(boDoc));
            }

            return (IReadOnlyList<TomTatQuanLyHoaDonDto>)danhSach.AsReadOnly();
        });
    }

    public ChiTietQuanLyHoaDonDto? LayChiTietQuanLy(int idHoaDon, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT
                    inv.IdHoaDon,
                    inv.MaHoaDon,
                    inv.NgayLap,
                    inv.IdKhachHang,
                    ISNULL(c.HoTen, N'Khách lẻ') AS CustomerName,
                    c.SoDienThoai AS CustomerPhone,
                    inv.IdNguoiLap,
                    CASE WHEN cu.IdNguoiDung IS NULL THEN CONCAT(N'User #', inv.IdNguoiLap)
                         ELSE CONCAT(cu.HoTen, N' (', cu.TenDangNhap, N')') END AS CreatedByUserName,
                    inv.PhuongThucThanhToan,
                    inv.MaChienLuocGiamGia,
                    inv.TamTinh,
                    inv.SoTienGiam,
                    inv.TongThanhToan,
                    inv.DiemTichLuyNhanDuoc,
                    inv.TrangThai,
                    inv.LyDoHuy,
                    CASE WHEN xu.IdNguoiDung IS NULL THEN NULL
                         ELSE CONCAT(xu.HoTen, N' (', xu.TenDangNhap, N')') END AS CancelledByUserName,
                    inv.ThoiDiemHuy,
                    inv.GhiChu,
                    ISNULL((SELECT COUNT(*) FROM dbo.ChiTietHoaDon WHERE IdHoaDon = inv.IdHoaDon), 0) AS ItemCount
                FROM dbo.HoaDon inv
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = inv.IdKhachHang
                LEFT JOIN dbo.NguoiDung cu ON cu.IdNguoiDung = inv.IdNguoiLap
                LEFT JOIN dbo.NguoiDung xu ON xu.IdNguoiDung = inv.IdNguoiHuy
                WHERE inv.IdHoaDon = @IdHoaDon;
                """;

            TomTatQuanLyHoaDonDto? tieuDe;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDon", SqlDbType.Int, idHoaDon);
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                tieuDe = AnhXaTomTatQuanLy(boDoc);
            }

            const string linesSql = """
                SELECT
                    item.IdThuoc,
                    ISNULL(d.MaThuoc, CONCAT(N'TH#', item.IdThuoc)) AS DrugCode,
                    ISNULL(d.TenThuoc, CONCAT(N'Thuốc #', item.IdThuoc)) AS DrugName,
                    ISNULL(d.DonViTinh, N'ĐV') AS Unit,
                    item.IdLoThuoc,
                    item.SoLuong,
                    item.DonGiaBanLichSu,
                    item.GiaVonLichSu,
                    CAST(item.SoLuong AS DECIMAL(18,2)) * item.DonGiaBanLichSu AS LineTotal
                FROM dbo.ChiTietHoaDon item
                LEFT JOIN dbo.Thuoc d ON d.IdThuoc = item.IdThuoc
                WHERE item.IdHoaDon = @IdHoaDon
                ORDER BY item.IdChiTietHoaDon ASC;
                """;

            var chiTiet = new List<DongQuanLyHoaDonDto>();
            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdHoaDon", SqlDbType.Int, idHoaDon);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    chiTiet.Add(new DongQuanLyHoaDonDto(
                        IdThuoc: docDong.GetInt32(0),
                        MaThuoc: docDong.GetString(1),
                        TenThuoc: docDong.GetString(2),
                        DonViTinh: docDong.GetString(3),
                        IdLoThuoc: docDong.GetInt32(4),
                        SoLuong: docDong.GetInt32(5),
                        DonGiaBanLichSu: docDong.GetDecimal(6),
                        GiaVonLichSu: docDong.GetDecimal(7),
                        ThanhTien: docDong.GetDecimal(8)));
                }
            }

            return new ChiTietQuanLyHoaDonDto(tieuDe, chiTiet.AsReadOnly());
        });
    }

    private static TomTatQuanLyHoaDonDto AnhXaTomTatQuanLy(SqlDataReader boDoc)
    {
        return new TomTatQuanLyHoaDonDto(
            Id: boDoc.GetInt32(0),
            MaHoaDon: boDoc.GetString(1),
            NgayLap: boDoc.GetDateTime(2),
            IdKhachHang: boDoc.IsDBNull(3) ? null : boDoc.GetInt32(3),
            TenKhachHang: boDoc.GetString(4),
            SoDienThoaiKhachHang: boDoc.IsDBNull(5) ? null : boDoc.GetString(5),
            IdNguoiLap: boDoc.GetInt32(6),
            TenNguoiLap: boDoc.GetString(7),
            PhuongThucThanhToan: (PhuongThucThanhToan)boDoc.GetByte(8),
            MaChienLuocGiamGia: boDoc.GetString(9),
            TamTinh: boDoc.GetDecimal(10),
            SoTienGiam: boDoc.GetDecimal(11),
            TongThanhToan: boDoc.GetDecimal(12),
            DiemTichLuyNhanDuoc: boDoc.GetInt32(13),
            TrangThai: (TrangThaiChungTu)boDoc.GetByte(14),
            LyDoHuy: boDoc.IsDBNull(15) ? null : boDoc.GetString(15),
            TenNguoiHuy: boDoc.IsDBNull(16) ? null : boDoc.GetString(16),
            ThoiDiemHuy: boDoc.IsDBNull(17) ? null : boDoc.GetDateTime(17),
            GhiChu: boDoc.IsDBNull(18) ? null : boDoc.GetString(18),
            SoDongChiTiet: boDoc.GetInt32(19));
    }

    public int ThemMoi(HoaDon hoaDon, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                INSERT INTO dbo.HoaDon
                    (MaHoaDon, NgayLap, IdKhachHang, IdNguoiLap, PhuongThucThanhToan,
                     MaChienLuocGiamGia, TamTinh, SoTienGiam, TongThanhToan, DiemTichLuyNhanDuoc,
                     TrangThai, LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat)
                VALUES
                    (@MaHoaDon, @NgayLap, @IdKhachHang, @IdNguoiLap, @PhuongThucThanhToan,
                     @MaChienLuocGiamGia, @TamTinh, @SoTienGiam, @TongThanhToan, @DiemTichLuyNhanDuoc,
                     @TrangThai, @LyDoHuy, @IdNguoiHuy, @ThoiDiemHuy, @GhiChu, @NgayTao, @NgayCapNhat);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int idMoi;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaHoaDon", SqlDbType.NVarChar, hoaDon.MaHoaDon);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayLap", SqlDbType.DateTime2, hoaDon.NgayLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, hoaDon.IdKhachHang);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, hoaDon.IdNguoiLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)hoaDon.PhuongThucThanhToan);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaChienLuocGiamGia", SqlDbType.NVarChar, hoaDon.MaChienLuocGiamGia);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TamTinh", hoaDon.TamTinh);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienGiam", hoaDon.SoTienGiam);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongThanhToan", hoaDon.TongThanhToan);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@DiemTichLuyNhanDuoc", SqlDbType.Int, hoaDon.DiemTichLuyNhanDuoc);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)hoaDon.TrangThai);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoHuy", SqlDbType.NVarChar, hoaDon.LyDoHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiHuy", SqlDbType.Int, hoaDon.IdNguoiHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemHuy", SqlDbType.DateTime2, hoaDon.ThoiDiemHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, hoaDon.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, hoaDon.NgayTao);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, hoaDon.NgayCapNhat);

                idMoi = Convert.ToInt32(lenhSql.ExecuteScalar());
            }

            hoaDon.GanId(idMoi);

            const string lineSql = """
                INSERT INTO dbo.ChiTietHoaDon
                    (IdHoaDon, IdThuoc, IdLoThuoc, SoLuong, DonGiaBanLichSu, GiaVonLichSu)
                VALUES
                    (@IdHoaDon, @IdThuoc, @IdLoThuoc, @SoLuong, @DonGiaBanLichSu, @GiaVonLichSu);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (ChiTietHoaDon dong in hoaDon.ChiTiet)
            {
                dong.GanVaoHoaDon(idMoi);

                using var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, lineSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdHoaDon", SqlDbType.Int, idMoi);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdThuoc", SqlDbType.Int, dong.IdThuoc);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdLoThuoc", SqlDbType.Int, dong.IdLoThuoc);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@SoLuong", SqlDbType.Int, dong.SoLuong);
                TroGiupKhoSql.ThemThamSoDecimal(lenhDong, "@DonGiaBanLichSu", dong.DonGiaBanLichSu);
                TroGiupKhoSql.ThemThamSoDecimal(lenhDong, "@GiaVonLichSu", dong.GiaVonLichSu);

                int idDong = Convert.ToInt32(lenhDong.ExecuteScalar());
                if (dong.Id == 0)
                {
                    dong.GanId(idDong);
                }
            }

            return idMoi;
        });
    }

    public void CapNhatTrangThaiVaHuy(HoaDon hoaDon, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.HoaDon
                SET TrangThai = @TrangThai,
                    LyDoHuy = @LyDoHuy,
                    IdNguoiHuy = @IdNguoiHuy,
                    ThoiDiemHuy = @ThoiDiemHuy,
                    GhiChu = @GhiChu,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdHoaDon = @IdHoaDon;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDon", SqlDbType.Int, hoaDon.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)hoaDon.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoHuy", SqlDbType.NVarChar, hoaDon.LyDoHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiHuy", SqlDbType.Int, hoaDon.IdNguoiHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemHuy", SqlDbType.DateTime2, hoaDon.ThoiDiemHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, hoaDon.GhiChu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, hoaDon.NgayCapNhat ?? DateTime.Now);

            lenhSql.ExecuteNonQuery();
        });
    }

    private void NapChiTietChoMotHoaDon(SqlConnection ketNoi, SqlTransaction? giaoDich, HoaDon hoaDon)
    {
        const string linesSql = """
            SELECT IdChiTietHoaDon, IdHoaDon, IdThuoc, IdLoThuoc, SoLuong, DonGiaBanLichSu, GiaVonLichSu
            FROM dbo.ChiTietHoaDon
            WHERE IdHoaDon = @IdHoaDon
            ORDER BY IdChiTietHoaDon ASC;
            """;

        using var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
        TroGiupKhoSql.ThemThamSo(lenhDong, "@IdHoaDon", SqlDbType.Int, hoaDon.Id);
        using var docDong = lenhDong.ExecuteReader();
        while (docDong.Read())
        {
            hoaDon.NapDongChiTietDaCo(AnhXaDong(docDong));
        }
    }

    private static void ThemThamSoTimKiem(
        SqlCommand lenhSql,
        DateTime? tuNgay,
        DateTime? denNgay,
        int? idKhachHang,
        int? idNguoiLap,
        TrangThaiChungTu? trangThai,
        string? tuKhoa)
    {
        DateTime? denNgayLoaiTru = denNgay.HasValue
            ? (denNgay.Value.TimeOfDay == TimeSpan.Zero ? denNgay.Value.Date.AddDays(1) : denNgay.Value.AddSeconds(1))
            : null;
        string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
        string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, idKhachHang);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, idNguoiLap);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);
    }

    private static HoaDon AnhXaTieuDe(SqlDataReader boDoc)
    {
        return new HoaDon(
            maHoaDon: boDoc.GetString(1),
            ngayLap: boDoc.GetDateTime(2),
            idNguoiLap: boDoc.GetInt32(4),
            idKhachHang: boDoc.IsDBNull(3) ? null : boDoc.GetInt32(3),
            phuongThucThanhToan: (PhuongThucThanhToan)boDoc.GetByte(5),
            maChienLuocGiamGia: boDoc.GetString(6),
            trangThai: (TrangThaiChungTu)boDoc.GetByte(11),
            tamTinh: boDoc.GetDecimal(7),
            soTienGiam: boDoc.GetDecimal(8),
            tongThanhToan: boDoc.GetDecimal(9),
            diemTichLuyNhanDuoc: boDoc.GetInt32(10),
            lyDoHuy: boDoc.IsDBNull(12) ? null : boDoc.GetString(12),
            idNguoiHuy: boDoc.IsDBNull(13) ? null : boDoc.GetInt32(13),
            thoiDiemHuy: boDoc.IsDBNull(14) ? null : boDoc.GetDateTime(14),
            ghiChu: boDoc.IsDBNull(15) ? null : boDoc.GetString(15),
            id: boDoc.GetInt32(0),
            ngayTao: boDoc.GetDateTime(16),
            ngayCapNhat: boDoc.IsDBNull(17) ? null : boDoc.GetDateTime(17));
    }

    private static ChiTietHoaDon AnhXaDong(SqlDataReader boDoc)
    {
        return new ChiTietHoaDon(
            idHoaDon: boDoc.GetInt32(1),
            idThuoc: boDoc.GetInt32(2),
            idLoThuoc: boDoc.GetInt32(3),
            soLuong: boDoc.GetInt32(4),
            donGiaBanLichSu: boDoc.GetDecimal(5),
            giaVonLichSu: boDoc.GetDecimal(6),
            id: boDoc.GetInt32(0));
    }
}
