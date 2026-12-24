using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.BaoMat;

/// <summary>
/// Cài đặt an toàn đa luồng cho ngữ cảnh phiên người dùng đang đăng nhập (dùng chung TV1 ↔ TV2).
/// </summary>
public sealed class NguCanhNguoiDungHienTai : INguoiDungHienTai
{
    private readonly object _khoaDongBo = new();

    private int? _idNguoiDung;
    private string? _tenDangNhap;
    private string? _hoTen;
    private VaiTroNguoiDung? _vaiTro;

    public int? IdNguoiDung
    {
        get
        {
            lock (_khoaDongBo)
            {
                return _idNguoiDung;
            }
        }
    }

    public string? TenDangNhap
    {
        get
        {
            lock (_khoaDongBo)
            {
                return _tenDangNhap;
            }
        }
    }

    public string? HoTen
    {
        get
        {
            lock (_khoaDongBo)
            {
                return _hoTen;
            }
        }
    }

    public VaiTroNguoiDung? VaiTro
    {
        get
        {
            lock (_khoaDongBo)
            {
                return _vaiTro;
            }
        }
    }

    public bool DaDangNhap
    {
        get
        {
            lock (_khoaDongBo)
            {
                return _idNguoiDung is > 0 && _vaiTro.HasValue;
            }
        }
    }

    public void DatNguoiDungHienTai(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro)
    {
        if (idNguoiDung <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã người dùng trong phiên đăng nhập phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(tenDangNhap))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên đăng nhập không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(hoTen))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Họ tên người dùng không được để trống.");
        }

        if (!Enum.IsDefined(typeof(VaiTroNguoiDung), vaiTro))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Vai trò '{vaiTro}' không hợp lệ.");
        }

        lock (_khoaDongBo)
        {
            _idNguoiDung = idNguoiDung;
            _tenDangNhap = tenDangNhap.Trim();
            _hoTen = hoTen.Trim();
            _vaiTro = vaiTro;
        }
    }

    public void XoaPhien()
    {
        lock (_khoaDongBo)
        {
            _idNguoiDung = null;
            _tenDangNhap = null;
            _hoTen = null;
            _vaiTro = null;
        }
    }
}
