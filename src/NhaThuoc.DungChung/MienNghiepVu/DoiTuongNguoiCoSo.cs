using System.Net.Mail;
using System.Text.RegularExpressions;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Lớp cha trừu tượng cho các đối tượng con người/đối tác (NhaCungCap, KhachHang, NguoiDung).
/// Cây kế thừa LSP thứ hai trong Shared Kernel.
/// </summary>
public abstract class DoiTuongNguoiCoSo : ThucTheCoSo
{
    private static readonly Regex MauSoDienThoai = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

    public string MaDoiTuong { get; protected set; }
    public string HoTen { get; protected set; }
    public string? SoDienThoai { get; protected set; }
    public string? Email { get; protected set; }
    public string? DiaChi { get; protected set; }
    public bool DangHoatDong { get; protected set; }

    protected DoiTuongNguoiCoSo(
        string maDoiTuong,
        string hoTen,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        bool dangHoatDong = true,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (string.IsNullOrWhiteSpace(maDoiTuong))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã đối tượng không được để trống.");
        }

        MaDoiTuong = maDoiTuong.Trim();
        HoTen = KiemTraHoTen(hoTen);
        SoDienThoai = KiemTraSoDienThoai(soDienThoai);
        Email = KiemTraEmail(email);
        DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        DangHoatDong = dangHoatDong;
    }

    public void CapNhatThongTinLienHe(string hoTen, string? soDienThoai, string? email, string? diaChi, DateTime? thoiDiemHienTai = null)
    {
        HoTen = KiemTraHoTen(hoTen);
        SoDienThoai = KiemTraSoDienThoai(soDienThoai);
        Email = KiemTraEmail(email);
        DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void VoHieuHoa(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = false;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void KichHoat(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = true;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public abstract string LayHoSoHienThi();

    /// <summary>
    /// Trả về chuỗi tóm tắt thông tin liên hệ thống nhất cho mọi lớp con kế thừa DoiTuongNguoiCoSo (LSP #2).
    /// </summary>
    public virtual string LayTomTatLienHe()
    {
        var cacPhan = new List<string> { $"{HoTen} ({MaDoiTuong})" };

        if (!string.IsNullOrWhiteSpace(SoDienThoai))
        {
            cacPhan.Add($"SĐT: {SoDienThoai}");
        }

        if (!string.IsNullOrWhiteSpace(Email))
        {
            cacPhan.Add($"Email: {Email}");
        }

        if (!string.IsNullOrWhiteSpace(DiaChi))
        {
            cacPhan.Add($"Đ/c: {DiaChi}");
        }

        return string.Join(" | ", cacPhan);
    }

    private static string KiemTraHoTen(string hoTen)
    {
        if (string.IsNullOrWhiteSpace(hoTen))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Họ tên / tên đối tác không được để trống.");
        }

        return hoTen.Trim();
    }

    private static string? KiemTraSoDienThoai(string? soDienThoai)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            return null;
        }

        var chuoiDaCat = soDienThoai.Trim();
        var soChuSo = chuoiDaCat.Count(char.IsDigit);
        if (!MauSoDienThoai.IsMatch(chuoiDaCat) || soChuSo is < 8 or > 15)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Số điện thoại '{chuoiDaCat}' không hợp lệ (cần 8–15 chữ số).");
        }

        return chuoiDaCat;
    }

    private static string? KiemTraEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var chuoiDaCat = email.Trim();
        try
        {
            var diaChiMail = new MailAddress(chuoiDaCat);
            if (!string.Equals(diaChiMail.Address, chuoiDaCat, StringComparison.OrdinalIgnoreCase) || !chuoiDaCat.Contains('.'))
            {
                throw new NgoaiLeDuLieuKhongHopLe($"Địa chỉ email '{chuoiDaCat}' không hợp lệ.");
            }

            return chuoiDaCat;
        }
        catch (FormatException)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Địa chỉ email '{chuoiDaCat}' không hợp lệ.");
        }
    }
}
