using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.HaTang.CauHinh;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.HaTang.XuatBaoCao;
using NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;
using NhaThuoc.HaTang.KhoDuLieu.BanHang;
using NhaThuoc.HaTang.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.KhoThuoc.KhoDuLieu;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuTichHop.BanHang;

/// <summary>
/// Gom toàn bộ Integration Tests bán thuốc vào một xUnit Collection tuần tự (DisableParallelization = true)
/// để mỗi ca kiểm thử nạp sạch 01_TaoLuocDo_3NF.sql + 02_DuLieuMau_120Plus.sql mà không xung đột khóa DB.
/// </summary>
[CollectionDefinition(Ten, DisableParallelization = true)]
public sealed class NhomKiemThuTichHopBanHang : ICollectionFixture<CoSoDuLieuKiemThuBanHang>
{
    public const string Ten = "SalesSqlServerIntegration";
}

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.HoaDon từ kết nối SQL độc lập (ngoài IDonViCongViec) để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record BanChupHoaDonDb(
    int IdHoaDon,
    string MaHoaDon,
    TrangThaiChungTu TrangThai,
    int? IdNguoiHuy,
    DateTime? ThoiDiemHuy,
    string? LyDoHuy,
    decimal TongThanhToan,
    int DiemTichLuyNhanDuoc);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.LoThuoc (phân hệ TV1) từ kết nối SQL độc lập.
/// </summary>
public sealed record BanChupLoThuocDb(
    int IdLoThuoc,
    int IdThuoc,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    TrangThaiLoThuoc TrangThai);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.KhachHang từ kết nối SQL độc lập.
/// </summary>
public sealed record BanChupKhachHangDb(
    int IdKhachHang,
    string MaKhachHang,
    int DiemTichLuy,
    HangKhachHang HangKhachHang);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.PhieuDoiTra từ kết nối SQL độc lập để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record BanChupPhieuDoiTraDb(
    int IdPhieuDoiTra,
    string MaPhieuDoiTra,
    int IdHoaDonGoc,
    int? IdKhachHang,
    decimal TongTienHoan,
    TrangThaiChungTu TrangThai);

/// <summary>
/// Hạ tầng quản lý SQL Server thật cho các Integration Tests TV2 (IT02, IT04, IT06, IT07, IT10, IT13, IT14, IT15).
/// Đọc duy nhất chuỗi kết nối từ appsettings.json qua BoNapCauHinhUngDung (0 hard-code), nạp sạch Schema 3NF &amp; Seed 190 dòng.
/// </summary>
public sealed class CoSoDuLieuKiemThuBanHang : IDisposable
{
    private static readonly Regex BoTachLenhGo = new(
        @"^\s*GO\s*(?:--.*)?$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex RegexTenDbAnToan = new(
        @"^[A-Za-z0-9_]+$",
        RegexOptions.Compiled);

    public string ThuMucGocKho { get; }
    public string DuongDanScriptLuocDo { get; }
    public string DuongDanScriptDuLieuMau { get; }
    public CauHinhUngDungNhaThuoc CauHinhUngDung { get; }
    public NhaMayKetNoiSql NhaMayKetNoi { get; }
    public string TenCoSoDuLieu { get; }

    public CoSoDuLieuKiemThuBanHang()
    {
        ThuMucGocKho = TimThuMucGocKho();
        DuongDanScriptLuocDo = Path.Combine(ThuMucGocKho, "Database", "01_TaoLuocDo_3NF.sql");
        DuongDanScriptDuLieuMau = Path.Combine(ThuMucGocKho, "Database", "02_DuLieuMau_120Plus.sql");

        if (!File.Exists(DuongDanScriptLuocDo))
        {
            throw new FileNotFoundException($"Không tìm thấy script lược đồ 3NF: '{DuongDanScriptLuocDo}'.", DuongDanScriptLuocDo);
        }

        if (!File.Exists(DuongDanScriptDuLieuMau))
        {
            throw new FileNotFoundException($"Không tìm thấy script dữ liệu mẫu: '{DuongDanScriptDuLieuMau}'.", DuongDanScriptDuLieuMau);
        }

        string duongDanCauHinh = XacDinhDuongDanCauHinh(ThuMucGocKho);
        CauHinhUngDung = BoNapCauHinhUngDung.NapCauHinh(duongDanCauHinh);
        NhaMayKetNoi = new NhaMayKetNoiSql(CauHinhUngDung);

        var csBuilder = new SqlConnectionStringBuilder(CauHinhUngDung.ChuoiKetNoi);
        TenCoSoDuLieu = string.IsNullOrWhiteSpace(csBuilder.InitialCatalog)
            ? "QuanLyNhaThuocDB"
            : csBuilder.InitialCatalog.Trim();

        if (!RegexTenDbAnToan.IsMatch(TenCoSoDuLieu))
        {
            throw new InvalidOperationException($"Tên database '{TenCoSoDuLieu}' không hợp lệ cho Integration Test.");
        }
    }

    /// <summary>
    /// Tái tạo sạch hoàn toàn cơ sở dữ liệu thật trên SQL Server bằng 01_TaoLuocDo_3NF.sql và 02_DuLieuMau_120Plus.sql.
    /// </summary>
    public void KhoiTaoLaiDuLieuMauSach()
    {
        SqlConnection.ClearAllPools();

        var masterBuilder = new SqlConnectionStringBuilder(CauHinhUngDung.ChuoiKetNoi)
        {
            InitialCatalog = "master",
            Pooling = false
        };

        using (var ketNoiMaster = new SqlConnection(masterBuilder.ConnectionString))
        {
            ketNoiMaster.Open();

            string recreateSql = $"""
                IF DB_ID(N'{TenCoSoDuLieu}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{TenCoSoDuLieu}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{TenCoSoDuLieu}];
                END;
                CREATE DATABASE [{TenCoSoDuLieu}];
                """;

            using var lenhSql = ketNoiMaster.CreateCommand();
            lenhSql.CommandText = recreateSql;
            lenhSql.CommandTimeout = 120;
            lenhSql.ExecuteNonQuery();
        }

        SqlConnection.ClearAllPools();

        ChayTepScriptSql(DuongDanScriptLuocDo);
        ChayTepScriptSql(DuongDanScriptDuLieuMau);

        string[] cacMigration =
        [
            "03_BoSungQuyDoiDonViVaDinhMuc.sql"
        ];
        foreach (string migration in cacMigration)
        {
            string duongDanMigration = Path.Combine(ThuMucGocKho, "Database", migration);
            if (File.Exists(duongDanMigration))
            {
                ChayTepScriptSql(duongDanMigration);
            }
        }

        SqlConnection.ClearAllPools();
    }

    /// <summary>
    /// Khởi tạo cụm dịch vụ thật TV1 + TV2 + Infrastructure cho mỗi ca kiểm thử tích hợp.
    /// Cho phép bọc IKhoKhachHang bằng KhoKhachHangGiaLapLoi (Decorator) để kiểm chứng ACID Rollback.
    /// </summary>
    public PhamViKiemThuBanHang TaoPhamVi(Func<IKhoKhachHang, IKhoKhachHang>? bocKhoKhachHang = null)
    {
        return new PhamViKiemThuBanHang(NhaMayKetNoi, bocKhoKhachHang);
    }

    public BanChupLoThuocDb LayBanChupLoThuoc(int idLoThuoc)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        const string sql = """
            SELECT IdLoThuoc, IdThuoc, SoLuongNhapBanDau, SoLuongTon, TrangThai
            FROM dbo.LoThuoc
            WHERE IdLoThuoc = @IdLoThuoc;
            """;

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = sql;
        lenhSql.Parameters.Add("@IdLoThuoc", SqlDbType.Int).Value = idLoThuoc;

        using SqlDataReader boDoc = lenhSql.ExecuteReader();
        if (!boDoc.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy LoThuoc #{idLoThuoc} trong CSDL.");
        }

        return new BanChupLoThuocDb(
            IdLoThuoc: boDoc.GetInt32(0),
            IdThuoc: boDoc.GetInt32(1),
            SoLuongNhapBanDau: boDoc.GetInt32(2),
            SoLuongTon: boDoc.GetInt32(3),
            TrangThai: (TrangThaiLoThuoc)boDoc.GetByte(4));
    }

    public BanChupHoaDonDb? LayBanChupHoaDon(int idHoaDon)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        const string sql = """
            SELECT IdHoaDon, MaHoaDon, TrangThai, IdNguoiHuy, ThoiDiemHuy, LyDoHuy, TongThanhToan, DiemTichLuyNhanDuoc
            FROM dbo.HoaDon
            WHERE IdHoaDon = @IdHoaDon;
            """;

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = sql;
        lenhSql.Parameters.Add("@IdHoaDon", SqlDbType.Int).Value = idHoaDon;

        using SqlDataReader boDoc = lenhSql.ExecuteReader();
        if (!boDoc.Read())
        {
            return null;
        }

        return new BanChupHoaDonDb(
            IdHoaDon: boDoc.GetInt32(0),
            MaHoaDon: boDoc.GetString(1),
            TrangThai: (TrangThaiChungTu)boDoc.GetByte(2),
            IdNguoiHuy: boDoc.IsDBNull(3) ? null : boDoc.GetInt32(3),
            ThoiDiemHuy: boDoc.IsDBNull(4) ? null : boDoc.GetDateTime(4),
            LyDoHuy: boDoc.IsDBNull(5) ? null : boDoc.GetString(5),
            TongThanhToan: boDoc.GetDecimal(6),
            DiemTichLuyNhanDuoc: boDoc.GetInt32(7));
    }

    public bool TonTaiMaHoaDon(string maHoaDon)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = "SELECT COUNT(1) FROM dbo.HoaDon WHERE MaHoaDon = @MaHoaDon;";
        lenhSql.Parameters.Add("@MaHoaDon", SqlDbType.NVarChar, 30).Value = maHoaDon;
        return Convert.ToInt32(lenhSql.ExecuteScalar()) > 0;
    }

    public int LaySoLuongHoaDon() => ThucThiDemInt("SELECT COUNT(1) FROM dbo.HoaDon;");

    public int LaySoLuongChiTietHoaDon() => ThucThiDemInt("SELECT COUNT(1) FROM dbo.ChiTietHoaDon;");

    public int LaySoLuongPhieuDoiTra() => ThucThiDemInt("SELECT COUNT(1) FROM dbo.PhieuDoiTra;");

    public int LaySoLuongChiTietPhieuDoiTra() => ThucThiDemInt("SELECT COUNT(1) FROM dbo.ChiTietPhieuDoiTra;");

    public bool TonTaiMaPhieuDoiTra(string maPhieuDoiTra)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = "SELECT COUNT(1) FROM dbo.PhieuDoiTra WHERE MaPhieuDoiTra = @MaPhieuDoiTra;";
        lenhSql.Parameters.Add("@MaPhieuDoiTra", SqlDbType.NVarChar, 30).Value = maPhieuDoiTra;
        return Convert.ToInt32(lenhSql.ExecuteScalar()) > 0;
    }

    public BanChupPhieuDoiTraDb? LayBanChupPhieuDoiTra(int idPhieuDoiTra)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        const string sql = """
            SELECT IdPhieuDoiTra, MaPhieuDoiTra, IdHoaDonGoc, IdKhachHang, TongTienHoan, TrangThai
            FROM dbo.PhieuDoiTra
            WHERE IdPhieuDoiTra = @IdPhieuDoiTra;
            """;

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = sql;
        lenhSql.Parameters.Add("@IdPhieuDoiTra", SqlDbType.Int).Value = idPhieuDoiTra;

        using SqlDataReader boDoc = lenhSql.ExecuteReader();
        if (!boDoc.Read())
        {
            return null;
        }

        return new BanChupPhieuDoiTraDb(
            IdPhieuDoiTra: boDoc.GetInt32(0),
            MaPhieuDoiTra: boDoc.GetString(1),
            IdHoaDonGoc: boDoc.GetInt32(2),
            IdKhachHang: boDoc.IsDBNull(3) ? null : boDoc.GetInt32(3),
            TongTienHoan: boDoc.GetDecimal(4),
            TrangThai: (TrangThaiChungTu)boDoc.GetByte(5));
    }

    public BanChupKhachHangDb LayBanChupKhachHang(int idKhachHang)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        const string sql = """
            SELECT IdKhachHang, MaKhachHang, DiemTichLuy, HangKhachHang
            FROM dbo.KhachHang
            WHERE IdKhachHang = @IdKhachHang;
            """;

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = sql;
        lenhSql.Parameters.Add("@IdKhachHang", SqlDbType.Int).Value = idKhachHang;

        using SqlDataReader boDoc = lenhSql.ExecuteReader();
        if (!boDoc.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy KhachHang #{idKhachHang} trong CSDL.");
        }

        return new BanChupKhachHangDb(
            IdKhachHang: boDoc.GetInt32(0),
            MaKhachHang: boDoc.GetString(1),
            DiemTichLuy: boDoc.GetInt32(2),
            HangKhachHang: (HangKhachHang)boDoc.GetByte(3));
    }

    public void Dispose()
    {
        // Đảm bảo sau khi chạy xong bộ test, CSDL QuanLyNhaThuocDB quay lại trạng thái Seed chuẩn sạch
        try
        {
            KhoiTaoLaiDuLieuMauSach();
        }
        catch
        {
            SqlConnection.ClearAllPools();
        }
    }

    private int ThucThiDemInt(string sql)
    {
        using SqlConnection ketNoi = NhaMayKetNoi.TaoKetNoi();
        ketNoi.Open();

        using var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = sql;
        return Convert.ToInt32(lenhSql.ExecuteScalar());
    }

    private void ChayTepScriptSql(string duongDanScript)
    {
        string noiDung = File.ReadAllText(duongDanScript);
        string[] cacLenhBatch = BoTachLenhGo.Split(noiDung);

        var dbBuilder = new SqlConnectionStringBuilder(CauHinhUngDung.ChuoiKetNoi)
        {
            Pooling = false
        };

        using var ketNoi = new SqlConnection(dbBuilder.ConnectionString);
        ketNoi.Open();

        foreach (string lenhBatch in cacLenhBatch)
        {
            string lenhSach = lenhBatch.Trim();
            if (lenhSach.Length == 0)
            {
                continue;
            }

            using var lenhSql = ketNoi.CreateCommand();
            lenhSql.CommandText = lenhSach;
            lenhSql.CommandTimeout = 120;
            lenhSql.ExecuteNonQuery();
        }
    }

    private static string TimThuMucGocKho()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null)
        {
            string ungVienLuocDo = Path.Combine(thuMuc.FullName, "Database", "01_TaoLuocDo_3NF.sql");
            if (File.Exists(ungVienLuocDo))
            {
                return thuMuc.FullName;
            }

            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Không thể xác định thư mục gốc chứa 'Database/01_TaoLuocDo_3NF.sql' từ '{AppContext.BaseDirectory}'.");
    }

    private static string XacDinhDuongDanCauHinh(string thuMucGoc)
    {
        string? duongDanEnv = Environment.GetEnvironmentVariable(BoNapCauHinhUngDung.BienMoiTruongDuongDanCauHinh);
        if (!string.IsNullOrWhiteSpace(duongDanEnv) && File.Exists(duongDanEnv.Trim()))
        {
            return Path.GetFullPath(duongDanEnv.Trim());
        }

        string[] cacUngVien =
        [
            Path.Combine(AppContext.BaseDirectory, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
            Path.Combine(thuMucGoc, "src", "NhaThuoc.WebApi", BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
            Path.Combine(thuMucGoc, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
            Path.Combine(thuMucGoc, "src", "NhaThuoc.WebApi", "appsettings.example.json")
        ];

        foreach (string ungVien in cacUngVien)
        {
            if (File.Exists(ungVien))
            {
                return ungVien;
            }
        }

        return BoNapCauHinhUngDung.XacDinhDuongDanTepCauHinh();
    }
}

/// <summary>
/// Scope lắp ráp toàn bộ dịch vụ thật TV1 + TV2 + ADO.NET SQL Server cho từng ca kiểm thử tích hợp.
/// </summary>
public sealed class PhamViKiemThuBanHang : IDisposable
{
    public DonViCongViecSql DonViCongViec { get; }
    public NguCanhNguoiDungHienTai NguCanhNguoiDung { get; }
    public TrucSuKienNhaThuoc TrucSuKien { get; }
    public NhaMayXuatBaoCaoFactory NhaMayXuatBaoCaoFactory { get; }
    public BoChonChienLuocGiamGia BoChonChienLuocGiamGia { get; }
    public IDichVuKho DichVuKho { get; }
    public IDichVuTruyVanKho DichVuTruyVanKho { get; }
    public DichVuBaoCaoKho DichVuBaoCaoKho { get; }
    public DichVuNhapKho DichVuNhapKho { get; }
    public DichVuXuatHuy DichVuXuatHuy { get; }
    public DichVuCongNoNcc DichVuCongNoNcc { get; }
    public BoKiemToanChungTu BoKiemToanChungTu { get; }
    public IKhoNguoiDung KhoNguoiDung { get; }
    public IKhoHoaDon KhoHoaDon { get; }
    public IKhoKhachHang KhoKhachHang { get; }
    public IKhoKhuyenMai KhoKhuyenMai { get; }
    public IKhoPhieuDoiTra KhoPhieuDoiTra { get; }
    public IKhoBaoCaoTongHop KhoBaoCaoTongHop { get; }
    public ThanhToanFacade ThanhToanFacade { get; }
    public DichVuXacThucNguoiDung DichVuXacThucNguoiDung { get; }
    public DichVuKhuyenMai DichVuKhuyenMai { get; }
    public DichVuBanHang DichVuBanHang { get; }
    public DichVuDoiTra DichVuDoiTra { get; }
    public DichVuBaoCaoTongHop DichVuBaoCaoTongHop { get; }

    public PhamViKiemThuBanHang(
        NhaMayKetNoiSql nhaMayKetNoi,
        Func<IKhoKhachHang, IKhoKhachHang>? bocKhoKhachHang = null)
    {
        DonViCongViec = new DonViCongViecSql(nhaMayKetNoi);
        NguCanhNguoiDung = new NguCanhNguoiDungHienTai();
        TrucSuKien = new TrucSuKienNhaThuoc();

        NhaMayXuatBaoCaoFactory = new NhaMayXuatBaoCaoFactory(
        [
            new BoXuatExcel(),
            new BoXuatPdf()
        ]);

        IKhoThuoc khoThuoc = new KhoThuocSql(nhaMayKetNoi);
        IKhoLoThuoc khoLoThuoc = new KhoLoThuocSql(nhaMayKetNoi);
        IKhoNhaCungCap khoNcc = new KhoNhaCungCapSql(nhaMayKetNoi);
        IKhoPhieuNhap khoPhieuNhap = new KhoPhieuNhapSql(nhaMayKetNoi);
        IKhoPhieuXuatHuy khoXuatHuy = new KhoPhieuXuatHuySql(nhaMayKetNoi);
        IKhoPhieuThanhToanCongNo khoThanhToanCongNo = new KhoPhieuThanhToanCongNoSql(nhaMayKetNoi);
        var khoImpl = new DichVuKho(khoThuoc, khoLoThuoc, new BoPhanBoFefo(), TrucSuKien);
        DichVuKho = khoImpl;
        DichVuTruyVanKho = khoImpl;
        DichVuBaoCaoKho = new DichVuBaoCaoKho(
            khoLoThuoc,
            khoPhieuNhap,
            khoNcc,
            NguCanhNguoiDung,
            khoThanhToanCongNo);
        DichVuNhapKho = new DichVuNhapKho(khoPhieuNhap, khoLoThuoc, khoNcc, khoThuoc, DonViCongViec, NguCanhNguoiDung, TrucSuKien);
        DichVuXuatHuy = new DichVuXuatHuy(khoXuatHuy, khoLoThuoc, khoThuoc, DonViCongViec, NguCanhNguoiDung, TrucSuKien);
        DichVuCongNoNcc = new DichVuCongNoNcc(khoThanhToanCongNo, khoNcc, DonViCongViec, NguCanhNguoiDung);
        BoKiemToanChungTu = new BoKiemToanChungTu();

        KhoNguoiDung = new KhoNguoiDungSql(nhaMayKetNoi);
        KhoHoaDon = new KhoHoaDonSql(nhaMayKetNoi);

        IKhoKhachHang khoKhachHangGoc = new KhoKhachHangSql(nhaMayKetNoi);
        KhoKhachHang = bocKhoKhachHang is null ? khoKhachHangGoc : bocKhoKhachHang(khoKhachHangGoc);

        KhoKhuyenMai = new KhoKhuyenMaiSql(nhaMayKetNoi);
        KhoPhieuDoiTra = new KhoPhieuDoiTraSql(nhaMayKetNoi);
        KhoBaoCaoTongHop = new KhoBaoCaoTongHopSql(nhaMayKetNoi);

        BoChonChienLuocGiamGia = new BoChonChienLuocGiamGia(
        [
            new KhongGiamGiaStrategy(),
            new GiamGiaHangThanhVienStrategy(),
            new GiamGiaDonLonStrategy()
        ], KhoKhuyenMai);

        ThanhToanFacade = new ThanhToanFacade(
            DichVuKho,
            DichVuTruyVanKho,
            KhoHoaDon,
            KhoKhachHang,
            BoChonChienLuocGiamGia,
            DonViCongViec,
            TrucSuKien,
            NguCanhNguoiDung);

        DichVuXacThucNguoiDung = new DichVuXacThucNguoiDung(
            KhoNguoiDung,
            new BoBamMatKhauPbkdf2(),
            NguCanhNguoiDung);

        DichVuKhuyenMai = new DichVuKhuyenMai(
            KhoKhuyenMai,
            NguCanhNguoiDung);

        DichVuBanHang = new DichVuBanHang(
            KhoHoaDon,
            KhoKhachHang,
            BoChonChienLuocGiamGia,
            ThanhToanFacade,
            NguCanhNguoiDung);

        DichVuDoiTra = new DichVuDoiTra(
            KhoPhieuDoiTra,
            KhoHoaDon,
            KhoKhachHang,
            DichVuKho,
            DonViCongViec,
            TrucSuKien,
            NguCanhNguoiDung);

        DichVuBaoCaoTongHop = new DichVuBaoCaoTongHop(
            KhoBaoCaoTongHop,
            NguCanhNguoiDung);
    }

    public void DangNhapQuanTriVien() => NguCanhNguoiDung.DatNguoiDungHienTai(1, "admin", "Nguyễn Quản Trị", VaiTroNguoiDung.QuanTriVien);

    public void DangNhapThuKho() => NguCanhNguoiDung.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);

    public void DangNhapDuocSi() => NguCanhNguoiDung.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ", VaiTroNguoiDung.DuocSi);

    public void Dispose()
    {
        DonViCongViec.Dispose();
    }
}
