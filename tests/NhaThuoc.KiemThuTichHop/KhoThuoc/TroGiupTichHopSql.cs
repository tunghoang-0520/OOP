using System.Diagnostics;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.HaTang.CauHinh;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace NhaThuoc.KiemThuTichHop.KhoThuoc;

internal static class TroGiupTichHopSql
{
    public static string TimThuMucGocKho()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null)
        {
            string duongDanUngVien = Path.Combine(thuMuc.FullName, "QuanLyNhaThuoc.sln");
            if (File.Exists(duongDanUngVien))
            {
                return thuMuc.FullName;
            }

            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc chứa QuanLyNhaThuoc.sln.");
    }

    public static void KhoiTaoLaiDuLieuMau()
    {
        string thuMucGoc = TimThuMucGocKho();
        string duongDanScript = Path.Combine(thuMucGoc, "Database", "KhoiTaoLaiCSDL.ps1");
        if (!File.Exists(duongDanScript))
        {
            throw new FileNotFoundException("Không tìm thấy script KhoiTaoLaiCSDL.ps1.", duongDanScript);
        }

        var thongTinKhoiChay = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{duongDanScript}\" -SkipExtendedSeed",
            WorkingDirectory = thuMucGoc,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var tienTrinh = Process.Start(thongTinKhoiChay)
            ?? throw new InvalidOperationException("Không thể khởi chạy powershell.exe để nạp lại Seed DB.");

        string stdout = tienTrinh.StandardOutput.ReadToEnd();
        string stderr = tienTrinh.StandardError.ReadToEnd();
        tienTrinh.WaitForExit();

        if (tienTrinh.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"KhoiTaoLaiCSDL.ps1 thất bại (ExitCode={tienTrinh.ExitCode}).\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        }
    }

    public static NhaMayKetNoiSql TaoNhaMayKetNoi()
    {
        string thuMucGoc = TimThuMucGocKho();
        string cauHinhCucBo = Path.Combine(thuMucGoc, "src", "NhaThuoc.WebApi", "appsettings.json");
        string cauHinhMau = Path.Combine(thuMucGoc, "src", "NhaThuoc.WebApi", "appsettings.example.json");
        string duongDanCauHinh = File.Exists(cauHinhCucBo) ? cauHinhCucBo : cauHinhMau;
        CauHinhUngDungNhaThuoc cauHinh = BoNapCauHinhUngDung.NapCauHinh(duongDanCauHinh);
        return new NhaMayKetNoiSql(cauHinh);
    }
}

internal sealed class NguCanhNguoiDungKiemThu : INguoiDungHienTai
{
    public int? IdNguoiDung { get; private set; }
    public string? TenDangNhap { get; private set; }
    public string? HoTen { get; private set; }
    public VaiTroNguoiDung? VaiTro { get; private set; }
    public bool DaDangNhap => IdNguoiDung.HasValue && VaiTro.HasValue;

    public void DatNguoiDungHienTai(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro)
    {
        IdNguoiDung = idNguoiDung;
        TenDangNhap = tenDangNhap;
        HoTen = hoTen;
        VaiTro = vaiTro;
    }

    public void XoaPhien()
    {
        IdNguoiDung = null;
        TenDangNhap = null;
        HoTen = null;
        VaiTro = null;
    }
}

internal sealed class TrucSuKienGhiNhan : ITrucSuKienNhaThuoc
{
    private readonly List<object> _danhSachSuKien = [];

    public IReadOnlyList<SuKienTonKhoThayDoi> SuKienTonKhoThayDoi =>
        _danhSachSuKien.OfType<SuKienTonKhoThayDoi>().ToList().AsReadOnly();

    public void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
    {
    }

    public void HuyDangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
    {
    }

    public void PhatSuKien<TSuKien>(TSuKien suKienMien)
    {
        if (suKienMien is not null)
        {
            _danhSachSuKien.Add(suKienMien);
        }
    }
}

internal sealed class KhoNhaCungCapGiaLapLoi : IKhoNhaCungCap
{
    private readonly KhoNhaCungCapSql _khoGoc;

    public KhoNhaCungCapGiaLapLoi(KhoNhaCungCapSql khoGoc)
    {
        _khoGoc = khoGoc;
    }

    public NhaCungCap? LayTheoId(int idNhaCungCap, IDonViCongViec? donViCongViec = null) => _khoGoc.LayTheoId(idNhaCungCap, donViCongViec);

    public NhaCungCap? LayTheoMa(string maNhaCungCap, IDonViCongViec? donViCongViec = null) => _khoGoc.LayTheoMa(maNhaCungCap, donViCongViec);

    public IReadOnlyList<NhaCungCap> LayTatCa(string? tuKhoa = null, bool baoGomNgungHoatDong = false, IDonViCongViec? donViCongViec = null)
        => _khoGoc.LayTatCa(tuKhoa, baoGomNgungHoatDong, donViCongViec);

    public int Them(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null) => _khoGoc.Them(nhaCungCap, donViCongViec);

    public void CapNhat(NhaCungCap nhaCungCap, IDonViCongViec? donViCongViec = null)
    {
        throw new NgoaiLeTruyCapDuLieu("Injected fault during supplier debt update");
    }
}
