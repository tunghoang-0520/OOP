using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MauThietKe;

/// <summary>
/// Observer theo dõi lô thuốc cận hạn sử dụng / hết hạn và đồng bộ sự kiện hoàn tất hóa đơn từ TV2.
/// </summary>
public sealed class QuanSatCanHanObserver :
    IBoQuanSatSuKien<SuKienTonKhoThayDoi>,
    IBoQuanSatSuKien<SuKienHoaDonHoanTat>,
    IDisposable
{
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly int _soNgayCanhBao;
    private readonly Func<int>? _cungCapSoNgayCanhBao;
    private readonly Dictionary<int, MucCanhBaoKho> _cacCanhBaoDangHoatDong = new();
    private readonly object _khoaDongBo = new();
    private bool _daDangKy;

    private DateTime? _thoiDiemHoaDonHoanTatCuoi;
    private string? _maHoaDonCuoi;

    public DateTime? ThoiDiemHoaDonHoanTatCuoi
    {
        get { lock (_khoaDongBo) { return _thoiDiemHoaDonHoanTatCuoi; } }
    }

    public string? MaHoaDonCuoi
    {
        get { lock (_khoaDongBo) { return _maHoaDonCuoi; } }
    }

    public event Action<IReadOnlyList<MucCanhBaoKho>>? CanhBaoDaThayDoi;

    public QuanSatCanHanObserver(
        ITrucSuKienNhaThuoc trucSuKien,
        int soNgayCanhBao = 30,
        bool tuDongDangKy = true,
        Func<int>? cungCapSoNgayCanhBao = null)
    {
        ArgumentNullException.ThrowIfNull(trucSuKien);

        if (soNgayCanhBao <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        _trucSuKien = trucSuKien;
        _soNgayCanhBao = soNgayCanhBao;
        _cungCapSoNgayCanhBao = cungCapSoNgayCanhBao;

        if (tuDongDangKy)
        {
            GanTheoDoi();
        }
    }

    public void GanTheoDoi()
    {
        lock (_khoaDongBo)
        {
            if (_daDangKy)
            {
                return;
            }

            _trucSuKien.DangKy<SuKienTonKhoThayDoi>(this);
            _trucSuKien.DangKy<SuKienHoaDonHoanTat>(this);
            _daDangKy = true;
        }
    }

    public void GoTheoDoi()
    {
        lock (_khoaDongBo)
        {
            if (!_daDangKy)
            {
                return;
            }

            _trucSuKien.HuyDangKy<SuKienTonKhoThayDoi>(this);
            _trucSuKien.HuyDangKy<SuKienHoaDonHoanTat>(this);
            _daDangKy = false;
        }
    }

    public IReadOnlyList<MucCanhBaoKho> LayCanhBaoHienTai()
    {
        lock (_khoaDongBo)
        {
            return _cacCanhBaoDangHoatDong.Values
                .OrderByDescending(canhBao => canhBao.MucDo)
                .ThenByDescending(canhBao => canhBao.ThoiDiemPhatSinh)
                .ToList()
                .AsReadOnly();
        }
    }

    public void XuLy(SuKienTonKhoThayDoi suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        IReadOnlyList<MucCanhBaoKho> banChup;
        bool coThayDoi = false;

        lock (_khoaDongBo)
        {
            DateTime ngayThamChieu = suKienMien.ThoiDiemPhatSinh.Date;
            if (suKienMien.SoLuongTonHienTai > 0 && suKienMien.HanSuDungGanNhat.HasValue)
            {
                DateTime hanSuDung = suKienMien.HanSuDungGanNhat.Value.Date;
                int soNgayConLai = (hanSuDung - ngayThamChieu).Days;

                int nguongHieuLuc = _cungCapSoNgayCanhBao?.Invoke() ?? _soNgayCanhBao;
                if (nguongHieuLuc <= 0)
                {
                    nguongHieuLuc = _soNgayCanhBao;
                }

                if (soNgayConLai <= nguongHieuLuc)
                {
                    MucDoCanhBaoKho mucDo = soNgayConLai <= 0
                        ? MucDoCanhBaoKho.NghiemTrong
                        : MucDoCanhBaoKho.CanhBao;

                    string tieuDe = soNgayConLai <= 0
                        ? $"Lô hết hạn: {suKienMien.TenThuoc}"
                        : $"Lô cận date ({soNgayConLai} ngày): {suKienMien.TenThuoc}";

                    string thongDiep =
                        $"HSD gần nhất: {hanSuDung:dd/MM/yyyy} | Tồn khả dụng: {suKienMien.SoLuongTonHienTai:#,##0}.";

                    _cacCanhBaoDangHoatDong[suKienMien.IdThuoc] = new MucCanhBaoKho(
                        DanhMuc: "Hạn sử dụng (FEFO)",
                        MucDo: mucDo,
                        IdThuoc: suKienMien.IdThuoc,
                        TieuDe: tieuDe,
                        ThongDiep: thongDiep,
                        ThoiDiemPhatSinh: suKienMien.ThoiDiemPhatSinh);
                    coThayDoi = true;
                }
                else if (_cacCanhBaoDangHoatDong.Remove(suKienMien.IdThuoc))
                {
                    coThayDoi = true;
                }
            }
            else if (_cacCanhBaoDangHoatDong.Remove(suKienMien.IdThuoc))
            {
                coThayDoi = true;
            }

            banChup = _cacCanhBaoDangHoatDong.Values
                .OrderByDescending(canhBao => canhBao.MucDo)
                .ThenByDescending(canhBao => canhBao.ThoiDiemPhatSinh)
                .ToList()
                .AsReadOnly();
        }

        if (coThayDoi)
        {
            CanhBaoDaThayDoi?.Invoke(banChup);
        }
    }

    public void XuLy(SuKienHoaDonHoanTat suKienMien)
    {
        ArgumentNullException.ThrowIfNull(suKienMien);

        IReadOnlyList<MucCanhBaoKho> banChup;
        lock (_khoaDongBo)
        {
            _thoiDiemHoaDonHoanTatCuoi = suKienMien.ThoiDiemHoanTat;
            _maHoaDonCuoi = suKienMien.MaHoaDon;

            banChup = _cacCanhBaoDangHoatDong.Values
                .OrderByDescending(canhBao => canhBao.MucDo)
                .ThenByDescending(canhBao => canhBao.ThoiDiemPhatSinh)
                .ToList()
                .AsReadOnly();
        }

        CanhBaoDaThayDoi?.Invoke(banChup);
    }

    public void Dispose()
    {
        GoTheoDoi();
    }
}
