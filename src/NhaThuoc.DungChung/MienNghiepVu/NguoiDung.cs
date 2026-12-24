using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Thực thể Người dùng dùng chung cho xác thực và phân quyền RBAC xuyên phân hệ TV1 ↔ TV2.
/// Kế thừa DoiTuongNguoiCoSo (cây kế thừa LSP #2), đóng gói chặt với private set và hành vi miền thực chất.
/// </summary>
public sealed class NguoiDung : DoiTuongNguoiCoSo
{
    private const int DoDaiTenDangNhapToiThieu = 3;
    private const int DoDaiTenDangNhapToiDa = 50;
    private const int DoDaiMatKhauToiThieu = 6;
    private static readonly Regex MauTenDangNhap = new(@"^[A-Za-z0-9._\-]{3,50}$", RegexOptions.Compiled);

    public string MaNguoiDung => MaDoiTuong;
    public string TenDangNhap { get; private set; }
    [JsonIgnore]
    public string MatKhauBam { get; private set; }
    public VaiTroNguoiDung VaiTro { get; private set; }
    public string? BangCap { get; private set; }
    public string? SoBangCap { get; private set; }
    public string? NoiCapBangCap { get; private set; }
    public DateTime? NgayCapBangCap { get; private set; }
    public string? DuongDanAnhBangCap { get; private set; }

    public NguoiDung(
        string maNguoiDung,
        string tenDangNhap,
        string matKhauBam,
        string hoTen,
        VaiTroNguoiDung vaiTro,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        bool dangHoatDong = true,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        string? bangCap = null,
        string? soBangCap = null,
        string? noiCapBangCap = null,
        DateTime? ngayCapBangCap = null,
        string? duongDanAnhBangCap = null)
        : base(maNguoiDung, hoTen, soDienThoai, email, diaChi, dangHoatDong, id, ngayTao, ngayCapNhat)
    {
        TenDangNhap = KiemTraTenDangNhap(tenDangNhap);
        MatKhauBam = KiemTraMatKhauBam(matKhauBam);
        VaiTro = KiemTraVaiTroHopLe(vaiTro);
        BangCap = ChuanHoaChuoiTuyChon(bangCap, 120, "Thông tin bằng cấp");
        SoBangCap = ChuanHoaChuoiTuyChon(soBangCap, 60, "Số hiệu bằng cấp/chứng chỉ");
        NoiCapBangCap = ChuanHoaChuoiTuyChon(noiCapBangCap, 150, "Nơi cấp bằng cấp/chứng chỉ");
        NgayCapBangCap = ChuanHoaNgayCapBangCap(ngayCapBangCap);
        DuongDanAnhBangCap = ChuanHoaChuoiTuyChon(duongDanAnhBangCap, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
    }

    /// <summary>
    /// Tạo mới người dùng từ mật khẩu thuần và băm an toàn qua IBoBamMatKhau.
    /// </summary>
    public static NguoiDung TaoVoiMatKhauThuan(
        string maNguoiDung,
        string tenDangNhap,
        string matKhauThuan,
        string hoTen,
        VaiTroNguoiDung vaiTro,
        IBoBamMatKhau boBamMatKhau,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        DateTime? thoiDiemHienTai = null,
        string? bangCap = null,
        string? soBangCap = null,
        string? noiCapBangCap = null,
        DateTime? ngayCapBangCap = null,
        string? duongDanAnhBangCap = null)
    {
        ArgumentNullException.ThrowIfNull(boBamMatKhau);
        KiemTraMatKhauThuan(matKhauThuan);

        var chuoiBam = boBamMatKhau.BamMatKhau(matKhauThuan);
        return new NguoiDung(
            maNguoiDung: maNguoiDung,
            tenDangNhap: tenDangNhap,
            matKhauBam: chuoiBam,
            hoTen: hoTen,
            vaiTro: vaiTro,
            soDienThoai: soDienThoai,
            email: email,
            diaChi: diaChi,
            dangHoatDong: true,
            id: 0,
            ngayTao: thoiDiemHienTai ?? DateTime.Now,
            bangCap: bangCap,
            soBangCap: soBangCap,
            noiCapBangCap: noiCapBangCap,
            ngayCapBangCap: ngayCapBangCap,
            duongDanAnhBangCap: duongDanAnhBangCap);
    }

    public void CapNhatBangCap(
        string? bangCap,
        string? soBangCap = null,
        string? noiCapBangCap = null,
        DateTime? ngayCapBangCap = null,
        string? duongDanAnhBangCap = null,
        DateTime? thoiDiemHienTai = null)
    {
        BangCap = ChuanHoaChuoiTuyChon(bangCap, 120, "Thông tin bằng cấp");
        SoBangCap = ChuanHoaChuoiTuyChon(soBangCap, 60, "Số hiệu bằng cấp/chứng chỉ");
        NoiCapBangCap = ChuanHoaChuoiTuyChon(noiCapBangCap, 150, "Nơi cấp bằng cấp/chứng chỉ");
        NgayCapBangCap = ChuanHoaNgayCapBangCap(ngayCapBangCap);
        DuongDanAnhBangCap = ChuanHoaChuoiTuyChon(duongDanAnhBangCap, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void CapNhatAnhBangCap(string? duongDanAnhBangCap, DateTime? thoiDiemHienTai = null)
    {
        DuongDanAnhBangCap = ChuanHoaChuoiTuyChon(duongDanAnhBangCap, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
        DanhDauCapNhat(thoiDiemHienTai);
    }

    private static string? ChuanHoaChuoiTuyChon(string? giaTri, int doDaiToiDa, string nhanTruong)
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            return null;
        }

        string chuoiDaCat = giaTri.Trim();
        if (chuoiDaCat.Length > doDaiToiDa)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"{nhanTruong} không được vượt quá {doDaiToiDa} ký tự.");
        }

        return chuoiDaCat;
    }

    private static DateTime? ChuanHoaNgayCapBangCap(DateTime? ngay)
    {
        if (!ngay.HasValue)
        {
            return null;
        }

        DateTime ngayChuanHoa = ngay.Value.Date;
        if (ngayChuanHoa > DateTime.Today)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày cấp bằng cấp/chứng chỉ không được lớn hơn ngày hiện tại.");
        }

        return ngayChuanHoa;
    }

    /// <summary>
    /// Xác thực mật khẩu đầu vào so với chuỗi hash lưu trong thực thể.
    /// </summary>
    public bool XacThucMatKhau(string matKhauThuan, IBoBamMatKhau boBamMatKhau)
    {
        ArgumentNullException.ThrowIfNull(boBamMatKhau);

        if (string.IsNullOrEmpty(matKhauThuan))
        {
            return false;
        }

        return boBamMatKhau.XacThucMatKhau(matKhauThuan, MatKhauBam);
    }

    /// <summary>
    /// Kiểm tra điều kiện tài khoản đang hoạt động trước khi cho phép đăng nhập hoặc thao tác.
    /// </summary>
    public void DamBaoTaiKhoanHoatDong()
    {
        if (!DangHoatDong)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Tài khoản '{TenDangNhap}' đã bị khóa và không thể sử dụng.");
        }
    }

    /// <summary>
    /// Đổi mật khẩu của người dùng sau khi xác thực mật khẩu hiện tại.
    /// </summary>
    public void DoiMatKhau(
        string matKhauHienTai,
        string matKhauMoi,
        IBoBamMatKhau boBamMatKhau,
        DateTime? thoiDiemHienTai = null)
    {
        ArgumentNullException.ThrowIfNull(boBamMatKhau);
        DamBaoTaiKhoanHoatDong();

        if (!XacThucMatKhau(matKhauHienTai, boBamMatKhau))
        {
            throw new NgoaiLeQuyTacNghiepVu("Mật khẩu hiện tại không chính xác.");
        }

        KiemTraMatKhauThuan(matKhauMoi);

        if (string.Equals(matKhauHienTai, matKhauMoi, StringComparison.Ordinal))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        MatKhauBam = KiemTraMatKhauBam(boBamMatKhau.BamMatKhau(matKhauMoi));
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Đặt lại mật khẩu do Quản trị viên thực hiện.
    /// </summary>
    public void DatLaiMatKhau(string matKhauMoi, IBoBamMatKhau boBamMatKhau, DateTime? thoiDiemHienTai = null)
    {
        ArgumentNullException.ThrowIfNull(boBamMatKhau);
        KiemTraMatKhauThuan(matKhauMoi);

        MatKhauBam = KiemTraMatKhauBam(boBamMatKhau.BamMatKhau(matKhauMoi));
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Khóa tài khoản người dùng (State Guard ngăn khóa lặp).
    /// </summary>
    public void KhoaTaiKhoan(DateTime? thoiDiemHienTai = null)
    {
        if (!DangHoatDong)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                "DaKhoa",
                "DaKhoa",
                $"Tài khoản '{TenDangNhap}' đã bị khóa trước đó.");
        }

        VoHieuHoa(thoiDiemHienTai);
    }

    /// <summary>
    /// Mở khóa tài khoản người dùng (State Guard ngăn mở khóa lặp).
    /// </summary>
    public void MoKhoaTaiKhoan(DateTime? thoiDiemHienTai = null)
    {
        if (DangHoatDong)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                "HoatDong",
                "HoatDong",
                $"Tài khoản '{TenDangNhap}' đang ở trạng thái hoạt động.");
        }

        KichHoat(thoiDiemHienTai);
    }

    /// <summary>
    /// Thay đổi vai trò RBAC của người dùng.
    /// </summary>
    public void DoiVaiTro(VaiTroNguoiDung vaiTroMoi, DateTime? thoiDiemHienTai = null)
    {
        VaiTro = KiemTraVaiTroHopLe(vaiTroMoi);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Kiểm tra người dùng có sở hữu đúng vai trò chỉ định hay không.
    /// </summary>
    public bool CoVaiTro(VaiTroNguoiDung vaiTro)
    {
        return VaiTro == vaiTro;
    }

    /// <summary>
    /// Kiểm tra người dùng có thuộc một trong các vai trò được phép hay không.
    /// </summary>
    public bool CoBatKyVaiTroNao(params VaiTroNguoiDung[] cacVaiTro)
    {
        return cacVaiTro is not null && cacVaiTro.Contains(VaiTro);
    }

    public override string LayHoSoHienThi()
    {
        var trangThai = DangHoatDong ? "Hoạt động" : "Đã khóa";
        return $"[Người dùng] {MaNguoiDung} - {HoTen} ({TenDangNhap} | {VaiTro} | {trangThai})";
    }

    public override string LayTomTatLienHe()
    {
        return $"{base.LayTomTatLienHe()} | Tài khoản: {TenDangNhap} | Vai trò: {VaiTro}";
    }

    private static string KiemTraTenDangNhap(string tenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên đăng nhập không được để trống.");
        }

        var chuoiDaCat = tenDangNhap.Trim();
        if (chuoiDaCat.Length < DoDaiTenDangNhapToiThieu || chuoiDaCat.Length > DoDaiTenDangNhapToiDa || !MauTenDangNhap.IsMatch(chuoiDaCat))
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Tên đăng nhập '{chuoiDaCat}' không hợp lệ (3–50 ký tự gồm chữ, số, '.', '_', '-').");
        }

        return chuoiDaCat;
    }

    private static string KiemTraMatKhauBam(string matKhauBam)
    {
        if (string.IsNullOrWhiteSpace(matKhauBam))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Chuỗi băm mật khẩu không được để trống.");
        }

        var chuoiDaCat = matKhauBam.Trim();
        if (chuoiDaCat.Length > 256)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Chuỗi băm mật khẩu vượt quá độ dài tối đa 256 ký tự.");
        }

        return chuoiDaCat;
    }

    private static void KiemTraMatKhauThuan(string matKhauThuan)
    {
        if (string.IsNullOrWhiteSpace(matKhauThuan) || matKhauThuan.Length < DoDaiMatKhauToiThieu)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Mật khẩu phải có ít nhất {DoDaiMatKhauToiThieu} ký tự và không chỉ gồm khoảng trắng.");
        }
    }

    private static VaiTroNguoiDung KiemTraVaiTroHopLe(VaiTroNguoiDung vaiTro)
    {
        if (!Enum.IsDefined(typeof(VaiTroNguoiDung), vaiTro))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Vai trò người dùng '{vaiTro}' không hợp lệ.");
        }

        return vaiTro;
    }
}
