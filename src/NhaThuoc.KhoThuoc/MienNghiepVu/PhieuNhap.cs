using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Chứng từ Phiếu nhập kho kế thừa ChungTuCoSo (cây LSP #1), cài đặt BR01 &amp; BR02.
/// </summary>
public sealed class PhieuNhap : ChungTuCoSo
{
    private readonly List<ChiTietPhieuNhap> _danhSachChiTiet = new();

    public int IdNhaCungCap { get; private set; }
    public decimal SoTienChietKhau { get; private set; }
    public decimal PhanTramVat { get; private set; }
    public decimal SoTienVat { get; private set; }
    public decimal SoTienDaThanhToan { get; private set; }
    public decimal TongTienNhap => TinhTongTien();
    public decimal SoTienTangCongNo => Math.Max(0m, TinhTongTien() - SoTienDaThanhToan);
    public string MaPhieuNhap => MaChungTu;
    public IReadOnlyList<ChiTietPhieuNhap> DanhSachChiTiet => _danhSachChiTiet.AsReadOnly();
    public override string MaLoaiChungTu => "PN";

    public PhieuNhap(
        string maPhieuNhap,
        DateTime ngayLap,
        int idNhaCungCap,
        int idNguoiLap,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        decimal soTienChietKhau = 0m,
        decimal phanTramVat = 0m,
        decimal soTienVat = 0m,
        decimal soTienDaThanhToan = 0m)
        : base(maPhieuNhap, ngayLap, idNguoiLap, trangThai, ghiChu, id, ngayTao, ngayCapNhat)
    {
        if (idNhaCungCap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        if (soTienChietKhau < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Chiết khấu phiếu nhập không được âm.");
        }

        if (phanTramVat < 0m || phanTramVat > 100m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        if (soTienVat < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tiền thuế VAT không được âm.");
        }

        if (soTienDaThanhToan < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền đã thanh toán không được âm.");
        }

        IdNhaCungCap = idNhaCungCap;
        SoTienChietKhau = soTienChietKhau;
        PhanTramVat = phanTramVat;
        SoTienVat = soTienVat;
        SoTienDaThanhToan = soTienDaThanhToan;
    }

    public void CapNhatDieuKhoanTaiChinh(
        decimal soTienChietKhau,
        decimal phanTramVat,
        decimal soTienDaThanhToan,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "cập nhật thông tin tài chính phiếu nhập");

        if (soTienChietKhau < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Chiết khấu phiếu nhập không được âm.");
        }

        if (phanTramVat < 0m || phanTramVat > 100m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        if (soTienDaThanhToan < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền đã thanh toán không được âm.");
        }

        SoTienChietKhau = soTienChietKhau;
        PhanTramVat = phanTramVat;
        decimal sauChietKhau = Math.Max(0m, TinhTamTinh() - soTienChietKhau);
        SoTienVat = phanTramVat > 0m
            ? Math.Round(sauChietKhau * (phanTramVat / 100m), 0, MidpointRounding.AwayFromZero)
            : 0m;
        SoTienDaThanhToan = soTienDaThanhToan;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void DoiNhaCungCap(int idNhaCungCap, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "đổi nhà cung cấp");

        if (idNhaCungCap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        IdNhaCungCap = idNhaCungCap;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public ChiTietPhieuNhap ThemDongChiTiet(
        int idThuoc,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "thêm chi tiết phiếu nhập");

        var chiTiet = new ChiTietPhieuNhap(idThuoc, soLo, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, Id);
        chiTiet.KiemTraHanDungKhiNhap(NgayLap);

        if (_danhSachChiTiet.Any(dong => dong.IdThuoc == chiTiet.IdThuoc && string.Equals(dong.SoLo, chiTiet.SoLo, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NgoaiLeQuyTacNghiepVu($"Thuốc #{chiTiet.IdThuoc} với số lô '{chiTiet.SoLo}' đã tồn tại trong phiếu nhập {MaPhieuNhap}.");
        }

        _danhSachChiTiet.Add(chiTiet);
        TinhLaiTienVat();
        DanhDauCapNhat(thoiDiemHienTai);
        return chiTiet;
    }

    public void ThemDongChiTietTaiTao(ChiTietPhieuNhap dongChiTiet)
    {
        ArgumentNullException.ThrowIfNull(dongChiTiet);

        if (Id > 0 && dongChiTiet.IdPhieuNhap != Id)
        {
            dongChiTiet.GanIdPhieuNhap(Id);
        }

        _danhSachChiTiet.Add(dongChiTiet);
    }

    public void CapNhatDongChiTiet(
        int idThuoc,
        string soLoHienTai,
        string soLoMoi,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "cập nhật chi tiết phiếu nhập");

        var mucTieu = _danhSachChiTiet.FirstOrDefault(dong =>
            dong.IdThuoc == idThuoc && string.Equals(dong.SoLo, soLoHienTai?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy dòng thuốc #{idThuoc} lô '{soLoHienTai}' trong phiếu {MaPhieuNhap}.");

        var soLoMoiChuanHoa = string.IsNullOrWhiteSpace(soLoMoi) ? string.Empty : soLoMoi.Trim();
        bool trungLap = _danhSachChiTiet.Any(dong =>
            !ReferenceEquals(dong, mucTieu)
            && dong.IdThuoc == idThuoc
            && string.Equals(dong.SoLo, soLoMoiChuanHoa, StringComparison.OrdinalIgnoreCase));
        if (trungLap)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Số lô '{soLoMoiChuanHoa}' của thuốc #{idThuoc} bị trùng trong phiếu nhập.");
        }

        var chiTietKiemTra = new ChiTietPhieuNhap(idThuoc, soLoMoi, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, Id);
        chiTietKiemTra.KiemTraHanDungKhiNhap(NgayLap);

        mucTieu.CapNhatDong(soLoMoi, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, thoiDiemHienTai);
        TinhLaiTienVat();
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void XoaDongChiTiet(int idThuoc, string soLo, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "xóa chi tiết phiếu nhập");

        var mucTieu = _danhSachChiTiet.FirstOrDefault(dong =>
            dong.IdThuoc == idThuoc && string.Equals(dong.SoLo, soLo?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy dòng thuốc #{idThuoc} lô '{soLo}' để xóa.");

        _danhSachChiTiet.Remove(mucTieu);
        TinhLaiTienVat();
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Duyệt phiếu nhập kho (BR02): chuyển Nhap -> HoanTat và sinh danh sách Lô thuốc mới.
    /// </summary>
    public IReadOnlyList<LoThuoc> DuyetPhieu(DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "duyệt nhập kho");
        KiemTraBatBienNghiepVu();

        DateTime ngayDuyet = thoiDiemHienTai ?? DateTime.Now;
        foreach (var dong in _danhSachChiTiet)
        {
            dong.KiemTraHanDungKhiNhap(ngayDuyet);
        }

        TrangThai = TrangThaiChungTu.HoanTat;
        DanhDauCapNhat(thoiDiemHienTai);

        var danhSachLo = new List<LoThuoc>(_danhSachChiTiet.Count);
        foreach (var dong in _danhSachChiTiet)
        {
            danhSachLo.Add(new LoThuoc(
                idThuoc: dong.IdThuoc,
                idPhieuNhap: Id,
                soLo: dong.SoLo,
                ngaySanXuat: dong.NgaySanXuat,
                hanSuDung: dong.HanSuDung,
                soLuongNhapBanDau: dong.SoLuong,
                soLuongTon: dong.SoLuong,
                giaVonLichSu: dong.DonGiaNhap,
                trangThai: TrangThaiLoThuoc.DangBan,
                ngayTao: thoiDiemHienTai));
        }

        return danhSachLo.AsReadOnly();
    }

    /// <summary>
    /// Hủy phiếu nhập (BR02): cho phép hủy Nhap hoặc HoanTat khi lô chưa từng xuất bán/hủy.
    /// </summary>
    public void HuyPhieu(bool coLoDaSuDung, string? lyDo = null, DateTime? thoiDiemHienTai = null)
    {
        if (TrangThai == TrangThaiChungTu.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiChungTu.DaHuy.ToString(),
                $"Phiếu nhập {MaPhieuNhap} đã bị hủy trước đó.");
        }

        if (TrangThai == TrangThaiChungTu.HoanTat && coLoDaSuDung)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Không thể hủy phiếu nhập {MaPhieuNhap} vì đã có lô thuốc phát sinh xuất bán hoặc xuất hủy (BR02).");
        }

        if (!string.IsNullOrWhiteSpace(lyDo))
        {
            var ghiChuHuy = $"Hủy phiếu: {lyDo.Trim()}";
            CapNhatGhiChu(string.IsNullOrWhiteSpace(GhiChu) ? ghiChuHuy : $"{GhiChu} | {ghiChuHuy}", thoiDiemHienTai);
        }

        TrangThai = TrangThaiChungTu.DaHuy;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    private void TinhLaiTienVat()
    {
        if (PhanTramVat > 0m)
        {
            decimal sauChietKhau = Math.Max(0m, TinhTamTinh() - SoTienChietKhau);
            SoTienVat = Math.Round(sauChietKhau * (PhanTramVat / 100m), 0, MidpointRounding.AwayFromZero);
        }
    }

    public decimal TinhTamTinh()
    {
        decimal tamTinh = 0m;
        foreach (var chiTiet in _danhSachChiTiet)
        {
            tamTinh += chiTiet.ThanhTien;
        }

        return tamTinh;
    }

    public override decimal TinhTongTien()
    {
        decimal tamTinh = TinhTamTinh();
        decimal sauChietKhau = Math.Max(0m, tamTinh - SoTienChietKhau);
        decimal tienVatHieuLuc = PhanTramVat > 0m
            ? Math.Round(sauChietKhau * (PhanTramVat / 100m), 0, MidpointRounding.AwayFromZero)
            : SoTienVat;
        return Math.Round(sauChietKhau + tienVatHieuLuc, 0, MidpointRounding.AwayFromZero);
    }

    public override void KiemTraBatBienNghiepVu()
    {
        if (IdNhaCungCap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu nhập chưa chọn nhà cung cấp hợp lệ.");
        }

        if (_danhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Phiếu nhập {MaPhieuNhap} phải có ít nhất một dòng thuốc chi tiết.");
        }

        foreach (var dong in _danhSachChiTiet)
        {
            dong.KiemTraHanDungKhiNhap(NgayLap);
        }

        decimal tamTinh = TinhTamTinh();
        if (SoTienChietKhau < 0m || SoTienChietKhau > tamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu("Chiết khấu phiếu nhập không được âm và không được vượt quá tạm tính.");
        }

        if (PhanTramVat < 0m || PhanTramVat > 100m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thuế suất VAT phải nằm trong khoảng 0% đến 100%.");
        }

        decimal tongTien = TinhTongTien();
        if (SoTienDaThanhToan < 0m || SoTienDaThanhToan > tongTien)
        {
            throw new NgoaiLeQuyTacNghiepVu("Số tiền đã thanh toán không được âm và không được vượt quá tổng tiền phiếu nhập.");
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
            $"Phiếu nhập NCC #{IdNhaCungCap}");
    }
}
