using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Hình thức giảm giá của chương trình khuyến mãi danh mục (BR14).
/// </summary>
public enum LoaiGiamGiaKhuyenMai : byte
{
    PhanTram = 1,
    SoTienCoDinh = 2
}

/// <summary>
/// Phạm vi áp dụng của chương trình khuyến mãi (toàn hóa đơn hoặc thuốc cụ thể).
/// </summary>
public enum PhamViApDungKhuyenMai : byte
{
    ToanHoaDon = 1,
    TheoThuoc = 2
}

/// <summary>
/// Rich Domain Entity đại diện Chương trình Khuyến mãi trong Danh mục (BFD 2.4, BR14).
/// Đóng gói hoàn toàn (0 public set mutable), cưỡng chế toàn bộ bất biến hiệu lực &amp; công thức decimal.
/// </summary>
public sealed class KhuyenMai : ThucTheCoSo
{
    public string MaKhuyenMai { get; private set; }
    public string TenChuongTrinh { get; private set; }
    public LoaiGiamGiaKhuyenMai LoaiGiamGia { get; private set; }
    public decimal GiaTriGiam { get; private set; }
    public decimal? GiamToiDa { get; private set; }
    public decimal DonHangToiThieu { get; private set; }
    public DateTime NgayBatDau { get; private set; }
    public DateTime NgayKetThuc { get; private set; }
    public bool DangHoatDong { get; private set; }
    public string? MoTa { get; private set; }
    public PhamViApDungKhuyenMai PhamViApDung { get; private set; }
    public int? IdThuocApDung { get; private set; }
    public HangKhachHang? HangKhachHangToiThieu { get; private set; }
    public int? GioiHanLuotDung { get; private set; }
    public int SoLuotDaDung { get; private set; }

    public KhuyenMai(
        string maKhuyenMai,
        string tenChuongTrinh,
        LoaiGiamGiaKhuyenMai loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donHangToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        bool dangHoatDong = true,
        string? moTa = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        PhamViApDungKhuyenMai phamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? idThuocApDung = null,
        HangKhachHang? hangKhachHangToiThieu = null,
        int? gioiHanLuotDung = null,
        int soLuotDaDung = 0)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (string.IsNullOrWhiteSpace(maKhuyenMai))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khuyến mãi không được để trống.");
        }

        string maChuanHoa = maKhuyenMai.Trim().ToUpperInvariant();
        if (maChuanHoa.Length > 30)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khuyến mãi không được vượt quá 30 ký tự.");
        }

        KiemTraGiaTriKhuyenMai(
            tenChuongTrinh,
            loaiGiamGia,
            giaTriGiam,
            giamToiDa,
            donHangToiThieu,
            ngayBatDau,
            ngayKetThuc,
            phamViApDung,
            idThuocApDung,
            hangKhachHangToiThieu,
            gioiHanLuotDung,
            soLuotDaDung);

        MaKhuyenMai = maChuanHoa;
        TenChuongTrinh = tenChuongTrinh.Trim();
        LoaiGiamGia = loaiGiamGia;
        GiaTriGiam = giaTriGiam;
        GiamToiDa = giamToiDa;
        DonHangToiThieu = donHangToiThieu;
        NgayBatDau = ngayBatDau.Date;
        NgayKetThuc = ngayKetThuc.Date;
        DangHoatDong = dangHoatDong;
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        PhamViApDung = phamViApDung;
        IdThuocApDung = idThuocApDung;
        HangKhachHangToiThieu = hangKhachHangToiThieu;
        GioiHanLuotDung = gioiHanLuotDung;
        SoLuotDaDung = soLuotDaDung;
    }

    public void CapNhatThongTin(
        string tenChuongTrinh,
        LoaiGiamGiaKhuyenMai loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donHangToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null,
        DateTime? thoiDiemHienTai = null,
        PhamViApDungKhuyenMai phamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? idThuocApDung = null,
        HangKhachHang? hangKhachHangToiThieu = null,
        int? gioiHanLuotDung = null,
        int? soLuotDaDung = null)
    {
        int soLuotHieuLuc = soLuotDaDung ?? SoLuotDaDung;

        KiemTraGiaTriKhuyenMai(
            tenChuongTrinh,
            loaiGiamGia,
            giaTriGiam,
            giamToiDa,
            donHangToiThieu,
            ngayBatDau,
            ngayKetThuc,
            phamViApDung,
            idThuocApDung,
            hangKhachHangToiThieu,
            gioiHanLuotDung,
            soLuotHieuLuc);

        TenChuongTrinh = tenChuongTrinh.Trim();
        LoaiGiamGia = loaiGiamGia;
        GiaTriGiam = giaTriGiam;
        GiamToiDa = giamToiDa;
        DonHangToiThieu = donHangToiThieu;
        NgayBatDau = ngayBatDau.Date;
        NgayKetThuc = ngayKetThuc.Date;
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        PhamViApDung = phamViApDung;
        IdThuocApDung = idThuocApDung;
        HangKhachHangToiThieu = hangKhachHangToiThieu;
        GioiHanLuotDung = gioiHanLuotDung;
        SoLuotDaDung = soLuotHieuLuc;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void KichHoat(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = true;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void VoHieuHoa(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = false;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public bool ConLuotSuDung()
    {
        return !GioiHanLuotDung.HasValue || SoLuotDaDung < GioiHanLuotDung.Value;
    }

    public bool DuDieuKienChoKhachHang(KhachHang? khachHang)
    {
        if (!HangKhachHangToiThieu.HasValue)
        {
            return true;
        }

        return khachHang is not null && khachHang.HangKhachHang >= HangKhachHangToiThieu.Value;
    }

    public void TangLuotSuDung(DateTime? thoiDiemHienTai = null)
    {
        if (GioiHanLuotDung.HasValue && SoLuotDaDung >= GioiHanLuotDung.Value)
        {
            throw new NgoaiLeQuyTacNghiepVu("Chương trình khuyến mãi đã hết lượt sử dụng.");
        }

        SoLuotDaDung++;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void GiamLuotSuDung(DateTime? thoiDiemHienTai = null)
    {
        if (SoLuotDaDung > 0)
        {
            SoLuotDaDung--;
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// BR14: Kiểm tra chương trình đang kích hoạt, còn lượt sử dụng và nằm trong [NgayBatDau, NgayKetThuc] theo ngày bán.
    /// </summary>
    public bool CoHieuLucNgay(DateTime ngayBan)
    {
        DateTime ngay = ngayBan.Date;
        return DangHoatDong && ngay >= NgayBatDau.Date && ngay <= NgayKetThuc.Date && ConLuotSuDung();
    }

    /// <summary>
    /// BR14: Kiểm tra đủ điều kiện áp dụng tại ngày bán và mức tạm tính hóa đơn.
    /// </summary>
    public bool DuDieuKienTai(DateTime ngayBan, decimal tamTinh)
    {
        return CoHieuLucNgay(ngayBan) && tamTinh >= DonHangToiThieu;
    }

    /// <summary>
    /// BR14: Tính tiền giảm giá chính xác bằng kiểu decimal (MidpointRounding.AwayFromZero),
    /// chặn trần GiamToiDa (nếu có) và không bao giờ vượt quá số tiền tính giảm.
    /// </summary>
    public decimal TinhSoTienGiam(DateTime ngayBan, decimal tamTinh, decimal? tamTinhKiemTraDieuKien = null)
    {
        if (tamTinh < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tạm tính hóa đơn không được âm.");
        }

        decimal giaTriKiemTra = tamTinhKiemTraDieuKien ?? tamTinh;
        if (giaTriKiemTra < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tạm tính hóa đơn kiểm tra điều kiện không được âm.");
        }

        if (!DuDieuKienTai(ngayBan, giaTriKiemTra))
        {
            return 0m;
        }

        return TinhGiamGiaNoiBo(tamTinh);
    }

    /// <summary>
    /// Tính tiền giảm giá theo danh sách dòng hàng và hạng khách hàng.
    /// Khi phạm vi áp dụng là TheoThuoc, chỉ tính trên thuốc không kê đơn (!LaThuocKeDon) khớp mục tiêu.
    /// </summary>
    public decimal TinhSoTienGiamChoDanhSachHang(
        DateTime ngayBan,
        IReadOnlyList<(ThongTinTomTatThuocDto Thuoc, decimal ThanhTien)> danhSachHang,
        KhachHang? khachHang,
        decimal? tamTinhKiemTraDieuKien = null)
    {
        ArgumentNullException.ThrowIfNull(danhSachHang);

        decimal tongTamTinh = 0m;
        decimal tamTinhDuDieuKien = 0m;

        for (int chiSo = 0; chiSo < danhSachHang.Count; chiSo++)
        {
            (ThongTinTomTatThuocDto thuoc, decimal thanhTien) = danhSachHang[chiSo];
            if (thuoc is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Thông tin thuốc trong danh sách tính giảm giá không được null.");
            }
            if (thanhTien < 0m)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Thành tiền dòng hàng không được âm.");
            }

            tongTamTinh += thanhTien;

            if (PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon)
            {
                continue;
            }

            if (thuoc.LaThuocKeDon)
            {
                continue;
            }

            bool khop = PhamViApDung switch
            {
                PhamViApDungKhuyenMai.TheoThuoc => thuoc.IdThuoc == IdThuocApDung,
                _ => false
            };

            if (khop)
            {
                tamTinhDuDieuKien += thanhTien;
            }
        }

        decimal giaTriKiemTra = tamTinhKiemTraDieuKien ?? tongTamTinh;
        if (giaTriKiemTra < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tạm tính hóa đơn kiểm tra điều kiện không được âm.");
        }

        if (!DuDieuKienTai(ngayBan, giaTriKiemTra) || !DuDieuKienChoKhachHang(khachHang))
        {
            return 0m;
        }

        decimal tamTinhApDung = PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon
            ? tongTamTinh
            : tamTinhDuDieuKien;

        if (tamTinhApDung <= 0m)
        {
            return 0m;
        }

        return TinhGiamGiaNoiBo(tamTinhApDung);
    }

    private decimal TinhGiamGiaNoiBo(decimal tamTinhApDung)
    {
        decimal giamTho = LoaiGiamGia switch
        {
            LoaiGiamGiaKhuyenMai.PhanTram => Math.Round(tamTinhApDung * (GiaTriGiam / 100m), 0, MidpointRounding.AwayFromZero),
            LoaiGiamGiaKhuyenMai.SoTienCoDinh => Math.Round(GiaTriGiam, 0, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (GiamToiDa.HasValue)
        {
            giamTho = Math.Min(giamTho, GiamToiDa.Value);
        }

        return Math.Min(giamTho, tamTinhApDung);
    }

    public string LayTomTatGiamGia()
    {
        string giaTriText = LoaiGiamGia == LoaiGiamGiaKhuyenMai.PhanTram
            ? $"-{GiaTriGiam:0.##}%"
            : $"-{GiaTriGiam:#,##0}đ";

        string tranText = GiamToiDa.HasValue ? $", tối đa {GiamToiDa.Value:#,##0}đ" : string.Empty;
        string donToiThieuText = DonHangToiThieu > 0m ? $", đơn ≥ {DonHangToiThieu:#,##0}đ" : string.Empty;
        return $"{giaTriText}{tranText}{donToiThieuText}";
    }

    private static void KiemTraGiaTriKhuyenMai(
        string tenChuongTrinh,
        LoaiGiamGiaKhuyenMai loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donHangToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        PhamViApDungKhuyenMai phamViApDung,
        int? idThuocApDung,
        HangKhachHang? hangKhachHangToiThieu,
        int? gioiHanLuotDung,
        int soLuotDaDung)
    {
        if (string.IsNullOrWhiteSpace(tenChuongTrinh))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên chương trình khuyến mãi không được để trống.");
        }

        if (tenChuongTrinh.Trim().Length > 150)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên chương trình khuyến mãi không được vượt quá 150 ký tự.");
        }

        if (!Enum.IsDefined(loaiGiamGia))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Loại giảm giá khuyến mãi không hợp lệ.");
        }

        if (giaTriGiam <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giá trị giảm của chương trình khuyến mãi phải lớn hơn 0 (BR14).");
        }

        if (loaiGiamGia == LoaiGiamGiaKhuyenMai.PhanTram && giaTriGiam > 100m)
        {
            throw new NgoaiLeQuyTacNghiepVu("Tỷ lệ giảm theo phần trăm phải nằm trong khoảng (0, 100]% (BR14).");
        }

        if (giamToiDa.HasValue && giamToiDa.Value <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mức giảm tối đa (nếu thiết lập) phải lớn hơn 0.");
        }

        if (donHangToiThieu < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giá trị đơn tối thiểu không được âm.");
        }

        if (ngayBatDau == default || ngayKetThuc == default)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày bắt đầu và ngày kết thúc khuyến mãi phải hợp lệ.");
        }

        if (ngayKetThuc.Date < ngayBatDau.Date)
        {
            throw new NgoaiLeQuyTacNghiepVu("Ngày kết thúc khuyến mãi phải lớn hơn hoặc bằng ngày bắt đầu (BR14).");
        }

        if (!Enum.IsDefined(phamViApDung))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phạm vi áp dụng khuyến mãi không hợp lệ.");
        }

        switch (phamViApDung)
        {
            case PhamViApDungKhuyenMai.ToanHoaDon:
                if (idThuocApDung.HasValue)
                {
                    throw new NgoaiLeDuLieuKhongHopLe("Khuyến mãi áp dụng toàn hóa đơn không được chỉ định thuốc cụ thể.");
                }
                break;

            case PhamViApDungKhuyenMai.TheoThuoc:
                if (!idThuocApDung.HasValue || idThuocApDung.Value <= 0)
                {
                    throw new NgoaiLeDuLieuKhongHopLe("Khuyến mãi theo thuốc phải chỉ định IdThuocApDung hợp lệ.");
                }
                break;
        }

        if (hangKhachHangToiThieu.HasValue && !Enum.IsDefined(hangKhachHangToiThieu.Value))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Hạng thành viên tối thiểu không hợp lệ.");
        }

        if (gioiHanLuotDung.HasValue && gioiHanLuotDung.Value <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giới hạn lượt sử dụng (nếu thiết lập) phải lớn hơn 0.");
        }

        if (soLuotDaDung < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượt đã sử dụng không được âm.");
        }

        if (gioiHanLuotDung.HasValue && soLuotDaDung > gioiHanLuotDung.Value)
        {
            throw new NgoaiLeQuyTacNghiepVu("Số lượt đã sử dụng không được vượt quá giới hạn lượt sử dụng.");
        }
    }
}
