using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Dòng giỏ hàng tối giản phục vụ xem trước giảm giá theo phạm vi CTKM trên POS.
/// </summary>
public sealed record DongGioHangXemTruoc(int IdThuoc, int SoLuong, decimal? DonGia = null);

/// <summary>
/// Bản xem trước tính tiền động trên giao diện POS theo chiến lược giảm giá (IChienLuocGiamGiaStrategy).
/// </summary>
public sealed record KetQuaXemTruocGiamGia(
    string MaChienLuoc,
    string TenHienThiChienLuoc,
    decimal TamTinh,
    decimal SoTienGiam,
    decimal TongThanhToan,
    int DiemDuKien);

/// <summary>
/// Dịch vụ tra cứu, xem trước giảm giá và điều phối hủy hóa đơn (RBAC chặt tại tầng Service).
/// </summary>
public sealed class DichVuBanHang
{
    private readonly IKhoHoaDon _khoHoaDon;
    private readonly IKhoKhachHang _khoKhachHang;
    private readonly BoChonChienLuocGiamGia _boChonChienLuoc;
    private readonly ThanhToanFacade _thanhToanFacade;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly IDichVuTruyVanKho? _dichVuTruyVanKho;
    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;

    public DichVuBanHang(
        IKhoHoaDon khoHoaDon,
        IKhoKhachHang khoKhachHang,
        BoChonChienLuocGiamGia boChonChienLuoc,
        ThanhToanFacade thanhToanFacade,
        INguoiDungHienTai nguoiDungHienTai,
        IDichVuTruyVanKho? dichVuTruyVanKho = null,
        ICungCapCauHinhHeThong? cungCapCauHinh = null)
    {
        ArgumentNullException.ThrowIfNull(khoHoaDon);
        ArgumentNullException.ThrowIfNull(khoKhachHang);
        ArgumentNullException.ThrowIfNull(boChonChienLuoc);
        ArgumentNullException.ThrowIfNull(thanhToanFacade);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoHoaDon = khoHoaDon;
        _khoKhachHang = khoKhachHang;
        _boChonChienLuoc = boChonChienLuoc;
        _thanhToanFacade = thanhToanFacade;
        _nguoiDungHienTai = nguoiDungHienTai;
        _dichVuTruyVanKho = dichVuTruyVanKho;
        _cungCapCauHinh = cungCapCauHinh;
    }

    public HoaDon? LayTheoId(int idHoaDon)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (idHoaDon <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn phải lớn hơn 0.");
        }

        return _khoHoaDon.LayTheoId(idHoaDon);
    }

    public IReadOnlyList<HoaDon> TimKiemHoaDon(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idKhachHang = null,
        int? idNguoiLap = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Từ ngày không được lớn hơn đến ngày.");
        }

        return _khoHoaDon.TimKiem(tuNgay, denNgay, idKhachHang, idNguoiLap, trangThai, tuKhoa);
    }

    public IReadOnlyList<TomTatQuanLyHoaDonDto> TimKiemTomTatQuanLy(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null,
        PhuongThucThanhToan? phuongThucThanhToan = null,
        string? tuKhoa = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Từ ngày không được lớn hơn đến ngày.");
        }

        return _khoHoaDon.TimKiemTomTatQuanLy(tuNgay, denNgay, trangThai, phuongThucThanhToan, tuKhoa);
    }

    public ChiTietQuanLyHoaDonDto? LayChiTietQuanLy(int idHoaDon)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (idHoaDon <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn phải lớn hơn 0.");
        }

        return _khoHoaDon.LayChiTietQuanLy(idHoaDon);
    }

    public IReadOnlyList<IChienLuocGiamGiaStrategy> LayDanhSachChienLuocGiamGia(DateTime? taiNgay = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        return _boChonChienLuoc.LayTatCaChienLuocKemKhuyenMai(taiNgay);
    }

    /// <summary>
    /// Xem trước số tiền giảm giá và điểm dự kiến ngay khi người dùng thay đổi giỏ hàng hoặc chọn Strategy/CTKM trên POS.
    /// </summary>
    public KetQuaXemTruocGiamGia XemTruocGiamGia(
        decimal tamTinh,
        string? maChienLuoc,
        int? idKhachHang = null,
        DateTime? ngayBan = null,
        IReadOnlyList<DongGioHangXemTruoc>? danhSachMatHang = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);

        if (tamTinh < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tạm tính không được âm.");
        }

        IChienLuocGiamGiaStrategy chienLuoc = _boChonChienLuoc.ChonChienLuoc(maChienLuoc);
        KhachHang? khachHang = idKhachHang.HasValue ? _khoKhachHang.LayTheoId(idKhachHang.Value) : null;
        DateTime thoiDiemHieuLuc = ngayBan ?? DateTime.Now;

        var hoaDonXemTruoc = new HoaDon(
            maHoaDon: "PREVIEW",
            ngayLap: thoiDiemHieuLuc,
            idNguoiLap: idNguoiThucHien,
            idKhachHang: khachHang?.Id,
            tamTinh: tamTinh,
            soTienGiam: 0m);

        decimal soTienGiam;
        if (danhSachMatHang is { Count: > 0 }
            && _dichVuTruyVanKho is not null
            && chienLuoc.CanChiTietThuoc)
        {
            var banDoThuoc = new Dictionary<int, ThongTinTomTatThuocDto>();
            int idLoGia = 1;
            foreach (DongGioHangXemTruoc dong in danhSachMatHang)
            {
                if (dong is null)
                {
                    throw new NgoaiLeDuLieuKhongHopLe("Danh sách mặt hàng xem trước không được chứa phần tử null.");
                }
                if (dong.IdThuoc <= 0 || dong.SoLuong <= 0)
                {
                    continue;
                }

                if (!banDoThuoc.TryGetValue(dong.IdThuoc, out ThongTinTomTatThuocDto? thuoc))
                {
                    thuoc = _dichVuTruyVanKho.LayThongTinThuoc(dong.IdThuoc);
                    if (thuoc is null)
                    {
                        continue;
                    }

                    banDoThuoc[dong.IdThuoc] = thuoc;
                }

                decimal donGia = dong.DonGia is > 0m ? dong.DonGia.Value : thuoc.GiaNiemYet;
                if (donGia <= 0m)
                {
                    continue;
                }

                hoaDonXemTruoc.ThemDongChiTiet(
                    idThuoc: dong.IdThuoc,
                    idLoThuoc: idLoGia++,
                    soLuong: dong.SoLuong,
                    donGiaBanLichSu: donGia,
                    giaVonLichSu: 0m,
                    thoiDiemHienTai: thoiDiemHieuLuc);
            }

            soTienGiam = hoaDonXemTruoc.ChiTiet.Count > 0
                ? chienLuoc.TinhGiamGiaChoThuoc(hoaDonXemTruoc, khachHang, banDoThuoc)
                : chienLuoc.TinhGiamGia(hoaDonXemTruoc, khachHang);
        }
        else
        {
            soTienGiam = chienLuoc.TinhGiamGia(hoaDonXemTruoc, khachHang);
        }

        decimal tamTinhHieuLuc = hoaDonXemTruoc.ChiTiet.Count > 0 ? hoaDonXemTruoc.TamTinh : tamTinh;
        if (soTienGiam < 0m)
        {
            soTienGiam = 0m;
        }
        else if (soTienGiam > tamTinhHieuLuc)
        {
            soTienGiam = tamTinhHieuLuc;
        }

        decimal tongThanhToan = tamTinhHieuLuc - soTienGiam;
        int diemDuKien = khachHang is not null
            ? KhachHang.TinhDiemTuSoTien(tongThanhToan, _cungCapCauHinh?.HienTai.SoTienTrenMotDiemTichLuy)
            : 0;

        return new KetQuaXemTruocGiamGia(
            MaChienLuoc: chienLuoc.Ma,
            TenHienThiChienLuoc: chienLuoc.TenHienThi,
            TamTinh: tamTinhHieuLuc,
            SoTienGiam: soTienGiam,
            TongThanhToan: tongThanhToan,
            DiemDuKien: diemDuKien);
    }

    /// <summary>
    /// Hủy hóa đơn (UC08, BR09): chặn RBAC chỉ Admin ở dòng đầu tiên, ủy quyền Facade chạy ACID hoàn kho TV1 &amp; trừ điểm KH.
    /// </summary>
    public HoaDon HuyHoaDon(int idHoaDon, string lyDo, DateTime? thoiDiemHuy = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        return _thanhToanFacade.HuyHoaDon(idHoaDon, lyDo, thoiDiemHuy);
    }
}
