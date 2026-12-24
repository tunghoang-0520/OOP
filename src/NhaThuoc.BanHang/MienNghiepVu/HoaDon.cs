using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Chứng từ Hóa đơn bán thuốc kế thừa ChungTuCoSo (Cross-Module LSP #1).
/// Cài đặt Composition (IReadOnlyList), BR08 (bất biến tài chính &amp; snapshot giá) và BR09 (State Guard hủy 24h + RBAC Admin).
/// </summary>
public sealed class HoaDon : ChungTuCoSo
{
    public const int SoGioHuyToiDa = 24;
    public const string MaChienLuocGiamGiaMacDinh = "NONE";

    private readonly List<ChiTietHoaDon> _danhSachChiTiet = new();

    public string MaHoaDon => MaChungTu;
    public int? IdKhachHang { get; private set; }
    public PhuongThucThanhToan PhuongThucThanhToan { get; private set; }
    public string MaChienLuocGiamGia { get; private set; }
    public decimal TamTinh { get; private set; }
    public decimal SoTienGiam { get; private set; }
    public decimal TongThanhToan { get; private set; }
    public int DiemTichLuyNhanDuoc { get; private set; }
    public string? LyDoHuy { get; private set; }
    public int? IdNguoiHuy { get; private set; }
    public DateTime? ThoiDiemHuy { get; private set; }
    public IReadOnlyList<ChiTietHoaDon> ChiTiet => _danhSachChiTiet.AsReadOnly();
    public override string MaLoaiChungTu => "HD";

    public HoaDon(
        string maHoaDon,
        DateTime ngayLap,
        int idNguoiLap,
        int? idKhachHang = null,
        PhuongThucThanhToan phuongThucThanhToan = PhuongThucThanhToan.TienMat,
        string maChienLuocGiamGia = MaChienLuocGiamGiaMacDinh,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        decimal tamTinh = 0m,
        decimal soTienGiam = 0m,
        decimal? tongThanhToan = null,
        int diemTichLuyNhanDuoc = 0,
        string? lyDoHuy = null,
        int? idNguoiHuy = null,
        DateTime? thoiDiemHuy = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(maHoaDon, ngayLap, idNguoiLap, trangThai, ghiChu, id, ngayTao, ngayCapNhat)
    {
        if (idKhachHang.HasValue && idKhachHang.Value <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khách hàng trên hóa đơn phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(PhuongThucThanhToan), phuongThucThanhToan))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Phương thức thanh toán '{phuongThucThanhToan}' không hợp lệ.");
        }

        if (tamTinh < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tạm tính hóa đơn không được âm (BR08).");
        }

        if (soTienGiam < 0m || soTienGiam > tamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tiền giảm giá ({soTienGiam:#,##0} VNĐ) phải nằm trong khoảng [0, {tamTinh:#,##0} VNĐ] (BR08).");
        }

        decimal phaiTraMongDoi = tamTinh - soTienGiam;
        if (tongThanhToan.HasValue && tongThanhToan.Value != phaiTraMongDoi)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tổng thanh toán ({tongThanhToan.Value:#,##0} VNĐ) không khớp công thức TamTinh - SoTienGiam ({phaiTraMongDoi:#,##0} VNĐ) (BR08).");
        }

        if (diemTichLuyNhanDuoc < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy cộng từ hóa đơn không được âm.");
        }

        if (idNguoiHuy.HasValue && idNguoiHuy.Value <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã người hủy hóa đơn phải lớn hơn 0.");
        }

        if (thoiDiemHuy.HasValue && thoiDiemHuy.Value < ngayLap)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày hủy hóa đơn không được trước ngày lập hóa đơn.");
        }

        IdKhachHang = idKhachHang;
        PhuongThucThanhToan = phuongThucThanhToan;
        MaChienLuocGiamGia = ChuanHoaMaChienLuoc(maChienLuocGiamGia);
        TamTinh = tamTinh;
        SoTienGiam = soTienGiam;
        TongThanhToan = phaiTraMongDoi;
        DiemTichLuyNhanDuoc = diemTichLuyNhanDuoc;
        LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? null : lyDoHuy.Trim();
        IdNguoiHuy = idNguoiHuy;
        ThoiDiemHuy = thoiDiemHuy;
    }

    /// <summary>
    /// Thêm dòng chi tiết thuốc kèm snapshot giá bán &amp; giá vốn theo lô FEFO và tự cập nhật tạm tính (BR08).
    /// </summary>
    public ChiTietHoaDon ThemDongChiTiet(
        int idThuoc,
        int idLoThuoc,
        int soLuong,
        decimal donGiaBanLichSu,
        decimal giaVonLichSu,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "thêm chi tiết hóa đơn");

        if (_danhSachChiTiet.Any(dongHienCo => dongHienCo.IdLoThuoc == idLoThuoc))
        {
            throw new NgoaiLeQuyTacNghiepVu($"Lô thuốc #{idLoThuoc} đã tồn tại trong hóa đơn {MaHoaDon}.");
        }

        var dong = new ChiTietHoaDon(Id, idThuoc, idLoThuoc, soLuong, donGiaBanLichSu, giaVonLichSu, ngayTao: thoiDiemHienTai);
        _danhSachChiTiet.Add(dong);
        TinhLaiTaiChinh();
        DanhDauCapNhat(thoiDiemHienTai);
        return dong;
    }

    public void XoaDongChiTiet(int idLoThuoc, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "xóa chi tiết hóa đơn");

        var mucTieu = _danhSachChiTiet.FirstOrDefault(dongHienCo => dongHienCo.IdLoThuoc == idLoThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy dòng chi tiết lô #{idLoThuoc} trong hóa đơn {MaHoaDon}.");

        _danhSachChiTiet.Remove(mucTieu);
        TinhLaiTaiChinh();
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Nạp lại dòng chi tiết đã lưu từ CSDL khi tái dựng đối tượng (Repository hydration).
    /// </summary>
    public void NapDongChiTietDaCo(ChiTietHoaDon dong)
    {
        ArgumentNullException.ThrowIfNull(dong);

        if (_danhSachChiTiet.Any(dongHienCo => dongHienCo.IdLoThuoc == dong.IdLoThuoc))
        {
            throw new NgoaiLeQuyTacNghiepVu($"Lô thuốc #{dong.IdLoThuoc} bị trùng lặp khi nạp hóa đơn {MaHoaDon}.");
        }

        _danhSachChiTiet.Add(dong);
    }

    public void GanKhachHang(int? idKhachHang, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "gắn khách hàng");

        if (idKhachHang.HasValue && idKhachHang.Value <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khách hàng phải lớn hơn 0.");
        }

        IdKhachHang = idKhachHang;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void DoiPhuongThucThanhToan(PhuongThucThanhToan phuongThucThanhToan, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "đổi phương thức thanh toán");

        if (!Enum.IsDefined(typeof(PhuongThucThanhToan), phuongThucThanhToan))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Phương thức thanh toán '{phuongThucThanhToan}' không hợp lệ.");
        }

        PhuongThucThanhToan = phuongThucThanhToan;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Áp dụng số tiền giảm giá vào hóa đơn nháp và cưỡng chế bất biến 0 &lt;= SoTienGiam &lt;= TamTinh (BR08).
    /// </summary>
    public void ApDungSoTienGiam(
        decimal soTienGiam,
        string maChienLuoc = MaChienLuocGiamGiaMacDinh,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "áp dụng giảm giá");

        if (soTienGiam < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tiền giảm giá không được âm (BR08).");
        }

        if (soTienGiam > TamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tiền giảm giá ({soTienGiam:#,##0} VNĐ) không được vượt quá tạm tính ({TamTinh:#,##0} VNĐ) (BR08).");
        }

        SoTienGiam = soTienGiam;
        MaChienLuocGiamGia = ChuanHoaMaChienLuoc(maChienLuoc);
        TongThanhToan = TamTinh - SoTienGiam;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Áp dụng chính sách giảm giá đa hình qua GoF Strategy (IChienLuocGiamGiaStrategy) và bảo toàn bất biến BR08.
    /// </summary>
    public decimal ApDungGiamGia(IChienLuocGiamGiaStrategy chienLuoc, KhachHang? khachHang, DateTime? thoiDiemHienTai = null)
    {
        ArgumentNullException.ThrowIfNull(chienLuoc);
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "áp dụng chiến lược giảm giá");

        decimal tienGiam = chienLuoc.TinhGiamGia(this, khachHang);
        ApDungSoTienGiam(tienGiam, chienLuoc.Ma, thoiDiemHienTai);
        return tienGiam;
    }

    /// <summary>
    /// Hoàn tất thanh toán hóa đơn: chỉ cho phép chuyển Nhap -&gt; HoanTat khi thỏa mọi bất biến BR08.
    /// </summary>
    public void HoanTat(int diemThuong = 0, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "hoàn tất thanh toán hóa đơn");
        KiemTraBatBienNghiepVu();

        if (diemThuong < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy cộng cho hóa đơn không được âm.");
        }

        if (!IdKhachHang.HasValue && diemThuong > 0)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể ghi nhận điểm tích lũy cho hóa đơn khách vãng lai chưa gắn khách hàng.");
        }

        DiemTichLuyNhanDuoc = diemThuong;
        TrangThai = TrangThaiChungTu.HoanTat;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Hủy hóa đơn theo BR09:
    /// - Cấm hủy hóa đơn đã DaHuy (ném NgoaiLeChuyenTrangThaiKhongHopLe).
    /// - Hóa đơn HoanTat: chỉ Admin được phép hủy (ném NgoaiLeKhongCoQuyenTruyCap) và chỉ trong vòng 24 giờ kể từ NgayLap.
    /// </summary>
    public void Huy(VaiTroNguoiDung vaiTroThucHien, int idNguoiThucHien, DateTime thoiDiemHuy, string lyDo, int? soGioHuyToiDa = null)
    {
        if (idNguoiThucHien <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã người thực hiện hủy hóa đơn phải lớn hơn 0.");
        }

        if (thoiDiemHuy == default)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thời điểm hủy hóa đơn không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do hủy hóa đơn không được để trống.");
        }

        if (TrangThai == TrangThaiChungTu.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThaiChungTu.DaHuy.ToString(),
                TrangThaiChungTu.DaHuy.ToString(),
                $"Hóa đơn {MaHoaDon} đã bị hủy trước đó, không thể hủy lần thứ hai (BR09).");
        }

        if (TrangThai == TrangThaiChungTu.HoanTat)
        {
            if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
            {
                throw new NgoaiLeKhongCoQuyenTruyCap(
                    new[] { VaiTroNguoiDung.QuanTriVien },
                    vaiTroThucHien,
                    $"Chỉ Quản trị viên (Admin) mới được phép hủy hóa đơn đã thanh toán {MaHoaDon} (BR09).");
            }

            if (thoiDiemHuy < NgayLap)
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Thời điểm hủy ({thoiDiemHuy:dd/MM/yyyy HH:mm}) không được nhỏ hơn thời điểm lập hóa đơn ({NgayLap:dd/MM/yyyy HH:mm}).");
            }

            int gioiHanGio = soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa;
            TimeSpan khoangThoiGian = thoiDiemHuy - NgayLap;
            if (khoangThoiGian > TimeSpan.FromHours(gioiHanGio))
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Hóa đơn {MaHoaDon} đã quá thời hạn hủy {gioiHanGio} giờ kể từ thời điểm lập ({NgayLap:dd/MM/yyyy HH:mm}) (BR09).");
            }
        }
        else if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien && vaiTroThucHien != VaiTroNguoiDung.DuocSi)
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                new[] { VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi },
                vaiTroThucHien,
                $"Vai trò {vaiTroThucHien} không có quyền hủy hóa đơn nháp {MaHoaDon}.");
        }

        string lyDoDaCat = lyDo.Trim();
        if (lyDoDaCat.Length > 300)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do hủy hóa đơn không được vượt quá 300 ký tự.");
        }

        TrangThai = TrangThaiChungTu.DaHuy;
        LyDoHuy = lyDoDaCat;
        IdNguoiHuy = idNguoiThucHien;
        ThoiDiemHuy = thoiDiemHuy;
        DanhDauCapNhat(thoiDiemHuy);
    }

    /// <summary>
    /// Tổng giá vốn hàng bán (COGS) dựa trên snapshot GiaVonLichSu của từng lô FEFO.
    /// </summary>
    public decimal TinhTongGiaVon()
    {
        decimal tongGiaVon = 0m;
        foreach (ChiTietHoaDon dong in _danhSachChiTiet)
        {
            tongGiaVon += dong.TongGiaVon;
        }

        return tongGiaVon;
    }

    /// <summary>
    /// Lợi nhuận gộp của hóa đơn = Doanh thu thực (TongThanhToan) - Tổng giá vốn COGS (BC05).
    /// </summary>
    public decimal TinhLoiNhuanGop()
    {
        return TongThanhToan - TinhTongGiaVon();
    }

    public override decimal TinhTongTien()
    {
        return TongThanhToan;
    }

    public override void KiemTraBatBienNghiepVu()
    {
        if (_danhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Hóa đơn {MaHoaDon} phải có ít nhất một dòng thuốc chi tiết.");
        }

        decimal tamTinhMongDoi = 0m;
        foreach (ChiTietHoaDon dong in _danhSachChiTiet)
        {
            tamTinhMongDoi += dong.ThanhTien;
        }

        if (TamTinh != tamTinhMongDoi)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tạm tính của hóa đơn {MaHoaDon} ({TamTinh:#,##0} VNĐ) không khớp tổng chi tiết ({tamTinhMongDoi:#,##0} VNĐ) (BR08).");
        }

        if (SoTienGiam < 0m || SoTienGiam > TamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tiền giảm giá của hóa đơn {MaHoaDon} ({SoTienGiam:#,##0} VNĐ) vi phạm bất biến 0 <= SoTienGiam <= TamTinh (BR08).");
        }

        if (TongThanhToan != TamTinh - SoTienGiam)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Tổng thanh toán của hóa đơn {MaHoaDon} ({TongThanhToan:#,##0} VNĐ) không khớp TamTinh - SoTienGiam (BR08).");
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
            $"Hóa đơn | Giảm: {SoTienGiam:#,##0} VNĐ | TT: {PhuongThucThanhToan}");
    }

    private void TinhLaiTaiChinh()
    {
        decimal tamTinh = 0m;
        foreach (ChiTietHoaDon dong in _danhSachChiTiet)
        {
            tamTinh += dong.ThanhTien;
        }

        TamTinh = tamTinh;
        if (SoTienGiam > TamTinh)
        {
            SoTienGiam = 0m;
            MaChienLuocGiamGia = MaChienLuocGiamGiaMacDinh;
        }

        TongThanhToan = TamTinh - SoTienGiam;
    }

    private static string ChuanHoaMaChienLuoc(string? maChienLuoc)
    {
        if (string.IsNullOrWhiteSpace(maChienLuoc))
        {
            return MaChienLuocGiamGiaMacDinh;
        }

        string daCat = maChienLuoc.Trim();
        if (daCat.Length > 40)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã chiến lược giảm giá không được vượt quá 40 ký tự.");
        }

        return daCat;
    }
}
