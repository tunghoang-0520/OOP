using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Thuc the Khach hang ke thua DoiTuongNguoiCoSo (cay ke thua LSP #2).
/// Cai dat BR10 (tich/tru diem &amp; tu dong thang/ha hang).
/// </summary>
public sealed class KhachHang : DoiTuongNguoiCoSo
{
    public const decimal SoTienTrenMotDiem = 10_000m;
    public const int DiemToiThieuHangBac = 100;
    public const int DiemToiThieuHangVang = 500;
    public const int DiemToiThieuHangVip = 1000;

    public string MaKhachHang => MaDoiTuong;
    public DateTime? NgaySinh { get; private set; }
    public byte? GioiTinh { get; private set; }
    public string? SoCccd { get; private set; }
    public string? SoTheBhyt { get; private set; }
    public string? GhiChuDiUng { get; private set; }
    public int DiemTichLuy { get; private set; }
    public HangKhachHang HangKhachHang { get; private set; }

    public KhachHang(
        string maKhachHang,
        string hoTen,
        string? soDienThoai = null,
        int diemTichLuy = 0,
        HangKhachHang? hangKhachHang = null,
        bool dangHoatDong = true,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        DateTime? ngaySinh = null,
        byte? gioiTinh = null,
        string? diaChi = null,
        string? soCccd = null,
        string? soTheBhyt = null,
        string? ghiChuDiUng = null)
        : base(maKhachHang, hoTen, soDienThoai, email: null, diaChi: diaChi, dangHoatDong, id, ngayTao, ngayCapNhat)
    {
        if (diemTichLuy < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy của khách hàng không được âm.");
        }

        NgaySinh = ngaySinh?.Date;
        GioiTinh = KiemTraGioiTinh(gioiTinh);
        SoCccd = ChuanHoaChuoiTuyChon(soCccd);
        SoTheBhyt = ChuanHoaChuoiTuyChon(soTheBhyt);
        GhiChuDiUng = ChuanHoaChuoiTuyChon(ghiChuDiUng);
        DiemTichLuy = diemTichLuy;

        HangKhachHang hangMongDoi = TinhHang(diemTichLuy);
        if (hangKhachHang.HasValue)
        {
            if (!Enum.IsDefined(typeof(HangKhachHang), hangKhachHang.Value))
            {
                throw new NgoaiLeDuLieuKhongHopLe($"Hạng thành viên '{hangKhachHang.Value}' không hợp lệ.");
            }

            if (hangKhachHang.Value != hangMongDoi)
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Hạng thành viên ({hangKhachHang.Value}) không khớp điểm tích lũy ({diemTichLuy} điểm -> {hangMongDoi}) (BR10).");
            }
        }

        HangKhachHang = hangMongDoi;
    }

    /// <summary>
    /// Cập nhật toàn bộ hồ sơ hành chính và lâm sàng (dị ứng, BHYT) của khách hàng.
    /// </summary>
    public void CapNhatHoSo(
        string hoTen,
        string? soDienThoai,
        string? diaChi,
        DateTime? ngaySinh,
        byte? gioiTinh,
        string? soCccd,
        string? soTheBhyt,
        string? ghiChuDiUng,
        DateTime? thoiDiemHienTai = null)
    {
        CapNhatThongTinLienHe(hoTen, soDienThoai, Email, diaChi, thoiDiemHienTai);
        NgaySinh = ngaySinh?.Date;
        GioiTinh = KiemTraGioiTinh(gioiTinh);
        SoCccd = ChuanHoaChuoiTuyChon(soCccd);
        SoTheBhyt = ChuanHoaChuoiTuyChon(soTheBhyt);
        GhiChuDiUng = ChuanHoaChuoiTuyChon(ghiChuDiUng);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    private static byte? KiemTraGioiTinh(byte? gioiTinh)
    {
        if (gioiTinh.HasValue && gioiTinh.Value is not (1 or 2 or 3))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giới tính không hợp lệ (chấp nhận 1: Nam, 2: Nữ, 3: Khác).");
        }

        return gioiTinh;
    }

    private static string? ChuanHoaChuoiTuyChon(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();

    /// <summary>
    /// Quy đổi điểm tích lũy sang hạng thành viên theo BR10:
    /// CoBan (&lt; 100), Bac (100..499), Vang (500..999), VIP (&gt;= 1000).
    /// </summary>
    public static HangKhachHang TinhHang(int diem)
    {
        if (diem < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Điểm tích lũy không được âm.");
        }

        if (diem >= DiemToiThieuHangVip)
        {
            return HangKhachHang.VIP;
        }

        if (diem >= DiemToiThieuHangVang)
        {
            return HangKhachHang.Vang;
        }

        if (diem >= DiemToiThieuHangBac)
        {
            return HangKhachHang.Bac;
        }

        return HangKhachHang.CoBan;
    }

    /// <summary>
    /// Quy đổi số tiền thanh toán thành số điểm tích lũy (1 điểm / 10.000 VNĐ — BR10).
    /// </summary>
    public static int TinhDiemTuSoTien(decimal soTienThanhToan, decimal? soTienTrenMotDiem = null)
    {
        if (soTienThanhToan < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền thanh toán để tích điểm không được âm.");
        }

        decimal mucHieuLuc = soTienTrenMotDiem is > 0m ? soTienTrenMotDiem.Value : SoTienTrenMotDiem;
        return (int)decimal.Floor(soTienThanhToan / mucHieuLuc);
    }

    /// <summary>
    /// Tích điểm từ số tiền thanh toán và tự động thăng hạng thành viên (BR10).
    /// Trả về số điểm thực tế vừa được cộng.
    /// </summary>
    public int TichDiem(decimal soTienThanhToan, DateTime? thoiDiemHienTai = null, decimal? soTienTrenMotDiem = null)
    {
        int diemCong = TinhDiemTuSoTien(soTienThanhToan, soTienTrenMotDiem);
        if (diemCong == 0)
        {
            return 0;
        }

        DiemTichLuy = checked(DiemTichLuy + diemCong);
        HangKhachHang = TinhHang(DiemTichLuy);
        DanhDauCapNhat(thoiDiemHienTai);
        return diemCong;
    }

    /// <summary>
    /// Trừ điểm khi hủy hóa đơn và tự động tính lại hạng thành viên, bảo đảm điểm không âm (BR10).
    /// Trả về số điểm thực tế đã bị trừ.
    /// </summary>
    public int TruDiem(int diem, DateTime? thoiDiemHienTai = null)
    {
        if (diem < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số điểm trừ không được âm.");
        }

        if (diem == 0 || DiemTichLuy == 0)
        {
            return 0;
        }

        int diemThucTru = Math.Min(DiemTichLuy, diem);
        DiemTichLuy -= diemThucTru;
        HangKhachHang = TinhHang(DiemTichLuy);
        DanhDauCapNhat(thoiDiemHienTai);
        return diemThucTru;
    }

    /// <summary>
    /// Hoàn lại điểm đã quy đổi khi hủy hóa đơn và tự động tính lại hạng thành viên (BR09/BR10).
    /// Trả về số điểm thực tế đã được hoàn.
    /// </summary>
    public int HoanDiem(int diem, DateTime? thoiDiemHienTai = null)
    {
        if (diem < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số điểm hoàn lại không được âm.");
        }

        if (diem == 0)
        {
            return 0;
        }

        DiemTichLuy = checked(DiemTichLuy + diem);
        HangKhachHang = TinhHang(DiemTichLuy);
        DanhDauCapNhat(thoiDiemHienTai);
        return diem;
    }

    public override string LayHoSoHienThi()
    {
        string trangThai = DangHoatDong ? "Hoạt động" : "Ngừng theo dõi";
        return $"[Khách hàng] {MaKhachHang} - {HoTen} | Hạng: {HangKhachHang} ({DiemTichLuy} điểm) | {trangThai}";
    }

    public override string LayTomTatLienHe()
    {
        return $"{base.LayTomTatLienHe()} | Hạng: {HangKhachHang} ({DiemTichLuy} điểm)";
    }
}
