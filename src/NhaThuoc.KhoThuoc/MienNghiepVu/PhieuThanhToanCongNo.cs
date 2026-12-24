using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Thực thể Phiếu thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Kế thừa ChungTuCoSo tham gia Cross-Module LSP (BoKiemToanChungTu).
/// </summary>
public sealed class PhieuThanhToanCongNo : ChungTuCoSo
{
    public const int SoGioChoPhepHuyToiDa = 24;

    public string MaPhieuThanhToan => MaChungTu;
    public DateTime NgayThanhToan => NgayLap;
    public int IdNhaCungCap { get; private set; }
    public decimal SoTienThanhToan { get; private set; }
    public PhuongThucThanhToan PhuongThucThanhToan { get; private set; }
    public string? SoChungTuThamChieu { get; private set; }
    public string? LyDoHuy { get; private set; }
    public int? IdNguoiHuy { get; private set; }
    public DateTime? ThoiDiemHuy { get; private set; }

    public PhieuThanhToanCongNo(
        string maPhieuThanhToan,
        DateTime ngayThanhToan,
        int idNhaCungCap,
        int idNguoiLap,
        decimal soTienThanhToan,
        PhuongThucThanhToan phuongThucThanhToan = PhuongThucThanhToan.ChuyenKhoan,
        string? soChungTuThamChieu = null,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        string? lyDoHuy = null,
        int? idNguoiHuy = null,
        DateTime? thoiDiemHuy = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(maPhieuThanhToan, ngayThanhToan, idNguoiLap, trangThai, ghiChu, id, ngayTao, ngayCapNhat)
    {
        if (idNhaCungCap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã nhà cung cấp thanh toán công nợ phải lớn hơn 0.");
        }

        if (soTienThanhToan <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (!Enum.IsDefined(typeof(PhuongThucThanhToan), phuongThucThanhToan))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Phương thức thanh toán '{phuongThucThanhToan}' không hợp lệ.");
        }

        if (thoiDiemHuy.HasValue && thoiDiemHuy.Value < ngayThanhToan)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thời điểm hủy phiếu chi không được nhỏ hơn ngày thanh toán.");
        }

        if (trangThai == TrangThaiChungTu.DaHuy && string.IsNullOrWhiteSpace(lyDoHuy))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu thanh toán công nợ đã hủy phải có lý do hủy.");
        }

        IdNhaCungCap = idNhaCungCap;
        SoTienThanhToan = soTienThanhToan;
        PhuongThucThanhToan = phuongThucThanhToan;
        SoChungTuThamChieu = string.IsNullOrWhiteSpace(soChungTuThamChieu) ? null : soChungTuThamChieu.Trim();
        LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? null : lyDoHuy.Trim();
        IdNguoiHuy = idNguoiHuy;
        ThoiDiemHuy = thoiDiemHuy;
    }

    public override string MaLoaiChungTu => "PCN";

    public override decimal TinhTongTien() => SoTienThanhToan;

    public override void KiemTraBatBienNghiepVu()
    {
        if (IdNhaCungCap <= 0)
        {
            throw new NgoaiLeQuyTacNghiepVu("Phiếu thanh toán công nợ phải gắn với một nhà cung cấp hợp lệ.");
        }

        if (SoTienThanhToan <= 0m)
        {
            throw new NgoaiLeQuyTacNghiepVu("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (TrangThai == TrangThaiChungTu.DaHuy && string.IsNullOrWhiteSpace(LyDoHuy))
        {
            throw new NgoaiLeQuyTacNghiepVu("Phiếu thanh toán công nợ đã hủy phải có lý do hủy.");
        }
    }

    public override TomTatSoCaiChungTu LayTomTatSoCai()
    {
        return new TomTatSoCaiChungTu(
            MaLoaiChungTu: MaLoaiChungTu,
            MaChungTu: MaPhieuThanhToan,
            NgayLap: NgayThanhToan,
            TrangThai: TrangThai,
            TongTien: SoTienThanhToan,
            SoDongChiTiet: 1,
            GhiChuTomTat: $"Chi nợ NCC #{IdNhaCungCap} ({PhuongThucThanhToan})");
    }

    /// <summary>
    /// Hoàn tất phiếu thanh toán công nợ: số tiền chi không được vượt công nợ hiện tại của NCC (BR13).
    /// </summary>
    public void HoanTat(decimal congNoNccHienTai, DateTime? thoiDiemHienTai = null)
    {
        DamBaoTrangThai(TrangThaiChungTu.Nhap, "Hoàn tất thanh toán công nợ");

        if (congNoNccHienTai <= 0m)
        {
            throw new NgoaiLeQuyTacNghiepVu("Nhà cung cấp hiện không còn dư nợ để thanh toán (BR13).");
        }

        if (SoTienThanhToan > congNoNccHienTai)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Số tiền thanh toán ({SoTienThanhToan:#,##0} VNĐ) vượt quá công nợ hiện tại ({congNoNccHienTai:#,##0} VNĐ) (BR13).");
        }

        TrangThai = TrangThaiChungTu.HoanTat;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ (BR13): cấm hủy 2 lần; phiếu đã HoanTat chỉ QuanTriVien hủy trong vòng 24 giờ.
    /// </summary>
    public void HuyPhieu(
        VaiTroNguoiDung vaiTroThucHien,
        int idNguoiThucHien,
        DateTime thoiDiemHuy,
        string lyDo,
        int? soGioChoPhepHuyToiDa = null)
    {
        if (idNguoiThucHien <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã người thực hiện hủy phiếu không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Lý do hủy phiếu thanh toán công nợ không được để trống.");
        }

        if (TrangThai == TrangThaiChungTu.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiChungTu.DaHuy.ToString(),
                $"Phiếu chi công nợ {MaPhieuThanhToan} đã bị hủy trước đó, không thể hủy lần 2.");
        }

        if (TrangThai == TrangThaiChungTu.HoanTat)
        {
            if (vaiTroThucHien != VaiTroNguoiDung.QuanTriVien)
            {
                throw new NgoaiLeKhongCoQuyenTruyCap(
                    [VaiTroNguoiDung.QuanTriVien],
                    vaiTroThucHien,
                    $"Chỉ Admin mới có quyền hủy phiếu thanh toán công nợ đã hoàn tất ({MaPhieuThanhToan}) (BR13).");
            }

            if (thoiDiemHuy < NgayThanhToan)
            {
                throw new NgoaiLeQuyTacNghiepVu("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
            }

            int soGioHieuLuc = soGioChoPhepHuyToiDa is > 0 ? soGioChoPhepHuyToiDa.Value : SoGioChoPhepHuyToiDa;
            double soGioDaTroiQua = (thoiDiemHuy - NgayThanhToan).TotalHours;
            if (soGioDaTroiQua > soGioHieuLuc)
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Phiếu chi {MaPhieuThanhToan} đã quá thời hạn hủy {soGioHieuLuc} giờ ({soGioDaTroiQua:0.##}h) (BR13).");
            }
        }

        TrangThai = TrangThaiChungTu.DaHuy;
        LyDoHuy = lyDo.Trim();
        IdNguoiHuy = idNguoiThucHien;
        ThoiDiemHuy = thoiDiemHuy;
        DanhDauCapNhat(thoiDiemHuy);
    }
}
