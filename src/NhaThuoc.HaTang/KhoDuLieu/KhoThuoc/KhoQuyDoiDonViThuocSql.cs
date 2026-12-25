using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

public sealed class KhoQuyDoiDonViThuocSql : IKhoQuyDoiDonViThuoc
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoQuyDoiDonViThuocSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public IReadOnlyList<QuyDoiDonViThuoc> LayTheoIdThuoc(int idThuoc, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdQuyDoiDonViThuoc, IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan,
                       LaDonViCoSo, ThuTuHienThi, NgayTao, NgayCapNhat
                FROM dbo.QuyDoiDonViThuoc
                WHERE IdThuoc = @IdThuoc
                ORDER BY ThuTuHienThi ASC, HeSoQuyDoi ASC, IdQuyDoiDonViThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);

            var danhSach = new List<QuyDoiDonViThuoc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                danhSach.Add(AnhXa(boDoc));
            }
            return (IReadOnlyList<QuyDoiDonViThuoc>)danhSach;
        });
    }

    public IReadOnlyDictionary<int, IReadOnlyList<QuyDoiDonViThuoc>> LayTatCaNhomTheoIdThuoc(IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdQuyDoiDonViThuoc, IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan,
                       LaDonViCoSo, ThuTuHienThi, NgayTao, NgayCapNhat
                FROM dbo.QuyDoiDonViThuoc
                ORDER BY IdThuoc ASC, ThuTuHienThi ASC, HeSoQuyDoi ASC, IdQuyDoiDonViThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            var banDo = new Dictionary<int, List<QuyDoiDonViThuoc>>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                QuyDoiDonViThuoc muc = AnhXa(boDoc);
                if (!banDo.TryGetValue(muc.IdThuoc, out List<QuyDoiDonViThuoc>? danhSach))
                {
                    danhSach = [];
                    banDo[muc.IdThuoc] = danhSach;
                }
                danhSach.Add(muc);
            }

            return (IReadOnlyDictionary<int, IReadOnlyList<QuyDoiDonViThuoc>>)
                banDo.ToDictionary(cap => cap.Key, cap => (IReadOnlyList<QuyDoiDonViThuoc>)cap.Value.AsReadOnly());
        });
    }

    public void ThayTheChoThuoc(int idThuoc, IReadOnlyList<QuyDoiDonViThuoc> danhSachQuyDoi, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(danhSachQuyDoi);

        if (donViCongViec is not null)
        {
            TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
            {
                ThucThiThayThe(ketNoi, giaoDich, idThuoc, danhSachQuyDoi);
            });
            return;
        }

        try
        {
            using var ketNoi = _nhaMayKetNoi.TaoKetNoi();
            ketNoi.Open();
            using var giaoDich = ketNoi.BeginTransaction();
            try
            {
                ThucThiThayThe(ketNoi, giaoDich, idThuoc, danhSachQuyDoi);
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
            throw new NgoaiLeTruyCapDuLieu($"Lỗi cập nhật quy đổi đơn vị thuốc: {ngoaiLe.Message}", ngoaiLe);
        }
    }

    private void ThucThiThayThe(
        SqlConnection ketNoi,
        SqlTransaction? giaoDich,
        int idThuoc,
        IReadOnlyList<QuyDoiDonViThuoc> danhSachQuyDoi)
    {
        const string deleteSql = "DELETE FROM dbo.QuyDoiDonViThuoc WHERE IdThuoc = @IdThuoc;";
        using (var lenhXoa = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, deleteSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
        {
            TroGiupKhoSql.ThemThamSo(lenhXoa, "@IdThuoc", SqlDbType.Int, idThuoc);
            lenhXoa.ExecuteNonQuery();
        }

        const string insertSql = """
            INSERT INTO dbo.QuyDoiDonViThuoc
                (IdThuoc, TenDonVi, HeSoQuyDoi, GiaBan, LaDonViCoSo, ThuTuHienThi, NgayTao, NgayCapNhat)
            VALUES
                (@IdThuoc, @TenDonVi, @HeSoQuyDoi, @GiaBan, @LaDonViCoSo, @ThuTuHienThi, @NgayTao, @NgayCapNhat);
            """;

        foreach (QuyDoiDonViThuoc muc in danhSachQuyDoi)
        {
            using var lenhThem = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, insertSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@TenDonVi", SqlDbType.NVarChar, muc.TenDonVi);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@HeSoQuyDoi", SqlDbType.Int, muc.HeSoQuyDoi);
            TroGiupKhoSql.ThemThamSoDecimal(lenhThem, "@GiaBan", muc.GiaBan);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@LaDonViCoSo", SqlDbType.Bit, muc.LaDonViCoSo);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@ThuTuHienThi", SqlDbType.Int, muc.ThuTuHienThi);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@NgayTao", SqlDbType.DateTime2, muc.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhThem, "@NgayCapNhat", SqlDbType.DateTime2, muc.NgayCapNhat);
            lenhThem.ExecuteNonQuery();
        }
    }

    private static QuyDoiDonViThuoc AnhXa(SqlDataReader boDoc)
    {
        return new QuyDoiDonViThuoc(
            idThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
            tenDonVi: boDoc.GetString(boDoc.GetOrdinal("TenDonVi")),
            heSoQuyDoi: boDoc.GetInt32(boDoc.GetOrdinal("HeSoQuyDoi")),
            giaBan: boDoc.GetDecimal(boDoc.GetOrdinal("GiaBan")),
            laDonViCoSo: boDoc.GetBoolean(boDoc.GetOrdinal("LaDonViCoSo")),
            thuTuHienThi: boDoc.GetInt32(boDoc.GetOrdinal("ThuTuHienThi")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdQuyDoiDonViThuoc")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")));
    }
}
