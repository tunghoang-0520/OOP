using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Xác thực đăng nhập PBKDF2-SHA256, đổi mật khẩu cá nhân và quản trị tài khoản RBAC (F1.1).
/// </summary>
public sealed partial class DichVuXacThucNguoiDung
{
    private readonly IKhoNguoiDung _khoNguoiDung;
    private readonly IBoBamMatKhau _boBamMatKhau;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuXacThucNguoiDung(
        IKhoNguoiDung khoNguoiDung,
        IBoBamMatKhau boBamMatKhau,
        INguoiDungHienTai nguoiDungHienTai)
    {
        ArgumentNullException.ThrowIfNull(khoNguoiDung);
        ArgumentNullException.ThrowIfNull(boBamMatKhau);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoNguoiDung = khoNguoiDung;
        _boBamMatKhau = boBamMatKhau;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    public NguoiDung DangNhap(string tenDangNhap, string matKhauThuan)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap)) throw new NgoaiLeDuLieuKhongHopLe("Vui lòng nhập tên đăng nhập.");
        if (string.IsNullOrEmpty(matKhauThuan)) throw new NgoaiLeDuLieuKhongHopLe("Vui lòng nhập mật khẩu.");

        string tenDaCat = tenDangNhap.Trim();
        NguoiDung? nguoiDung = _khoNguoiDung.LayTheoTenDangNhap(tenDaCat);
        if (nguoiDung is null)
        {
            throw new NgoaiLeQuyTacNghiepVu("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        if (!nguoiDung.XacThucMatKhau(matKhauThuan, _boBamMatKhau))
        {
            throw new NgoaiLeQuyTacNghiepVu("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        nguoiDung.DamBaoTaiKhoanHoatDong();

        _nguoiDungHienTai.DatNguoiDungHienTai(nguoiDung.Id, nguoiDung.TenDangNhap, nguoiDung.HoTen, nguoiDung.VaiTro);
        return nguoiDung;
    }

    public void DangXuat() => _nguoiDungHienTai.XoaPhien();

    public NguoiDung LayHoSoNguoiDungHienTai()
    {
        int idNguoiDungHienTai = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        NguoiDung nguoiDung = _khoNguoiDung.LayTheoId(idNguoiDungHienTai)
            ?? throw new NgoaiLeQuyTacNghiepVu("Không tìm thấy tài khoản hiện đang đăng nhập.");
        nguoiDung.DamBaoTaiKhoanHoatDong();
        return nguoiDung;
    }

    public void DoiMatKhauCaNhan(string matKhauHienTai, string matKhauMoi)
    {
        int idNguoiDungHienTai = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        NguoiDung nguoiDung = _khoNguoiDung.LayTheoId(idNguoiDungHienTai)
            ?? throw new NgoaiLeQuyTacNghiepVu("Không tìm thấy tài khoản hiện đang đăng nhập.");

        nguoiDung.DoiMatKhau(matKhauHienTai, matKhauMoi, _boBamMatKhau, DateTime.Now);
        _khoNguoiDung.CapNhat(nguoiDung);
    }
}
