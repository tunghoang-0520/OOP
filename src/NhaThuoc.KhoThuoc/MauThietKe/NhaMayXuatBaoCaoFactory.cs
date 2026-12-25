using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MauThietKe;

public sealed record TuyChonDinhDangBaoCao(
    string MaDinhDang,
    string TenHienThi,
    string PhanMoRongTep);

/// <summary>
/// GoF Factory Method tạo IBoXuatBaoCao theo mã định dạng (EXCEL, PDF, CSV...).
/// Mở rộng định dạng mới qua DangKy mà không sửa code cũ (Live OCP).
/// </summary>
public class NhaMayXuatBaoCaoFactory
{
    private readonly object _khoaDongBo = new();
    private readonly Dictionary<string, (TuyChonDinhDangBaoCao TuyChon, Func<IBoXuatBaoCao> BoTao)> _soDangKy =
        new(StringComparer.OrdinalIgnoreCase);

    public NhaMayXuatBaoCaoFactory(IEnumerable<IBoXuatBaoCao>? cacBoXuatBanDau = null)
    {
        if (cacBoXuatBanDau is null)
        {
            return;
        }

        foreach (IBoXuatBaoCao boXuat in cacBoXuatBanDau)
        {
            DangKy(boXuat);
        }
    }

    public void DangKy(IBoXuatBaoCao boXuat)
    {
        ArgumentNullException.ThrowIfNull(boXuat);
        DangKy(boXuat.MaDinhDang, boXuat.TenHienThi, boXuat.PhanMoRongTep, () => boXuat);
    }

    public void DangKy(Func<IBoXuatBaoCao> boTao)
    {
        ArgumentNullException.ThrowIfNull(boTao);
        IBoXuatBaoCao mau = boTao()
            ?? throw new NgoaiLeDuLieuKhongHopLe("Factory creator trả về bộ xuất báo cáo rỗng.");
        DangKy(mau.MaDinhDang, mau.TenHienThi, mau.PhanMoRongTep, boTao);
    }

    public void DangKy(string maDinhDang, string tenHienThi, string phanMoRongTep, Func<IBoXuatBaoCao> boTao)
    {
        ArgumentNullException.ThrowIfNull(boTao);

        if (string.IsNullOrWhiteSpace(maDinhDang))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã định dạng xuất báo cáo không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(tenHienThi))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên hiển thị định dạng xuất báo cáo không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(phanMoRongTep))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phần mở rộng tệp báo cáo không được để trống.");
        }

        string maChuanHoa = maDinhDang.Trim().ToUpperInvariant();
        string duoiChuanHoa = phanMoRongTep.Trim().StartsWith('.') ? phanMoRongTep.Trim() : $".{phanMoRongTep.Trim()}";
        var tuyChon = new TuyChonDinhDangBaoCao(maChuanHoa, tenHienThi.Trim(), duoiChuanHoa);
        lock (_khoaDongBo)
        {
            _soDangKy[maChuanHoa] = (tuyChon, boTao);
        }
    }

    public virtual IBoXuatBaoCao TaoBoXuat(string maDinhDang)
    {
        if (string.IsNullOrWhiteSpace(maDinhDang))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Vui lòng chọn định dạng xuất báo cáo.");
        }

        string maChuanHoa = maDinhDang.Trim().ToUpperInvariant();
        Func<IBoXuatBaoCao> boTao;
        lock (_khoaDongBo)
        {
            if (!_soDangKy.TryGetValue(maChuanHoa, out var muc))
            {
                throw new NgoaiLeQuyTacNghiepVu($"Định dạng xuất báo cáo '{maDinhDang}' chưa được hỗ trợ.");
            }

            boTao = muc.BoTao;
        }

        return boTao()
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Bộ tạo xuất báo cáo cho định dạng '{maChuanHoa}' trả về giá trị rỗng.");
    }

    public bool HoTro(string maDinhDang)
    {
        if (string.IsNullOrWhiteSpace(maDinhDang))
        {
            return false;
        }

        lock (_khoaDongBo)
        {
            return _soDangKy.ContainsKey(maDinhDang.Trim());
        }
    }

    public IReadOnlyList<TuyChonDinhDangBaoCao> LayCacDinhDangHoTro()
    {
        lock (_khoaDongBo)
        {
            return _soDangKy.Values
                .Select(muc => muc.TuyChon)
                .OrderBy(tuyChon => tuyChon.MaDinhDang, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }
    }
}
