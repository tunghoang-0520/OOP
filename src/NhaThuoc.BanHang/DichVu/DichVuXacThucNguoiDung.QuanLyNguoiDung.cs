using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

public sealed partial class DichVuXacThucNguoiDung
{
    public IReadOnlyList<NguoiDung> TimKiemNguoiDung(string? tuKhoa = null, VaiTroNguoiDung? vaiTro = null, bool? dangHoatDong = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        if (vaiTro == VaiTroNguoiDung.QuanTriVien)
        {
            throw new NgoaiLeQuyTacNghiepVu("Trang quản lý nhân viên không hỗ trợ lọc hoặc quản lý tài khoản Quản trị viên (Admin).");
        }

        return _khoNguoiDung.TimKiem(tuKhoa, vaiTro, dangHoatDong)
            .Where(nguoiDung => nguoiDung.VaiTro != VaiTroNguoiDung.QuanTriVien)
            .ToList();
    }

    public NguoiDung TaoNguoiDung(
        string maNguoiDung,
        string tenDangNhap,
        string matKhauThuan,
        string hoTen,
        VaiTroNguoiDung vaiTro = VaiTroNguoiDung.DuocSi,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        string? bangCap = null,
        string? soBangCap = null,
        string? noiCapBangCap = null,
        DateTime? ngayCapBangCap = null,
        string? duongDanAnhBangCap = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (vaiTro == VaiTroNguoiDung.QuanTriVien)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể tạo tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        string maHieuLuc = string.IsNullOrWhiteSpace(maNguoiDung) ? TaoMaNguoiDungTiepTheo() : maNguoiDung.Trim();
        if (_khoNguoiDung.LayTheoMa(maHieuLuc) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã người dùng '{maHieuLuc}' đã tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(tenDangNhap) && _khoNguoiDung.LayTheoTenDangNhap(tenDangNhap.Trim()) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Tên đăng nhập '{tenDangNhap.Trim()}' đã tồn tại.");
        }

        NguoiDung nguoiDung = NguoiDung.TaoVoiMatKhauThuan(
            maHieuLuc, tenDangNhap, matKhauThuan, hoTen, vaiTro, _boBamMatKhau,
            soDienThoai, email, diaChi, DateTime.Now, bangCap, soBangCap, noiCapBangCap, ngayCapBangCap, duongDanAnhBangCap);

        _khoNguoiDung.ThemMoi(nguoiDung);
        return nguoiDung;
    }

    public NguoiDung CapNhatNguoiDung(
        int idNguoiDung,
        string hoTen,
        VaiTroNguoiDung? vaiTro = null,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        string? bangCap = null,
        string? soBangCap = null,
        string? noiCapBangCap = null,
        DateTime? ngayCapBangCap = null,
        string? duongDanAnhBangCap = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (vaiTro == VaiTroNguoiDung.QuanTriVien)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể gán vai trò Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        NguoiDung nguoiDung = NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể chỉnh sửa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        DateTime thoiDiemHienTai = DateTime.Now;
        nguoiDung.CapNhatThongTinLienHe(hoTen, soDienThoai, email, diaChi, thoiDiemHienTai);
        nguoiDung.CapNhatBangCap(bangCap, soBangCap, noiCapBangCap, ngayCapBangCap, duongDanAnhBangCap, thoiDiemHienTai);
        if (vaiTro.HasValue) nguoiDung.DoiVaiTro(vaiTro.Value, thoiDiemHienTai);

        _khoNguoiDung.CapNhat(nguoiDung);
        return nguoiDung;
    }

    public NguoiDung DoiVaiTroNguoiDung(int idNguoiDung, VaiTroNguoiDung vaiTroMoi)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (vaiTroMoi == VaiTroNguoiDung.QuanTriVien)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể gán vai trò Quản trị viên (Admin) tại màn hình phân quyền nhân viên.");
        }

        NguoiDung nguoiDung = NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể thay đổi vai trò của tài khoản Quản trị viên (Admin).");
        nguoiDung.DoiVaiTro(vaiTroMoi, DateTime.Now);
        _khoNguoiDung.CapNhat(nguoiDung);
        return nguoiDung;
    }

    public void DatLaiMatKhauNguoiDung(int idNguoiDung, string matKhauMoi)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        NguoiDung nguoiDung = NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể đặt lại mật khẩu tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");

        nguoiDung.DatLaiMatKhau(matKhauMoi, _boBamMatKhau, DateTime.Now);
        _khoNguoiDung.CapNhat(nguoiDung);
    }

    public NguoiDung KhoaNguoiDung(int idNguoiDung)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (_nguoiDungHienTai.IdNguoiDung == idNguoiDung) throw new NgoaiLeQuyTacNghiepVu("Không thể tự khóa tài khoản đang đăng nhập.");

        NguoiDung nguoiDung = NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        nguoiDung.KhoaTaiKhoan(DateTime.Now);
        _khoNguoiDung.CapNhat(nguoiDung);
        return nguoiDung;
    }

    public NguoiDung MoKhoaNguoiDung(int idNguoiDung)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        NguoiDung nguoiDung = NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể mở khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");

        nguoiDung.MoKhoaTaiKhoan(DateTime.Now);
        _khoNguoiDung.CapNhat(nguoiDung);
        return nguoiDung;
    }

    public void XoaNguoiDung(int idNguoiDung)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (_nguoiDungHienTai.IdNguoiDung == idNguoiDung) throw new NgoaiLeQuyTacNghiepVu("Không thể tự xóa tài khoản đang đăng nhập.");

        NapNguoiDungKhongPhaiAdmin(idNguoiDung, "Không thể xóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        _khoNguoiDung.Xoa(idNguoiDung);
    }

    private NguoiDung NapNguoiDungKhongPhaiAdmin(int idNguoiDung, string thongBaoLoiAdmin)
    {
        NguoiDung nguoiDung = _khoNguoiDung.LayTheoId(idNguoiDung)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy tài khoản #{idNguoiDung}.");
        if (nguoiDung.VaiTro == VaiTroNguoiDung.QuanTriVien) throw new NgoaiLeQuyTacNghiepVu(thongBaoLoiAdmin);
        return nguoiDung;
    }

    private string TaoMaNguoiDungTiepTheo()
    {
        int soLonNhat = 0;
        foreach (NguoiDung nguoiDungHienCo in _khoNguoiDung.TimKiem())
        {
            if (nguoiDungHienCo.MaNguoiDung.StartsWith("ND", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(nguoiDungHienCo.MaNguoiDung.AsSpan(2), out int so) &&
                so > soLonNhat)
            {
                soLonNhat = so;
            }
        }

        int tiepTheo = soLonNhat + 1;
        while (_khoNguoiDung.LayTheoMa($"ND{tiepTheo:D3}") is not null) tiepTheo++;
        return $"ND{tiepTheo:D3}";
    }
}
