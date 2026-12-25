using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Phan loai xuat huy lo thuoc (BFD 3.3).
/// </summary>
public enum LoaiXuatHuy : byte
{
    HetHanHoacHuHong = 1,
    ThuHoiBoYTe = 2,
    SuDungNoiBo = 3
}

/// <summary>
/// Chung tu Phieu xuat huy lo thuoc ke thua ChungTuCoSo (cay LSP #1), cai dat BR04.
/// </summary>
public sealed class PhieuXuatHuy : ChungTuCoSo
{
    private readonly List<ChiTietPhieuXuatHuy> _danhSachChiTiet = new();

    public const string TienToTuPhieuDoiTra = "PXH-RT-";

    public string MaPhieuXuatHuy => MaChungTu;
    public bool TuPhieuDoiTraHangLoi =>
        MaPhieuXuatHuy.StartsWith(TienToTuPhieuDoiTra, StringComparison.OrdinalIgnoreCase);
    public string LyDoXuatHuy { get; private set; }
    public LoaiXuatHuy LoaiXuatHuy { get; private set; }
    public int? IdNguoiDuyet { get; private set; }
    public DateTime? ThoiDiemDuyet { get; private set; }
    public IReadOnlyList<ChiTietPhieuXuatHuy> DanhSachChiTiet => _danhSachChiTiet.AsReadOnly();
    public override string MaLoaiChungTu => "PXH";

    public PhieuXuatHuy(
        string maPhieuXuatHuy,
        DateTime ngayLap,
        int idNguoiLap,
        string lyDoXuatHuy,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        int? idNguoiDuyet = null,
        DateTime? thoiDiemDuyet = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        LoaiXuatHuy loaiXuatHuy = LoaiXuatHuy.HetHanHoacHuHong)
        : base(maPhieuXuatHuy, ngayLap, idNguoiLap, trangThai, ghiChu, id, ngayTao, ngayCapNhat)
    {
        LyDoXuatHuy = KiemTraLyDo(lyDoXuatHuy);
        LoaiXuatHuy = KiemTraLoaiXuatHuy(loaiXuatHuy);
        IdNguoiDuyet = idNguoiDuyet;
        ThoiDiemDuyet = thoiDiemDuyet;
    }

    public void CapNhatLyDo(string lyDoXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "cập nhật lý do xuất hủy");
        LyDoXuatHuy = KiemTraLyDo(lyDoXuatHuy);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void CapNhatLoaiXuatHuy(LoaiXuatHuy loaiXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "cập nhật loại xuất hủy");
        LoaiXuatHuy = KiemTraLoaiXuatHuy(loaiXuatHuy);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public ChiTietPhieuXuatHuy ThemDongChiTiet(
        int idLoThuoc,
        int soLuongXuatHuy,
        decimal giaVonLichSu,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "thêm lô xuất hủy");

        if (_danhSachChiTiet.Any(dong => dong.IdLoThuoc == idLoThuoc))
        {
            throw new NgoaiLeQuyTacNghiepVu($"Lô thuốc #{idLoThuoc} đã có trong phiếu xuất hủy {MaPhieuXuatHuy}.");
        }

        var chiTiet = new ChiTietPhieuXuatHuy(idLoThuoc, soLuongXuatHuy, giaVonLichSu, Id);
        _danhSachChiTiet.Add(chiTiet);
        DanhDauCapNhat(thoiDiemHienTai);
        return chiTiet;
    }

    public void ThemDongChiTietTaiTao(ChiTietPhieuXuatHuy dongChiTiet)
    {
        ArgumentNullException.ThrowIfNull(dongChiTiet);

        if (Id > 0 && dongChiTiet.IdPhieuXuatHuy != Id)
        {
            dongChiTiet.GanIdPhieuXuatHuy(Id);
        }

        _danhSachChiTiet.Add(dongChiTiet);
    }

    public void CapNhatDongChiTiet(int idLoThuoc, int soLuongXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "cập nhật số lượng xuất hủy");

        var mucTieu = _danhSachChiTiet.FirstOrDefault(dong => dong.IdLoThuoc == idLoThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô #{idLoThuoc} trong phiếu xuất hủy {MaPhieuXuatHuy}.");

        mucTieu.CapNhatSoLuong(soLuongXuatHuy, thoiDiemHienTai);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void XoaDongChiTiet(int idLoThuoc, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "xóa dòng xuất hủy");

        var mucTieu = _danhSachChiTiet.FirstOrDefault(dong => dong.IdLoThuoc == idLoThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô #{idLoThuoc} để xóa khỏi phiếu {MaPhieuXuatHuy}.");

        _danhSachChiTiet.Remove(mucTieu);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Duyệt phiếu xuất hủy (BR04): chỉ duyệt từ Nhap và ghi nhận người duyệt (QuanTriVien).
    /// </summary>
    public void DuyetPhieu(int idNguoiDuyet, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt xuất hủy");

        if (idNguoiDuyet <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã người duyệt xuất hủy phải lớn hơn 0.");
        }

        // Dam bao tach bach nhiem vu BR04: nguoi lap khong duoc tu duyet phieu cua minh.
        if (idNguoiDuyet == IdNguoiLap)
        {
            throw new NgoaiLeQuyTacNghiepVu("Người lập phiếu xuất hủy không được tự duyệt phiếu của chính mình (BR04).");
        }

        KiemTraBatBienNghiepVu();

        IdNguoiDuyet = idNguoiDuyet;
        ThoiDiemDuyet = thoiDiemHienTai ?? DateTime.Now;
        TrangThai = TrangThaiChungTu.HoanTat;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void HuyPhieu(string? lyDo = null, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "hủy phiếu xuất hủy");

        if (!string.IsNullOrWhiteSpace(lyDo))
        {
            var ghiChuHuy = $"Hủy phiếu: {lyDo.Trim()}";
            CapNhatGhiChu(string.IsNullOrWhiteSpace(GhiChu) ? ghiChuHuy : $"{GhiChu} | {ghiChuHuy}", thoiDiemHienTai);
        }

        TrangThai = TrangThaiChungTu.DaHuy;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public override decimal TinhTongTien()
    {
        decimal tongTien = 0m;
        foreach (var chiTiet in _danhSachChiTiet)
        {
            tongTien += chiTiet.GiaTriThietHai;
        }

        return tongTien;
    }

    public override void KiemTraBatBienNghiepVu()
    {
        if (string.IsNullOrWhiteSpace(LyDoXuatHuy))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do xuất hủy không được để trống.");
        }

        if (_danhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Phiếu xuất hủy {MaPhieuXuatHuy} phải có ít nhất một lô thuốc.");
        }
    }

    public override TomTatSoCaiChungTu LayTomTatSoCai()
    {
        return new TomTatSoCaiChungTu(
            MaLoaiChungTu,
            MaChungTu,
            NgayLap,
            TrangThai,
            TinhTongTien(),
            _danhSachChiTiet.Count,
            $"Xuất hủy: {LyDoXuatHuy}");
    }

    private static string KiemTraLyDo(string lyDoXuatHuy)
    {
        if (string.IsNullOrWhiteSpace(lyDoXuatHuy))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do xuất hủy không được để trống.");
        }

        return lyDoXuatHuy.Trim();
    }

    private static LoaiXuatHuy KiemTraLoaiXuatHuy(LoaiXuatHuy loaiXuatHuy)
    {
        if (!Enum.IsDefined(typeof(LoaiXuatHuy), loaiXuatHuy))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Loại xuất hủy '{loaiXuatHuy}' không hợp lệ.");
        }

        return loaiXuatHuy;
    }
}
