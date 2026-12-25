using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.BaoMat;

/// <summary>
/// Cổng kiểm tra phân quyền RBAC bắt buộc tại đầu mỗi phương thức Service.
/// </summary>
public static class KiemTraVaiTro
{
    private static readonly AsyncLocal<IReadOnlySet<VaiTroNguoiDung>?> CacVaiTroChucNangDong = new();

    /// <summary>
    /// Mở phạm vi kiểm tra phân quyền động theo ma trận RBAC cho luồng xử lý hiện tại.
    /// Khi giải phóng (Dispose), phạm vi trở về kiểm tra tĩnh mặc định.
    /// </summary>
    public static IDisposable BatDauPhamViChucNangDong(IEnumerable<VaiTroNguoiDung> cacVaiTroDuocPhep)
    {
        ArgumentNullException.ThrowIfNull(cacVaiTroDuocPhep);
        IReadOnlySet<VaiTroNguoiDung>? truocDo = CacVaiTroChucNangDong.Value;
        CacVaiTroChucNangDong.Value = new HashSet<VaiTroNguoiDung>(cacVaiTroDuocPhep);
        return new TayCamPhamViDong(truocDo);
    }

    public static void YeuCauDaDangNhap(INguoiDungHienTai nguCanh)
    {
        ArgumentNullException.ThrowIfNull(nguCanh);

        if (!nguCanh.DaDangNhap
            || nguCanh.IdNguoiDung is null or <= 0
            || nguCanh.VaiTro is null
            || !Enum.IsDefined(typeof(VaiTroNguoiDung), nguCanh.VaiTro.Value))
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                Array.Empty<VaiTroNguoiDung>(),
                null,
                "Phiên làm việc chưa đăng nhập. Vui lòng đăng nhập trước khi thao tác.");
        }
    }

    public static void YeuCauVaiTro(INguoiDungHienTai nguCanh, params VaiTroNguoiDung[] cacVaiTroDuocPhep)
    {
        YeuCauDaDangNhap(nguCanh);

        if (cacVaiTroDuocPhep is null || cacVaiTroDuocPhep.Length == 0)
        {
            throw new ArgumentException("Phải chỉ định ít nhất một vai trò hợp lệ.", nameof(cacVaiTroDuocPhep));
        }

        // Khong bao gio cho phep pham vi RBAC dong nang quyen mot chot bao ve chi danh cho QuanTriVien.
        bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
        IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
        bool duocPhep = chiQuanTriVien
            ? nguCanh.VaiTro!.Value == VaiTroNguoiDung.QuanTriVien
            : (vaiTroDong is not null
                ? vaiTroDong.Contains(nguCanh.VaiTro!.Value)
                : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro!.Value));

        if (!duocPhep)
        {
            VaiTroNguoiDung[] danhSachYeuCauHieuLuc = chiQuanTriVien || vaiTroDong is null
                ? cacVaiTroDuocPhep
                : vaiTroDong.ToArray();
            throw new NgoaiLeKhongCoQuyenTruyCap(danhSachYeuCauHieuLuc, nguCanh.VaiTro);
        }
    }

    /// <summary>
    /// Xác thực phiên đăng nhập hiện tại và trả về IdNguoiDung hợp lệ để gán IdNguoiLap/IdNguoiHuy.
    /// </summary>
    public static int YeuCauIdNguoiDungHienTai(INguoiDungHienTai nguCanh)
    {
        YeuCauDaDangNhap(nguCanh);
        return nguCanh.IdNguoiDung!.Value;
    }

    /// <summary>
    /// Kiểm tra nhanh ngữ cảnh hiện tại có thuộc một trong các vai trò cho phép hay không (không ném ngoại lệ).
    /// </summary>
    public static bool CoBatKyVaiTroNao(INguoiDungHienTai nguCanh, params VaiTroNguoiDung[] cacVaiTroDuocPhep)
    {
        if (nguCanh is null
            || !nguCanh.DaDangNhap
            || nguCanh.VaiTro is null
            || !Enum.IsDefined(typeof(VaiTroNguoiDung), nguCanh.VaiTro.Value)
            || cacVaiTroDuocPhep is null
            || cacVaiTroDuocPhep.Length == 0)
        {
            return false;
        }

        bool chiQuanTriVien = cacVaiTroDuocPhep.All(vaiTro => vaiTro == VaiTroNguoiDung.QuanTriVien);
        if (chiQuanTriVien)
        {
            return nguCanh.VaiTro.Value == VaiTroNguoiDung.QuanTriVien;
        }

        IReadOnlySet<VaiTroNguoiDung>? vaiTroDong = CacVaiTroChucNangDong.Value;
        return vaiTroDong is not null
            ? vaiTroDong.Contains(nguCanh.VaiTro.Value)
            : cacVaiTroDuocPhep.Contains(nguCanh.VaiTro.Value);
    }

    private sealed class TayCamPhamViDong : IDisposable
    {
        private readonly IReadOnlySet<VaiTroNguoiDung>? _truocDo;
        private bool _daGiaiPhong;

        public TayCamPhamViDong(IReadOnlySet<VaiTroNguoiDung>? truocDo)
        {
            _truocDo = truocDo;
        }

        public void Dispose()
        {
            if (_daGiaiPhong) return;
            _daGiaiPhong = true;
            CacVaiTroChucNangDong.Value = _truocDo;
        }
    }
}
