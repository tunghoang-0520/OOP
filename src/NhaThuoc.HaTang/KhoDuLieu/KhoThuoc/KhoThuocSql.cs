using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;

/// <summary>
/// Repository ADO.NET Parameterized cho Thuoc (0 N+1 query).
/// </summary>
public sealed class KhoThuocSql : IKhoThuoc
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;

    public KhoThuocSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    public Thuoc? LayTheoId(int idThuoc, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdThuoc, MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh,
                       GiaNiemYet, DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra, DangHoatDong,
                       SoDangKy, DangBaoChe, HamLuong,
                       NhaSanXuat, LaThuocKeDon, ViTriLuuTru,
                       NgayTao, NgayCapNhat
                FROM dbo.Thuoc
                WHERE IdThuoc = @IdThuoc;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaThuoc(boDoc) : null;
        });
    }

    public Thuoc? LayTheoMa(string maThuoc, IDonViCongViec? donViCongViec = null)
    {
        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdThuoc, MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh,
                       GiaNiemYet, DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra, DangHoatDong,
                       SoDangKy, DangBaoChe, HamLuong,
                       NhaSanXuat, LaThuocKeDon, ViTriLuuTru,
                       NgayTao, NgayCapNhat
                FROM dbo.Thuoc
                WHERE MaThuoc = @MaThuoc;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaThuoc", SqlDbType.NVarChar, maThuoc.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaThuoc(boDoc) : null;
        });
    }

    public Thuoc? LayTheoMaVach(string maVach, IDonViCongViec? donViCongViec = null)
    {
        if (string.IsNullOrWhiteSpace(maVach))
        {
            return null;
        }

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT IdThuoc, MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh,
                       GiaNiemYet, DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra, DangHoatDong,
                       SoDangKy, DangBaoChe, HamLuong,
                       NhaSanXuat, LaThuocKeDon, ViTriLuuTru,
                       NgayTao, NgayCapNhat
                FROM dbo.Thuoc
                WHERE MaVach = @MaVach;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaVach", SqlDbType.NVarChar, maVach.Trim());

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaThuoc(boDoc) : null;
        });
    }

    public ThongTinTomTatThuocDto? LayTomTatTheoId(int idThuoc, DateTime? tinhDenNgay = null, IDonViCongViec? donViCongViec = null)
    {
        DateTime ngayHieuLuc = (tinhDenNgay ?? DateTime.Today).Date;

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT d.IdThuoc, d.MaThuoc, d.MaVach, d.TenThuoc, d.HoatChat, d.DonViTinh,
                       d.GiaNiemYet, d.DinhMucTonToiThieu, d.DinhMucTonToiDa, d.DieuKienBaoQuan, d.DuocPhepDoiTra, d.DangHoatDong,
                       d.SoDangKy, d.DangBaoChe, d.HamLuong,
                       d.NhaSanXuat, d.LaThuocKeDon, d.ViTriLuuTru,
                       COALESCE(SUM(CASE
                           WHEN db.TrangThai = 1 AND db.HanSuDung > @NgayTinh AND db.SoLuongTon > 0
                           THEN db.SoLuongTon ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Thuoc d
                LEFT JOIN dbo.LoThuoc db ON db.IdThuoc = d.IdThuoc
                WHERE d.IdThuoc = @IdThuoc
                GROUP BY d.IdThuoc, d.MaThuoc, d.MaVach, d.TenThuoc, d.HoatChat, d.DonViTinh,
                         d.GiaNiemYet, d.DinhMucTonToiThieu, d.DinhMucTonToiDa, d.DieuKienBaoQuan, d.DuocPhepDoiTra, d.DangHoatDong,
                         d.SoDangKy, d.DangBaoChe, d.HamLuong,
                         d.NhaSanXuat, d.LaThuocKeDon, d.ViTriLuuTru;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, idThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTinh", SqlDbType.Date, ngayHieuLuc);

            using var boDoc = lenhSql.ExecuteReader();
            return boDoc.Read() ? AnhXaTomTatThuoc(boDoc) : null;
        });
    }

    public IReadOnlyList<ThongTinTomTatThuocDto> TimKiem(
        string? tuKhoa = null,
        bool chiDuoiDinhMucToiThieu = false,
        bool baoGomNgungHoatDong = false,
        DateTime? tinhDenNgay = null,
        IDonViCongViec? donViCongViec = null,
        bool? laThuocKeDon = null)
    {
        DateTime ngayHieuLuc = (tinhDenNgay ?? DateTime.Today).Date;
        string? tuKhoaDaCat = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
        string? tuKhoaChuanHoa = tuKhoaDaCat is null ? null : $"%{tuKhoaDaCat}%";
        string? tuKhoaTienTo = tuKhoaDaCat is null ? null : $"{tuKhoaDaCat}%";
        string? tuKhoaTuTienTo = tuKhoaDaCat is null ? null : $"% {tuKhoaDaCat}%";

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                SELECT d.IdThuoc, d.MaThuoc, d.MaVach, d.TenThuoc, d.HoatChat, d.DonViTinh,
                       d.GiaNiemYet, d.DinhMucTonToiThieu, d.DinhMucTonToiDa, d.DieuKienBaoQuan, d.DuocPhepDoiTra, d.DangHoatDong,
                       d.SoDangKy, d.DangBaoChe, d.HamLuong,
                       d.NhaSanXuat, d.LaThuocKeDon, d.ViTriLuuTru,
                       COALESCE(SUM(CASE
                           WHEN db.TrangThai = 1 AND db.HanSuDung > @NgayTinh AND db.SoLuongTon > 0
                           THEN db.SoLuongTon ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Thuoc d
                LEFT JOIN dbo.LoThuoc db ON db.IdThuoc = d.IdThuoc
                WHERE (@BaoGomNgungHoatDong = 1 OR d.DangHoatDong = 1)
                  AND (@LaThuocKeDon IS NULL OR d.LaThuocKeDon = @LaThuocKeDon)
                  AND (@TuKhoa IS NULL OR d.MaThuoc LIKE @TuKhoa OR d.MaVach LIKE @TuKhoa OR d.TenThuoc LIKE @TuKhoa OR d.HoatChat LIKE @TuKhoa OR d.SoDangKy LIKE @TuKhoa)
                GROUP BY d.IdThuoc, d.MaThuoc, d.MaVach, d.TenThuoc, d.HoatChat, d.DonViTinh,
                         d.GiaNiemYet, d.DinhMucTonToiThieu, d.DinhMucTonToiDa, d.DieuKienBaoQuan, d.DuocPhepDoiTra, d.DangHoatDong,
                         d.SoDangKy, d.DangBaoChe, d.HamLuong,
                         d.NhaSanXuat, d.LaThuocKeDon, d.ViTriLuuTru
                HAVING (@ChiDuoiDinhMuc = 0 OR COALESCE(SUM(CASE
                           WHEN db.TrangThai = 1 AND db.HanSuDung > @NgayTinh AND db.SoLuongTon > 0
                           THEN db.SoLuongTon ELSE 0 END), 0) <= d.DinhMucTonToiThieu)
                ORDER BY
                    CASE
                        WHEN @TuKhoaTienTo IS NULL THEN 0
                        WHEN d.TenThuoc LIKE @TuKhoaTienTo OR d.MaThuoc LIKE @TuKhoaTienTo OR d.MaVach LIKE @TuKhoaTienTo THEN 0
                        WHEN d.TenThuoc LIKE @TuKhoaTuTienTo OR d.HoatChat LIKE @TuKhoaTienTo OR d.HoatChat LIKE @TuKhoaTuTienTo THEN 1
                        ELSE 2
                    END ASC,
                    d.TenThuoc ASC;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTinh", SqlDbType.Date, ngayHieuLuc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@BaoGomNgungHoatDong", SqlDbType.Bit, baoGomNgungHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LaThuocKeDon", SqlDbType.Bit, laThuocKeDon);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoa", SqlDbType.NVarChar, tuKhoaChuanHoa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoaTienTo", SqlDbType.NVarChar, tuKhoaTienTo);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TuKhoaTuTienTo", SqlDbType.NVarChar, tuKhoaTuTienTo);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ChiDuoiDinhMuc", SqlDbType.Bit, chiDuoiDinhMucToiThieu);

            var ketQua = new List<ThongTinTomTatThuocDto>();
            using var boDoc = lenhSql.ExecuteReader();
            while (boDoc.Read())
            {
                ketQua.Add(AnhXaTomTatThuoc(boDoc));
            }

            return (IReadOnlyList<ThongTinTomTatThuocDto>)ketQua;
        });
    }

    public int Them(Thuoc thuoc, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(thuoc);

        return TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                INSERT INTO dbo.Thuoc
                    (MaThuoc, MaVach, TenThuoc, HoatChat, DonViTinh, GiaNiemYet,
                     DinhMucTonToiThieu, DinhMucTonToiDa, DieuKienBaoQuan, DuocPhepDoiTra, DangHoatDong,
                     SoDangKy, DangBaoChe, HamLuong,
                     NhaSanXuat, LaThuocKeDon, ViTriLuuTru,
                     NgayTao, NgayCapNhat)
                OUTPUT INSERTED.IdThuoc
                VALUES
                    (@MaThuoc, @MaVach, @TenThuoc, @HoatChat, @DonViTinh, @GiaNiemYet,
                     @DinhMucTonToiThieu, @DinhMucTonToiDa, @DieuKienBaoQuan, @DuocPhepDoiTra, @DangHoatDong,
                     @SoDangKy, @DangBaoChe, @HamLuong,
                     @NhaSanXuat, @LaThuocKeDon, @ViTriLuuTru,
                     @NgayTao, @NgayCapNhat);
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaThuoc", SqlDbType.NVarChar, thuoc.MaThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaVach", SqlDbType.NVarChar, thuoc.MaVach);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenThuoc", SqlDbType.NVarChar, thuoc.TenThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HoatChat", SqlDbType.NVarChar, thuoc.HoatChat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DonViTinh", SqlDbType.NVarChar, thuoc.DonViTinh);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaNiemYet", thuoc.GiaNiemYet);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DinhMucTonToiThieu", SqlDbType.Int, thuoc.DinhMucTonToiThieu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DinhMucTonToiDa", SqlDbType.Int, thuoc.DinhMucTonToiDa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DieuKienBaoQuan", SqlDbType.NVarChar, thuoc.DieuKienBaoQuan);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DuocPhepDoiTra", SqlDbType.Bit, thuoc.DuocPhepDoiTra);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, thuoc.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDangKy", SqlDbType.NVarChar, thuoc.SoDangKy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangBaoChe", SqlDbType.NVarChar, thuoc.DangBaoChe);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HamLuong", SqlDbType.NVarChar, thuoc.HamLuong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NhaSanXuat", SqlDbType.NVarChar, thuoc.NhaSanXuat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LaThuocKeDon", SqlDbType.Bit, thuoc.LaThuocKeDon);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ViTriLuuTru", SqlDbType.NVarChar, thuoc.ViTriLuuTru);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayTao", SqlDbType.DateTime2, thuoc.NgayTao);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, thuoc.NgayCapNhat);

            int idMoi = (int)lenhSql.ExecuteScalar()!;
            thuoc.GanId(idMoi);
            return idMoi;
        });
    }

    public void CapNhat(Thuoc thuoc, IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(thuoc);

        TroGiupKhoSql.ThucThiVoiKetNoi(_nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            const string sql = """
                UPDATE dbo.Thuoc
                SET MaVach = @MaVach,
                    TenThuoc = @TenThuoc,
                    HoatChat = @HoatChat,
                    DonViTinh = @DonViTinh,
                    GiaNiemYet = @GiaNiemYet,
                    DinhMucTonToiThieu = @DinhMucTonToiThieu,
                    DinhMucTonToiDa = @DinhMucTonToiDa,
                    DieuKienBaoQuan = @DieuKienBaoQuan,
                    DuocPhepDoiTra = @DuocPhepDoiTra,
                    DangHoatDong = @DangHoatDong,
                    SoDangKy = @SoDangKy,
                    DangBaoChe = @DangBaoChe,
                    HamLuong = @HamLuong,
                    NhaSanXuat = @NhaSanXuat,
                    LaThuocKeDon = @LaThuocKeDon,
                    ViTriLuuTru = @ViTriLuuTru,
                    NgayCapNhat = @NgayCapNhat
                WHERE IdThuoc = @IdThuoc;
                """;

            using var lenhSql = TroGiupKhoSql.TaoLenh(ketNoi, giaoDich, sql, _nhaMayKetNoi.ThoiGianChoLenhGiay);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@IdThuoc", SqlDbType.Int, thuoc.Id);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@MaVach", SqlDbType.NVarChar, thuoc.MaVach);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@TenThuoc", SqlDbType.NVarChar, thuoc.TenThuoc);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HoatChat", SqlDbType.NVarChar, thuoc.HoatChat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DonViTinh", SqlDbType.NVarChar, thuoc.DonViTinh);
            TroGiupKhoSql.ThemThamSoDecimal(lenhSql, "@GiaNiemYet", thuoc.GiaNiemYet);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DinhMucTonToiThieu", SqlDbType.Int, thuoc.DinhMucTonToiThieu);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DinhMucTonToiDa", SqlDbType.Int, thuoc.DinhMucTonToiDa);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DieuKienBaoQuan", SqlDbType.NVarChar, thuoc.DieuKienBaoQuan);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DuocPhepDoiTra", SqlDbType.Bit, thuoc.DuocPhepDoiTra);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangHoatDong", SqlDbType.Bit, thuoc.DangHoatDong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@SoDangKy", SqlDbType.NVarChar, thuoc.SoDangKy);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@DangBaoChe", SqlDbType.NVarChar, thuoc.DangBaoChe);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@HamLuong", SqlDbType.NVarChar, thuoc.HamLuong);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NhaSanXuat", SqlDbType.NVarChar, thuoc.NhaSanXuat);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@LaThuocKeDon", SqlDbType.Bit, thuoc.LaThuocKeDon);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@ViTriLuuTru", SqlDbType.NVarChar, thuoc.ViTriLuuTru);
            TroGiupKhoSql.ThemThamSo(lenhSql, "@NgayCapNhat", SqlDbType.DateTime2, thuoc.NgayCapNhat ?? DateTime.Now);
            lenhSql.ExecuteNonQuery();
        });
    }

    private static Thuoc AnhXaThuoc(SqlDataReader boDoc)
    {
        return new Thuoc(
            maThuoc: boDoc.GetString(boDoc.GetOrdinal("MaThuoc")),
            tenThuoc: boDoc.GetString(boDoc.GetOrdinal("TenThuoc")),
            hoatChat: boDoc.GetString(boDoc.GetOrdinal("HoatChat")),
            donViTinh: boDoc.GetString(boDoc.GetOrdinal("DonViTinh")),
            giaNiemYet: boDoc.GetDecimal(boDoc.GetOrdinal("GiaNiemYet")),
            dinhMucTonToiThieu: boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiThieu")),
            dangHoatDong: boDoc.GetBoolean(boDoc.GetOrdinal("DangHoatDong")),
            id: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
            ngayTao: boDoc.GetDateTime(boDoc.GetOrdinal("NgayTao")),
            ngayCapNhat: boDoc.IsDBNull(boDoc.GetOrdinal("NgayCapNhat")) ? null : boDoc.GetDateTime(boDoc.GetOrdinal("NgayCapNhat")),
            dieuKienBaoQuan: boDoc.GetString(boDoc.GetOrdinal("DieuKienBaoQuan")),
            duocPhepDoiTra: boDoc.GetBoolean(boDoc.GetOrdinal("DuocPhepDoiTra")),
            maVach: boDoc.IsDBNull(boDoc.GetOrdinal("MaVach")) ? null : boDoc.GetString(boDoc.GetOrdinal("MaVach")),
            dinhMucTonToiDa: boDoc.IsDBNull(boDoc.GetOrdinal("DinhMucTonToiDa")) ? null : boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiDa")),
            soDangKy: boDoc.IsDBNull(boDoc.GetOrdinal("SoDangKy")) ? null : boDoc.GetString(boDoc.GetOrdinal("SoDangKy")),
            dangBaoChe: boDoc.IsDBNull(boDoc.GetOrdinal("DangBaoChe")) ? null : boDoc.GetString(boDoc.GetOrdinal("DangBaoChe")),
            hamLuong: boDoc.IsDBNull(boDoc.GetOrdinal("HamLuong")) ? null : boDoc.GetString(boDoc.GetOrdinal("HamLuong")),
            nhaSanXuat: boDoc.IsDBNull(boDoc.GetOrdinal("NhaSanXuat")) ? null : boDoc.GetString(boDoc.GetOrdinal("NhaSanXuat")),
            laThuocKeDon: boDoc.GetBoolean(boDoc.GetOrdinal("LaThuocKeDon")),
            viTriLuuTru: boDoc.IsDBNull(boDoc.GetOrdinal("ViTriLuuTru")) ? null : boDoc.GetString(boDoc.GetOrdinal("ViTriLuuTru")));
    }

    private static ThongTinTomTatThuocDto AnhXaTomTatThuoc(SqlDataReader boDoc)
    {
        return new ThongTinTomTatThuocDto(
            IdThuoc: boDoc.GetInt32(boDoc.GetOrdinal("IdThuoc")),
            MaThuoc: boDoc.GetString(boDoc.GetOrdinal("MaThuoc")),
            TenThuoc: boDoc.GetString(boDoc.GetOrdinal("TenThuoc")),
            HoatChat: boDoc.GetString(boDoc.GetOrdinal("HoatChat")),
            DonViTinh: boDoc.GetString(boDoc.GetOrdinal("DonViTinh")),
            GiaNiemYet: boDoc.GetDecimal(boDoc.GetOrdinal("GiaNiemYet")),
            DinhMucTonToiThieu: boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiThieu")),
            TongTonKhaDung: boDoc.GetInt32(boDoc.GetOrdinal("TotalAvailableStock")),
            DangHoatDong: boDoc.GetBoolean(boDoc.GetOrdinal("DangHoatDong")),
            DieuKienBaoQuan: boDoc.GetString(boDoc.GetOrdinal("DieuKienBaoQuan")),
            DuocPhepDoiTra: boDoc.GetBoolean(boDoc.GetOrdinal("DuocPhepDoiTra")),
            MaVach: boDoc.IsDBNull(boDoc.GetOrdinal("MaVach")) ? null : boDoc.GetString(boDoc.GetOrdinal("MaVach")),
            DinhMucTonToiDa: boDoc.IsDBNull(boDoc.GetOrdinal("DinhMucTonToiDa")) ? null : boDoc.GetInt32(boDoc.GetOrdinal("DinhMucTonToiDa")),
            SoDangKy: boDoc.IsDBNull(boDoc.GetOrdinal("SoDangKy")) ? null : boDoc.GetString(boDoc.GetOrdinal("SoDangKy")),
            DangBaoChe: boDoc.IsDBNull(boDoc.GetOrdinal("DangBaoChe")) ? null : boDoc.GetString(boDoc.GetOrdinal("DangBaoChe")),
            HamLuong: boDoc.IsDBNull(boDoc.GetOrdinal("HamLuong")) ? null : boDoc.GetString(boDoc.GetOrdinal("HamLuong")),
            NhaSanXuat: boDoc.IsDBNull(boDoc.GetOrdinal("NhaSanXuat")) ? null : boDoc.GetString(boDoc.GetOrdinal("NhaSanXuat")),
            LaThuocKeDon: boDoc.GetBoolean(boDoc.GetOrdinal("LaThuocKeDon")),
            ViTriLuuTru: boDoc.IsDBNull(boDoc.GetOrdinal("ViTriLuuTru")) ? null : boDoc.GetString(boDoc.GetOrdinal("ViTriLuuTru")));
    }
}
