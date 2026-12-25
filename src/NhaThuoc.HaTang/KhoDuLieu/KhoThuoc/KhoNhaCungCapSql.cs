using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET Parameterized cho NhaCungCap (theo dõi công nợ &amp; thông tin liên hệ).
/// </summary>
public sealed class KhoNhaCungCapSql : IKhoNhaCungCap
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoNhaCungCapSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public NhaCungCap? LayTheoId(int idNhaCungCap, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdNhaCungCap, MaNhaCungCap, TenNhaCungCap, MaSoThue, NguoiLienHe,
                       SoDienThoai, Email, DiaChi, HanThanhToanNgay, CongNoHienTai, DangHoatDong, NgayTao, NgayCapNhat
                FROM dbo.NhaCungCap{goiYKhoa}
                WHERE IdNhaCungCap = @IdNhaCungCap;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, idNhaCungCap);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaNhaCungCap(boDoc) : null;
        });
    }

    public NhaCungCap? LayTheoMa(string maNhaCungCap, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            string goiYKhoa = donViCongViec is not null ? " WITH (UPDLOCK, ROWLOCK)" : string.Empty;
            string sql = $"""
                SELECT IdNhaCungCap, MaNhaCungCap, TenNhaCungCap, MaSoThue, NguoiLienHe,
                       SoDienThoai, Email, DiaChi, HanThanhToanNgay, CongNoHienTai, DangHoatDong, NgayTao, NgayCapNhat
                FROM dbo.NhaCungCap{goiYKhoa}
                WHERE MaNhaCungCap = @MaNhaCungCap;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaNhaCungCap", SqlDbType.NVarChar, maNhaCungCap.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaNhaCungCap(boDoc) : null;
        });
    }

    public IReadOnlyList<NhaCungCap> LayTatCa(string? tuKhoa = null, bool baoGomNgungHoatDong = false, IDonViCongViec? donViCongViec = null)
    {
        string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : $"%{tuKhoa.Trim()}%";

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNhaCungCap, MaNhaCungCap, TenNhaCungCap, MaSoThue, NguoiLienHe,
                       SoDienThoai, Email, DiaChi, HanThanhToanNgay, CongNoHienTai, DangHoatDong, NgayTao, NgayCapNhat
                FROM dbo.NhaCungCap
                WHERE (@BaoGomNgungHoatDong = 1 OR DangHoatDong = 1)
                  AND (@TuKhoa IS NULL OR MaNhaCungCap LIKE @TuKhoa OR TenNhaCungCap LIKE @TuKhoa OR SoDienThoai LIKE @TuKhoa)
                ORDER BY TenNhaCungCap ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@BaoGomNgungHoatDong", SqlDbType.Bit, baoGomNgungHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);

            var ketQua = new List<NhaCungCap>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaNhaCungCap(boDoc));
            }

            return (IReadOnlyList<NhaCungCap>)ketQua;
        });
    }

    public int Them(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(nhaCungCap);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.NhaCungCap
                    (MaNhaCungCap, TenNhaCungCap, MaSoThue, NguoiLienHe, SoDienThoai, Email, DiaChi, HanThanhToanNgay, CongNoHienTai, DangHoatDong, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdNhaCungCap
                VALUES
                    (@MaNhaCungCap, @TenNhaCungCap, @MaSoThue, @NguoiLienHe, @SoDienThoai, @Email, @DiaChi, @HanThanhToanNgay, @CongNoHienTai, @DangHoatDong, @NgayTao, @NgayCapNhat);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaNhaCungCap", SqlDbType.NVarChar, nhaCungCap.MaNhaCungCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenNhaCungCap", SqlDbType.NVarChar, nhaCungCap.TenNhaCungCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaSoThue", SqlDbType.NVarChar, nhaCungCap.MaSoThue);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NguoiLienHe", SqlDbType.NVarChar, nhaCungCap.NguoiLienHe);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, nhaCungCap.SoDienThoai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@Email", SqlDbType.NVarChar, nhaCungCap.Email);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiaChi", SqlDbType.NVarChar, nhaCungCap.DiaChi);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HanThanhToanNgay", SqlDbType.Int, nhaCungCap.HanThanhToanNgay);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@CongNoHienTai", nhaCungCap.CongNoHienTai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, nhaCungCap.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, nhaCungCap.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, nhaCungCap.NgayCapNhat);

            int idMoi = (int)lenhSql.ExecuteScalar()!;
            nhaCungCap.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(nhaCungCap);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.NhaCungCap
                SET TenNhaCungCap = @TenNhaCungCap,
                    MaSoThue = @MaSoThue,
                    NguoiLienHe = @NguoiLienHe,
                    SoDienThoai = @SoDienThoai,
                    Email = @Email,
                    DiaChi = @DiaChi,
                    HanThanhToanNgay = @HanThanhToanNgay,
                    CongNoHienTai = @CongNoHienTai,
                    DangHoatDong = @DangHoatDong,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdNhaCungCap = @IdNhaCungCap;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, nhaCungCap.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenNhaCungCap", SqlDbType.NVarChar, nhaCungCap.TenNhaCungCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaSoThue", SqlDbType.NVarChar, nhaCungCap.MaSoThue);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NguoiLienHe", SqlDbType.NVarChar, nhaCungCap.NguoiLienHe);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDienThoai", SqlDbType.NVarChar, nhaCungCap.SoDienThoai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@Email", SqlDbType.NVarChar, nhaCungCap.Email);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DiaChi", SqlDbType.NVarChar, nhaCungCap.DiaChi);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HanThanhToanNgay", SqlDbType.Int, nhaCungCap.HanThanhToanNgay);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@CongNoHienTai", nhaCungCap.CongNoHienTai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, nhaCungCap.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, nhaCungCap.NgayCapNhat ?? DateTime.Now);
            lenhSql.ExecuteNonQuery();
        });
    }

    private static NhaCungCap AnhXaNhaCungCap(SqlDataReader boDoc)
    {
        int cotNguoiLienHe = boDoc.GetOrdinal("NguoiLienHe");

        return new NhaCungCap(
            maNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("MaNhaCungCap")),
            tenNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("TenNhaCungCap")),
            maSoThue: boDoc.IsDBNull(boDoc.GetOrdinal("MaSoThue")) ? null : boDoc.GetString(boDoc.GetOrdinal("MaSoThue")),
            soDienThoai: boDoc.IsDBNull(boDoc.GetOrdinal("SoDienThoai")) ? null : boDoc.GetString(boDoc.GetOrdinal("SoDienThoai")),
            email: boDoc.IsDBNull(boDoc.GetOrdinal("Email")) ? null : boDoc.GetString(boDoc.GetOrdinal("Email")),
            diaChi: boDoc.IsDBNull(boDoc.GetOrdinal("DiaChi")) ? null : boDoc.GetString(boDoc.GetOrdinal("DiaChi")),
            congNoHienTai: boDoc.GetDecimal(boDoc.GetOrdinal("CongNoHienTai")),
            dangHoatDong: boDoc.GetBoolean(boDoc.GetOrdinal("DangHoatDong")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdNhaCungCap")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")),
            nguoiLienHe: boDoc.IsDBNull(cotNguoiLienHe) ? null : boDoc.GetString(cotNguoiLienHe),
            hanThanhToanNgay: boDoc.GetInt32(boDoc.GetOrdinal("HanThanhToanNgay")));
    }
}
