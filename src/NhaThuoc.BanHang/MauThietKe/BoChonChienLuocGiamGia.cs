using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Bộ định tuyến/tra cứu động các chiến lược giảm giá qua Constructor Injection (tuân thủ tuyệt đối OCP &amp; DIP).
/// Hỗ trợ song song:
/// - Các Concrete Strategy OCP (KhongGiamGia, HangThanhVien, DonLon và điểm Live OCP).
/// - Các chương trình khuyến mãi động từ danh mục dbo.KhuyenMai (BR14) qua GiamGiaKhuyenMaiStrategy.
/// </summary>
public sealed class BoChonChienLuocGiamGia
{
    private readonly Dictionary<string, IChienLuocGiamGiaStrategy> _chienLuocTheoMa;
    private readonly IReadOnlyList<IChienLuocGiamGiaStrategy> _danhSachChienLuoc;
    private readonly IKhoKhuyenMai? _khoKhuyenMai;

    public BoChonChienLuocGiamGia(
        IEnumerable<IChienLuocGiamGiaStrategy> danhSachChienLuoc,
        IKhoKhuyenMai? khoKhuyenMai = null)
    {
        ArgumentNullException.ThrowIfNull(danhSachChienLuoc);

        var traCuu = new Dictionary<string, IChienLuocGiamGiaStrategy>(StringComparer.OrdinalIgnoreCase);
        var sapXep = new List<IChienLuocGiamGiaStrategy>();

        foreach (IChienLuocGiamGiaStrategy chienLuoc in danhSachChienLuoc)
        {
            if (chienLuoc is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Danh sách chiến lược giảm giá không được chứa phần tử null.");
            }

            if (string.IsNullOrWhiteSpace(chienLuoc.Ma))
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Chiến lược giảm giá '{chienLuoc.GetType().Name}' phải khai báo mã hợp lệ.");
            }

            string maChuanHoa = chienLuoc.Ma.Trim();
            if (!traCuu.TryAdd(maChuanHoa, chienLuoc))
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Mã chiến lược giảm giá '{maChuanHoa}' bị đăng ký trùng lặp.");
            }

            sapXep.Add(chienLuoc);
        }

        if (sapXep.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phải đăng ký ít nhất một chiến lược giảm giá trong hệ thống.");
        }

        _chienLuocTheoMa = traCuu;
        _danhSachChienLuoc = sapXep.AsReadOnly();
        _khoKhuyenMai = khoKhuyenMai;
    }

    /// <summary>
    /// Trả về toàn bộ danh sách chiến lược OCP cốt lõi đã đăng ký theo thứ tự.
    /// </summary>
    public IReadOnlyList<IChienLuocGiamGiaStrategy> LayTatCaChienLuoc()
    {
        return _danhSachChienLuoc;
    }

    /// <summary>
    /// Trả về danh sách đầy đủ cho quầy POS: gồm các Strategy OCP cốt lõi + các CTKM đang hiệu lực từ danh mục dbo.KhuyenMai (BR14).
    /// </summary>
    public IReadOnlyList<IChienLuocGiamGiaStrategy> LayTatCaChienLuocKemKhuyenMai(DateTime? taiNgay = null)
    {
        if (_khoKhuyenMai is null)
        {
            return _danhSachChienLuoc;
        }

        DateTime ngayHieuLuc = (taiNgay ?? DateTime.Now).Date;
        IReadOnlyList<KhuyenMai> danhSachKhuyenMai = _khoKhuyenMai.TimKiem(dangHoatDong: true, ngayHieuLuc: ngayHieuLuc);
        if (danhSachKhuyenMai.Count == 0)
        {
            return _danhSachChienLuoc;
        }

        var ketHop = new List<IChienLuocGiamGiaStrategy>(_danhSachChienLuoc.Count + danhSachKhuyenMai.Count);
        ketHop.AddRange(_danhSachChienLuoc);
        foreach (KhuyenMai khuyenMai in danhSachKhuyenMai)
        {
            if (khuyenMai.CoHieuLucNgay(ngayHieuLuc) && khuyenMai.ConLuotSuDung())
            {
                ketHop.Add(new GiamGiaKhuyenMaiStrategy(khuyenMai));
            }
        }

        return ketHop.AsReadOnly();
    }

    /// <summary>
    /// Tra cứu chiến lược theo mã (ưu tiên Strategy OCP đã đăng ký, sau đó tra cứu danh mục KhuyenMai nếu có).
    /// </summary>
    public IChienLuocGiamGiaStrategy ChonChienLuoc(string? ma)
    {
        if (string.IsNullOrWhiteSpace(ma))
        {
            if (_chienLuocTheoMa.TryGetValue(KhongGiamGiaStrategy.MaChienLuoc, out IChienLuocGiamGiaStrategy? macDinh))
            {
                return macDinh;
            }

            return _danhSachChienLuoc[0];
        }

        string maChuanHoa = ma.Trim();
        if (_chienLuocTheoMa.TryGetValue(maChuanHoa, out IChienLuocGiamGiaStrategy? khop))
        {
            return khop;
        }

        if (ThuChonChienLuocKhuyenMai(maChuanHoa, out IChienLuocGiamGiaStrategy? chienLuocKhuyenMai))
        {
            return chienLuocKhuyenMai!;
        }

        throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy chiến lược giảm giá có mã '{maChuanHoa}'.");
    }

    public bool ThuChonChienLuoc(string? ma, out IChienLuocGiamGiaStrategy? chienLuoc)
    {
        if (string.IsNullOrWhiteSpace(ma))
        {
            chienLuoc = null;
            return false;
        }

        string maChuanHoa = ma.Trim();
        if (_chienLuocTheoMa.TryGetValue(maChuanHoa, out chienLuoc))
        {
            return true;
        }

        if (ThuChonChienLuocKhuyenMai(maChuanHoa, out chienLuoc))
        {
            return true;
        }

        chienLuoc = null;
        return false;
    }

    private bool ThuChonChienLuocKhuyenMai(string maChuanHoa, out IChienLuocGiamGiaStrategy? chienLuoc)
    {
        chienLuoc = null;
        if (_khoKhuyenMai is null)
        {
            return false;
        }

        string maKhuyenMai = GiamGiaKhuyenMaiStrategy.TachMaKhuyenMai(maChuanHoa);
        if (!string.IsNullOrWhiteSpace(maKhuyenMai))
        {
            KhuyenMai? khuyenMai = _khoKhuyenMai.LayTheoMa(maKhuyenMai);
            if (khuyenMai is not null)
            {
                chienLuoc = new GiamGiaKhuyenMaiStrategy(khuyenMai);
                return true;
            }
        }

        return false;
    }
}
