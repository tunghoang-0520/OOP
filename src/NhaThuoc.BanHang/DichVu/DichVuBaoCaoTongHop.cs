using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Dịch vụ Báo cáo phân hệ Bán hàng (BC03, BC04) và Báo cáo Tổng hợp Lợi nhuận gộp liên phân hệ TV1 ↔ TV2 (BC05).
/// RBAC tầng Service: BC03/BC04 cho Admin &amp; DuocSi; BC05 CHỈ cho Admin.
/// </summary>
public sealed class DichVuBaoCaoTongHop
{
    private readonly IKhoBaoCaoTongHop _khoBaoCao;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuBaoCaoTongHop(
        IKhoBaoCaoTongHop khoBaoCao,
        INguoiDungHienTai nguoiDungHienTai)
    {
        ArgumentNullException.ThrowIfNull(khoBaoCao);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoBaoCao = khoBaoCao;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    /// <summary>
    /// BC03: Doanh thu theo kỳ và nhân viên (đã loại trừ đơn DaHuy/Nhap).
    /// </summary>
    public IReadOnlyList<DongBaoCaoDoanhThu> LayBaoCaoDoanhThu(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNguoiLap = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        KiemTraKhoangNgay(tuNgay, denNgay);

        return _khoBaoCao.LayBaoCaoDoanhThu(tuNgay, denNgay, idNguoiLap);
    }

    /// <summary>
    /// BC04: Báo cáo Đơn thuốc (thống kê hóa đơn &amp; thuốc kê đơn Rx / OTC đã bán).
    /// </summary>
    public KetQuaBaoCaoDonThuoc LayBaoCaoDonThuoc(
        DateTime tuNgay,
        DateTime denNgay,
        string? boLocRx = "RX",
        string? tuKhoa = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        KiemTraKhoangNgay(tuNgay, denNgay);

        string boLocChuanHoa = string.IsNullOrWhiteSpace(boLocRx)
            ? "RX"
            : boLocRx.Trim().ToUpperInvariant();

        if (boLocChuanHoa is not ("RX" or "OTC" or "ALL"))
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Bộ lọc loại đơn thuốc '{boLocRx}' không hợp lệ. Chỉ chấp nhận: RX, OTC hoặc ALL.");
        }

        return _khoBaoCao.LayBaoCaoDonThuoc(tuNgay, denNgay, boLocChuanHoa, tuKhoa);
    }

    /// <summary>
    /// BC05 (Liên phân hệ TV1 ↔ TV2): Báo cáo Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp — CHỈ Admin được xem.
    /// </summary>
    public TomTatLoiNhuanTongHopDto LayBaoCaoLoiNhuanGop(DateTime tuNgay, DateTime denNgay)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        KiemTraKhoangNgay(tuNgay, denNgay);

        return _khoBaoCao.LayBaoCaoLoiNhuanTongHop(tuNgay, denNgay);
    }

    public YeuCauXuatBaoCao TaoYeuCauXuatBc03(
        DateTime tuNgay,
        DateTime denNgay,
        IReadOnlyList<DongBaoCaoDoanhThu> cacDong)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        ArgumentNullException.ThrowIfNull(cacDong);

        var tieuDeCot = new[]
        {
            "Ngày", "Mã NV", "Nhân viên", "Số HĐ",
            "Tạm tính (VNĐ)", "Giảm giá (VNĐ)", "Tiền hoàn đổi trả (VNĐ)",
            "Doanh thu thuần sau đổi trả (VNĐ)", "Giá vốn COGS (VNĐ)", "Lợi nhuận gộp (VNĐ)"
        };

        var duLieuBang = cacDong.Select(dong => (IReadOnlyList<string>)new[]
        {
            dong.Ngay.ToString("dd/MM/yyyy"),
            dong.MaNguoiDung,
            dong.TenNhanVien,
            dong.SoHoaDon.ToString("#,##0"),
            dong.TongTamTinh.ToString("#,##0"),
            dong.TongGiamGia.ToString("#,##0"),
            dong.TongTienHoanDoiTra.ToString("#,##0"),
            dong.DoanhThuThuan.ToString("#,##0"),
            dong.TongGiaVon.ToString("#,##0"),
            dong.LoiNhuanGop.ToString("#,##0")
        }).ToList();

        var tongHop = new Dictionary<string, string>
        {
            ["Tổng số hóa đơn hoàn tất"] = cacDong.Sum(dong => dong.SoHoaDon).ToString("#,##0"),
            ["Tổng tiền hoàn đổi trả (BR15)"] = $"{cacDong.Sum(dong => dong.TongTienHoanDoiTra):#,##0} VNĐ",
            ["Tổng doanh thu thuần sau đổi trả"] = $"{cacDong.Sum(dong => dong.DoanhThuThuan):#,##0} VNĐ",
            ["Tổng giá vốn COGS"] = $"{cacDong.Sum(dong => dong.TongGiaVon):#,##0} VNĐ",
            ["Tổng lợi nhuận gộp"] = $"{cacDong.Sum(dong => dong.LoiNhuanGop):#,##0} VNĐ"
        };

        return new YeuCauXuatBaoCao(
            TieuDeBaoCao: "BÁO CÁO DOANH THU",
            PhuDe: $"Giai đoạn: {tuNgay:dd/MM/yyyy} – {denNgay:dd/MM/yyyy} (Loại trừ 100% đơn DaHuy)",
            ThoiDiemTao: DateTime.Now,
            NguoiTao: _nguoiDungHienTai.HoTen ?? _nguoiDungHienTai.TenDangNhap ?? "System",
            TieuDeCot: tieuDeCot,
            CacDong: duLieuBang,
            TongHopSoLieu: tongHop);
    }

    public YeuCauXuatBaoCao TaoYeuCauXuatBc04(KetQuaBaoCaoDonThuoc baoCao)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        ArgumentNullException.ThrowIfNull(baoCao);

        var tieuDeCot = new[]
        {
            "Ngày bán", "Mã HĐ", "Khách hàng", "Dược sĩ", "Mã thuốc",
            "Tên thuốc", "Hoạt chất", "Số lô", "Phân loại", "SL", "ĐVT",
            "Đơn giá (VNĐ)", "Thành tiền (VNĐ)"
        };

        var duLieuBang = baoCao.ChiTiet.Select(dong => (IReadOnlyList<string>)new[]
        {
            dong.NgayLap.ToString("dd/MM/yyyy HH:mm"),
            dong.MaHoaDon,
            dong.TenKhachHang,
            dong.TenNhanVien,
            dong.MaThuoc,
            dong.TenThuoc,
            dong.HoatChat,
            dong.SoLo,
            dong.LaThuocKeDon ? "Kê đơn (Rx)" : "Không kê đơn (OTC)",
            dong.SoLuong.ToString("#,##0"),
            dong.DonViTinh,
            dong.DonGiaBanLichSu.ToString("#,##0"),
            dong.ThanhTien.ToString("#,##0")
        }).ToList();

        var tongHop = new Dictionary<string, string>
        {
            ["Số HĐ có thuốc kê đơn (Rx) / Tổng HĐ"] = $"{baoCao.SoHoaDonKeDon:#,##0} / {baoCao.TongSoHoaDon:#,##0}",
            ["Tổng SL thuốc kê đơn (Rx) đã bán"] = $"{baoCao.TongSoLuongThuocKeDon:#,##0}",
            ["Doanh thu thuốc kê đơn (Rx)"] = $"{baoCao.DoanhThuThuocKeDon:#,##0} VNĐ",
            ["Doanh thu thuốc không kê đơn (OTC)"] = $"{baoCao.DoanhThuThuocOtc:#,##0} VNĐ",
            ["Tỷ trọng doanh thu Rx"] = $"{baoCao.TyTrongDoanhThuRxPhanTram:0.##}%"
        };

        string nhanBoLoc = baoCao.CheDoLoc switch
        {
            "RX" => "Chỉ thuốc kê đơn (Rx)",
            "OTC" => "Không kê đơn (OTC)",
            _ => "Tất cả Rx & OTC"
        };

        return new YeuCauXuatBaoCao(
            TieuDeBaoCao: "BÁO CÁO ĐƠN THUỐC",
            PhuDe: $"Giai đoạn: {baoCao.TuNgay:dd/MM/yyyy} – {baoCao.DenNgay:dd/MM/yyyy} | Bộ lọc: {nhanBoLoc}",
            ThoiDiemTao: DateTime.Now,
            NguoiTao: _nguoiDungHienTai.HoTen ?? _nguoiDungHienTai.TenDangNhap ?? "System",
            TieuDeCot: tieuDeCot,
            CacDong: duLieuBang,
            TongHopSoLieu: tongHop);
    }

    public YeuCauXuatBaoCao TaoYeuCauXuatBc05(TomTatLoiNhuanTongHopDto tomTat)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        ArgumentNullException.ThrowIfNull(tomTat);

        var tieuDeCot = new[]
        {
            "Mã thuốc", "Tên thuốc", "ĐVT",
            "SL Nhập", "Giá trị Nhập (VNĐ)", "SL Bán", "Tiền bán trước giảm (VNĐ)",
            "Giá vốn COGS (VNĐ)", "SL Xuất hủy", "Thiệt hại hủy (VNĐ)", "Tồn hiện tại"
        };

        var duLieuBang = tomTat.ChiTietThuoc.Select(dong => (IReadOnlyList<string>)new[]
        {
            dong.MaThuoc,
            dong.TenThuoc,
            dong.DonViTinh,
            dong.TongSoLuongNhap.ToString("#,##0"),
            dong.TongGiaTriNhap.ToString("#,##0"),
            dong.TongSoLuongBan.ToString("#,##0"),
            dong.TongDoanhSoGop.ToString("#,##0"),
            dong.TongGiaVonBan.ToString("#,##0"),
            dong.TongSoLuongXuatHuy.ToString("#,##0"),
            dong.TongThietHaiXuatHuy.ToString("#,##0"),
            dong.SoLuongTonHienTai.ToString("#,##0")
        }).ToList();

        var tongHop = new Dictionary<string, string>
        {
            ["Số hóa đơn hoàn tất / Đã hủy"] = $"{tomTat.SoHoaDonHoanTat:#,##0} / {tomTat.SoHoaDonDaHuy:#,##0}",
            ["Tổng giá trị nhập kho (TV1)"] = $"{tomTat.TongGiaTriNhap:#,##0} VNĐ",
            ["Tiền hoàn đổi trả (HoanTat — BR15)"] = $"{tomTat.TongTienHoanDoiTra:#,##0} VNĐ",
            ["Doanh thu thuần sau đổi trả"] = $"{tomTat.DoanhThuThuan:#,##0} VNĐ",
            ["Tổng giá vốn COGS thuần"] = $"{tomTat.TongGiaVon:#,##0} VNĐ",
            ["Thiệt hại xuất hủy (HoanTat TV1)"] = $"{tomTat.TongThietHaiXuatHuy:#,##0} VNĐ",
            ["Lợi nhuận gộp liên phân hệ"] = $"{tomTat.LoiNhuanGop:#,##0} VNĐ ({tomTat.BienLoiNhuanGopPhanTram:0.##}%)"
        };

        return new YeuCauXuatBaoCao(
            TieuDeBaoCao: "BÁO CÁO LỢI NHUẬN",
            PhuDe: $"Giai đoạn: {tomTat.TuNgay:dd/MM/yyyy} – {tomTat.DenNgay:dd/MM/yyyy}",
            ThoiDiemTao: DateTime.Now,
            NguoiTao: _nguoiDungHienTai.HoTen ?? _nguoiDungHienTai.TenDangNhap ?? "System",
            TieuDeCot: tieuDeCot,
            CacDong: duLieuBang,
            TongHopSoLieu: tongHop);
    }

    private static void KiemTraKhoangNgay(DateTime tuNgay, DateTime denNgay)
    {
        if (tuNgay > denNgay)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Từ ngày ({tuNgay:dd/MM/yyyy}) không được lớn hơn đến ngày ({denNgay:dd/MM/yyyy}).");
        }
    }
}
