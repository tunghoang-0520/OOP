using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET 100% Parameterized SQL cho PhieuThanhToanCongNo.
/// </summary>
public sealed class KhoPhieuThanhToanCongNoSql : IKhoPhieuThanhToanCongNo
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoPhieuThanhToanCongNoSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public PhieuThanhToanCongNo? LayTheoId(int idPhieuThanhToanCongNo, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdPhieuThanhToanCongNo, MaPhieuThanhToan, IdNhaCungCap, IdNguoiLap, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoChungTuThamChieu, TrangThai,
                       LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuThanhToanCongNo
                WHERE IdPhieuThanhToanCongNo = @IdPhieuThanhToanCongNo;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuThanhToanCongNo", SqlDbType.Int, idPhieuThanhToanCongNo);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaPhieu(boDoc) : null;
        });
    }

    public PhieuThanhToanCongNo? LayTheoMa(string maPhieuThanhToan, IDonViCongViec? donViCongViec = null)
    {
        if (string.IsNullOrWhiteSpace(maPhieuThanhToan))
        {
            return null;
        }

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdPhieuThanhToanCongNo, MaPhieuThanhToan, IdNhaCungCap, IdNguoiLap, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoChungTuThamChieu, TrangThai,
                       LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuThanhToanCongNo
                WHERE MaPhieuThanhToan = @MaPhieuThanhToan;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuThanhToan", SqlDbType.NVarChar, maPhieuThanhToan.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaPhieu(boDoc) : null;
        });
    }

    public IReadOnlyList<PhieuThanhToanCongNo> LayTatCa(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdPhieuThanhToanCongNo, MaPhieuThanhToan, IdNhaCungCap, IdNguoiLap, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoChungTuThamChieu, TrangThai,
                       LyDoHuy, IdNguoiHuy, ThoiDiemHuy, GhiChu, NgayTao, NgayCapNhat
                FROM dbo.PhieuThanhToanCongNo
                WHERE (@TuNgay IS NULL OR NgayThanhToan >= @TuNgay)
                  AND (@DenNgay IS NULL OR NgayThanhToan <= @DenNgay)
                  AND (@IdNhaCungCap IS NULL OR IdNhaCungCap = @IdNhaCungCap)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayThanhToan DESC, IdPhieuThanhToanCongNo DESC;
                """;

            DateTime? denNgayHieuLuc = denNgay.HasValue && denNgay.Value.TimeOfDay == TimeSpan.Zero
                ? denNgay.Value.Date.AddDays(1).AddSeconds(-1)
                : denNgay;
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgay", SqlDbType.DateTime2, denNgayHieuLuc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, idNhaCungCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);

            var ketQua = new List<PhieuThanhToanCongNo>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaPhieu(boDoc));
            }

            return (IReadOnlyList<PhieuThanhToanCongNo>)ketQua;
        });
    }

    public IReadOnlyDictionary<int, decimal> LayTongTienDaThanhToanHoanTatTheoNcc(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNhaCungCap = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdNhaCungCap, COALESCE(SUM(SoTienThanhToan), 0) AS TotalPaid
                FROM dbo.PhieuThanhToanCongNo
                WHERE TrangThai = 2
                  AND NgayThanhToan >= @TuNgay
                  AND NgayThanhToan <= @DenNgay
                  AND (@IdNhaCungCap IS NULL OR IdNhaCungCap = @IdNhaCungCap)
                GROUP BY IdNhaCungCap;
                """;

            DateTime denNgayHieuLuc = denNgay.TimeOfDay == TimeSpan.Zero
                ? denNgay.Date.AddDays(1).AddSeconds(-1)
                : denNgay;
            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuNgay", SqlDbType.DateTime2, tuNgay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DenNgay", SqlDbType.DateTime2, denNgayHieuLuc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, idNhaCungCap);

            var tongTien = new Dictionary<int, decimal>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                tongTien[boDoc.GetInt32(0)] = boDoc.GetDecimal(1);
            }

            return (IReadOnlyDictionary<int, decimal>)tongTien;
        });
    }

    public int Them(PhieuThanhToanCongNo phieuThanhToan, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuThanhToan);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.PhieuThanhToanCongNo
                    (MaPhieuThanhToan, IdNhaCungCap, IdNguoiLap, NgayThanhToan, SoTienThanhToan,
                     PhuongThucThanhToan, SoChungTuThamChieu, TrangThai, LyDoHuy, IdNguoiHuy, ThoiDiemHuy,
                     GhiChu, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdPhieuThanhToanCongNo
                VALUES
                    (@MaPhieuThanhToan, @IdNhaCungCap, @IdNguoiLap, @NgayThanhToan, @SoTienThanhToan,
                     @PhuongThucThanhToan, @SoChungTuThamChieu, @TrangThai, @LyDoHuy, @IdNguoiHuy, @ThoiDiemHuy,
                     @GhiChu, @NgayTao, @NgayCapNhat);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaPhieuThanhToan", SqlDbType.NVarChar, phieuThanhToan.MaPhieuThanhToan);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNhaCungCap", SqlDbType.Int, phieuThanhToan.IdNhaCungCap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiLap", SqlDbType.Int, phieuThanhToan.IdNguoiLap);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayThanhToan", SqlDbType.DateTime2, phieuThanhToan.NgayThanhToan);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@SoTienThanhToan", phieuThanhToan.SoTienThanhToan);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)phieuThanhToan.PhuongThucThanhToan);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoChungTuThamChieu", SqlDbType.NVarChar, phieuThanhToan.SoChungTuThamChieu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuThanhToan.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoHuy", SqlDbType.NVarChar, phieuThanhToan.LyDoHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiHuy", SqlDbType.Int, phieuThanhToan.IdNguoiHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemHuy", SqlDbType.DateTime2, phieuThanhToan.ThoiDiemHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuThanhToan.GhiChu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, phieuThanhToan.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuThanhToan.NgayCapNhat);

            int idMoi = (int)lenhSql.ExecuteScalar()!;
            phieuThanhToan.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(PhieuThanhToanCongNo phieuThanhToan, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(phieuThanhToan);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.PhieuThanhToanCongNo
                SET TrangThai = @TrangThai,
                    LyDoHuy = @LyDoHuy,
                    IdNguoiHuy = @IdNguoiHuy,
                    ThoiDiemHuy = @ThoiDiemHuy,
                    GhiChu = @GhiChu,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdPhieuThanhToanCongNo = @IdPhieuThanhToanCongNo;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdPhieuThanhToanCongNo", SqlDbType.Int, phieuThanhToan.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TrangThai", SqlDbType.TinyInt, (byte)phieuThanhToan.TrangThai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LyDoHuy", SqlDbType.NVarChar, phieuThanhToan.LyDoHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdNguoiHuy", SqlDbType.Int, phieuThanhToan.IdNguoiHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ThoiDiemHuy", SqlDbType.DateTime2, phieuThanhToan.ThoiDiemHuy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GhiChu", SqlDbType.NVarChar, phieuThanhToan.GhiChu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, phieuThanhToan.NgayCapNhat ?? DateTime.Now);
            lenhSql.ExecuteNonQuery();
        });
    }

    private static PhieuThanhToanCongNo AnhXaPhieu(SqlDataReader boDoc)
    {
        int cotSoChungTu = boDoc.GetOrdinal("SoChungTuThamChieu");
        int cotLyDoHuy = boDoc.GetOrdinal("LyDoHuy");
        int cotIdNguoiHuy = boDoc.GetOrdinal("IdNguoiHuy");
        int cotThoiDiemHuy = boDoc.GetOrdinal("ThoiDiemHuy");
        int cotGhiChu = boDoc.GetOrdinal("GhiChu");
        int cotNgayCapNhat = boDoc.GetOrdinal("NgayCapNhat");

        return new PhieuThanhToanCongNo(
            maPhieuThanhToan: boDoc.GetString(boDoc.GetOrdinal("MaPhieuThanhToan")),
            ngayThanhToan: boDoc.GetDateTime(boDoc.GetOrdinal("NgayThanhToan")),
            idNhaCungCap: boDoc.GetInt32(boDoc.GetOrdinal("IdNhaCungCap")),
            idNguoiLap: boDoc.GetInt32(boDoc.GetOrdinal("IdNguoiLap")),
            soTienThanhToan: boDoc.GetDecimal(boDoc.GetOrdinal("SoTienThanhToan")),
            phuongThucThanhToan: (PhuongThucThanhToan)boDoc.GetByte(boDoc.GetOrdinal("PhuongThucThanhToan")),
            soChungTuThamChieu: boDoc.IsDBNull(cotSoChungTu) ? null : boDoc.GetString(cotSoChungTu),
            trangThai: (TrangThaiChungTu)boDoc.GetByte(boDoc.GetOrdinal("TrangThai")),
            lyDoHuy: boDoc.IsDBNull(cotLyDoHuy) ? null : boDoc.GetString(cotLyDoHuy),
            idNguoiHuy: boDoc.IsDBNull(cotIdNguoiHuy) ? null : boDoc.GetInt32(cotIdNguoiHuy),
            thoiDiemHuy: boDoc.IsDBNull(cotThoiDiemHuy) ? null : boDoc.GetDateTime(cotThoiDiemHuy),
            ghiChu: boDoc.IsDBNull(cotGhiChu) ? null : boDoc.GetString(cotGhiChu),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdPhieuThanhToanCongNo")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(cotNgayCapNhat) ? null : boDoc.GetDateTime(cotNgayCapNhat));
    }
}
