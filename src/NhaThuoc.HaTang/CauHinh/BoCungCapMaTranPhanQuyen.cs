using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.HaTang.CauHinh;

/// <summary>
/// Cung cấp snapshot ma trận phân quyền RBAC đang hiệu lực (thread-safe).
/// </summary>
public sealed class BoCungCapMaTranPhanQuyen : ICungCapMaTranPhanQuyen
{
    private readonly object _dongBo = new();
    private IReadOnlyList<MucMaTranPhanQuyen> _cacMuc;
    private Dictionary<string, MucMaTranPhanQuyen> _theoMa;
    private DateTime? _capNhatLanCuoiLuc;
    private string? _tenNguoiCapNhatCuoi;

    public BoCungCapMaTranPhanQuyen(
        IReadOnlyList<MucMaTranPhanQuyen> cacMucBanDau,
        DateTime? capNhatLanCuoiLuc = null,
        string? tenNguoiCapNhatCuoi = null)
    {
        ArgumentNullException.ThrowIfNull(cacMucBanDau);
        _cacMuc = cacMucBanDau;
        _theoMa = cacMucBanDau.ToDictionary(muc => muc.MaChucNang, StringComparer.OrdinalIgnoreCase);
        _capNhatLanCuoiLuc = capNhatLanCuoiLuc;
        _tenNguoiCapNhatCuoi = tenNguoiCapNhatCuoi;
    }

    public IReadOnlyList<MucMaTranPhanQuyen> HienTai
    {
        get
        {
            lock (_dongBo)
            {
                return _cacMuc;
            }
        }
    }

    public DateTime? CapNhatLanCuoiLuc
    {
        get
        {
            lock (_dongBo)
            {
                return _capNhatLanCuoiLuc;
            }
        }
    }

    public string? TenNguoiCapNhatCuoi
    {
        get
        {
            lock (_dongBo)
            {
                return _tenNguoiCapNhatCuoi;
            }
        }
    }

    public bool VaiTroDuocPhep(string maChucNang, VaiTroNguoiDung vaiTro)
    {
        if (string.IsNullOrWhiteSpace(maChucNang))
        {
            return false;
        }

        lock (_dongBo)
        {
            return _theoMa.TryGetValue(maChucNang, out MucMaTranPhanQuyen? muc) && muc.VaiTroDuocPhep(vaiTro);
        }
    }

    public IReadOnlyList<VaiTroNguoiDung> LayCacVaiTroDuocPhep(string maChucNang)
    {
        if (string.IsNullOrWhiteSpace(maChucNang))
        {
            return Array.Empty<VaiTroNguoiDung>();
        }

        lock (_dongBo)
        {
            return _theoMa.TryGetValue(maChucNang, out MucMaTranPhanQuyen? muc)
                ? muc.LayCacVaiTroDuocPhep()
                : Array.Empty<VaiTroNguoiDung>();
        }
    }

    public void CapNhat(IReadOnlyList<MucMaTranPhanQuyen> cacMuc, DateTime? ngayCapNhat, string? tenNguoiCapNhat)
    {
        ArgumentNullException.ThrowIfNull(cacMuc);
        Dictionary<string, MucMaTranPhanQuyen> banDoMoi = cacMuc.ToDictionary(muc => muc.MaChucNang, StringComparer.OrdinalIgnoreCase);

        lock (_dongBo)
        {
            _cacMuc = cacMuc;
            _theoMa = banDoMoi;
            _capNhatLanCuoiLuc = ngayCapNhat;
            _tenNguoiCapNhatCuoi = tenNguoiCapNhat;
        }
    }

    public static IReadOnlyList<MucMaTranPhanQuyen> TaoDanhSachBanDau(
        IReadOnlyList<MucMaTranPhanQuyen> cacMucMacDinh,
        IReadOnlyList<MucMaTranPhanQuyen> cacMucCsdl)
    {
        if (cacMucCsdl is null || cacMucCsdl.Count == 0)
        {
            return cacMucMacDinh;
        }

        Dictionary<string, MucMaTranPhanQuyen> banDoCsdl = cacMucCsdl.ToDictionary(muc => muc.MaChucNang, StringComparer.OrdinalIgnoreCase);
        var danhSachGop = new List<MucMaTranPhanQuyen>(cacMucMacDinh.Count);

        foreach (MucMaTranPhanQuyen macDinh in cacMucMacDinh)
        {
            if (banDoCsdl.TryGetValue(macDinh.MaChucNang, out MucMaTranPhanQuyen? daLuu))
            {
                string? quyenQuanTri = macDinh.KhoaQuanTriVien && string.IsNullOrWhiteSpace(daLuu.QuyenQuanTriVien)
                    ? macDinh.QuyenQuanTriVien
                    : daLuu.QuyenQuanTriVien;

                danhSachGop.Add(macDinh with
                {
                    QuyenQuanTriVien = quyenQuanTri,
                    QuyenThuKho = daLuu.QuyenThuKho,
                    QuyenDuocSi = daLuu.QuyenDuocSi
                });
            }
            else
            {
                danhSachGop.Add(macDinh);
            }
        }

        return danhSachGop.AsReadOnly();
    }
}
