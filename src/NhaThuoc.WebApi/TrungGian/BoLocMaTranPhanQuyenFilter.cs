using Microsoft.AspNetCore.Mvc.Filters;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.WebApi.TrungGian;

/// <summary>
/// Đánh dấu Controller hoặc Action thuộc về một MaChucNang trong ma trận phân quyền RBAC động.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class ChucNangPhanQuyenAttribute : Attribute
{
    public ChucNangPhanQuyenAttribute(string maChucNang)
    {
        MaChucNang = maChucNang;
    }

    public string MaChucNang { get; }
    public bool ChiDoc { get; set; }
}

/// <summary>
/// Bộ lọc kiểm tra và áp dụng quyền truy cập động theo ma trận phân quyền RBAC hiện hành.
/// </summary>
public sealed class BoLocMaTranPhanQuyenFilter : IAsyncActionFilter
{
    private readonly ICungCapMaTranPhanQuyen _cungCapMaTranPhanQuyen;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public BoLocMaTranPhanQuyenFilter(
        ICungCapMaTranPhanQuyen cungCapMaTranPhanQuyen,
        INguoiDungHienTai nguoiDungHienTai)
    {
        _cungCapMaTranPhanQuyen = cungCapMaTranPhanQuyen;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext nguCanh, ActionExecutionDelegate tiepTheo)
    {
        ChucNangPhanQuyenAttribute? thuocTinhChucNang = nguCanh.ActionDescriptor.EndpointMetadata
            .OfType<ChucNangPhanQuyenAttribute>()
            .LastOrDefault();

        if (thuocTinhChucNang is null || string.IsNullOrWhiteSpace(thuocTinhChucNang.MaChucNang))
        {
            await tiepTheo();
            return;
        }

        if (!_nguoiDungHienTai.DaDangNhap || _nguoiDungHienTai.VaiTro is null)
        {
            await tiepTheo();
            return;
        }

        IReadOnlyList<VaiTroNguoiDung> cacVaiTroDuocPhep = XacDinhVaiTroChoYeuCau(
            thuocTinhChucNang.MaChucNang,
            nguCanh.HttpContext.Request.Method,
            thuocTinhChucNang.ChiDoc);

        if (!cacVaiTroDuocPhep.Contains(_nguoiDungHienTai.VaiTro.Value))
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                cacVaiTroDuocPhep,
                _nguoiDungHienTai.VaiTro,
                $"Vai trò '{_nguoiDungHienTai.VaiTro.Value}' không có quyền thực hiện thao tác trên chức năng '{thuocTinhChucNang.MaChucNang}' theo ma trận phân quyền hiện tại.");
        }

        using (KiemTraVaiTro.BatDauPhamViChucNangDong(cacVaiTroDuocPhep))
        {
            await tiepTheo();
        }
    }

    private IReadOnlyList<VaiTroNguoiDung> XacDinhVaiTroChoYeuCau(string maChucNang, string phuongThucHttp, bool chiDoc)
    {
        if (chiDoc || !LaPhuongThucGhi(phuongThucHttp))
        {
            return _cungCapMaTranPhanQuyen.LayCacVaiTroDuocPhep(maChucNang);
        }

        MucMaTranPhanQuyen? muc = _cungCapMaTranPhanQuyen.HienTai
            .FirstOrDefault(mucMaTran => string.Equals(mucMaTran.MaChucNang, maChucNang, StringComparison.OrdinalIgnoreCase));

        if (muc is null)
        {
            return _cungCapMaTranPhanQuyen.LayCacVaiTroDuocPhep(maChucNang);
        }

        var cacVaiTroGhi = new List<VaiTroNguoiDung>(3);
        foreach (VaiTroNguoiDung vaiTro in new[] { VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho, VaiTroNguoiDung.DuocSi })
        {
            if (CoToanQuyen(muc.LayQuyenChoVaiTro(vaiTro)))
            {
                cacVaiTroGhi.Add(vaiTro);
            }
        }

        return cacVaiTroGhi;
    }

    private static bool LaPhuongThucGhi(string phuongThucHttp) =>
        HttpMethods.IsPost(phuongThucHttp) ||
        HttpMethods.IsPut(phuongThucHttp) ||
        HttpMethods.IsPatch(phuongThucHttp) ||
        HttpMethods.IsDelete(phuongThucHttp);

    private static bool CoToanQuyen(string? quyen) =>
        !string.IsNullOrWhiteSpace(quyen) &&
        string.Equals(quyen.Trim(), "Toàn quyền", StringComparison.OrdinalIgnoreCase);
}
