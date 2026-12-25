using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.MauThietKe;

// Facade điều phối giao dịch bán thuốc (UC07) và hủy hóa đơn (UC08) trong 1 ACID Transaction
public sealed class ThanhToanFacade
{
    private readonly IDichVuKho _dichVuKho;
    private readonly IDichVuTruyVanKho _dichVuTruyVanKho;
    private readonly IKhoHoaDon _khoHoaDon;
    private readonly IKhoKhachHang _khoKhachHang;
    private readonly BoChonChienLuocGiamGia _boChonChienLuoc;
    private readonly IDonViCongViec _donViCongViec;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly IKhoPhieuDoiTra? _khoPhieuDoiTra;
    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;
    private readonly IKhoKhuyenMai? _khoKhuyenMai;

    public ThanhToanFacade(
        IDichVuKho dichVuKho,
        IDichVuTruyVanKho dichVuTruyVanKho,
        IKhoHoaDon khoHoaDon,
        IKhoKhachHang khoKhachHang,
        BoChonChienLuocGiamGia boChonChienLuoc,
        IDonViCongViec donViCongViec,
        ITrucSuKienNhaThuoc trucSuKien,
        INguoiDungHienTai nguoiDungHienTai,
        IKhoPhieuDoiTra? khoPhieuDoiTra = null,
        ICungCapCauHinhHeThong? cungCapCauHinh = null,
        IKhoKhuyenMai? khoKhuyenMai = null)
    {
        ArgumentNullException.ThrowIfNull(dichVuKho);
        ArgumentNullException.ThrowIfNull(dichVuTruyVanKho);
        ArgumentNullException.ThrowIfNull(khoHoaDon);
        ArgumentNullException.ThrowIfNull(khoKhachHang);
        ArgumentNullException.ThrowIfNull(boChonChienLuoc);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(trucSuKien);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _dichVuKho = dichVuKho;
        _dichVuTruyVanKho = dichVuTruyVanKho;
        _khoHoaDon = khoHoaDon;
        _khoKhachHang = khoKhachHang;
        _boChonChienLuoc = boChonChienLuoc;
        _donViCongViec = donViCongViec;
        _trucSuKien = trucSuKien;
        _nguoiDungHienTai = nguoiDungHienTai;
        _khoPhieuDoiTra = khoPhieuDoiTra;
        _cungCapCauHinh = cungCapCauHinh;
        _khoKhuyenMai = khoKhuyenMai;
    }

    public KetQuaHoanTatBanHang HoanTatBanHang(YeuCauHoanTatBanHang yeuCau)
    {
        int idNguoiThucHien = BoKiemTraHopLeThanhToan.PhanQuyenVaKiemTraYeuCauBanHang(_nguoiDungHienTai, _cungCapCauHinh, yeuCau, out DateTime ngayBan);
        Dictionary<int, List<YeuCauDongBanHang>> nhomMatHang = BoKiemTraHopLeThanhToan.NhomVaKiemTraMatHang(yeuCau.DanhSachMatHang, out List<int> danhSachIdThuoc);
        (IChienLuocGiamGiaStrategy chienLuocGiamGia, KhuyenMai? khuyenMaiApDung) = BoApDungGiamGiaThanhToan.ChonVaKiemTraKhuyenMai(_boChonChienLuoc, yeuCau.MaChienLuocGiamGia, ngayBan);
        Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc = BoKiemTraHopLeThanhToan.NapThuocDangHoatDong(_dichVuTruyVanKho, danhSachIdThuoc);

        HoaDon hoaDon = ThucThiGiaoDichBanHang(
            yeuCau, idNguoiThucHien, ngayBan, nhomMatHang, danhSachIdThuoc,
            chienLuocGiamGia, khuyenMaiApDung, banDoThuoc,
            out KhachHang? khachHang, out HangKhachHang? hangTruocDo, out int diemTichLuyNhanDuoc);

        // Observer: chỉ phát sự kiện sau khi Transaction Commit thành công
        _trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(hoaDon.Id, hoaDon.MaHoaDon, hoaDon.IdKhachHang, hoaDon.TongThanhToan, ngayBan));

        return new KetQuaHoanTatBanHang(hoaDon, diemTichLuyNhanDuoc, hangTruocDo, khachHang?.HangKhachHang);
    }

    public HoaDon HuyHoaDon(int idHoaDon, string lyDo, DateTime? thoiDiemHuy = null)
    {
        int idNguoiThucHien = BoKiemTraHopLeThanhToan.KiemTraYeuCauHuy(_nguoiDungHienTai, idHoaDon, lyDo);
        DateTime thoiDiemHuyHieuLuc = thoiDiemHuy ?? DateTime.Now;

        HoaDon hoaDon;
        bool daHoanTatTruocDo;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            hoaDon = _khoHoaDon.LayTheoId(idHoaDon, _donViCongViec)
                ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy hóa đơn #{idHoaDon}.");

            daHoanTatTruocDo = hoaDon.TrangThai == TrangThaiChungTu.HoanTat;

            // BR09: cấm hủy lần 2 và kiểm tra thời hạn hủy cho phép
            hoaDon.Huy(_nguoiDungHienTai.VaiTro!.Value, idNguoiThucHien, thoiDiemHuyHieuLuc, lyDo, _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
            DamBaoKhongCoPhieuDoiTraHieuLuc(idHoaDon);

            ThucThiCapNhatHuyTrongGiaoDich(hoaDon, daHoanTatTruocDo, thoiDiemHuyHieuLuc);

            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        _trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(
            hoaDon.Id, hoaDon.MaHoaDon, hoaDon.IdKhachHang, hoaDon.TongThanhToan,
            thoiDiemHuyHieuLuc, hoaDon.LyDoHuy ?? lyDo.Trim(), daHoanTatTruocDo));

        return hoaDon;
    }

    private HoaDon ThucThiGiaoDichBanHang(
        YeuCauHoanTatBanHang yeuCau,
        int idNguoiThucHien,
        DateTime ngayBan,
        Dictionary<int, List<YeuCauDongBanHang>> nhomMatHang,
        List<int> danhSachIdThuoc,
        IChienLuocGiamGiaStrategy chienLuocGiamGia,
        KhuyenMai? khuyenMaiApDung,
        Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc,
        out KhachHang? khachHang,
        out HangKhachHang? hangTruocDo,
        out int diemTichLuyNhanDuoc)
    {
        khachHang = null;
        hangTruocDo = null;
        diemTichLuyNhanDuoc = 0;

        // ACID Transaction: trừ kho FEFO + lưu hóa đơn + cập nhật điểm trong 1 Unit of Work
        _donViCongViec.BatDauGiaoDich();
        try
        {
            khachHang = NapVaKiemTraKhachHangTrongGiaoDich(yeuCau.IdKhachHang, out hangTruocDo);

            if (khuyenMaiApDung is not null && _khoKhuyenMai is not null)
            {
                khuyenMaiApDung = _khoKhuyenMai.LayTheoMa(khuyenMaiApDung.MaKhuyenMai, _donViCongViec)
                    ?? throw new NgoaiLeQuyTacNghiepVu(
                        $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không còn tồn tại (BR14).");
                chienLuocGiamGia = new GiamGiaKhuyenMaiStrategy(khuyenMaiApDung);
            }

            BoApDungGiamGiaThanhToan.KiemTraDieuKienKhuyenMaiTrongGiaoDich(khuyenMaiApDung, khachHang, banDoThuoc, ngayBan);

            var hoaDon = new HoaDon(
                maHoaDon: yeuCau.MaHoaDon,
                ngayLap: ngayBan,
                idNguoiLap: idNguoiThucHien,
                idKhachHang: khachHang?.Id,
                phuongThucThanhToan: yeuCau.PhuongThucThanhToan,
                ghiChu: yeuCau.GhiChu,
                ngayTao: ngayBan);

            PhanBoVaThemDongHoaDon(hoaDon, danhSachIdThuoc, nhomMatHang, banDoThuoc, ngayBan, yeuCau.BoQuaKhoaCanHan);
            BoApDungGiamGiaThanhToan.ApDungGiamGiaHoaDon(yeuCau, hoaDon, khachHang, chienLuocGiamGia, banDoThuoc, _nguoiDungHienTai, _cungCapCauHinh, ngayBan);

            // BR10: tích điểm & thăng hạng thành viên
            if (khachHang is not null)
            {
                diemTichLuyNhanDuoc = khachHang.TichDiem(hoaDon.TongThanhToan, ngayBan, _cungCapCauHinh?.HienTai.SoTienTrenMotDiemTichLuy);
            }

            hoaDon.HoanTat(diemTichLuyNhanDuoc, ngayBan);
            _khoHoaDon.ThemMoi(hoaDon, _donViCongViec);

            if (khuyenMaiApDung is not null && hoaDon.SoTienGiam > 0m)
            {
                _khoKhuyenMai?.TangLuotSuDung(khuyenMaiApDung.Id, ngayBan, _donViCongViec);
            }

            if (khachHang is not null && (diemTichLuyNhanDuoc > 0 || yeuCau.SoDiemQuyDoi > 0))
            {
                _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, ngayBan, _donViCongViec);
            }

            _donViCongViec.XacNhanGiaoDich();
            return hoaDon;
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    private void PhanBoVaThemDongHoaDon(
        HoaDon hoaDon,
        List<int> danhSachIdThuoc,
        Dictionary<int, List<YeuCauDongBanHang>> nhomMatHang,
        Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc,
        DateTime ngayBan,
        bool boQuaKhoaCanHan)
    {
        foreach (int idThuoc in danhSachIdThuoc)
        {
            ThongTinTomTatThuocDto thuoc = banDoThuoc[idThuoc];
            int tongSoLuong = 0;
            bool coDonGiaTuyChinh = false;
            decimal tongDoanhThu = 0m;

            foreach (YeuCauDongBanHang dong in nhomMatHang[idThuoc])
            {
                int heSo = 1;
                decimal? donGiaChuan = null;

                if (dong.IdQuyDoiDonVi.HasValue)
                {
                    IReadOnlyList<ThongTinQuyDoiDonViDto> danhSachQuyDoi = _dichVuTruyVanKho.LayQuyDoiDonViThuoc(idThuoc);
                    if (danhSachQuyDoi.Count == 0)
                    {
                        throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy đơn vị quy đổi #{dong.IdQuyDoiDonVi.Value} cho thuốc '{thuoc.TenThuoc}'.");
                    }

                    ThongTinQuyDoiDonViDto quyDoi = danhSachQuyDoi.FirstOrDefault(mucQuyDoi => mucQuyDoi.Id == dong.IdQuyDoiDonVi.Value)
                        ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy đơn vị quy đổi #{dong.IdQuyDoiDonVi.Value} cho thuốc '{thuoc.TenThuoc}'.");
                    heSo = Math.Max(1, quyDoi.HeSoQuyDoi);
                    donGiaChuan = quyDoi.GiaBan;
                }
                else if (dong.DonGiaGhiDe.HasValue && dong.DonGiaGhiDe.Value > 0m && _cungCapCauHinh?.HienTai.ChoPhepNhanVienGiamGiaThuCong == true)
                {
                    donGiaChuan = dong.DonGiaGhiDe.Value;
                }

                int soLuongCoSo = checked(dong.SoLuong * heSo);
                tongSoLuong = checked(tongSoLuong + soLuongCoSo);
                if (donGiaChuan.HasValue)
                {
                    coDonGiaTuyChinh = true;
                    tongDoanhThu += dong.SoLuong * donGiaChuan.Value;
                }
                else
                {
                    tongDoanhThu += soLuongCoSo * thuoc.GiaNiemYet;
                }
            }

            decimal donGiaCoSoHieuLuc = coDonGiaTuyChinh
                ? Math.Round(tongDoanhThu / tongSoLuong, 2, MidpointRounding.AwayFromZero)
                : thuoc.GiaNiemYet;

            // FEFO: ưu tiên xuất lô có hạn sử dụng gần nhất
            IReadOnlyList<KetQuaPhanBoLo> phanBoLo = boQuaKhoaCanHan
                ? _dichVuKho.PhanBoVaTruKhoFefo(idThuoc, tongSoLuong, ngayBan, _donViCongViec, boQuaKhoaCanHan: true)
                : _dichVuKho.PhanBoVaTruKhoFefo(idThuoc, tongSoLuong, ngayBan, _donViCongViec);

            if (phanBoLo is null || phanBoLo.Count == 0)
            {
                throw new NgoaiLeKhongDuTonKho(idThuoc, tongSoLuong, 0);
            }

            foreach (KetQuaPhanBoLo lo in phanBoLo)
            {
                hoaDon.ThemDongChiTiet(lo.IdThuoc, lo.IdLoThuoc, lo.SoLuongPhanBo, donGiaCoSoHieuLuc, lo.GiaVonLichSu, ngayBan);
            }
        }
    }

    private void ThucThiCapNhatHuyTrongGiaoDich(
        HoaDon hoaDon,
        bool daHoanTatTruocDo,
        DateTime thoiDiemHuyHieuLuc)
    {
        IReadOnlyList<YeuCauHoanTonLo> yeuCauHoanTon = daHoanTatTruocDo
            ? hoaDon.ChiTiet.Select(dong => new YeuCauHoanTonLo(dong.IdLoThuoc, dong.SoLuong)).ToList().AsReadOnly()
            : Array.Empty<YeuCauHoanTonLo>();

        _khoHoaDon.CapNhatTrangThaiVaHuy(hoaDon, _donViCongViec);

        if (yeuCauHoanTon.Count > 0)
        {
            _dichVuKho.HoanTonLoThuoc(yeuCauHoanTon, _donViCongViec);
        }

        if (daHoanTatTruocDo && hoaDon.IdKhachHang.HasValue)
        {
            int diemCanTru = hoaDon.DiemTichLuyNhanDuoc;
            int diemCanHoan = BoApDungGiamGiaThanhToan.ThuTachSoDiemQuyDoi(hoaDon.MaChienLuocGiamGia, out int diemDaDoi)
                ? diemDaDoi
                : 0;

            if (diemCanTru > 0 || diemCanHoan > 0)
            {
                KhachHang? khachHang = NapKhachHangTrongGiaoDich(hoaDon.IdKhachHang.Value);
                if (khachHang is not null)
                {
                    int diemTruoc = khachHang.DiemTichLuy;
                    if (diemCanHoan > 0)
                    {
                        khachHang.HoanDiem(diemCanHoan, thoiDiemHuyHieuLuc);
                    }

                    if (diemCanTru > 0)
                    {
                        khachHang.TruDiem(diemCanTru, thoiDiemHuyHieuLuc);
                    }

                    if (khachHang.DiemTichLuy != diemTruoc)
                    {
                        _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, thoiDiemHuyHieuLuc, _donViCongViec);
                    }
                }
            }
        }

        if (daHoanTatTruocDo && _khoKhuyenMai is not null && BoApDungGiamGiaThanhToan.ThuTachMaKhuyenMai(hoaDon.MaChienLuocGiamGia, out string maKhuyenMai))
        {
            KhuyenMai? khuyenMai = _khoKhuyenMai.LayTheoMa(maKhuyenMai, _donViCongViec);
            if (khuyenMai is not null)
            {
                _khoKhuyenMai.GiamLuotSuDung(khuyenMai.Id, thoiDiemHuyHieuLuc, _donViCongViec);
            }
        }
    }

    private KhachHang? NapVaKiemTraKhachHangTrongGiaoDich(int? idKhachHang, out HangKhachHang? hangTruocDo)
    {
        hangTruocDo = null;
        if (!idKhachHang.HasValue) return null;

        KhachHang khachHang = NapKhachHangTrongGiaoDich(idKhachHang.Value)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy khách hàng #{idKhachHang.Value}.");

        if (!khachHang.DangHoatDong)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Khách hàng '{khachHang.HoTen}' đang ở trạng thái ngừng hoạt động.");
        }

        hangTruocDo = khachHang.HangKhachHang;
        return khachHang;
    }

    private KhachHang? NapKhachHangTrongGiaoDich(int idKhachHang)
        => _khoKhachHang.LayTheoId(idKhachHang, _donViCongViec);

    private void DamBaoKhongCoPhieuDoiTraHieuLuc(int idHoaDon)
    {
        if (_khoPhieuDoiTra is null) return;

        IReadOnlyList<PhieuDoiTra> phieuHienCo = _khoPhieuDoiTra.LayTheoIdHoaDonGoc(idHoaDon, _donViCongViec);
        if (phieuHienCo.Any(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat || phieu.TrangThai == TrangThaiChungTu.Nhap))
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể hủy hóa đơn đã phát sinh phiếu đổi trả hàng (BR09/BR15).");
        }
    }
}
