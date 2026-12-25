using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.HaTang.CauHinh;

/// <summary>
/// Quản lý và cập nhật ma trận phân quyền RBAC theo vai trò.
/// Chỉ Quản trị viên mới có quyền sửa đổi hoặc khôi phục mặc định ma trận phân quyền.
/// </summary>
public sealed class DichVuMaTranPhanQuyen
{
    public static readonly IReadOnlyList<MucMaTranPhanQuyen> DanhSachMacDinh =
    [
        // 1. Quản trị Hệ thống
        new("users", "Quản trị Hệ thống", "Quản lý Tài khoản (/users)", "/users", "Toàn quyền", null, null, KhoaQuanTriVien: true),
        new("permissions", "Quản trị Hệ thống", "Phân quyền (/permissions)", "/permissions", "Toàn quyền", null, null, KhoaQuanTriVien: true),
        new("profile", "Quản trị Hệ thống", "Đổi mật khẩu (/change-password)", "/change-password", "Toàn quyền", "Toàn quyền", "Toàn quyền"),

        // 2. Quản lý Danh mục
        new("drugs", "Quản lý Danh mục", "Quản lý Danh mục Thuốc (/drugs)", "/drugs", "Toàn quyền", "Toàn quyền", "Xem"),
        new("suppliers", "Quản lý Danh mục", "Quản lý Nhà cung cấp (/suppliers)", "/suppliers", "Toàn quyền", "Toàn quyền", null),
        new("customers", "Quản lý Danh mục", "Quản lý Khách hàng (/customers)", "/customers", "Toàn quyền", "Xem", "Toàn quyền"),
        new("promotions", "Quản lý Danh mục", "Quản lý Khuyến mãi (/promotions)", "/promotions", "Toàn quyền", "Xem", "Xem"),

        // 3. Quản lý Kho thuốc
        new("imports", "Quản lý Kho thuốc", "Quản lý Nhập kho (/imports)", "/imports", "Toàn quyền", "Toàn quyền", null),
        new("batches", "Quản lý Kho thuốc", "Quản lý Lô thuốc (/batches)", "/batches", "Toàn quyền", "Toàn quyền", "Xem"),
        new("disposals", "Quản lý Kho thuốc", "Kiểm kê & Xuất hủy (/disposals)", "/disposals", "Toàn quyền", "Toàn quyền", null),
        new("debt-payments", "Quản lý Kho thuốc", "Thanh toán Công nợ NCC (/debt-payments)", "/debt-payments", "Toàn quyền", "Toàn quyền", null),

        // 4. Quản lý Bán thuốc
        new("pos", "Quản lý Bán thuốc", "Bán thuốc (/pos)", "/pos", "Toàn quyền", null, "Toàn quyền"),
        new("invoices", "Quản lý Bán thuốc", "Quản lý Hóa đơn (/invoices)", "/invoices", "Toàn quyền", null, "Toàn quyền"),
        new("returns", "Quản lý Bán thuốc", "Trả hàng (/returns)", "/returns", "Toàn quyền", null, "Toàn quyền"),

        // 5. Báo cáo Kho (BC01–BC02)
        new("reports-inventory", "Báo cáo Kho", "Báo cáo Tồn kho (/reports/inventory)", "/reports/inventory", "Toàn quyền", "Toàn quyền", null),
        new("reports-procurement", "Báo cáo Kho", "Báo cáo Nhập hàng (/reports/procurement)", "/reports/procurement", "Toàn quyền", "Toàn quyền", null),

        // 6. Báo cáo Doanh Thu (BC03–BC05)
        new("reports-revenue", "Báo cáo Doanh Thu", "Báo cáo Doanh thu (/reports/revenue)", "/reports/revenue", "Toàn quyền", null, "Xem"),
        new("reports-prescriptions", "Báo cáo Doanh Thu", "Báo cáo Đơn thuốc (/reports/prescriptions)", "/reports/prescriptions", "Toàn quyền", null, "Xem"),
        new("reports-profit", "Báo cáo Doanh Thu", "Báo cáo Lợi nhuận (/reports/profit)", "/reports/profit", "Toàn quyền", null, null),
    ];

    private readonly IKhoMaTranPhanQuyen _kho;
    private readonly ICungCapMaTranPhanQuyen _boCungCap;
    private readonly INguoiDungHienTai _nguCanhNguoiDung;

    public DichVuMaTranPhanQuyen(
        IKhoMaTranPhanQuyen kho,
        ICungCapMaTranPhanQuyen boCungCap,
        INguoiDungHienTai nguCanhNguoiDung)
    {
        ArgumentNullException.ThrowIfNull(kho);
        ArgumentNullException.ThrowIfNull(boCungCap);
        ArgumentNullException.ThrowIfNull(nguCanhNguoiDung);

        _kho = kho;
        _boCungCap = boCungCap;
        _nguCanhNguoiDung = nguCanhNguoiDung;
    }

    public BanChupMaTranPhanQuyenDto LayMaTran()
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguCanhNguoiDung);
        return new BanChupMaTranPhanQuyenDto(
            CacMuc: _boCungCap.HienTai,
            CapNhatLanCuoiLuc: _boCungCap.CapNhatLanCuoiLuc,
            TenNguoiCapNhatCuoi: _boCungCap.TenNguoiCapNhatCuoi);
    }

    public BanChupMaTranPhanQuyenDto CapNhatMaTran(YeuCauCapNhatMaTranPhanQuyen yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguCanhNguoiDung, VaiTroNguoiDung.QuanTriVien);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguCanhNguoiDung);

        if (yeuCau is null || yeuCau.CacMuc is null || yeuCau.CacMuc.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Danh sách cập nhật ma trận phân quyền không được để trống.");
        }

        Dictionary<string, MucMaTranPhanQuyen> banDoHienTai = _boCungCap.HienTai
            .ToDictionary(muc => muc.MaChucNang, StringComparer.OrdinalIgnoreCase);

        Dictionary<string, CapNhatMucMaTranPhanQuyen> banDoCapNhat = new(StringComparer.OrdinalIgnoreCase);
        foreach (CapNhatMucMaTranPhanQuyen mucCapNhat in yeuCau.CacMuc)
        {
            if (string.IsNullOrWhiteSpace(mucCapNhat.MaChucNang))
            {
                throw new NgoaiLeDuLieuKhongHopLe("MaChucNang trong ma trận phân quyền không được để trống.");
            }

            if (!banDoHienTai.ContainsKey(mucCapNhat.MaChucNang.Trim()))
            {
                throw new NgoaiLeDuLieuKhongHopLe($"Chức năng phân quyền '{mucCapNhat.MaChucNang}' không tồn tại.");
            }

            banDoCapNhat[mucCapNhat.MaChucNang.Trim()] = mucCapNhat;
        }

        var danhSachMoi = new List<MucMaTranPhanQuyen>(DanhSachMacDinh.Count);
        foreach (MucMaTranPhanQuyen macDinh in DanhSachMacDinh)
        {
            MucMaTranPhanQuyen hienTai = banDoHienTai.TryGetValue(macDinh.MaChucNang, out MucMaTranPhanQuyen? timThay) ? timThay : macDinh;

            if (banDoCapNhat.TryGetValue(macDinh.MaChucNang, out CapNhatMucMaTranPhanQuyen? capNhat))
            {
                string? quyenQuanTri = ChuanHoaQuyen(capNhat.QuyenQuanTriVien);
                string? quyenThuKho = ChuanHoaQuyen(capNhat.QuyenThuKho);
                string? quyenDuocSi = ChuanHoaQuyen(capNhat.QuyenDuocSi);

                if (macDinh.KhoaQuanTriVien && !string.Equals(quyenQuanTri, "Toàn quyền", StringComparison.Ordinal))
                {
                    throw new NgoaiLeDuLieuKhongHopLe(
                        $"Không thể thu hồi hoặc hạ quyền Quản trị viên (Admin) đối với chức năng '{macDinh.TenChucNang}'. Bắt buộc giữ 'Toàn quyền'.");
                }

                danhSachMoi.Add(macDinh with
                {
                    QuyenQuanTriVien = quyenQuanTri,
                    QuyenThuKho = quyenThuKho,
                    QuyenDuocSi = quyenDuocSi
                });
            }
            else
            {
                danhSachMoi.Add(hienTai);
            }
        }

        DateTime thoiDiemHienTai = DateTime.Now;
        IReadOnlyList<MucMaTranPhanQuyen> danhSachChiDoc = danhSachMoi.AsReadOnly();
        _kho.LuuTatCa(danhSachChiDoc, idNguoiThucHien, thoiDiemHienTai);
        _boCungCap.CapNhat(danhSachChiDoc, thoiDiemHienTai, _nguCanhNguoiDung.HoTen ?? _nguCanhNguoiDung.TenDangNhap);

        return new BanChupMaTranPhanQuyenDto(
            CacMuc: _boCungCap.HienTai,
            CapNhatLanCuoiLuc: _boCungCap.CapNhatLanCuoiLuc,
            TenNguoiCapNhatCuoi: _boCungCap.TenNguoiCapNhatCuoi);
    }

    public BanChupMaTranPhanQuyenDto KhoiPhucMacDinh()
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguCanhNguoiDung, VaiTroNguoiDung.QuanTriVien);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguCanhNguoiDung);

        DateTime thoiDiemHienTai = DateTime.Now;
        _kho.LuuTatCa(DanhSachMacDinh, idNguoiThucHien, thoiDiemHienTai);
        _boCungCap.CapNhat(DanhSachMacDinh, thoiDiemHienTai, _nguCanhNguoiDung.HoTen ?? _nguCanhNguoiDung.TenDangNhap);

        return new BanChupMaTranPhanQuyenDto(
            CacMuc: _boCungCap.HienTai,
            CapNhatLanCuoiLuc: _boCungCap.CapNhatLanCuoiLuc,
            TenNguoiCapNhatCuoi: _boCungCap.TenNguoiCapNhatCuoi);
    }

    private static string? ChuanHoaQuyen(string? giaTri)
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            return null;
        }

        string daCat = giaTri.Trim();
        if (string.Equals(daCat, "Xem", StringComparison.OrdinalIgnoreCase))
        {
            return "Xem";
        }

        if (string.Equals(daCat, "Toàn quyền", StringComparison.OrdinalIgnoreCase))
        {
            return "Toàn quyền";
        }

        throw new NgoaiLeDuLieuKhongHopLe(
            $"Giá trị quyền '{daCat}' không hợp lệ. Chỉ chấp nhận: để trống (không cấp quyền), 'Xem' hoặc 'Toàn quyền'.");
    }
}
