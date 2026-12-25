using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET Parameterized cho LoThuoc (tối ưu truy vấn FEFO &amp; báo cáo BC01).
/// </summary>
public sealed class KhoLoThuocSql : IKhoLoThuoc
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoLoThuocSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public LoThuoc? LayTheoId(int idLoThuoc, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdLoThuoc, IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao, NgayCapNhat
                FROM dbo.LoThuoc{goiYKhoa}
                WHERE IdLoThuoc = @IdLoThuoc;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdLoThuoc", SqlDbType.Int, idLoThuoc);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaLo(boDoc) : null;
        });
    }

    public IReadOnlyList<LoThuoc> LayCacLoDuocPhepBanTheoThuoc(int idThuoc, DateTime ngayBan, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdLoThuoc, IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao, NgayCapNhat
                FROM dbo.LoThuoc{goiYKhoa}
                WHERE IdThuoc = @IdThuoc
                  AND TrangThai = 1
                  AND HanSuDung > @NgayBan
                  AND SoLuongTon > 0
                ORDER BY HanSuDung ASC, IdLoThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayBan", SqlDbType.Date, ngayBan.Date);

            var ketQua = new List<LoThuoc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaLo(boDoc));
            }

            return (IReadOnlyList<LoThuoc>)ketQua;
        });
    }

    public IReadOnlyList<LoThuoc> LayTheoIdPhieuNhap(int idPhieuNhap, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdLoThuoc, IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao, NgayCapNhat
                FROM dbo.LoThuoc{goiYKhoa}
                WHERE IdPhieuNhap = @IdPhieuNhap
                ORDER BY IdLoThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuNhap", SqlDbType.Int, idPhieuNhap);

            var ketQua = new List<LoThuoc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaLo(boDoc));
            }

            return (IReadOnlyList<LoThuoc>)ketQua;
        });
    }

    public IReadOnlyList<DongBaoCaoLoTonKho> LayDongBaoCaoTonKho(
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT db.IdLoThuoc, db.IdThuoc, d.MaThuoc, d.TenThuoc, d.HoatChat, d.DonViTinh,
                       db.SoLo, db.NgaySanXuat, db.HanSuDung, db.SoLuongNhapBanDau, db.SoLuongTon,
                       db.GiaVonLichSu, d.GiaNiemYet, db.TrangThai, d.DinhMucTonToiThieu
                FROM dbo.LoThuoc db
                INNER JOIN dbo.Thuoc d ON d.IdThuoc = db.IdThuoc
                WHERE (@IdThuoc IS NULL OR db.IdThuoc = @IdThuoc)
                  AND (@TrangThai IS NULL OR db.TrangThai = @TrangThai)
                ORDER BY db.HanSuDung ASC, d.TenThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);

            var ketQua = new List<DongBaoCaoLoTonKho>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(new DongBaoCaoLoTonKho(
                    IdLoThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdLoThuoc")),
                    IdThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
                    MaThuoc: boDoc.GetString(boDoc.GetOrdinal("MaThuoc")),
                    TenThuoc: boDoc.GetString(boDoc.GetOrdinal("TenThuoc")),
                    HoatChat: boDoc.GetString(boDoc.GetOrdinal("HoatChat")),
                    DonViTinh: boDoc.GetString(boDoc.GetOrdinal("DonViTinh")),
                    SoLo: boDoc.GetString(boDoc.GetOrdinal("SoLo")),
                    NgaySanXuat: boDoc.GetDateTime(boDoc.GetOrdinal("NgaySanXuat")),
                    HanSuDung: boDoc.GetDateTime(boDoc.GetOrdinal("HanSuDung")),
                    SoLuongNhapBanDau: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongNhapBanDau")),
                    SoLuongTon: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongTon")),
                    GiaVonLichSu: boDoc.GetDecimal(boDoc.GetOrdinal("GiaVonLichSu")),
                    GiaNiemYet: boDoc.GetDecimal(boDoc.GetOrdinal("GiaNiemYet")),
                    TrangThai: (TrangThaiLoThuoc)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
                    DinhMucTonToiThieu: boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<DongBaoCaoLoTonKho>)ketQua;
        });
    }

    public IReadOnlyList<DongQuanLyLoThuoc> LayDongQuanLyLo(
        string? tuKhoa = null,
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        bool chiConTon = false,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT db.IdLoThuoc, db.IdThuoc, d.MaThuoc, d.TenThuoc,
                       d.HoatChat, d.DonViTinh, db.IdPhieuNhap, ir.MaPhieuNhap, ir.NgayLap AS ImportDate,
                       s.MaNhaCungCap, s.TenNhaCungCap, db.SoLo, db.NgaySanXuat, db.HanSuDung,
                       db.SoLuongNhapBanDau, db.SoLuongTon, db.GiaVonLichSu, d.GiaNiemYet,
                       db.TrangThai, d.DinhMucTonToiThieu
                FROM dbo.LoThuoc db
                INNER JOIN dbo.Thuoc d ON d.IdThuoc = db.IdThuoc
                INNER JOIN dbo.PhieuNhap ir ON ir.IdPhieuNhap = db.IdPhieuNhap
                INNER JOIN dbo.NhaCungCap s ON s.IdNhaCungCap = ir.IdNhaCungCap
                WHERE (@TuKhoa IS NULL
                       OR db.SoLo LIKE N'%' + @TuKhoa + N'%'
                       OR d.MaThuoc LIKE N'%' + @TuKhoa + N'%'
                       OR d.TenThuoc LIKE N'%' + @TuKhoa + N'%'
                       OR d.HoatChat LIKE N'%' + @TuKhoa + N'%'
                       OR ir.MaPhieuNhap LIKE N'%' + @TuKhoa + N'%'
                       OR s.MaNhaCungCap LIKE N'%' + @TuKhoa + N'%'
                       OR s.TenNhaCungCap LIKE N'%' + @TuKhoa + N'%')
                  AND (@IdThuoc IS NULL OR db.IdThuoc = @IdThuoc)
                  AND (@TrangThai IS NULL OR db.TrangThai = @TrangThai)
                  AND (@ChiLayConTon = 0 OR db.SoLuongTon > 0)
                ORDER BY db.HanSuDung ASC, d.TenThuoc ASC, db.IdLoThuoc ASC;
                """;

            string? tuKhoaDaCat = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaDaCat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ChiLayConTon", SqlDbType.Bit, chiConTon ? 1 : 0);

            var ketQua = new List<DongQuanLyLoThuoc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(new DongQuanLyLoThuoc(
                    IdLoThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdLoThuoc")),
                    IdThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
                    MaThuoc: boDoc.GetString(boDoc.GetOrdinal("MaThuoc")),
                    TenThuoc: boDoc.GetString(boDoc.GetOrdinal("TenThuoc")),
                    HoatChat: boDoc.GetString(boDoc.GetOrdinal("HoatChat")),
                    DonViTinh: boDoc.GetString(boDoc.GetOrdinal("DonViTinh")),
                    IdPhieuNhap: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuNhap")),
                    MaPhieuNhap: boDoc.GetString(boDoc.GetOrdinal("MaPhieuNhap")),
                    NgayNhap: boDoc.GetDateTime(boDoc.GetOrdinal("ImportDate")),
                    MaNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("MaNhaCungCap")),
                    TenNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("TenNhaCungCap")),
                    SoLo: boDoc.GetString(boDoc.GetOrdinal("SoLo")),
                    NgaySanXuat: boDoc.GetDateTime(boDoc.GetOrdinal("NgaySanXuat")),
                    HanSuDung: boDoc.GetDateTime(boDoc.GetOrdinal("HanSuDung")),
                    SoLuongNhapBanDau: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongNhapBanDau")),
                    SoLuongTon: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongTon")),
                    GiaVonLichSu: boDoc.GetDecimal(boDoc.GetOrdinal("GiaVonLichSu")),
                    GiaNiemYet: boDoc.GetDecimal(boDoc.GetOrdinal("GiaNiemYet")),
                    TrangThai: (TrangThaiLoThuoc)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
                    DinhMucTonToiThieu: boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<DongQuanLyLoThuoc>)ketQua;
        });
    }

    public IReadOnlyList<LoThuoc> LayCacLoDangBanDaHetHan(DateTime ngayThamChieu, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdLoThuoc, IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaVonLichSu, TrangThai, NgayTao, NgayCapNhat
                FROM dbo.LoThuoc{goiYKhoa}
                WHERE TrangThai = 1
                  AND HanSuDung <= @NgayThamChieu
                ORDER BY HanSuDung ASC, IdLoThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayThamChieu", SqlDbType.Date, ngayThamChieu.Date);

            var ketQua = new List<LoThuoc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaLo(boDoc));
            }

            return (IReadOnlyList<LoThuoc>)ketQua;
        });
    }

    public int LayTongTonKhaDung(int idThuoc, DateTime tinhDenNgay, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT COALESCE(SUM(SoLuongTon), 0)
                FROM dbo.LoThuoc
                WHERE IdThuoc = @IdThuoc
                  AND TrangThai = 1
                  AND HanSuDung > @NgayTinh
                  AND SoLuongTon > 0;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTinh", SqlDbType.Date, tinhDenNgay.Date);
            return (int)lenhSql.ExecuteScalar()!;
        });
    }

    public int Them(LoThuoc loThuoc, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(loThuoc);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.LoThuoc
                    (IdThuoc, IdPhieuNhap, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau,
                     SoLuongTon, GiaVonLichSu, TrangThai, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdLoThuoc
                VALUES
                    (@IdThuoc, @IdPhieuNhap, @SoLo, @NgaySanXuat, @HanSuDung, @SoLuongNhapBanDau,
                     @SoLuongTon, @GiaVonLichSu, @TrangThai, @NgayTao, @NgayCapNhat);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, loThuoc.IdThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuNhap", SqlDbType.Int, loThuoc.IdPhieuNhap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLo", SqlDbType.NVarChar, loThuoc.SoLo);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgaySanXuat", SqlDbType.Date, loThuoc.NgaySanXuat.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HanSuDung", SqlDbType.Date, loThuoc.HanSuDung.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuongNhapBanDau", SqlDbType.Int, loThuoc.SoLuongNhapBanDau);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuongTon", SqlDbType.Int, loThuoc.SoLuongTon);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaVonLichSu", loThuoc.GiaVonLichSu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)loThuoc.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, loThuoc.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, loThuoc.NgayCapNhat);

            int idMoi = (int)lenhSql.ExecuteScalar()!;
            loThuoc.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(LoThuoc loThuoc, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(loThuoc);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.LoThuoc
                SET SoLuongTon = @SoLuongTon,
                    TrangThai = @TrangThai,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdLoThuoc = @IdLoThuoc;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdLoThuoc", SqlDbType.Int, loThuoc.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuongTon", SqlDbType.Int, loThuoc.SoLuongTon);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)loThuoc.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, loThuoc.NgayCapNhat ?? DateTime.Now);
            lenhSql.ExecuteNonQuery();
        });
    }

    private static LoThuoc AnhXaLo(SqlDataReader boDoc)
    {
        return new LoThuoc(
            idThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
            idPhieuNhap: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuNhap")),
            soLo: boDoc.GetString(boDoc.GetOrdinal("SoLo")),
            ngaySanXuat: boDoc.GetDateTime(boDoc.GetOrdinal("NgaySanXuat")),
            hanSuDung: boDoc.GetDateTime(boDoc.GetOrdinal("HanSuDung")),
            soLuongNhapBanDau: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongNhapBanDau")),
            soLuongTon: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongTon")),
            giaVonLichSu: boDoc.GetDecimal(boDoc.GetOrdinal("GiaVonLichSu")),
            trangThai: (TrangThaiLoThuoc)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdLoThuoc")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")));
    }
}
