using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dùng chung dbo.NguoiDung.
/// </summary>
public sealed class KhoNguoiDungSql : IKhoNguoiDung
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoNguoiDungSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public NguoiDung? LayTheoId(int idNguoiDung, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNguoiDung, MaNguoiDung, TenDangNhap, MatKhauBam, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, DangHoatDong, NgayTao, NgayCapNhat,
                       BangCap, SoBangCap, NoiCapBangCap, NgayCapBangCap, DuongDanAnhBangCap
                FROM dbo.NguoiDung
                WHERE IdNguoiDung = @IdNguoiDung;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiDung", SqlDbType.Int, idNguoiDung);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public NguoiDung? LayTheoTenDangNhap(string tenDangNhap, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNguoiDung, MaNguoiDung, TenDangNhap, MatKhauBam, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, DangHoatDong, NgayTao, NgayCapNhat,
                       BangCap, SoBangCap, NoiCapBangCap, NgayCapBangCap, DuongDanAnhBangCap
                FROM dbo.NguoiDung
                WHERE TenDangNhap = @TenDangNhap;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenDangNhap", SqlDbType.NVarChar, tenDangNhap.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public NguoiDung? LayTheoMa(string maNguoiDung, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNguoiDung, MaNguoiDung, TenDangNhap, MatKhauBam, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, DangHoatDong, NgayTao, NgayCapNhat,
                       BangCap, SoBangCap, NoiCapBangCap, NgayCapBangCap, DuongDanAnhBangCap
                FROM dbo.NguoiDung
                WHERE MaNguoiDung = @MaNguoiDung;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaNguoiDung", SqlDbType.NVarChar, maNguoiDung.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public IReadOnlyList<NguoiDung> TimKiem(
        string? tuKhoa = null,
        VaiTroNguoiDung? vaiTro = null,
        bool? dangHoatDong = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNguoiDung, MaNguoiDung, TenDangNhap, MatKhauBam, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, DangHoatDong, NgayTao, NgayCapNhat,
                       BangCap, SoBangCap, NoiCapBangCap, NgayCapBangCap, DuongDanAnhBangCap
                FROM dbo.NguoiDung
                WHERE (@VaiTro IS NULL OR VaiTro = @VaiTro)
                  AND (@DangHoatDong IS NULL OR DangHoatDong = @DangHoatDong)
                  AND (@TuKhoa IS NULL
                       OR MaNguoiDung LIKE @MauTuKhoa
                       OR TenDangNhap LIKE @MauTuKhoa
                       OR HoTen LIKE @MauTuKhoa
                       OR ISNULL(SoDienThoai, N'') LIKE @MauTuKhoa)
                ORDER BY VaiTro ASC, MaNguoiDung ASC;
                """;

            string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
            string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@VaiTro", SqlDbType.TinyInt, vaiTro.HasValue ? (byte)vaiTro.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, dangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);

            var danhSach = new List<NguoiDung>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                danhSach.Add(AnhXa(boDoc));
            }

            return (IReadOnlyList<NguoiDung>)danhSach.AsReadOnly();
        });
    }

    public int ThemMoi(NguoiDung nguoiDung, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(nguoiDung);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.NguoiDung
                    (MaNguoiDung, TenDangNhap, MatKhauBam, HoTen, SoDienThoai, Email, DiaChi, VaiTro, DangHoatDong, NgayTao, NgayCapNhat,
                     BangCap, SoBangCap, NoiCapBangCap, NgayCapBangCap, DuongDanAnhBangCap)
                VALUES
                    (@MaNguoiDung, @TenDangNhap, @MatKhauBam, @HoTen, @SoDienThoai, @Email, @DiaChi, @VaiTro, @DangHoatDong, @NgayTao, @NgayCapNhat,
                     @BangCap, @SoBangCap, @NoiCapBangCap, @NgayCapBangCap, @DuongDanAnhBangCap);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaNguoiDung", SqlDbType.NVarChar, nguoiDung.MaNguoiDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenDangNhap", SqlDbType.NVarChar, nguoiDung.TenDangNhap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MatKhauBam", SqlDbType.NVarChar, nguoiDung.MatKhauBam);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HoTen", SqlDbType.NVarChar, nguoiDung.HoTen);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, nguoiDung.SoDienThoai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@Email", SqlDbType.NVarChar, nguoiDung.Email);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiaChi", SqlDbType.NVarChar, nguoiDung.DiaChi);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@VaiTro", SqlDbType.TinyInt, (byte)nguoiDung.VaiTro);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, nguoiDung.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, nguoiDung.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, nguoiDung.NgayCapNhat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@BangCap", SqlDbType.NVarChar, nguoiDung.BangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoBangCap", SqlDbType.NVarChar, nguoiDung.SoBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NoiCapBangCap", SqlDbType.NVarChar, nguoiDung.NoiCapBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapBangCap", SqlDbType.Date, nguoiDung.NgayCapBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DuongDanAnhBangCap", SqlDbType.NVarChar, nguoiDung.DuongDanAnhBangCap);

            int idMoi = Convert.ToInt32(lenhSql.ExecuteScalar());
            nguoiDung.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(NguoiDung nguoiDung, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(nguoiDung);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.NguoiDung
                SET MatKhauBam = @MatKhauBam,
                    HoTen = @HoTen,
                    SoDienThoai = @SoDienThoai,
                    Email = @Email,
                    DiaChi = @DiaChi,
                    VaiTro = @VaiTro,
                    DangHoatDong = @DangHoatDong,
                    NgayCapNhat = @NgayCapNhat,
                    BangCap = @BangCap,
                    SoBangCap = @SoBangCap,
                    NoiCapBangCap = @NoiCapBangCap,
                    NgayCapBangCap = @NgayCapBangCap,
                    DuongDanAnhBangCap = @DuongDanAnhBangCap
                WHERE IdNguoiDung = @IdNguoiDung;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiDung", SqlDbType.Int, nguoiDung.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MatKhauBam", SqlDbType.NVarChar, nguoiDung.MatKhauBam);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HoTen", SqlDbType.NVarChar, nguoiDung.HoTen);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, nguoiDung.SoDienThoai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@Email", SqlDbType.NVarChar, nguoiDung.Email);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiaChi", SqlDbType.NVarChar, nguoiDung.DiaChi);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@VaiTro", SqlDbType.TinyInt, (byte)nguoiDung.VaiTro);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, nguoiDung.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, nguoiDung.NgayCapNhat ?? DateTime.Now);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@BangCap", SqlDbType.NVarChar, nguoiDung.BangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoBangCap", SqlDbType.NVarChar, nguoiDung.SoBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NoiCapBangCap", SqlDbType.NVarChar, nguoiDung.NoiCapBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapBangCap", SqlDbType.Date, nguoiDung.NgayCapBangCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DuongDanAnhBangCap", SqlDbType.NVarChar, nguoiDung.DuongDanAnhBangCap);

            lenhSql.ExecuteNonQuery();
        });
    }

    public void Xoa(int idNguoiDung, IDonViCongViec? donViCongViec = null)
    {
        try
        {
            TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
            {
                const string sql = """
                    DELETE FROM dbo.NguoiDung
                    WHERE IdNguoiDung = @IdNguoiDung;
                    """;

                using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiDung", SqlDbType.Int, idNguoiDung);
                lenhSql.ExecuteNonQuery();
            });
        }
        catch (NgoaiLeTruyCapDuLieu ngoaiLe) when (ngoaiLe.InnerException is SqlException ngoaiLeSql && ngoaiLeSql.Number == 547)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                "Tài khoản này đã phát sinh dữ liệu nghiệp vụ trong hệ thống nên không thể xóa. Vui lòng sử dụng chức năng Khóa tài khoản.");
        }
    }

    private static NguoiDung AnhXa(SqlDataReader boDoc)
    {
        return new NguoiDung(
            maNguoiDung: boDoc.GetString(1),
            tenDangNhap: boDoc.GetString(2),
            matKhauBam: boDoc.GetString(3),
            hoTen: boDoc.GetString(4),
            vaiTro: (VaiTroNguoiDung)boDoc.GetByte(8),
            soDienThoai: boDoc.IsDBNull(5) ? null : boDoc.GetString(5),
            email: boDoc.IsDBNull(6) ? null : boDoc.GetString(6),
            diaChi: boDoc.IsDBNull(7) ? null : boDoc.GetString(7),
            dangHoatDong: boDoc.GetBoolean(9),
            id: boDoc.GetInt32(0),
            ngayTao: boDoc.GetDateTime(10),
            ngayCapNhat: boDoc.IsDBNull(11) ? null : boDoc.GetDateTime(11),
            bangCap: boDoc.IsDBNull(12) ? null : boDoc.GetString(12),
            soBangCap: boDoc.IsDBNull(13) ? null : boDoc.GetString(13),
            noiCapBangCap: boDoc.IsDBNull(14) ? null : boDoc.GetString(14),
            ngayCapBangCap: boDoc.IsDBNull(15) ? null : boDoc.GetDateTime(15),
            duongDanAnhBangCap: boDoc.IsDBNull(16) ? null : boDoc.GetString(16));
    }
}
