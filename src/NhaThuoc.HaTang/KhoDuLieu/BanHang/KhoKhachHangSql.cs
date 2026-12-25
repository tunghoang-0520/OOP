using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.KhachHang.
/// Hỗ trợ tham gia IDonViCongViec ACID Transaction xuyên phân hệ khi tích/trừ điểm (BR10).
/// </summary>
public sealed class KhoKhachHangSql : IKhoKhachHang
{
    private const string CacCotChon = """
        IdKhachHang, MaKhachHang, HoTen, SoDienThoai,
        NgaySinh, GioiTinh, DiaChi, SoCccd, SoTheBhyt,
        GhiChuDiUng, DiemTichLuy, HangKhachHang, DangHoatDong,
        NgayTao, NgayCapNhat
        """;

    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoKhachHangSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public KhachHang? LayTheoId(int idKhachHang, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhachHang{goiYKhoa}
                WHERE IdKhachHang = @IdKhachHang;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, idKhachHang);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public KhachHang? LayTheoMa(string maKhachHang, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhachHang{goiYKhoa}
                WHERE MaKhachHang = @MaKhachHang;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaKhachHang", SqlDbType.NVarChar, maKhachHang.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public KhachHang? LayTheoSoDienThoai(string soDienThoai, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT TOP (1) {CacCotChon}
                FROM dbo.KhachHang{goiYKhoa}
                WHERE SoDienThoai = @SoDienThoai
                ORDER BY IdKhachHang ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, soDienThoai.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public IReadOnlyList<KhachHang> TimKiem(
        string? tuKhoa = null,
        HangKhachHang? hangKhachHang = null,
        bool? dangHoatDong = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhachHang
                WHERE (@HangKhachHang IS NULL OR HangKhachHang = @HangKhachHang)
                  AND (@DangHoatDong IS NULL OR DangHoatDong = @DangHoatDong)
                  AND (@TuKhoa IS NULL
                       OR MaKhachHang LIKE @MauTuKhoa
                       OR HoTen LIKE @MauTuKhoa
                       OR ISNULL(SoDienThoai, N'') LIKE @MauTuKhoa
                       OR ISNULL(SoCccd, N'') LIKE @MauTuKhoa
                       OR ISNULL(SoTheBhyt, N'') LIKE @MauTuKhoa)
                ORDER BY DiemTichLuy DESC, MaKhachHang ASC;
                """;

            string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
            string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHang", SqlDbType.TinyInt, hangKhachHang.HasValue ? (byte)hangKhachHang.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, dangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);

            var danhSach = new List<KhachHang>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                danhSach.Add(AnhXa(boDoc));
            }

            return (IReadOnlyList<KhachHang>)danhSach.AsReadOnly();
        });
    }

    public int ThemMoi(KhachHang khachHang, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(khachHang);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.KhachHang
                    (MaKhachHang, HoTen, SoDienThoai,
                     NgaySinh, GioiTinh, DiaChi, SoCccd, SoTheBhyt,
                     GhiChuDiUng, DiemTichLuy, HangKhachHang, DangHoatDong,
                     NgayTao, NgayCapNhat)
                VALUES
                    (@MaKhachHang, @HoTen, @SoDienThoai,
                     @NgaySinh, @GioiTinh, @DiaChi, @SoCccd, @SoTheBhyt,
                     @GhiChuDiUng, @DiemTichLuy, @HangKhachHang, @DangHoatDong,
                     @NgayTao, @NgayCapNhat);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaKhachHang", SqlDbType.NVarChar, khachHang.MaKhachHang);
            ThemThamSoHoSoKhachHang(lenhSql, khachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiemTichLuy", SqlDbType.Int, khachHang.DiemTichLuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHang", SqlDbType.TinyInt, (byte)khachHang.HangKhachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, khachHang.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, khachHang.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, khachHang.NgayCapNhat);

            int idMoi = Convert.ToInt32(lenhSql.ExecuteScalar());
            khachHang.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(KhachHang khachHang, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(khachHang);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.KhachHang
                SET HoTen = @HoTen,
                    SoDienThoai = @SoDienThoai,
                    NgaySinh = @NgaySinh,
                    GioiTinh = @GioiTinh,
                    DiaChi = @DiaChi,
                    SoCccd = @SoCccd,
                    SoTheBhyt = @SoTheBhyt,
                    GhiChuDiUng = @GhiChuDiUng,
                    DiemTichLuy = @DiemTichLuy,
                    HangKhachHang = @HangKhachHang,
                    DangHoatDong = @DangHoatDong,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdKhachHang = @IdKhachHang;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, khachHang.Id);
            ThemThamSoHoSoKhachHang(lenhSql, khachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiemTichLuy", SqlDbType.Int, khachHang.DiemTichLuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHang", SqlDbType.TinyInt, (byte)khachHang.HangKhachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, khachHang.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, khachHang.NgayCapNhat ?? DateTime.Now);

            lenhSql.ExecuteNonQuery();
        });
    }

    public void CapNhatDiemVaHang(
        int idKhachHang,
        int diemTichLuy,
        HangKhachHang hangKhachHang,
        DateTime ngayCapNhat,
        IDonViCongViec? donViCongViec = null)
    {
        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.KhachHang
                SET DiemTichLuy = @DiemTichLuy,
                    HangKhachHang = @HangKhachHang,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdKhachHang = @IdKhachHang;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhachHang", SqlDbType.Int, idKhachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiemTichLuy", SqlDbType.Int, diemTichLuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHang", SqlDbType.TinyInt, (byte)hangKhachHang);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, ngayCapNhat);

            lenhSql.ExecuteNonQuery();
        });
    }

    private static void ThemThamSoHoSoKhachHang(SqlCommand lenhSql, KhachHang khachHang)
    {
        TroGiupKhoSql.ThemThamSo(lenhSql, "@HoTen", SqlDbType.NVarChar, khachHang.HoTen);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, khachHang.SoDienThoai);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@NgaySinh", SqlDbType.Date, khachHang.NgaySinh?.Date);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@GioiTinh", SqlDbType.TinyInt, khachHang.GioiTinh);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@DiaChi", SqlDbType.NVarChar, khachHang.DiaChi);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@SoCccd", SqlDbType.NVarChar, khachHang.SoCccd);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@SoTheBhyt", SqlDbType.NVarChar, khachHang.SoTheBhyt);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChuDiUng", SqlDbType.NVarChar, khachHang.GhiChuDiUng);
    }

    private static KhachHang AnhXa(SqlDataReader boDoc)
    {
        return new KhachHang(
            maKhachHang: boDoc.GetString(1),
            hoTen: boDoc.GetString(2),
            soDienThoai: boDoc.IsDBNull(3) ? null : boDoc.GetString(3),
            diemTichLuy: boDoc.GetInt32(10),
            hangKhachHang: (HangKhachHang)boDoc.GetByte(11),
            dangHoatDong: boDoc.GetBoolean(12),
            id: boDoc.GetInt32(0),
            ngayTao: boDoc.GetDateTime(13),
            ngayCapNhat: boDoc.IsDBNull(14) ? null : boDoc.GetDateTime(14),
            ngaySinh: boDoc.IsDBNull(4) ? null : boDoc.GetDateTime(4),
            gioiTinh: boDoc.IsDBNull(5) ? null : boDoc.GetByte(5),
            diaChi: boDoc.IsDBNull(6) ? null : boDoc.GetString(6),
            soCccd: boDoc.IsDBNull(7) ? null : boDoc.GetString(7),
            soTheBhyt: boDoc.IsDBNull(8) ? null : boDoc.GetString(8),
            ghiChuDiUng: boDoc.IsDBNull(9) ? null : boDoc.GetString(9));
    }
}
