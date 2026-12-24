using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho bảng dbo.PhieuDoiTra &amp; dbo.ChiTietPhieuDoiTra (BFD 4.3, BR15).
/// </summary>
public sealed class KhoPhieuDoiTraSql : IKhoPhieuDoiTra
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoPhieuDoiTraSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public PhieuDoiTra? LayTheoId(int idPhieuDoiTra, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuDoiTra, MaPhieuDoiTra, IdHoaDonGoc, IdKhachHang, IdNguoiLap, NgayLap,
                       LyDo, TongTienHoan, TrangThai, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuDoiTra
                WHERE IdPhieuDoiTra = @IdPhieuDoiTra;
                """;

            PhieuDoiTra? phieu;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuDoiTra", SqlDbType.Int, idPhieuDoiTra);
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                phieu = AnhXaTieuDe(boDoc);
            }

            NapChiTietChoMotPhieu(ketNoi, giaoDich, phieu);
            return phieu;
        });
    }

    public PhieuDoiTra? LayTheoMa(string maPhieuDoiTra, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuDoiTra, MaPhieuDoiTra, IdHoaDonGoc, IdKhachHang, IdNguoiLap, NgayLap,
                       LyDo, TongTienHoan, TrangThai, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuDoiTra
                WHERE MaPhieuDoiTra = @MaPhieuDoiTra;
                """;

            PhieuDoiTra? phieu;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuDoiTra", SqlDbType.NVarChar, maPhieuDoiTra.Trim());
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                phieu = AnhXaTieuDe(boDoc);
            }

            NapChiTietChoMotPhieu(ketNoi, giaoDich, phieu);
            return phieu;
        });
    }

    public IReadOnlyList<PhieuDoiTra> LayTheoIdHoaDonGoc(int idHoaDonGoc, IDonViCongViec? donViCongViec = null)
    {
        return TimKiem(idHoaDonGoc: idHoaDonGoc, donViCongViec: donViCongViec);
    }

    public IReadOnlyDictionary<int, int> LaySoLuongDaTraTheoHoaDon(int idHoaDonGoc, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT item.IdLoThuoc, SUM(item.SoLuongTra) AS TotalReturnedQuantity
                FROM dbo.ChiTietPhieuDoiTra item
                INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = item.IdPhieuDoiTra
                WHERE rr.IdHoaDonGoc = @IdHoaDonGoc
                  AND rr.TrangThai = 2
                GROUP BY item.IdLoThuoc;
                """;

            var ketQua = new Dictionary<int, int>();
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDonGoc", SqlDbType.Int, idHoaDonGoc);

            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua[boDoc.GetInt32(0)] = boDoc.GetInt32(1);
            }

            return (IReadOnlyDictionary<int, int>)ketQua;
        });
    }

    public IReadOnlyList<PhieuDoiTra> TimKiem(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idHoaDonGoc = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT rr.IdPhieuDoiTra, rr.MaPhieuDoiTra, rr.IdHoaDonGoc, rr.IdKhachHang, rr.IdNguoiLap,
                       rr.NgayLap, rr.LyDo, rr.TongTienHoan, rr.TrangThai,
                       rr.GhiChu, rr.NgayTao, rr.NgayCapNhat
                FROM dbo.PhieuDoiTra rr
                INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = rr.IdHoaDonGoc
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = rr.IdKhachHang
                WHERE (@TuNgay IS NULL OR rr.NgayLap >= @TuNgay)
                  AND (@DenNgayLoaiTru IS NULL OR rr.NgayLap < @DenNgayLoaiTru)
                  AND (@IdHoaDonGoc IS NULL OR rr.IdHoaDonGoc = @IdHoaDonGoc)
                  AND (@TrangThai IS NULL OR rr.TrangThai = @TrangThai)
                  AND (@TuKhoa IS NULL
                       OR rr.MaPhieuDoiTra LIKE @MauTuKhoa
                       OR inv.MaHoaDon LIKE @MauTuKhoa
                       OR rr.LyDo LIKE @MauTuKhoa
                       OR ISNULL(c.HoTen, N'') LIKE @MauTuKhoa)
                ORDER BY rr.NgayLap DESC, rr.IdPhieuDoiTra DESC;
                """;

            var theoId = new Dictionary<int, PhieuDoiTra>();
            var danhSach = new List<PhieuDoiTra>();

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoTimKiem(lenhSql, tuNgay, denNgay, idHoaDonGoc, trangThai, tuKhoa);
                using var boDoc = lenhSql.ExecuteReader();
                while (boDoc.Read())
                {
                    PhieuDoiTra phieu = AnhXaTieuDe(boDoc);
                    theoId[phieu.Id] = phieu;
                    danhSach.Add(phieu);
                }
            }

            if (danhSach.Count == 0)
            {
                return (IReadOnlyList<PhieuDoiTra>)danhSach.AsReadOnly();
            }

            const string linesSql = """
                SELECT item.IdChiTietPhieuDoiTra, item.IdPhieuDoiTra, item.IdThuoc, item.IdLoThuoc,
                       item.SoLuongTra, item.DonGiaHoanLichSu, item.HoanTonVeKho
                FROM dbo.ChiTietPhieuDoiTra item
                INNER JOIN dbo.PhieuDoiTra rr ON rr.IdPhieuDoiTra = item.IdPhieuDoiTra
                INNER JOIN dbo.HoaDon inv ON inv.IdHoaDon = rr.IdHoaDonGoc
                LEFT JOIN dbo.KhachHang c ON c.IdKhachHang = rr.IdKhachHang
                WHERE (@TuNgay IS NULL OR rr.NgayLap >= @TuNgay)
                  AND (@DenNgayLoaiTru IS NULL OR rr.NgayLap < @DenNgayLoaiTru)
                  AND (@IdHoaDonGoc IS NULL OR rr.IdHoaDonGoc = @IdHoaDonGoc)
                  AND (@TrangThai IS NULL OR rr.TrangThai = @TrangThai)
                  AND (@TuKhoa IS NULL
                       OR rr.MaPhieuDoiTra LIKE @MauTuKhoa
                       OR inv.MaHoaDon LIKE @MauTuKhoa
                       OR rr.LyDo LIKE @MauTuKhoa
                       OR ISNULL(c.HoTen, N'') LIKE @MauTuKhoa)
                ORDER BY item.IdChiTietPhieuDoiTra ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoTimKiem(lenhDong, tuNgay, denNgay, idHoaDonGoc, trangThai, tuKhoa);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    ChiTietPhieuDoiTra dong = AnhXaDong(docDong);
                    if (theoId.TryGetValue(dong.IdPhieuDoiTra, out PhieuDoiTra? phieuCha))
                    {
                        phieuCha.NapDongChiTietDaCo(dong);
                    }
                }
            }

            return (IReadOnlyList<PhieuDoiTra>)danhSach.AsReadOnly();
        });
    }

    public int ThemMoi(PhieuDoiTra phieuDoiTra, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuDoiTra);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                INSERT INTO dbo.PhieuDoiTra
                    (MaPhieuDoiTra, IdHoaDonGoc, IdKhachHang, IdNguoiLap, NgayLap,
                     LyDo, TongTienHoan, TrangThai, GhiChu, NgayTao, NgayCapNhat)
                VALUES
                    (@MaPhieuDoiTra, @IdHoaDonGoc, @IdKhachHang, @IdNguoiLap, @NgayLap,
                     @LyDo, @TongTienHoan, @TrangThai, @GhiChu, @NgayTao, @NgayCapNhat);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int idMoi;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuDoiTra", SqlDbType.NVarChar, phieuDoiTra.MaPhieuDoiTra);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDonGoc", SqlDbType.Int, phieuDoiTra.IdHoaDonGoc);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, phieuDoiTra.IdKhachHang);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, phieuDoiTra.IdNguoiLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayLap", SqlDbType.DateTime2, phieuDoiTra.NgayLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDo", SqlDbType.NVarChar, phieuDoiTra.LyDo);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongTienHoan", phieuDoiTra.TongTienHoan);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuDoiTra.TrangThai);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuDoiTra.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, phieuDoiTra.NgayTao);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuDoiTra.NgayCapNhat);

                idMoi = Convert.ToInt32(lenhSql.ExecuteScalar());
            }

            phieuDoiTra.GanId(idMoi);

            const string lineSql = """
                INSERT INTO dbo.ChiTietPhieuDoiTra
                    (IdPhieuDoiTra, IdThuoc, IdLoThuoc, SoLuongTra, DonGiaHoanLichSu, HoanTonVeKho)
                VALUES
                    (@IdPhieuDoiTra, @IdThuoc, @IdLoThuoc, @SoLuongTra, @DonGiaHoanLichSu, @HoanTonVeKho);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (ChiTietPhieuDoiTra dong in phieuDoiTra.ChiTiet)
            {
                dong.GanVaoPhieuDoiTra(idMoi);
                using var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, lineSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdPhieuDoiTra", SqlDbType.Int, idMoi);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdThuoc", SqlDbType.Int, dong.IdThuoc);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdLoThuoc", SqlDbType.Int, dong.IdLoThuoc);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@SoLuongTra", SqlDbType.Int, dong.SoLuongTra);
                TroGiupKhoSql.ThemThamSoDecimal(lenhDong, "@DonGiaHoanLichSu", dong.DonGiaHoanLichSu);
                TroGiupKhoSql.ThemThamSo(lenhDong, "@HoanTonVeKho", SqlDbType.Bit, dong.HoanTonVeKho);

                int idDong = Convert.ToInt32(lenhDong.ExecuteScalar());
                dong.GanId(idDong);
            }

            return idMoi;
        });
    }

    public void CapNhatTrangThai(PhieuDoiTra phieuDoiTra, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuDoiTra);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.PhieuDoiTra
                SET TrangThai   = @TrangThai,
                    GhiChu      = @GhiChu,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdPhieuDoiTra = @IdPhieuDoiTra;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuDoiTra", SqlDbType.Int, phieuDoiTra.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuDoiTra.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuDoiTra.GhiChu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuDoiTra.NgayCapNhat ?? DateTime.Now);

            lenhSql.ExecuteNonQuery();
        });
    }

    private void NapChiTietChoMotPhieu(SqlConnection ketNoi, SqlTransaction? giaoDich, PhieuDoiTra phieu)
    {
        const string sql = """
            SELECT IdChiTietPhieuDoiTra, IdPhieuDoiTra, IdThuoc, IdLoThuoc, SoLuongTra, DonGiaHoanLichSu, HoanTonVeKho
            FROM dbo.ChiTietPhieuDoiTra
            WHERE IdPhieuDoiTra = @IdPhieuDoiTra
            ORDER BY IdChiTietPhieuDoiTra ASC;
            """;

        using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuDoiTra", SqlDbType.Int, phieu.Id);

        using var boDoc = lenhSql.ExecuteReader();
        while (boDoc.Read())
        {
            phieu.NapDongChiTietDaCo(AnhXaDong(boDoc));
        }
    }

    private static void ThemThamSoTimKiem(
        SqlCommand lenhSql,
        DateTime? tuNgay,
        DateTime? denNgay,
        int? idHoaDonGoc,
        TrangThaiChungTu? trangThai,
        string? tuKhoa)
    {
        DateTime? denNgayLoaiTru = denNgay?.Date.AddDays(1);
        string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
        string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay?.Date);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgayLoaiTru", SqlDbType.DateTime2, denNgayLoaiTru);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@IdHoaDonGoc", SqlDbType.Int, idHoaDonGoc);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);
    }

    private static PhieuDoiTra AnhXaTieuDe(SqlDataReader boDoc)
    {
        return new PhieuDoiTra(
            maPhieuDoiTra: boDoc.GetString(1),
            idHoaDonGoc: boDoc.GetInt32(2),
            ngayLap: boDoc.GetDateTime(5),
            idNguoiLap: boDoc.GetInt32(4),
            lyDo: boDoc.GetString(6),
            idKhachHang: boDoc.IsDBNull(3) ? null : boDoc.GetInt32(3),
            tongTienHoan: boDoc.GetDecimal(7),
            trangThai: (TrangThaiChungTu)boDoc.GetByte(8),
            ghiChu: boDoc.IsDBNull(9) ? null : boDoc.GetString(9),
            id: boDoc.GetInt32(0),
            ngayTao: boDoc.GetDateTime(10),
            ngayCapNhat: boDoc.IsDBNull(11) ? null : boDoc.GetDateTime(11));
    }

    private static ChiTietPhieuDoiTra AnhXaDong(SqlDataReader boDoc)
    {
        return new ChiTietPhieuDoiTra(
            idThuoc: boDoc.GetInt32(2),
            idLoThuoc: boDoc.GetInt32(3),
            soLuongTra: boDoc.GetInt32(4),
            donGiaHoanLichSu: boDoc.GetDecimal(5),
            hoanTonVeKho: boDoc.GetBoolean(6),
            idPhieuDoiTra: boDoc.GetInt32(1),
            id: boDoc.GetInt32(0));
    }
}
