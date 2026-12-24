using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Một dòng trong ma trận phân quyền RBAC theo từng chức năng/màn hình.
/// Giá trị null nghĩa là vai trò không có quyền truy cập chức năng đó.
/// </summary>
public sealed record MucMaTranPhanQuyen(
    string MaChucNang,
    string TenNhom,
    string TenChucNang,
    string? DuongDan,
    string? QuyenQuanTriVien,
    string? QuyenThuKho,
    string? QuyenDuocSi,
    bool KhoaQuanTriVien = false)
{
    public string? LayQuyenChoVaiTro(VaiTroNguoiDung vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.QuanTriVien => QuyenQuanTriVien,
        VaiTroNguoiDung.ThuKho => QuyenThuKho,
        VaiTroNguoiDung.DuocSi => QuyenDuocSi,
        _ => null
    };

    public bool VaiTroDuocPhep(VaiTroNguoiDung vaiTro) => !string.IsNullOrWhiteSpace(LayQuyenChoVaiTro(vaiTro));

    public IReadOnlyList<VaiTroNguoiDung> LayCacVaiTroDuocPhep()
    {
        var cacVaiTro = new List<VaiTroNguoiDung>(3);
        if (!string.IsNullOrWhiteSpace(QuyenQuanTriVien)) cacVaiTro.Add(VaiTroNguoiDung.QuanTriVien);
        if (!string.IsNullOrWhiteSpace(QuyenThuKho)) cacVaiTro.Add(VaiTroNguoiDung.ThuKho);
        if (!string.IsNullOrWhiteSpace(QuyenDuocSi)) cacVaiTro.Add(VaiTroNguoiDung.DuocSi);
        return cacVaiTro;
    }
}

public sealed record CapNhatMucMaTranPhanQuyen(
    string MaChucNang,
    string? QuyenQuanTriVien,
    string? QuyenThuKho,
    string? QuyenDuocSi);

public sealed record YeuCauCapNhatMaTranPhanQuyen(
    IReadOnlyList<CapNhatMucMaTranPhanQuyen> CacMuc);

public sealed record BanChupMaTranPhanQuyenDto(
    IReadOnlyList<MucMaTranPhanQuyen> CacMuc,
    DateTime? CapNhatLanCuoiLuc,
    string? TenNguoiCapNhatCuoi);

/// <summary>
/// Kho lưu trữ ma trận phân quyền RBAC trong cơ sở dữ liệu (dbo.MaTranPhanQuyen).
/// </summary>
public interface IKhoMaTranPhanQuyen
{
    IReadOnlyList<MucMaTranPhanQuyen> LayTatCa(out DateTime? capNhatLanCuoiLuc, out string? tenNguoiCapNhatCuoi);

    void LuuTatCa(
        IReadOnlyList<MucMaTranPhanQuyen> cacMuc,
        int idNguoiCapNhat,
        DateTime ngayCapNhat);
}

/// <summary>
/// Cung cấp snapshot ma trận phân quyền RBAC đang hiệu lực trong bộ nhớ.
/// </summary>
public interface ICungCapMaTranPhanQuyen
{
    IReadOnlyList<MucMaTranPhanQuyen> HienTai { get; }

    DateTime? CapNhatLanCuoiLuc { get; }

    string? TenNguoiCapNhatCuoi { get; }

    bool VaiTroDuocPhep(string maChucNang, VaiTroNguoiDung vaiTro);

    IReadOnlyList<VaiTroNguoiDung> LayCacVaiTroDuocPhep(string maChucNang);

    void CapNhat(IReadOnlyList<MucMaTranPhanQuyen> cacMuc, DateTime? ngayCapNhat, string? tenNguoiCapNhat);
}
