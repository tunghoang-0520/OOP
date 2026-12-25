using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Rich Domain Entity đại diện Phiếu Trả Hàng Thuốc (BFD 4.3, BR15).
/// Kế thừa ChungTuCoSo để tham gia đa hình xuyên phân hệ qua BoKiemToanChungTu (Cross-Module LSP, 0 cast).
/// Đóng gói chặt chẽ (0 public set mutable, danh sách chi tiết trả về IReadOnlyList&lt;ChiTietPhieuDoiTra&gt;).
/// </summary>
public sealed class PhieuDoiTra : ChungTuCoSo
{
    public const int SoNgayDoiTraToiDa = 7;
    public const int SoGioHuyToiDa = 24;

    private readonly List<ChiTietPhieuDoiTra> _danhSachChiTiet = [];
    private readonly bool _coTongTienHoanBanDau;

    public string MaPhieuDoiTra => MaChungTu;
    public int IdHoaDonGoc { get; private set; }
    public int? IdKhachHang { get; private set; }
    public string LyDo { get; private set; }
    public decimal TongTienHoan { get; private set; }
    public IReadOnlyList<ChiTietPhieuDoiTra> ChiTiet => _danhSachChiTiet.AsReadOnly();

    public override string MaLoaiChungTu => "RETURN";

    public PhieuDoiTra(
        string maPhieuDoiTra,
        int idHoaDonGoc,
        DateTime ngayLap,
        int idNguoiLap,
        string lyDo,
        int? idKhachHang = null,
        decimal tongTienHoan = 0m,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(maPhieuDoiTra, ngayLap, idNguoiLap, trangThai, ghiChu, id, ngayTao, ngayCapNhat)
    {
        if (idHoaDonGoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn gốc cần trả hàng phải lớn hơn 0.");
        }

        if (idKhachHang.HasValue && idKhachHang.Value <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khách hàng trên phiếu trả hàng không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do trả hàng thuốc không được để trống (BR15).");
        }

        if (tongTienHoan < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tổng tiền hoàn trả hàng không được âm.");
        }

        IdHoaDonGoc = idHoaDonGoc;
        IdKhachHang = idKhachHang;
        LyDo = lyDo.Trim();
        TongTienHoan = tongTienHoan;
        _coTongTienHoanBanDau = tongTienHoan > 0m;
    }

    public ChiTietPhieuDoiTra ThemDongChiTiet(
        int idThuoc,
        int idLoThuoc,
        int soLuongTra,
        decimal donGiaHoanLichSu,
        bool hoanTonVeKho = true,
        DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "Thêm dòng thuốc trả hàng");

        if (_danhSachChiTiet.Any(dongHienCo => dongHienCo.IdLoThuoc == idLoThuoc))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc #{idLoThuoc} đã tồn tại trong phiếu trả hàng {MaPhieuDoiTra}. Vui lòng gộp số lượng trên một dòng.");
        }

        var dong = new ChiTietPhieuDoiTra(
            idThuoc: idThuoc,
            idLoThuoc: idLoThuoc,
            soLuongTra: soLuongTra,
            donGiaHoanLichSu: donGiaHoanLichSu,
            hoanTonVeKho: hoanTonVeKho,
            idPhieuDoiTra: Id);

        _danhSachChiTiet.Add(dong);
        TinhLaiTong();
        DanhDauCapNhat(thoiDiemHienTai);
        return dong;
    }

    public void NapDongChiTietDaCo(ChiTietPhieuDoiTra dong)
    {
        ArgumentNullException.ThrowIfNull(dong);

        if (_danhSachChiTiet.Any(dongHienCo => dongHienCo.IdLoThuoc == dong.IdLoThuoc))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc #{dong.IdLoThuoc} bị trùng lặp khi nạp phiếu trả hàng {MaPhieuDoiTra}.");
        }

        _danhSachChiTiet.Add(dong);
        if (!_coTongTienHoanBanDau)
        {
            TinhLaiTong();
        }
    }

    /// <summary>
    /// BR15: Kiểm tra thời hạn trả hàng hợp lệ trong vòng &lt;= 7 ngày kể từ ngày lập hóa đơn gốc.
    /// </summary>
    public void DamBaoTrongThoiHanDoiTra(DateTime ngayLapHoaDonGoc, int? soNgayDoiTraToiDa = null)
    {
        if (NgayLap.Date < ngayLapHoaDonGoc.Date)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Ngày lập phiếu trả hàng ({NgayLap:dd/MM/yyyy}) không được trước ngày lập hóa đơn gốc ({ngayLapHoaDonGoc:dd/MM/yyyy}) (BR15).");
        }

        int gioiHanNgay = soNgayDoiTraToiDa is > 0 ? soNgayDoiTraToiDa.Value : SoNgayDoiTraToiDa;
        int soNgayDaQua = (NgayLap.Date - ngayLapHoaDonGoc.Date).Days;
        if (soNgayDaQua > gioiHanNgay)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Hóa đơn gốc lập ngày {ngayLapHoaDonGoc:dd/MM/yyyy} đã quá hạn trả hàng {gioiHanNgay} ngày (đã qua {soNgayDaQua} ngày) (BR15).");
        }
    }

    public void HoanTat(DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "Hoàn tất phiếu trả hàng");
        if (_danhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Phiếu trả hàng {MaPhieuDoiTra} phải có ít nhất một dòng thuốc trước khi hoàn tất (BR15).");
        }

        TinhLaiTong();
        KiemTraBatBienNghiepVu();
        TrangThai = TrangThaiChungTu.HoanTat;
        DanhDauCapNhat(thoiDiemHienTai ?? NgayLap);
    }

    /// <summary>
    /// BR15: Chỉ Admin được hủy phiếu trả hàng đã HoanTat trong vòng 24 giờ kể từ lúc lập.
    /// </summary>
    public void Huy(VaiTroNguoiDung vaiTroThucHien, DateTime thoiDiemHuy, string lyDo, int? soGioHuyToiDa = null)
    {
        if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                [VaiTroNguoiDung.QuanTriVien],
                vaiTroThucHien,
                "Chỉ quản trị viên (Admin) mới có quyền hủy phiếu trả hàng (BR15).");
        }

        if (thoiDiemHuy == default)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thời điểm hủy phiếu trả hàng không hợp lệ.");
        }

        if (TrangThai == TrangThaiChungTu.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiChungTu.DaHuy.ToString(),
                $"Phiếu trả hàng {MaPhieuDoiTra} đã ở trạng thái DaHuy, không thể hủy lặp lại.");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Bắt buộc nhập lý do khi hủy phiếu trả hàng.");
        }

        if (thoiDiemHuy < NgayLap)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thời điểm hủy không được sớm hơn thời điểm lập phiếu trả hàng.");
        }

        if (TrangThai == TrangThaiChungTu.HoanTat)
        {
            double soGioDaQua = (thoiDiemHuy - NgayLap).TotalHours;
            int gioiHanGio = soGioHuyToiDa is > 0 ? soGioHuyToiDa.Value : SoGioHuyToiDa;
            if (soGioDaQua > gioiHanGio)
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Không thể hủy phiếu trả hàng {MaPhieuDoiTra} do đã vượt quá giới hạn {gioiHanGio} giờ (BR15).");
            }
        }

        TrangThai = TrangThaiChungTu.DaHuy;
        string ghiChuHuy = $"[HỦY {thoiDiemHuy:dd/MM/yyyy HH:mm}] {lyDo.Trim()}";
        GhiChu = string.IsNullOrWhiteSpace(GhiChu) ? ghiChuHuy : $"{GhiChu} | {ghiChuHuy}";
        DanhDauCapNhat(thoiDiemHuy);
    }

    public override decimal TinhTongTien()
    {
        return TongTienHoan;
    }

    public override void KiemTraBatBienNghiepVu()
    {
        if (IdHoaDonGoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Phiếu trả hàng {MaPhieuDoiTra} thiếu tham chiếu hóa đơn gốc.");
        }

        if (string.IsNullOrWhiteSpace(LyDo))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Phiếu trả hàng {MaPhieuDoiTra} thiếu lý do trả hàng.");
        }

        if (TongTienHoan < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Tổng tiền hoàn của phiếu trả hàng {MaPhieuDoiTra} không được âm.");
        }

        if (TrangThai == TrangThaiChungTu.HoanTat && _danhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Phiếu trả hàng {MaPhieuDoiTra} ở trạng thái HoanTat phải có chi tiết thuốc.");
        }

        if (_danhSachChiTiet.Count > 0)
        {
            decimal mongDoi = _danhSachChiTiet.Sum(dong => dong.ThanhTienHoan);
            if (TongTienHoan != mongDoi)
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Bất biến tài chính vi phạm trên phiếu trả hàng {MaPhieuDoiTra}: TongTienHoan ({TongTienHoan:N0}) != tổng chi tiết ({mongDoi:N0}).");
            }
        }
    }

    public override TomTatSoCaiChungTu LayTomTatSoCai()
    {
        return new TomTatSoCaiChungTu(
            MaLoaiChungTu: MaLoaiChungTu,
            MaChungTu: MaChungTu,
            NgayLap: NgayLap,
            TrangThai: TrangThai,
            TongTien: TinhTongTien(),
            SoDongChiTiet: _danhSachChiTiet.Count,
            GhiChuTomTat: $"Trả hàng từ HĐ #{IdHoaDonGoc} | {LyDo}");
    }

    private void TinhLaiTong()
    {
        TongTienHoan = _danhSachChiTiet.Sum(dong => dong.ThanhTienHoan);
    }
}
