using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Cầu nối GoF Strategy cho các Chương trình Khuyến mãi động từ Danh mục dbo.KhuyenMai (BFD 2.4 &amp; 4.2, BR14).
/// Song song với 4 Concrete Strategy OCP hiện có (KhongGiamGia, HangThanhVien, DonLon, ...)
/// mà không làm ảnh hưởng điểm diễn tập Live OCP.
/// </summary>
public sealed class GiamGiaKhuyenMaiStrategy : IChienLuocGiamGiaStrategy
{
    public const string TienToMa = "KM:";

    public KhuyenMai KhuyenMai { get; }

    public GiamGiaKhuyenMaiStrategy(KhuyenMai khuyenMai)
    {
        ArgumentNullException.ThrowIfNull(khuyenMai);
        KhuyenMai = khuyenMai;
    }

    public string Ma => $"{TienToMa}{KhuyenMai.MaKhuyenMai}";

    public string TenHienThi =>
        $"[CTKM] {KhuyenMai.MaKhuyenMai} — {KhuyenMai.TenChuongTrinh} ({KhuyenMai.LayTomTatGiamGia()})";

    public bool CanChiTietThuoc => true;

    public KhuyenMai? KhuyenMaiLienKet => KhuyenMai;

    public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);
        if (!KhuyenMai.ConLuotSuDung() || !KhuyenMai.DuDieuKienChoKhachHang(khachHang))
        {
            return 0m;
        }

        if (KhuyenMai.PhamViApDung == PhamViApDungKhuyenMai.TheoThuoc && hoaDon.ChiTiet.Count == 0)
        {
            return 0m;
        }

        return KhuyenMai.TinhSoTienGiam(hoaDon.NgayLap, hoaDon.TamTinh);
    }

    public decimal TinhGiamGiaChoThuoc(
        HoaDon hoaDon,
        KhachHang? khachHang,
        IReadOnlyDictionary<int, ThongTinTomTatThuocDto> banDoThuoc)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);
        ArgumentNullException.ThrowIfNull(banDoThuoc);

        if (!KhuyenMai.ConLuotSuDung() || !KhuyenMai.DuDieuKienChoKhachHang(khachHang))
        {
            return 0m;
        }

        if (KhuyenMai.PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon)
        {
            return KhuyenMai.TinhSoTienGiam(hoaDon.NgayLap, hoaDon.TamTinh);
        }

        if (hoaDon.ChiTiet.Count == 0)
        {
            return 0m;
        }

        var danhSachHang = new List<(ThongTinTomTatThuocDto Thuoc, decimal ThanhTien)>(hoaDon.ChiTiet.Count);
        foreach (ChiTietHoaDon dong in hoaDon.ChiTiet)
        {
            if (banDoThuoc.TryGetValue(dong.IdThuoc, out ThongTinTomTatThuocDto? thuoc))
            {
                danhSachHang.Add((thuoc, dong.ThanhTien));
            }
        }

        return KhuyenMai.TinhSoTienGiamChoDanhSachHang(
            hoaDon.NgayLap,
            danhSachHang,
            khachHang,
            tamTinhKiemTraDieuKien: hoaDon.TamTinh);
    }

    public static string TachMaKhuyenMai(string maChienLuoc)
    {
        string daCat = maChienLuoc.Trim();
        return daCat.StartsWith(TienToMa, StringComparison.OrdinalIgnoreCase)
            ? daCat[TienToMa.Length..].Trim()
            : daCat;
    }
}
