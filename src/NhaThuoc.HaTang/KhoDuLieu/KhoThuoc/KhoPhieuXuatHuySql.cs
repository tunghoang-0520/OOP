using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET Parameterized cho PhieuXuatHuy &amp; ChiTietPhieuXuatHuy (0 N+1 query).
/// </summary>
public sealed class KhoPhieuXuatHuySql : IKhoPhieuXuatHuy
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoPhieuXuatHuySql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public PhieuXuatHuy? LayTheoId(int idPhieuXuatHuy, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuXuatHuy, MaPhieuXuatHuy, NgayLap, IdNguoiLap, IdNguoiDuyet, ThoiDiemDuyet,
                       LyDoXuatHuy, LoaiXuatHuy, TrangThai, TongGiaTriThietHai, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuXuatHuy
                WHERE IdPhieuXuatHuy = @IdPhieuXuatHuy;
                """;

            PhieuXuatHuy? phieu;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuXuatHuy", SqlDbType.Int, idPhieuXuatHuy);
                using var boDoc = lenhSql.ExecuteReader();
                if (!boDoc.Read())
                {
                    return null;
                }

                phieu = AnhXaTieuDe(boDoc);
            }

            const string linesSql = """
                SELECT IdChiTietPhieuXuatHuy, IdPhieuXuatHuy, IdLoThuoc, SoLuongXuatHuy, GiaVonLichSu
                FROM dbo.ChiTietPhieuXuatHuy
                WHERE IdPhieuXuatHuy = @IdPhieuXuatHuy
                ORDER BY IdChiTietPhieuXuatHuy ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhDong, "@IdPhieuXuatHuy", SqlDbType.Int, idPhieuXuatHuy);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    phieu.ThemDongChiTietTaiTao(AnhXaDong(docDong));
                }
            }

            return phieu;
        });
    }

    public IReadOnlyList<PhieuXuatHuy> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string headerSql = """
                SELECT IdPhieuXuatHuy, MaPhieuXuatHuy, NgayLap, IdNguoiLap, IdNguoiDuyet, ThoiDiemDuyet,
                       LyDoXuatHuy, LoaiXuatHuy, TrangThai, TongGiaTriThietHai, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuXuatHuy
                WHERE (@TuNgay IS NULL OR NgayLap >= @TuNgay)
                  AND (@DenNgay IS NULL OR NgayLap <= @DenNgay)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayLap DESC, IdPhieuXuatHuy DESC;
                """;

            var theoId = new Dictionary<int, PhieuXuatHuy>();
            var danhSach = new List<PhieuXuatHuy>();

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, headerSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoLoc(lenhSql, tuNgay, denNgay, trangThai);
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
                return (IReadOnlyList<PhieuXuatHuy>)danhSach;
            }

            const string linesSql = """
                SELECT item.IdChiTietPhieuXuatHuy, item.IdPhieuXuatHuy, item.IdLoThuoc, item.SoLuongXuatHuy, item.GiaVonLichSu
                FROM dbo.ChiTietPhieuXuatHuy item
                INNER JOIN dbo.PhieuXuatHuy dr ON dr.IdPhieuXuatHuy = item.IdPhieuXuatHuy
                WHERE (@TuNgay IS NULL OR dr.NgayLap >= @TuNgay)
                  AND (@DenNgay IS NULL OR dr.NgayLap <= @DenNgay)
                  AND (@TrangThai IS NULL OR dr.TrangThai = @TrangThai)
                ORDER BY item.IdChiTietPhieuXuatHuy ASC;
                """;

            using (var lenhDong = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, linesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                ThemThamSoLoc(lenhDong, tuNgay, denNgay, trangThai);
                using var docDong = lenhDong.ExecuteReader();
                while (docDong.Read())
                {
                    var dong = AnhXaDong(docDong);
                    if (theoId.TryGetValue(dong.IdPhieuXuatHuy, out var phieuCha))
                    {
                        phieuCha.ThemDongChiTietTaiTao(dong);
                    }
                }
            }

            return (IReadOnlyList<PhieuXuatHuy>)danhSach;
        });
    }

    public int Them(PhieuXuatHuy phieuXuatHuy, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.PhieuXuatHuy
                    (MaPhieuXuatHuy, NgayLap, IdNguoiLap, IdNguoiDuyet, ThoiDiemDuyet, LyDoXuatHuy,
                     LoaiXuatHuy, TrangThai, TongGiaTriThietHai, GhiChu, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdPhieuXuatHuy
                VALUES
                    (@MaPhieuXuatHuy, @NgayLap, @IdNguoiLap, @IdNguoiDuyet, @ThoiDiemDuyet, @LyDoXuatHuy,
                     @LoaiXuatHuy, @TrangThai, @TongGiaTriThietHai, @GhiChu, @NgayTao, @NgayCapNhat);
                """;

            int idMoi;
            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, insertHeaderSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuXuatHuy", SqlDbType.NVarChar, phieuXuatHuy.MaPhieuXuatHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayLap", SqlDbType.DateTime2, phieuXuatHuy.NgayLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, phieuXuatHuy.IdNguoiLap);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiDuyet", SqlDbType.Int, phieuXuatHuy.IdNguoiDuyet);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemDuyet", SqlDbType.DateTime2, phieuXuatHuy.ThoiDiemDuyet);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoXuatHuy", SqlDbType.NVarChar, phieuXuatHuy.LyDoXuatHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LoaiXuatHuy", SqlDbType.TinyInt, (byte)phieuXuatHuy.LoaiXuatHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuXuatHuy.TrangThai);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongGiaTriThietHai", phieuXuatHuy.TinhTongTien());
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuXuatHuy.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, phieuXuatHuy.NgayTao);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuXuatHuy.NgayCapNhat);

                idMoi = (int)lenhSql.ExecuteScalar()!;
                phieuXuatHuy.GanId(idMoi);
            }

            ThemCacDongChiTiet(ketNoi, giaoDich, idMoi, phieuXuatHuy.DanhSachChiTiet);
            return idMoi;
        });
    }

    public void CapNhat(PhieuXuatHuy phieuXuatHuy, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PhieuXuatHuy
                SET IdNguoiDuyet = @IdNguoiDuyet,
                    ThoiDiemDuyet = @ThoiDiemDuyet,
                    LyDoXuatHuy = @LyDoXuatHuy,
                    LoaiXuatHuy = @LoaiXuatHuy,
                    TrangThai = @TrangThai,
                    TongGiaTriThietHai = @TongGiaTriThietHai,
                    GhiChu = @GhiChu,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdPhieuXuatHuy = @IdPhieuXuatHuy;
                """;

            using (var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, updateHeaderSql, _nhaMayKetNoi.ThoiGianChoLenhGiay))
            {
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuXuatHuy", SqlDbType.Int, phieuXuatHuy.Id);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiDuyet", SqlDbType.Int, phieuXuatHuy.IdNguoiDuyet);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemDuyet", SqlDbType.DateTime2, phieuXuatHuy.ThoiDiemDuyet);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoXuatHuy", SqlDbType.NVarChar, phieuXuatHuy.LyDoXuatHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@LoaiXuatHuy", SqlDbType.TinyInt, (byte)phieuXuatHuy.LoaiXuatHuy);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuXuatHuy.TrangThai);
                TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@TongGiaTriThietHai", phieuXuatHuy.TinhTongTien());
                TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuXuatHuy.GhiChu);
                TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuXuatHuy.NgayCapNhat ?? DateTime.Now);
                lenhSql.ExecuteNonQuery();
            }

            if (phieuXuatHuy.TrangThai == TrangThaiChungTu.Nhap)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietPhieuXuatHuy WHERE IdPhieuXuatHuy = @IdPhieuXuatHuy;";
                using var lenhXoa = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, deleteLinesSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
                TroGiupKhoSql.ThemThamSo(lenhXoa, "@IdPhieuXuatHuy", SqlDbType.Int, phieuXuatHuy.Id);
                lenhXoa.ExecuteNonQuery();

                ThemCacDongChiTiet(ketNoi, giaoDich, phieuXuatHuy.Id, phieuXuatHuy.DanhSachChiTiet);
            }
        });
    }

    private void ThemCacDongChiTiet(
        SqlConnection ketNoi,
        SqlTransaction? giaoDich,
        int idPhieuXuatHuy,
        IReadOnlyList<ChiTietPhieuXuatHuy> danhSachChiTiet)
    {
        const string insertLineSql = """
            INSERT INTO dbo.ChiTietPhieuXuatHuy
                (IdPhieuXuatHuy, IdLoThuoc, SoLuongXuatHuy, GiaVonLichSu)
            OUTPUT INSERTED.IdChiTietPhieuXuatHuy
            VALUES
                (@IdPhieuXuatHuy, @IdLoThuoc, @SoLuongXuatHuy, @GiaVonLichSu);
            """;

        foreach (var dong in danhSachChiTiet)
        {
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, insertLineSql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuXuatHuy", SqlDbType.Int, idPhieuXuatHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdLoThuoc", SqlDbType.Int, dong.IdLoThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuongXuatHuy", SqlDbType.Int, dong.SoLuongXuatHuy);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaVonLichSu", dong.GiaVonLichSu);

            int idDong = (int)lenhSql.ExecuteScalar()!;
            dong.GanIdPhieuXuatHuy(idPhieuXuatHuy);
            dong.GanId(idDong);
        }
    }

    private static void ThemThamSoLoc(
        SqlCommand lenhSql,
        DateTime? tuNgay,
        DateTime? denNgay,
        TrangThaiChungTu? trangThai)
    {
        DateTime? denNgayHieuLuc = denNgay.HasValue && denNgay.Value.TimeOfDay == TimeSpan.Zero
            ? denNgay.Value.Date.AddDays(1).AddSeconds(-1)
            : denNgay;
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgay", SqlDbType.DateTime2, denNgayHieuLuc);
        TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
    }

    private static PhieuXuatHuy AnhXaTieuDe(SqlDataReader boDoc)
    {
        return new PhieuXuatHuy(
            maPhieuXuatHuy: boDoc.GetString(boDoc.GetOrdinal("MaPhieuXuatHuy")),
            ngayLap: boDoc.GetDateTime(boDoc.GetOrdinal("NgayLap")),
            idNguoiLap: boDoc.GetInt32(boDoc.GetOrdinal("IdNguoiLap")),
            lyDoXuatHuy: boDoc.GetString(boDoc.GetOrdinal("LyDoXuatHuy")),
            trangThai: (TrangThaiChungTu)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
            idNguoiDuyet: boDoc.IsDBNull(boDoc.GetOrdinal("IdNguoiDuyet")) ? null : boDoc.GetInt32(boDoc.GetOrdinal("IdNguoiDuyet")),
            thoiDiemDuyet: boDoc.IsDBNull(boDoc.GetOrdinal("ThoiDiemDuyet")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("ThoiDiemDuyet")),
            ghiChu: boDoc.IsDBNull(boDoc.GetOrdinal("GhiChu")) ? null : boDoc.GetString(boDoc.GetOrdinal("GhiChu")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuXuatHuy")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")),
            loaiXuatHuy: (LoaiXuatHuy)boDoc.GetByte(boDoc.GetOrdinal("LoaiXuatHuy")));
    }

    private static ChiTietPhieuXuatHuy AnhXaDong(SqlDataReader boDoc)
    {
        return new ChiTietPhieuXuatHuy(
            idLoThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdLoThuoc")),
            soLuongXuatHuy: boDoc.GetInt32(boDoc.GetOrdinal("SoLuongXuatHuy")),
            giaVonLichSu: boDoc.GetDecimal(boDoc.GetOrdinal("GiaVonLichSu")),
            idPhieuXuatHuy: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuXuatHuy")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdChiTietPhieuXuatHuy")));
    }
}
