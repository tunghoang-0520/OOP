using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.SuKien;

namespace NhaThuoc.KhoThuoc.MauThietKe;

/// <summary>
/// Observer theo dõi tồn kho tối thiểu khi có biến động nhập/xuất/hủy qua ITrucSuKienNhaThuoc.
/// </summary>
public sealed class QuanSatTonThapObserver : IBoQuanSatSuKien<SuKienTonKhoThayDoi>, IDisposable
{
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly Dictionary<int, MucCanhBaoKho> _cacCanhBaoDangHoatDong = new();
    private readonly object _khoaDongBo = new();
    private bool _daDangKy;

    public event Action<IReadOnlyList<MucCanhBaoKho>>? CanhBaoDaThayDoi;

    public QuanSatTonThapObserver(ITrucSuKienNhaThuoc trucSuKien, bool tuDongDangKy = true)
    {
        ArgumentNullException.ThrowIfNull(trucSuKien);
        _trucSuKien = trucSuKien;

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

            _trucSuKien.DangKy(this);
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

            _trucSuKien.HuyDangKy(this);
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
            if (suKienMien.SoLuongTonHienTai <= suKienMien.DinhMucTonToiThieu)
            {
                MucDoCanhBaoKho mucDo = suKienMien.SoLuongTonHienTai == 0
                    ? MucDoCanhBaoKho.NghiemTrong
                    : MucDoCanhBaoKho.CanhBao;

                string tieuDe = suKienMien.SoLuongTonHienTai == 0
                    ? $"Hết hàng: {suKienMien.TenThuoc}"
                    : $"Tồn thấp: {suKienMien.TenThuoc}";

                string thongDiep =
                    $"Tồn khả dụng: {suKienMien.SoLuongTonHienTai:#,##0} (định mức: {suKienMien.DinhMucTonToiThieu:#,##0}) — {suKienMien.LyDo}.";

                _cacCanhBaoDangHoatDong[suKienMien.IdThuoc] = new MucCanhBaoKho(
                    DanhMuc: "Tồn kho tối thiểu",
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

    public void Dispose()
    {
        GoTheoDoi();
    }
}
