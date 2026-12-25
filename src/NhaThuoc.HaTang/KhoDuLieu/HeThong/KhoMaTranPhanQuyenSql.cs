using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.HeThong;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng ma trận phân quyền dbo.MaTranPhanQuyen.
/// </summary>
public sealed class KhoMaTranPhanQuyenSql : IKhoMaTranPhanQuyen
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoMaTranPhanQuyenSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public IReadOnlyList<MucMaTranPhanQuyen> LayTatCa(out DateTime? capNhatLanCuoiLuc, out string? tenNguoiCapNhatCuoi)
    {
        DateTime? thoiDiemCapNhatDaGhiNhan = null;
        string? tenNguoiCapNhatDaGhiNhan = null;

        IReadOnlyList<MucMaTranPhanQuyen> ketQua = TroGiupKhoSql.ThucThiVoiKetNoi(
            _nhaMayKetNoi,
            null,
            (ketNoi, giaoDich) =>
            {
                const string sql = """
                    IF OBJECT_ID(N'dbo.MaTranPhanQuyen', N'U') IS NULL
                    BEGIN
                        SELECT CAST(NULL AS VARCHAR(100)) AS MaChucNang,
                               CAST(NULL AS NVARCHAR(120)) AS TenNhom,
                               CAST(NULL AS NVARCHAR(200)) AS TenChucNang,
                               CAST(NULL AS VARCHAR(120)) AS DuongDan,
                               CAST(NULL AS NVARCHAR(120)) AS QuyenQuanTriVien,
                               CAST(NULL AS NVARCHAR(120)) AS QuyenThuKho,
                               CAST(NULL AS NVARCHAR(120)) AS QuyenDuocSi,
                               CAST(0 AS BIT) AS KhoaQuanTriVien,
                               CAST(NULL AS DATETIME2(0)) AS NgayCapNhat,
                               CAST(NULL AS NVARCHAR(120)) AS UpdatedByName
                        WHERE 1 = 0;
                        RETURN;
                    END;

                    SELECT m.MaChucNang,
                           m.TenNhom,
                           m.TenChucNang,
                           m.DuongDan,
                           m.QuyenQuanTriVien,
                           m.QuyenThuKho,
                           m.QuyenDuocSi,
                           m.KhoaQuanTriVien,
                           m.NgayCapNhat,
                           u.HoTen AS UpdatedByName
                    FROM dbo.MaTranPhanQuyen m
                    LEFT JOIN dbo.NguoiDung u ON u.IdNguoiDung = m.IdNguoiCapNhat
                    ORDER BY m.ThuTuHienThi, m.MaChucNang;
                    """;

                using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                using var boDoc = lenhSql.ExecuteReader();

                var danhSachMuc = new List<MucMaTranPhanQuyen>();
                while (boDoc.Read())
                {
                    DateTime ngayCapNhatDong = boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat"));
                    string? tenNguoiCapNhatDong = boDoc.IsDBNull(boDoc.GetOrdinal("UpdatedByName"))
                        ? null
                        : boDoc.GetString(boDoc.GetOrdinal("UpdatedByName"));

                    if (thoiDiemCapNhatDaGhiNhan is null || ngayCapNhatDong > thoiDiemCapNhatDaGhiNhan.Value)
                    {
                        thoiDiemCapNhatDaGhiNhan = ngayCapNhatDong;
                        tenNguoiCapNhatDaGhiNhan = tenNguoiCapNhatDong;
                    }

                    danhSachMuc.Add(new MucMaTranPhanQuyen(
                        MaChucNang: boDoc.GetString(boDoc.GetOrdinal("MaChucNang")),
                        TenNhom: boDoc.GetString(boDoc.GetOrdinal("TenNhom")),
                        TenChucNang: boDoc.GetString(boDoc.GetOrdinal("TenChucNang")),
                        DuongDan: boDoc.IsDBNull(boDoc.GetOrdinal("DuongDan"))
                            ? null
                            : boDoc.GetString(boDoc.GetOrdinal("DuongDan")),
                        QuyenQuanTriVien: boDoc.IsDBNull(boDoc.GetOrdinal("QuyenQuanTriVien"))
                            ? null
                            : boDoc.GetString(boDoc.GetOrdinal("QuyenQuanTriVien")),
                        QuyenThuKho: boDoc.IsDBNull(boDoc.GetOrdinal("QuyenThuKho"))
                            ? null
                            : boDoc.GetString(boDoc.GetOrdinal("QuyenThuKho")),
                        QuyenDuocSi: boDoc.IsDBNull(boDoc.GetOrdinal("QuyenDuocSi"))
                            ? null
                            : boDoc.GetString(boDoc.GetOrdinal("QuyenDuocSi")),
                        KhoaQuanTriVien: boDoc.GetBoolean(boDoc.GetOrdinal("KhoaQuanTriVien"))));
                }

                return danhSachMuc.AsReadOnly();
            });

        capNhatLanCuoiLuc = thoiDiemCapNhatDaGhiNhan;
        tenNguoiCapNhatCuoi = tenNguoiCapNhatDaGhiNhan;
        return ketQua;
    }

    public void LuuTatCa(
        IReadOnlyList<MucMaTranPhanQuyen> cacMuc,
        int idNguoiCapNhat,
        DateTime ngayCapNhat)
    {
        ArgumentNullException.ThrowIfNull(cacMuc);
        if (cacMuc.Count == 0)
        {
            return;
        }

        try
        {
            using var ketNoi = _nhaMayKetNoi.TaoKetNoi();
            ketNoi.Open();
            using var giaoDich = ketNoi.BeginTransaction();

            try
            {
                const string ensureTableSql = """
                    IF OBJECT_ID(N'dbo.MaTranPhanQuyen', N'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.MaTranPhanQuyen
                        (
                            MaChucNang              VARCHAR(100)  NOT NULL,
                            ThuTuHienThi            INT           NOT NULL CONSTRAINT DF_MaTranPhanQuyen_ThuTuHienThi DEFAULT (0),
                            TenNhom                 NVARCHAR(120) NOT NULL,
                            TenChucNang             NVARCHAR(200) NOT NULL,
                            DuongDan                VARCHAR(120)  NULL,
                            QuyenQuanTriVien        NVARCHAR(120) NULL,
                            QuyenThuKho             NVARCHAR(120) NULL,
                            QuyenDuocSi             NVARCHAR(120) NULL,
                            KhoaQuanTriVien         BIT           NOT NULL CONSTRAINT DF_MaTranPhanQuyen_KhoaQuanTriVien DEFAULT (0),
                            IdNguoiCapNhat          INT           NULL,
                            NgayCapNhat             DATETIME2(0)  NOT NULL CONSTRAINT DF_MaTranPhanQuyen_NgayCapNhat DEFAULT (SYSDATETIME()),
                            CONSTRAINT PK_MaTranPhanQuyen PRIMARY KEY CLUSTERED (MaChucNang)
                        );
                    END;
                    """;

                using (var lenhTaoBang = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, ensureTableSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
                {
                    lenhTaoBang.ExecuteNonQuery();
                }

                const string mergeSql = """
                    MERGE dbo.MaTranPhanQuyen AS target
                    USING (SELECT @MaChucNang AS MaChucNang) AS source
                    ON target.MaChucNang = source.MaChucNang
                    WHEN MATCHED THEN
                        UPDATE SET
                            ThuTuHienThi = @ThuTuHienThi,
                            TenNhom = @TenNhom,
                            TenChucNang = @TenChucNang,
                            DuongDan = @DuongDan,
                            QuyenQuanTriVien = @QuyenQuanTriVien,
                            QuyenThuKho = @QuyenThuKho,
                            QuyenDuocSi = @QuyenDuocSi,
                            KhoaQuanTriVien = @KhoaQuanTriVien,
                            IdNguoiCapNhat = @IdNguoiCapNhat,
                            NgayCapNhat = @NgayCapNhat
                    WHEN NOT MATCHED THEN
                        INSERT (
                            MaChucNang, ThuTuHienThi, TenNhom, TenChucNang, DuongDan,
                            QuyenQuanTriVien, QuyenThuKho, QuyenDuocSi,
                            KhoaQuanTriVien, IdNguoiCapNhat, NgayCapNhat)
                        VALUES (
                            @MaChucNang, @ThuTuHienThi, @TenNhom, @TenChucNang, @DuongDan,
                            @QuyenQuanTriVien, @QuyenThuKho, @QuyenDuocSi,
                            @KhoaQuanTriVien, @IdNguoiCapNhat, @NgayCapNhat);
                    """;

                for (int chiSo = 0; chiSo < cacMuc.Count; chiSo++)
                {
                    MucMaTranPhanQuyen muc = cacMuc[chiSo];
                    using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, mergeSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                    lenhSql.Parameters.Add("@MaChucNang", SqlDbType.VarChar, 100).Value = muc.MaChucNang;
                    lenhSql.Parameters.Add("@ThuTuHienThi", SqlDbType.Int).Value = chiSo + 1;
                    lenhSql.Parameters.Add("@TenNhom", SqlDbType.NVarChar, 120).Value = muc.TenNhom;
                    lenhSql.Parameters.Add("@TenChucNang", SqlDbType.NVarChar, 200).Value = muc.TenChucNang;
                    lenhSql.Parameters.Add("@DuongDan", SqlDbType.VarChar, 120).Value = (object?)muc.DuongDan ?? DBNull.Value;
                    lenhSql.Parameters.Add("@QuyenQuanTriVien", SqlDbType.NVarChar, 120).Value = (object?)muc.QuyenQuanTriVien ?? DBNull.Value;
                    lenhSql.Parameters.Add("@QuyenThuKho", SqlDbType.NVarChar, 120).Value = (object?)muc.QuyenThuKho ?? DBNull.Value;
                    lenhSql.Parameters.Add("@QuyenDuocSi", SqlDbType.NVarChar, 120).Value = (object?)muc.QuyenDuocSi ?? DBNull.Value;
                    lenhSql.Parameters.Add("@KhoaQuanTriVien", SqlDbType.Bit).Value = muc.KhoaQuanTriVien;
                    lenhSql.Parameters.Add("@IdNguoiCapNhat", SqlDbType.Int).Value = idNguoiCapNhat;
                    lenhSql.Parameters.Add("@NgayCapNhat", SqlDbType.DateTime2, 0).Value = ngayCapNhat;
                    lenhSql.ExecuteNonQuery();
                }

                giaoDich.Commit();
            }
            catch
            {
                if (giaoDich.Connection is not null)
                {
                    giaoDich.Rollback();
                }

                throw;
            }
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Lỗi lưu ma trận phân quyền vào cơ sở dữ liệu: {ngoaiLe.Message}", ngoaiLe);
        }
    }
}
