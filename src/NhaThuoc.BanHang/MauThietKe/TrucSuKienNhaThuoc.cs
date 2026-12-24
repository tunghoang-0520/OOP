using System.Diagnostics;
using NhaThuoc.DungChung.HopDong;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Cài đặt GoF Observer Bus cầu nối liên phân hệ TV1 ↔ TV2.
/// Hỗ trợ DangKy / HuyDangKy / PhatSuKien an toàn đa luồng bằng bản sao snapshot khi phát sự kiện.
/// </summary>
public sealed class TrucSuKienNhaThuoc : ITrucSuKienNhaThuoc
{
    private readonly object _khoaDongBo = new();
    private readonly Dictionary<Type, List<object>> _danhSachDangKy = new();

    public void DangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
    {
        ArgumentNullException.ThrowIfNull(boQuanSat);

        lock (_khoaDongBo)
        {
            Type loaiSuKien = typeof(TSuKien);
            if (!_danhSachDangKy.TryGetValue(loaiSuKien, out List<object>? danhSach))
            {
                danhSach = new List<object>();
                _danhSachDangKy[loaiSuKien] = danhSach;
            }

            if (!danhSach.Contains(boQuanSat))
            {
                danhSach.Add(boQuanSat);
            }
        }
    }

    public void HuyDangKy<TSuKien>(IBoQuanSatSuKien<TSuKien> boQuanSat)
    {
        ArgumentNullException.ThrowIfNull(boQuanSat);

        lock (_khoaDongBo)
        {
            Type loaiSuKien = typeof(TSuKien);
            if (!_danhSachDangKy.TryGetValue(loaiSuKien, out List<object>? danhSach))
            {
                return;
            }

            danhSach.Remove(boQuanSat);
            if (danhSach.Count == 0)
            {
                _danhSachDangKy.Remove(loaiSuKien);
            }
        }
    }

    public void PhatSuKien<TSuKien>(TSuKien suKienMien)
    {
        if (suKienMien is null)
        {
            throw new ArgumentNullException(nameof(suKienMien));
        }

        IBoQuanSatSuKien<TSuKien>[] banChup;
        lock (_khoaDongBo)
        {
            if (!_danhSachDangKy.TryGetValue(typeof(TSuKien), out List<object>? danhSach) || danhSach.Count == 0)
            {
                return;
            }

            banChup = danhSach.OfType<IBoQuanSatSuKien<TSuKien>>().ToArray();
        }

        foreach (IBoQuanSatSuKien<TSuKien> boQuanSat in banChup)
        {
            try
            {
                boQuanSat.XuLy(suKienMien);
            }
            catch (Exception ngoaiLe)
            {
                // Cô lập lỗi của từng observer để không làm gián đoạn các observer khác hoặc request đã commit DB.
                Trace.TraceError(
                    $"[TrucSuKienNhaThuoc] Observer {boQuanSat.GetType().Name} threw while handling {typeof(TSuKien).Name}: {ngoaiLe}");
            }
        }
    }

    public int LaySoNguoiDangKy<TSuKien>()
    {
        lock (_khoaDongBo)
        {
            return _danhSachDangKy.TryGetValue(typeof(TSuKien), out List<object>? danhSach) ? danhSach.Count : 0;
        }
    }
}
