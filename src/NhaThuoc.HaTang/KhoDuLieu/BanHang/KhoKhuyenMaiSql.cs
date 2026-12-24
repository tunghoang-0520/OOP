using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.DuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.BanHang;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.KhuyenMai (BFD 2.4, BR14).
/// </summary>
public sealed class KhoKhuyenMaiSql : IKhoKhuyenMai
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    private const string CacCotChon = """
        IdKhuyenMai, MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam,
        GiamToiDa, DonHangToiThieu, NgayBatDau, NgayKetThuc, DangHoatDong, MoTa,
        PhamViApDung, IdThuocApDung, HangKhachHangToiThieu, GioiHanLuotDung, SoLuotDaDung,
        NgayTao, NgayCapNhat
        """;

    public KhoKhuyenMaiSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public KhuyenMai? LayTheoId(int idKhuyenMai, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhuyenMai
                WHERE IdKhuyenMai = @IdKhuyenMai;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhuyenMai", SqlDbType.Int, idKhuyenMai);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public KhuyenMai? LayTheoMa(string maKhuyenMai, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhuyenMai
                WHERE MaKhuyenMai = @MaKhuyenMai;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaKhuyenMai", SqlDbType.NVarChar, maKhuyenMai.Trim().ToUpperInvariant());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXa(boDoc) : null;
        });
    }

    public IReadOnlyList<KhuyenMai> TimKiem(
        string? tuKhoa = null,
        LoaiGiamGiaKhuyenMai? loaiGiamGia = null,
        bool? dangHoatDong = null,
        DateTime? ngayHieuLuc = null,
        IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = $"""
                SELECT {CacCotChon}
                FROM dbo.KhuyenMai
                WHERE (@LoaiGiamGia IS NULL OR LoaiGiamGia = @LoaiGiamGia)
                  AND (@DangHoatDong IS NULL OR DangHoatDong = @DangHoatDong)
                  AND (@NgayHieuLuc IS NULL OR (NgayBatDau <= @NgayHieuLuc AND NgayKetThuc >= @NgayHieuLuc))
                  AND (@TuKhoa IS NULL
                       OR MaKhuyenMai LIKE @MauTuKhoa
                       OR TenChuongTrinh LIKE @MauTuKhoa
                       OR ISNULL(MoTa, N'') LIKE @MauTuKhoa)
                ORDER BY DangHoatDong DESC, NgayKetThuc DESC, MaKhuyenMai ASC;
                """;

            string? tuKhoaChuanHoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
            string? mauTuKhoa = tuKhoaChuanHoa is null ? null : $"%{tuKhoaChuanHoa}%";

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LoaiGiamGia", SqlDbType.TinyInt, loaiGiamGia.HasValue ? (byte)loaiGiamGia.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, dangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayHieuLuc", SqlDbType.Date, ngayHieuLuc?.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MauTuKhoa", SqlDbType.NVarChar, mauTuKhoa);

            var danhSach = new List<KhuyenMai>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                danhSach.Add(AnhXa(boDoc));
            }

            return (IReadOnlyList<KhuyenMai>)danhSach.AsReadOnly();
        });
    }

    public int ThemMoi(KhuyenMai khuyenMai, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(khuyenMai);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.KhuyenMai
                    (MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam, GiamToiDa,
                     DonHangToiThieu, NgayBatDau, NgayKetThuc, DangHoatDong, MoTa,
                     PhamViApDung, IdThuocApDung, HangKhachHangToiThieu, GioiHanLuotDung, SoLuotDaDung,
                     NgayTao, NgayCapNhat)
                VALUES
                    (@MaKhuyenMai, @TenChuongTrinh, @LoaiGiamGia, @GiaTriGiam, @GiamToiDa,
                     @DonHangToiThieu, @NgayBatDau, @NgayKetThuc, @DangHoatDong, @MoTa,
                     @PhamViApDung, @IdThuocApDung, @HangKhachHangToiThieu, @GioiHanLuotDung, @SoLuotDaDung,
                     @NgayTao, @NgayCapNhat);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaKhuyenMai", SqlDbType.NVarChar, khuyenMai.MaKhuyenMai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenChuongTrinh", SqlDbType.NVarChar, khuyenMai.TenChuongTrinh);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)khuyenMai.LoaiGiamGia);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaTriGiam", khuyenMai.GiaTriGiam);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiamToiDa", khuyenMai.GiamToiDa);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@DonHangToiThieu", khuyenMai.DonHangToiThieu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayBatDau", SqlDbType.Date, khuyenMai.NgayBatDau.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayKetThuc", SqlDbType.Date, khuyenMai.NgayKetThuc.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, khuyenMai.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MoTa", SqlDbType.NVarChar, khuyenMai.MoTa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@PhamViApDung", SqlDbType.TinyInt, (byte)khuyenMai.PhamViApDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuocApDung", SqlDbType.Int, khuyenMai.IdThuocApDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHangToiThieu", SqlDbType.TinyInt, khuyenMai.HangKhachHangToiThieu.HasValue ? (byte)khuyenMai.HangKhachHangToiThieu.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GioiHanLuotDung", SqlDbType.Int, khuyenMai.GioiHanLuotDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuotDaDung", SqlDbType.Int, khuyenMai.SoLuotDaDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, khuyenMai.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, khuyenMai.NgayCapNhat);

            int idMoi = Convert.ToInt32(lenhSql.ExecuteScalar());
            khuyenMai.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(KhuyenMai khuyenMai, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(khuyenMai);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.KhuyenMai
                SET TenChuongTrinh        = @TenChuongTrinh,
                    LoaiGiamGia           = @LoaiGiamGia,
                    GiaTriGiam            = @GiaTriGiam,
                    GiamToiDa             = @GiamToiDa,
                    DonHangToiThieu       = @DonHangToiThieu,
                    NgayBatDau            = @NgayBatDau,
                    NgayKetThuc           = @NgayKetThuc,
                    DangHoatDong          = @DangHoatDong,
                    MoTa                  = @MoTa,
                    PhamViApDung          = @PhamViApDung,
                    IdThuocApDung         = @IdThuocApDung,
                    HangKhachHangToiThieu = @HangKhachHangToiThieu,
                    GioiHanLuotDung       = @GioiHanLuotDung,
                    SoLuotDaDung          = @SoLuotDaDung,
                    NgayCapNhat           = @NgayCapNhat
                WHERE IdKhuyenMai = @IdKhuyenMai;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhuyenMai", SqlDbType.Int, khuyenMai.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenChuongTrinh", SqlDbType.NVarChar, khuyenMai.TenChuongTrinh);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)khuyenMai.LoaiGiamGia);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaTriGiam", khuyenMai.GiaTriGiam);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiamToiDa", khuyenMai.GiamToiDa);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@DonHangToiThieu", khuyenMai.DonHangToiThieu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayBatDau", SqlDbType.Date, khuyenMai.NgayBatDau.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayKetThuc", SqlDbType.Date, khuyenMai.NgayKetThuc.Date);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, khuyenMai.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MoTa", SqlDbType.NVarChar, khuyenMai.MoTa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@PhamViApDung", SqlDbType.TinyInt, (byte)khuyenMai.PhamViApDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuocApDung", SqlDbType.Int, khuyenMai.IdThuocApDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HangKhachHangToiThieu", SqlDbType.TinyInt, khuyenMai.HangKhachHangToiThieu.HasValue ? (byte)khuyenMai.HangKhachHangToiThieu.Value : null);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@GioiHanLuotDung", SqlDbType.Int, khuyenMai.GioiHanLuotDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoLuotDaDung", SqlDbType.Int, khuyenMai.SoLuotDaDung);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, khuyenMai.NgayCapNhat ?? DateTime.Now);

            lenhSql.ExecuteNonQuery();
        });
    }

    public void Xoa(int idKhuyenMai, IDonViCongViec? donViCongViec = null)
    {
        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                DELETE FROM dbo.KhuyenMai
                WHERE IdKhuyenMai = @IdKhuyenMai;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhuyenMai", SqlDbType.Int, idKhuyenMai);

            try
            {
                lenhSql.ExecuteNonQuery();
            }
            catch (SqlException ngoaiLe) when (ngoaiLe.Number == 547)
            {
                throw new NgoaiLeQuyTacNghiepVu("Không thể xóa chương trình khuyến mãi đã phát sinh giao dịch. Vui lòng tạm ngưng thay vì xóa.");
            }
        });
    }

    public void TangLuotSuDung(int idKhuyenMai, DateTime ngayCapNhat, IDonViCongViec? donViCongViec = null)
    {
        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.KhuyenMai
                SET SoLuotDaDung = SoLuotDaDung + 1,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdKhuyenMai = @IdKhuyenMai
                  AND (GioiHanLuotDung IS NULL OR SoLuotDaDung < GioiHanLuotDung);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhuyenMai", SqlDbType.Int, idKhuyenMai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, ngayCapNhat);

            int soDongAnhHuong = lenhSql.ExecuteNonQuery();
            if (soDongAnhHuong == 0)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Không thể tăng lượt sử dụng cho chương trình khuyến mãi #{idKhuyenMai} (không tồn tại hoặc đã đạt giới hạn).");
            }
        });
    }

    public void GiamLuotSuDung(int idKhuyenMai, DateTime ngayCapNhat, IDonViCongViec? donViCongViec = null)
    {
        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.KhuyenMai
                SET SoLuotDaDung = CASE WHEN SoLuotDaDung > 0 THEN SoLuotDaDung - 1 ELSE 0 END,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdKhuyenMai = @IdKhuyenMai;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdKhuyenMai", SqlDbType.Int, idKhuyenMai);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, ngayCapNhat);

            lenhSql.ExecuteNonQuery();
        });
    }

    private static KhuyenMai AnhXa(SqlDataReader boDoc)
    {
        return new KhuyenMai(
            maKhuyenMai: boDoc.GetString(1),
            tenChuongTrinh: boDoc.GetString(2),
            loaiGiamGia: (LoaiGiamGiaKhuyenMai)boDoc.GetByte(3),
            giaTriGiam: boDoc.GetDecimal(4),
            giamToiDa: boDoc.IsDBNull(5) ? null : boDoc.GetDecimal(5),
            donHangToiThieu: boDoc.GetDecimal(6),
            ngayBatDau: boDoc.GetDateTime(7),
            ngayKetThuc: boDoc.GetDateTime(8),
            dangHoatDong: boDoc.GetBoolean(9),
            moTa: boDoc.IsDBNull(10) ? null : boDoc.GetString(10),
            id: boDoc.GetInt32(0),
            ngayTao: boDoc.GetDateTime(16),
            ngayCapNhat: boDoc.IsDBNull(17) ? null : boDoc.GetDateTime(17),
            phamViApDung: (PhamViApDungKhuyenMai)boDoc.GetByte(11),
            idThuocApDung: boDoc.IsDBNull(12) ? null : boDoc.GetInt32(12),
            hangKhachHangToiThieu: boDoc.IsDBNull(13) ? null : (HangKhachHang)boDoc.GetByte(13),
            gioiHanLuotDung: boDoc.IsDBNull(14) ? null : boDoc.GetInt32(14),
            soLuotDaDung: boDoc.GetInt32(15));
    }
}
