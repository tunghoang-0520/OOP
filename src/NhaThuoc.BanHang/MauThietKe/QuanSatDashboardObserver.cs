using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.SuKien;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Bản chụp chỉ số Dashboard thời gian thực được cập nhật qua GoF Observer.
/// </summary>
public sealed record BanChupChiSoDashboard(
    int SoHoaDonHoanTat,
    int SoHoaDonDaHuy,
    decimal TongDoanhThuHoanTat,
    decimal TongTienDaHuy,
    decimal DoanhThuThuanPhien,
    DateTime? CapNhatLanCuoiLuc,
    IReadOnlyList<string> HoatDongGanDay);

/// <summary>
/// GoF Observer phía TV2 lắng nghe SuKienHoaDonHoanTat, SuKienHoaDonDaHuy,
/// SuKienPhieuDoiTraHoanTat &amp; SuKienPhieuDoiTraDaHuy
/// để cập nhật KPI doanh thu thời gian thực cho Dashboard / Form báo cáo (luôn HuyDangKy khi đóng Form).
/// </summary>
public sealed class QuanSatDashboardObserver :
    IBoQuanSatSuKien<SuKienHoaDonHoanTat>,
    IBoQuanSatSuKien<SuKienHoaDonDaHuy>,
    IBoQuanSatSuKien<SuKienPhieuDoiTraHoanTat>,
    IBoQuanSatSuKien<SuKienPhieuDoiTraDaHuy>,
    IDisposable
{
    private const int SoHoatDongToiDa = 50;

    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly object _khoaDongBo = new();
    private readonly Queue<string> _hoatDongGanDay = new();

    private int _soHoaDonHoanTat;
    private int _soHoaDonDaHuy;
    private decimal _tongDoanhThuHoanTat;
    private decimal _tongTienDaHuy;
    private decimal _tongTienHoanDoiTra;
    private DateTime? _capNhatLanCuoiLuc;
    private bool _daDangKy;
    private bool _daGiaiPhong;

    public event Action<BanChupChiSoDashboard>? ChiSoThayDoi;

    public QuanSatDashboardObserver(ITrucSuKienNhaThuoc trucSuKien, bool tuDongDangKy = true)
    {
        ArgumentNullException.ThrowIfNull(trucSuKien);
        _trucSuKien = trucSuKien;

        if (tuDongDangKy)
        {
            DangKy();
        }
    }

    public void DangKy()
    {
        lock (_khoaDongBo)
        {
            if (_daDangKy || _daGiaiPhong)
            {
                return;
            }

            _trucSuKien.DangKy<SuKienHoaDonHoanTat>(this);
            _trucSuKien.DangKy<SuKienHoaDonDaHuy>(this);
            _trucSuKien.DangKy<SuKienPhieuDoiTraHoanTat>(this);
            _trucSuKien.DangKy<SuKienPhieuDoiTraDaHuy>(this);
            _daDangKy = true;
        }
    }

    public void HuyDangKy()
    {
        lock (_khoaDongBo)
        {
            if (!_daDangKy)
            {
                return;
            }

            _trucSuKien.HuyDangKy<SuKienHoaDonHoanTat>(this);
            _trucSuKien.HuyDangKy<SuKienHoaDonDaHuy>(this);
            _trucSuKien.HuyDangKy<SuKienPhieuDoiTraHoanTat>(this);
            _trucSuKien.HuyDangKy<SuKienPhieuDoiTraDaHuy>(this);
            _daDangKy = false;
        }
    }

    public void XuLy(SuKienHoaDonHoanTat suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        BanChupChiSoDashboard banChup;
        lock (_khoaDongBo)
        {
            _soHoaDonHoanTat++;
            _tongDoanhThuHoanTat += suKienMien.TongThanhToan;
            _capNhatLanCuoiLuc = suKienMien.ThoiDiemHoanTat;

            ThemHoatDong(
                $"[{suKienMien.ThoiDiemHoanTat:HH:mm:ss}] Hoàn tất HĐ {suKienMien.MaHoaDon}: +{suKienMien.TongThanhToan:#,##0} VNĐ");

            banChup = TaoBanChupKhongKhoa();
        }

        ChiSoThayDoi?.Invoke(banChup);
    }

    public void XuLy(SuKienHoaDonDaHuy suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        BanChupChiSoDashboard banChup;
        lock (_khoaDongBo)
        {
            _soHoaDonDaHuy++;
            if (suKienMien.DaHoanTatTruocDo)
            {
                _tongTienDaHuy += suKienMien.TongThanhToan;
            }
            _capNhatLanCuoiLuc = suKienMien.ThoiDiemHuy;

            string chuoiTien = suKienMien.DaHoanTatTruocDo
                ? $"-{suKienMien.TongThanhToan:#,##0} VNĐ"
                : "HĐ nháp (0 VNĐ)";
            ThemHoatDong(
                $"[{suKienMien.ThoiDiemHuy:HH:mm:ss}] Hủy HĐ {suKienMien.MaHoaDon}: {chuoiTien} ({suKienMien.LyDo})");

            banChup = TaoBanChupKhongKhoa();
        }

        ChiSoThayDoi?.Invoke(banChup);
    }

    public void XuLy(SuKienPhieuDoiTraHoanTat suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        BanChupChiSoDashboard banChup;
        lock (_khoaDongBo)
        {
            _tongTienHoanDoiTra += suKienMien.TongTienHoan;
            _capNhatLanCuoiLuc = suKienMien.ThoiDiemHoanTat;

            ThemHoatDong(
                $"[{suKienMien.ThoiDiemHoanTat:HH:mm:ss}] Hoàn tất đổi trả {suKienMien.MaPhieuDoiTra}: -{suKienMien.TongTienHoan:#,##0} VNĐ");

            banChup = TaoBanChupKhongKhoa();
        }

        ChiSoThayDoi?.Invoke(banChup);
    }

    public void XuLy(SuKienPhieuDoiTraDaHuy suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        BanChupChiSoDashboard banChup;
        lock (_khoaDongBo)
        {
            if (suKienMien.DaHoanTatTruocDo)
            {
                _tongTienHoanDoiTra = Math.Max(0m, _tongTienHoanDoiTra - suKienMien.TongTienHoan);
            }
            _capNhatLanCuoiLuc = suKienMien.ThoiDiemHuy;

            string chuoiTien = suKienMien.DaHoanTatTruocDo
                ? $"+{suKienMien.TongTienHoan:#,##0} VNĐ"
                : "Phiếu nháp (0 VNĐ)";
            ThemHoatDong(
                $"[{suKienMien.ThoiDiemHuy:HH:mm:ss}] Hủy đổi trả {suKienMien.MaPhieuDoiTra}: {chuoiTien}");

            banChup = TaoBanChupKhongKhoa();
        }

        ChiSoThayDoi?.Invoke(banChup);
    }

    public BanChupChiSoDashboard LayBanChup()
    {
        lock (_khoaDongBo)
        {
            return TaoBanChupKhongKhoa();
        }
    }

    public void DatLaiChiSoPhien()
    {
        BanChupChiSoDashboard banChup;
        lock (_khoaDongBo)
        {
            _soHoaDonHoanTat = 0;
            _soHoaDonDaHuy = 0;
            _tongDoanhThuHoanTat = 0m;
            _tongTienDaHuy = 0m;
            _tongTienHoanDoiTra = 0m;
            _capNhatLanCuoiLuc = null;
            _hoatDongGanDay.Clear();
            banChup = TaoBanChupKhongKhoa();
        }

        ChiSoThayDoi?.Invoke(banChup);
    }

    public void Dispose()
    {
        lock (_khoaDongBo)
        {
            if (_daGiaiPhong)
            {
                return;
            }

            _daGiaiPhong = true;
            ChiSoThayDoi = null;
            if (_daDangKy)
            {
                _trucSuKien.HuyDangKy<SuKienHoaDonHoanTat>(this);
                _trucSuKien.HuyDangKy<SuKienHoaDonDaHuy>(this);
                _trucSuKien.HuyDangKy<SuKienPhieuDoiTraHoanTat>(this);
                _trucSuKien.HuyDangKy<SuKienPhieuDoiTraDaHuy>(this);
                _daDangKy = false;
            }
        }
    }

    private void ThemHoatDong(string dong)
    {
        _hoatDongGanDay.Enqueue(dong);
        while (_hoatDongGanDay.Count > SoHoatDongToiDa)
        {
            _hoatDongGanDay.Dequeue();
        }
    }

    private BanChupChiSoDashboard TaoBanChupKhongKhoa()
    {
        return new BanChupChiSoDashboard(
            SoHoaDonHoanTat: _soHoaDonHoanTat,
            SoHoaDonDaHuy: _soHoaDonDaHuy,
            TongDoanhThuHoanTat: _tongDoanhThuHoanTat,
            TongTienDaHuy: _tongTienDaHuy,
            DoanhThuThuanPhien: _tongDoanhThuHoanTat - _tongTienDaHuy - _tongTienHoanDoiTra,
            CapNhatLanCuoiLuc: _capNhatLanCuoiLuc,
            HoatDongGanDay: _hoatDongGanDay.Reverse().ToList().AsReadOnly());
    }
}
