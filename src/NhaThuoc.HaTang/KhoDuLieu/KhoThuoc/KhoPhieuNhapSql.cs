using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET Parameterized cho PhieuNhap &amp; ChiTietPhieuNhap (0 N+1 query).
/// </summary>
public sealed class KhoPhieuNhapSql : IKhoPhieuNhap
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoPhieuNhapSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public PhieuNhap? LayTheoId(int idPhieuNhap, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuNhap, MaPhieuNhap, NgayLap, IdNhaCungCap, IdNguoiLap,
                       TrangThai, TongTienNhap, SoTienChietKhau, PhanTramVat, SoTienVat, SoTienDaThanhToan,
                       GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuNhap
                WHERE IdPhieuNhap = @IdPhieuNhap;
                """;

            PhieuNhap? phieu;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuNhap", SqlDbType.Int, idPhieuNhap);
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                phieu = AnhXaTieuDe(boDoc);
            }

            const string linesSql = """
                SELECT IdChiTietPhieuNhap, IdPhieuNhap, IdThuoc, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap
                FROM dbo.ChiTietPhieuNhap
                WHERE IdPhieuNhap = @IdPhieuNhap
                ORDER BY IdChiTietPhieuNhap ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdPhieuNhap", SqlDbType.Int, idPhieuNhap);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    phieu.ThemDongChiTietTaiTao(AnhXaDong(docDong));
                }
            }

            return phieu;
        });
    }

    public IReadOnlyList<PhieuNhap> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuNhap, MaPhieuNhap, NgayLap, IdNhaCungCap, IdNguoiLap,
                       TrangThai, TongTienNhap, SoTienChietKhau, PhanTramVat, SoTienVat, SoTienDaThanhToan,
                       GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuNhap
                WHERE (@TuNgay IS NULL OR NgayLap >= @TuNgay)
                  AND (@DenNgay IS NULL OR NgayLap <= @DenNgay)
                  AND (@IdNhaCungCap IS NULL OR IdNhaCungCap = @IdNhaCungCap)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayLap DESC, IdPhieuNhap DESC;
                """;

            var theoId = new Dictionary<int, PhieuNhap>();
            var danhSach = new List<PhieuNhap>();

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoLoc(lenhSql, tuNgay, denNgay, idNhaCungCap, trangThai);
                using var boDoc = lenhSql.ExecuteReader();
                while (boDoc.Read())
                {
                    var phieu = AnhXaTieuDe(boDoc);
                    theoId[phieu.Id] = phieu;
                    danhSach.Add(phieu);
                }
            }

            if (danhSach.Count == 0)
            {
                return (IReadOnlyList<PhieuNhap>)danhSach;
            }

            const string linesSql = """
                SELECT item.IdChiTietPhieuNhap, item.IdPhieuNhap, item.IdThuoc, item.SoLo,
                       item.NgaySanXuat, item.HanSuDung, item.SoLuong, item.DonGiaNhap
                FROM dbo.ChiTietPhieuNhap item
                INNER JOIN dbo.PhieuNhap ir ON ir.IdPhieuNhap = item.IdPhieuNhap
                WHERE (@TuNgay IS NULL OR ir.NgayLap >= @TuNgay)
                  AND (@DenNgay IS NULL OR ir.NgayLap <= @DenNgay)
                  AND (@IdNhaCungCap IS NULL OR ir.IdNhaCungCap = @IdNhaCungCap)
                  AND (@TrangThai IS NULL OR ir.TrangThai = @TrangThai)
                ORDER BY item.IdChiTietPhieuNhap ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoLoc(lenhDong, tuNgay, denNgay, idNhaCungCap, trangThai);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    var dong = AnhXaDong(docDong);
                    if (theoId.TryGetValue(dong.IdPhieuNhap, out var phieuCha))
                    {
                        phieuCha.ThemDongChiTietTaiTao(dong);
                    }
                }
            }

            return (IReadOnlyList<PhieuNhap>)danhSach;
        });
    }

    public int Them(PhieuNhap phieuNhap, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuNhap);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.PhieuNhap
                    (MaPhieuNhap, NgayLap, IdNhaCungCap, IdNguoiLap, TrangThai, TongTienNhap,
                     SoTienChietKhau, PhanTramVat, SoTienVat, SoTienDaThanhToan, GhiChu, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdPhieuNhap
                VALUES
                    (@MaPhieuNhap, @NgayLap, @IdNhaCungCap, @IdNguoiLap, @TrangThai, @TongTienNhap,
                     @SoTienChietKhau, @PhanTramVat, @SoTienVat, @SoTienDaThanhToan, @GhiChu, @NgayTao, @NgayCapNhat);
                """;

            int idMoi;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, insertHeaderSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuNhap", SqlDbType.NVarChar, phieuNhap.MaPhieuNhap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayLap", SqlDbType.DateTime2, phieuNhap.NgayLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, phieuNhap.IdNhaCungCap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, phieuNhap.IdNguoiLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuNhap.TrangThai);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongTienNhap", phieuNhap.TinhTongTien());
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienChietKhau", phieuNhap.SoTienChietKhau);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@PhanTramVat", phieuNhap.PhanTramVat);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienVat", phieuNhap.SoTienVat);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienDaThanhToan", phieuNhap.SoTienDaThanhToan);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuNhap.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, phieuNhap.NgayTao);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuNhap.NgayCapNhat);

                idMoi = (int)lenhSql.ExecuteScalar()!;
                phieuNhap.GanId(idMoi);
            }

            ThemCacDongChiTiet(ketNoi, giaoDich, idMoi, phieuNhap.DanhSachChiTiet);
            return idMoi;
        });
    }

    public void CapNhat(PhieuNhap phieuNhap, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuNhap);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PhieuNhap
                SET IdNhaCungCap = @IdNhaCungCap,
                    TrangThai = @TrangThai,
                    TongTienNhap = @TongTienNhap,
                    SoTienChietKhau = @SoTienChietKhau,
                    PhanTramVat = @PhanTramVat,
                    SoTienVat = @SoTienVat,
                    SoTienDaThanhToan = @SoTienDaThanhToan,
                    GhiChu = @GhiChu,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdPhieuNhap = @IdPhieuNhap;
                """;

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, updateHeaderSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuNhap", SqlDbType.Int, phieuNhap.Id);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, phieuNhap.IdNhaCungCap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuNhap.TrangThai);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongTienNhap", phieuNhap.TinhTongTien());
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienChietKhau", phieuNhap.SoTienChietKhau);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@PhanTramVat", phieuNhap.PhanTramVat);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienVat", phieuNhap.SoTienVat);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienDaThanhToan", phieuNhap.SoTienDaThanhToan);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuNhap.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuNhap.NgayCapNhat ?? DateTime.Now);
                lenhSql.ExecuteNonQuery();
            }

            if (phieuNhap.TrangThai == TrangThaiChungTu.Nhap)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietPhieuNhap WHERE IdPhieuNhap = @IdPhieuNhap;";
                using var lenhXoa = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, deleteLinesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                TroGiupKhoSql.ThemThamSo(lenhXoa, "@IdPhieuNhap", SqlDbType.Int, phieuNhap.Id);
                lenhXoa.ExecuteNonQuery();

                ThemCacDongChiTiet(ketNoi, giaoDich, phieuNhap.Id, phieuNhap.DanhSachChiTiet);
            }
        });
    }

    public IReadOnlyList<DongBaoCaoNhapHangNcc> LayDongBaoCaoNhapHang(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNhaCungCap = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT ir.IdPhieuNhap, ir.MaPhieuNhap, ir.NgayLap,
                       s.IdNhaCungCap, s.MaNhaCungCap, s.TenNhaCungCap, s.CongNoHienTai,
                       ir.TrangThai, ir.TongTienNhap, ir.SoTienDaThanhToan,
                       COUNT(item.IdChiTietPhieuNhap) AS LineCount
                FROM dbo.PhieuNhap ir
                INNER JOIN dbo.NhaCungCap s ON s.IdNhaCungCap = ir.IdNhaCungCap
                LEFT JOIN dbo.ChiTietPhieuNhap item ON item.IdPhieuNhap = ir.IdPhieuNhap
                WHERE ir.NgayLap >= @TuNgay
                  AND ir.NgayLap <= @DenNgay
                  AND (@IdNhaCungCap IS NULL OR ir.IdNhaCungCap = @IdNhaCungCap)
                GROUP BY ir.IdPhieuNhap, ir.MaPhieuNhap, ir.NgayLap,
                         s.IdNhaCungCap, s.MaNhaCungCap, s.TenNhaCungCap, s.CongNoHienTai,
                         ir.TrangThai, ir.TongTienNhap, ir.SoTienDaThanhToan
                ORDER BY ir.NgayLap DESC, ir.IdPhieuNhap DESC;
                """;

            DateTime denNgayHieuLuc = denNgay.TimeOfDay == TimeSpan.Zero ? denNgay.Date.AddDays(1).AddSeconds(-1) : denNgay;
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgay", SqlDbType.DateTime2, denNgayHieuLuc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, idNhaCungCap);

            var ketQua = new List<DongBaoCaoNhapHangNcc>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(new DongBaoCaoNhapHangNcc(
                    IdPhieuNhap: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuNhap")),
                    MaPhieuNhap: boDoc.GetString(boDoc.GetOrdinal("MaPhieuNhap")),
                    NgayLap: boDoc.GetDateTime(boDoc.GetOrdinal("NgayLap")),
                    IdNhaCungCap: boDoc.GetInt32(boDoc.GetOrdinal("IdNhaCungCap")),
                    MaNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("MaNhaCungCap")),
                    TenNhaCungCap: boDoc.GetString(boDoc.GetOrdinal("TenNhaCungCap")),
                    CongNoHienTai: boDoc.GetDecimal(boDoc.GetOrdinal("CongNoHienTai")),
                    TrangThai: (TrangThaiChungTu)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
                    TongTienNhap: boDoc.GetDecimal(boDoc.GetOrdinal("TongTienNhap")),
                    SoDongChiTiet: boDoc.GetInt32(boDoc.GetOrdinal("LineCount")),
                    SoTienDaThanhToan: boDoc.GetDecimal(boDoc.GetOrdinal("SoTienDaThanhToan"))));
            }

            return (IReadOnlyList<DongBaoCaoNhapHangNcc>)ketQua;
        });
    }

    private void ThemCacDongChiTiet(
        SqlConnection ketNoi,
        SqlTransaction? giaoDich,
        int idPhieuNhap,
        IReadOnlyList<ChiTietPhieuNhap> danhSachChiTiet)
    {
        const string insertLineSql = """
            INSERT INTO dbo.ChiTietPhieuNhap
                (IdPhieuNhap, IdThuoc, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap)
            OUTPUT INSERTED.IdChiTietPhieuNhap
            VALUES
                (@IdPhieuNhap, @IdThuoc, @SoLo, @NgaySanXuat, @HanSuDung, @SoLuong, @DonGiaNhap);
            """;

        foreach (var dong in danhSachChiTiet)
        {
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, insertLineSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuNhap", SqlDbType.Int, idPhieuNhap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, dong.IdThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLo", SqlDbType.NVarChar, dong.SoLo);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgaySanXuat", SqlDbType.Date, dong.NgaySanXuat.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HanSuDung", SqlDbType.Date, dong.HanSuDung.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuong", SqlDbType.Int, dong.SoLuong);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@DonGiaNhap", dong.DonGiaNhap);

            int idDong = (int)lenhSql.ExecuteScalar()!;
            dong.GanIdPhieuNhap(idPhieuNhap);
            dong.GanId(idDong);
        }
    }

    private static void ThemThamSoLoc(
        SqlCommand lenhSql,
        DateTime? tuNgay,
        DateTime? denNgay,
        int? idNhaCungCap,
        TrangThaiChungTu? trangThai)
    {
        DateTime? denNgayHieuLuc = denNgay.HasValue && denNgay.Value.TimeOfDay == TimeSpan.Zero
            ? denNgay.Value.Date.AddDays(1).AddSeconds(-1)
            : denNgay;
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgay", SqlDbType.DateTime2, denNgayHieuLuc);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, idNhaCungCap);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
    }

    private static PhieuNhap AnhXaTieuDe(SqlDataReader boDoc)
    {
        return new PhieuNhap(
            maPhieuNhap: boDoc.GetString(boDoc.GetOrdinal("MaPhieuNhap")),
            ngayLap: boDoc.GetDateTime(boDoc.GetOrdinal("NgayLap")),
            idNhaCungCap: boDoc.GetInt32(boDoc.GetOrdinal("IdNhaCungCap")),
            idNguoiLap: boDoc.GetInt32(boDoc.GetOrdinal("IdNguoiLap")),
            trangThai: (TrangThaiChungTu)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
            ghiChu: boDoc.IsDBNull(boDoc.GetOrdinal("GhiChu")) ? null : boDoc.GetString(boDoc.GetOrdinal("GhiChu")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuNhap")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")),
            soTienChietKhau: boDoc.GetDecimal(boDoc.GetOrdinal("SoTienChietKhau")),
            phanTramVat: boDoc.GetDecimal(boDoc.GetOrdinal("PhanTramVat")),
            soTienVat: boDoc.GetDecimal(boDoc.GetOrdinal("SoTienVat")),
            soTienDaThanhToan: boDoc.GetDecimal(boDoc.GetOrdinal("SoTienDaThanhToan")));
    }

    private static ChiTietPhieuNhap AnhXaDong(SqlDataReader boDoc)
    {
        return new ChiTietPhieuNhap(
            idThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
            soLo: boDoc.GetString(boDoc.GetOrdinal("SoLo")),
            ngaySanXuat: boDoc.GetDateTime(boDoc.GetOrdinal("NgaySanXuat")),
            hanSuDung: boDoc.GetDateTime(boDoc.GetOrdinal("HanSuDung")),
            soLuong: boDoc.GetInt32(boDoc.GetOrdinal("SoLuong")),
            donGiaNhap: boDoc.GetDecimal(boDoc.GetOrdinal("DonGiaNhap")),
            idPhieuNhap: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuNhap")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdChiTietPhieuNhap")));
    }
}
