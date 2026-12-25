using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

// Đổi/trả thuốc xuyên phân hệ TV1 (BanHang) ↔ TV2 (KhoThuoc) trong 1 ACID Transaction (BR15)
public sealed class DichVuDoiTra
{
    private readonly IKhoPhieuDoiTra _khoPhieuDoiTra;
    private readonly IKhoHoaDon _khoHoaDon;
    private readonly IKhoKhachHang _khoKhachHang;
    private readonly IDichVuKho _dichVuKho;
    private readonly IDichVuTruyVanKho? _dichVuTruyVanKho;
    private readonly IDonViCongViec _donViCongViec;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;

    public DichVuDoiTra(
        IKhoPhieuDoiTra khoPhieuDoiTra,
        IKhoHoaDon khoHoaDon,
        IKhoKhachHang khoKhachHang,
        IDichVuKho dichVuKho,
        IDonViCongViec donViCongViec,
        ITrucSuKienNhaThuoc trucSuKien,
        INguoiDungHienTai nguoiDungHienTai,
        IDichVuTruyVanKho? dichVuTruyVanKho = null,
        ICungCapCauHinhHeThong? cungCapCauHinh = null)
    {
        ArgumentNullException.ThrowIfNull(khoPhieuDoiTra);
        ArgumentNullException.ThrowIfNull(khoHoaDon);
        ArgumentNullException.ThrowIfNull(khoKhachHang);
        ArgumentNullException.ThrowIfNull(dichVuKho);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(trucSuKien);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoPhieuDoiTra = khoPhieuDoiTra;
        _khoHoaDon = khoHoaDon;
        _khoKhachHang = khoKhachHang;
        _dichVuKho = dichVuKho;
        _dichVuTruyVanKho = dichVuTruyVanKho;
        _donViCongViec = donViCongViec;
        _trucSuKien = trucSuKien;
        _nguoiDungHienTai = nguoiDungHienTai;
        _cungCapCauHinh = cungCapCauHinh;
    }

    public PhieuDoiTra? LayTheoId(int idPhieuDoiTra)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        if (idPhieuDoiTra <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả phải lớn hơn 0.");
        return _khoPhieuDoiTra.LayTheoId(idPhieuDoiTra);
    }

    public IReadOnlyList<PhieuDoiTra> TimKiem(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idHoaDonGoc = null,
        TrangThaiChungTu? trangThai = null,
        string? tuKhoa = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Từ ngày lọc phiếu đổi trả không được lớn hơn đến ngày.");
        }

        return _khoPhieuDoiTra.TimKiem(tuNgay, denNgay, idHoaDonGoc, trangThai, tuKhoa);
    }

    public IReadOnlyList<DongHoaDonCoTheDoiTraDto> LayCacDongCoTheDoiTra(int idHoaDonGoc)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        if (idHoaDonGoc <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn gốc phải lớn hơn 0.");

        HoaDon hoaDon = _khoHoaDon.LayTheoId(idHoaDonGoc)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy hóa đơn gốc #{idHoaDonGoc}.");

        if (hoaDon.TrangThai != TrangThaiChungTu.HoanTat)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Chỉ được lập đổi trả cho hóa đơn đang ở trạng thái HoanTat (hóa đơn {hoaDon.MaHoaDon} đang {hoaDon.TrangThai}) (BR15).");
        }

        IReadOnlyDictionary<int, int> daTraTheoLo = _khoPhieuDoiTra.LaySoLuongDaTraTheoHoaDon(idHoaDonGoc);
        bool coGiamGia = hoaDon.TamTinh > 0m && hoaDon.SoTienGiam > 0m;

        var danhSach = new List<DongHoaDonCoTheDoiTraDto>(hoaDon.ChiTiet.Count);
        foreach (ChiTietHoaDon dong in hoaDon.ChiTiet)
        {
            int daTra = daTraTheoLo.GetValueOrDefault(dong.IdLoThuoc, 0);
            int conLai = Math.Max(0, dong.SoLuong - daTra);
            decimal donGiaHoan = coGiamGia
                ? Math.Round((dong.DonGiaBanLichSu * hoaDon.TongThanhToan) / hoaDon.TamTinh, 0, MidpointRounding.AwayFromZero)
                : dong.DonGiaBanLichSu;
            ThongTinTomTatThuocDto? thuoc = _dichVuTruyVanKho?.LayThongTinThuoc(dong.IdThuoc);

            danhSach.Add(new DongHoaDonCoTheDoiTraDto(
                dong.IdThuoc, dong.IdLoThuoc, dong.SoLuong, daTra, conLai,
                dong.DonGiaBanLichSu, donGiaHoan, thuoc?.TenThuoc,
                thuoc?.DieuKienBaoQuan ?? "Thường", thuoc?.DuocPhepDoiTra ?? true));
        }

        return danhSach.AsReadOnly();
    }

    public KetQuaDoiTra TaoVaHoanTatDoiTra(YeuCauTaoPhieuDoiTra yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        ArgumentNullException.ThrowIfNull(yeuCau);

        DateTime ngayDoiTra = yeuCau.NgayDoiTra ?? DateTime.Now;
        PhieuDoiTra phieuDoiTra;
        List<YeuCauHoanTonLo> danhSachHoanTon;
        int soDiemDaTru = 0;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            HoaDon hoaDonGoc = KiemTraVaNapHoaDonGoc(yeuCau);
            phieuDoiTra = new PhieuDoiTra(
                maPhieuDoiTra: yeuCau.MaPhieuDoiTra,
                idHoaDonGoc: hoaDonGoc.Id,
                ngayLap: ngayDoiTra,
                idNguoiLap: idNguoiThucHien,
                lyDo: yeuCau.LyDo,
                idKhachHang: hoaDonGoc.IdKhachHang,
                ghiChu: yeuCau.GhiChu,
                ngayTao: ngayDoiTra);

            // BR15: kiểm tra thời hạn đổi trả theo cấu hình
            phieuDoiTra.DamBaoTrongThoiHanDoiTra(hoaDonGoc.NgayLap, _cungCapCauHinh?.HienTai.SoNgayChoPhepDoiTra);

            TaoCacDongDoiTra(yeuCau.DanhSachMatHang, hoaDonGoc, phieuDoiTra, ngayDoiTra, out danhSachHoanTon, out List<YeuCauHoanTonLo> danhSachHangLoi);

            ThucThiCapNhatDoiTraTrongGiaoDich(phieuDoiTra, hoaDonGoc, danhSachHoanTon, danhSachHangLoi, idNguoiThucHien, ngayDoiTra, out soDiemDaTru);

            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        // Observer: chỉ phát sự kiện sau khi Commit thành công
        _trucSuKien.PhatSuKien(new SuKienPhieuDoiTraHoanTat(
            phieuDoiTra.Id, phieuDoiTra.MaPhieuDoiTra, phieuDoiTra.IdHoaDonGoc,
            phieuDoiTra.IdKhachHang, phieuDoiTra.TongTienHoan, danhSachHoanTon.Count > 0, ngayDoiTra));

        return new KetQuaDoiTra(phieuDoiTra, soDiemDaTru, danhSachHoanTon.Count);
    }

    public PhieuDoiTra HuyPhieuDoiTra(int idPhieuDoiTra, string lyDo, DateTime? thoiDiemHuy = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (idPhieuDoiTra <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả cần hủy phải lớn hơn 0.");

        PhieuDoiTra phieuDoiTra = _khoPhieuDoiTra.LayTheoId(idPhieuDoiTra)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy phiếu đổi trả #{idPhieuDoiTra}.");

        DateTime thoiDiemHuyHieuLuc = thoiDiemHuy ?? DateTime.Now;
        bool daHoanTatTruocDo = phieuDoiTra.TrangThai == TrangThaiChungTu.HoanTat;
        phieuDoiTra.Huy(_nguoiDungHienTai.VaiTro!.Value, thoiDiemHuyHieuLuc, lyDo, _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);

        List<YeuCauTruTonLo> danhSachTruTon = daHoanTatTruocDo
            ? phieuDoiTra.ChiTiet.Where(dong => dong.HoanTonVeKho).Select(dong => new YeuCauTruTonLo(dong.IdLoThuoc, dong.SoLuongTra)).ToList()
            : [];

        _donViCongViec.BatDauGiaoDich();
        try
        {
            _khoPhieuDoiTra.CapNhatTrangThai(phieuDoiTra, _donViCongViec);
            if (danhSachTruTon.Count > 0)
            {
                _dichVuKho.TruTonLoCuThe(danhSachTruTon.AsReadOnly(), thoiDiemHuyHieuLuc, _donViCongViec);
            }

            if (daHoanTatTruocDo && phieuDoiTra.IdKhachHang.HasValue && phieuDoiTra.TongTienHoan > 0m)
            {
                KhachHang? khachHang = _khoKhachHang.LayTheoId(phieuDoiTra.IdKhachHang.Value, _donViCongViec);
                if (khachHang is not null)
                {
                    if (khachHang.TichDiem(phieuDoiTra.TongTienHoan, thoiDiemHuyHieuLuc, _cungCapCauHinh?.HienTai.SoTienTrenMotDiemTichLuy) > 0)
                    {
                        _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, thoiDiemHuyHieuLuc, _donViCongViec);
                    }
                }
            }

            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        _trucSuKien.PhatSuKien(new SuKienPhieuDoiTraDaHuy(
            phieuDoiTra.Id, phieuDoiTra.MaPhieuDoiTra, phieuDoiTra.IdHoaDonGoc,
            phieuDoiTra.TongTienHoan, thoiDiemHuyHieuLuc, daHoanTatTruocDo));

        return phieuDoiTra;
    }

    private HoaDon KiemTraVaNapHoaDonGoc(YeuCauTaoPhieuDoiTra yeuCau)
    {
        if (string.IsNullOrWhiteSpace(yeuCau.MaPhieuDoiTra))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả không được để trống.");
        }

        if (yeuCau.DanhSachMatHang is null || yeuCau.DanhSachMatHang.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu đổi trả phải có ít nhất một dòng thuốc cần đổi trả.");
        }

        bool yeuCauHoaDonGoc = _cungCapCauHinh?.HienTai.YeuCauHoaDonGocKhiDoiTra ?? true;
        if (yeuCauHoaDonGoc && yeuCau.IdHoaDonGoc <= 0)
        {
            throw new NgoaiLeQuyTacNghiepVu("Theo cấu hình hệ thống, giao dịch đổi/trả thuốc bắt buộc phải kèm hóa đơn gốc (BR15).");
        }

        if (_khoPhieuDoiTra.LayTheoMa(yeuCau.MaPhieuDoiTra.Trim(), _donViCongViec) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu đổi trả '{yeuCau.MaPhieuDoiTra.Trim()}' đã tồn tại.");
        }

        HoaDon hoaDonGoc = _khoHoaDon.LayTheoId(yeuCau.IdHoaDonGoc, _donViCongViec)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy hóa đơn gốc #{yeuCau.IdHoaDonGoc} (BR15).");

        if (hoaDonGoc.TrangThai != TrangThaiChungTu.HoanTat)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Chỉ cho phép đổi trả hóa đơn ở trạng thái HoanTat (hóa đơn {hoaDonGoc.MaHoaDon} đang {hoaDonGoc.TrangThai}) (BR15).");
        }

        return hoaDonGoc;
    }

    private void TaoCacDongDoiTra(
        IReadOnlyList<YeuCauDongDoiTra> danhSachMatHang,
        HoaDon hoaDonGoc,
        PhieuDoiTra phieuDoiTra,
        DateTime ngayDoiTra,
        out List<YeuCauHoanTonLo> danhSachHoanTon,
        out List<YeuCauHoanTonLo> danhSachHangLoi)
    {
        IReadOnlyDictionary<int, int> daTraTheoLo = _khoPhieuDoiTra.LaySoLuongDaTraTheoHoaDon(hoaDonGoc.Id, _donViCongViec);
        Dictionary<int, ChiTietHoaDon> dongGocTheoLo = hoaDonGoc.ChiTiet.ToDictionary(dong => dong.IdLoThuoc);

        bool coGiamGia = hoaDonGoc.TamTinh > 0m && hoaDonGoc.SoTienGiam > 0m;
        decimal daHoanTruocDo = coGiamGia && daTraTheoLo.Values.Any(sl => sl > 0)
            ? _khoPhieuDoiTra.LayTheoIdHoaDonGoc(hoaDonGoc.Id, _donViCongViec).Where(phieu => phieu.TrangThai == TrangThaiChungTu.HoanTat).Sum(phieu => phieu.TongTienHoan)
            : 0m;

        decimal hanMucHoanConLai = Math.Max(0m, hoaDonGoc.TongThanhToan - daHoanTruocDo);
        decimal tongHoanPhieuNay = 0m;
        danhSachHoanTon = [];
        danhSachHangLoi = [];

        foreach (YeuCauDongDoiTra matHang in danhSachMatHang)
        {
            if (matHang is null) throw new NgoaiLeDuLieuKhongHopLe("Danh sách mặt hàng đổi trả không được chứa phần tử null.");
            if (matHang.SoLuongTra <= 0) throw new NgoaiLeDuLieuKhongHopLe("Số lượng đổi trả của từng dòng phải lớn hơn 0.");

            if (!dongGocTheoLo.TryGetValue(matHang.IdLoThuoc, out ChiTietHoaDon? dongGoc) || dongGoc.IdThuoc != matHang.IdThuoc)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Lô thuốc #{matHang.IdLoThuoc} (Thuốc #{matHang.IdThuoc}) không tồn tại trên hóa đơn gốc {hoaDonGoc.MaHoaDon} (BR15).");
            }

            ThongTinTomTatThuocDto? thongTinThuoc = _dichVuTruyVanKho?.LayThongTinThuoc(dongGoc.IdThuoc);
            if (thongTinThuoc is not null && !thongTinThuoc.DuocPhepDoiTra)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Thuốc '{thongTinThuoc.TenThuoc}' ({thongTinThuoc.DieuKienBaoQuan}) thuộc danh mục không được phép đổi trả (BR15).");
            }

            int daTra = daTraTheoLo.GetValueOrDefault(matHang.IdLoThuoc, 0);
            int soLuongConLai = dongGoc.SoLuong - daTra;
            if (matHang.SoLuongTra > soLuongConLai)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Số lượng đổi trả ({matHang.SoLuongTra}) cho lô #{matHang.IdLoThuoc} vượt quá số lượng còn được phép trả ({soLuongConLai}, đã mua {dongGoc.SoLuong}, đã trả trước đó {daTra}) (BR15).");
            }

            // BR15: hoàn tiền theo tỷ lệ thực trả sau giảm giá và không vượt quá tổng tiền hóa đơn gốc
            decimal donGiaHoan = coGiamGia
                ? Math.Round((dongGoc.DonGiaBanLichSu * hoaDonGoc.TongThanhToan) / hoaDonGoc.TamTinh, 0, MidpointRounding.AwayFromZero)
                : dongGoc.DonGiaBanLichSu;

            if (coGiamGia)
            {
                decimal hanMucChoDongNay = hanMucHoanConLai - tongHoanPhieuNay;
                if (hanMucChoDongNay <= 0m)
                {
                    throw new NgoaiLeQuyTacNghiepVu($"Tổng tiền hoàn tích lũy cho hóa đơn {hoaDonGoc.MaHoaDon} đã đạt giới hạn thanh toán thực tế ({hoaDonGoc.TongThanhToan:N0} VNĐ) (BR15).");
                }

                if (matHang.SoLuongTra * donGiaHoan > hanMucChoDongNay)
                {
                    decimal donGiaGioiHan = Math.Floor(hanMucChoDongNay / matHang.SoLuongTra);
                    if (donGiaGioiHan <= 0m)
                    {
                        throw new NgoaiLeQuyTacNghiepVu($"Số tiền hoàn còn lại ({hanMucChoDongNay:N0} VNĐ) của hóa đơn {hoaDonGoc.MaHoaDon} không đủ để hoàn cho {matHang.SoLuongTra} sản phẩm (BR15).");
                    }
                    donGiaHoan = donGiaGioiHan;
                }

                tongHoanPhieuNay += matHang.SoLuongTra * donGiaHoan;
            }

            phieuDoiTra.ThemDongChiTiet(dongGoc.IdThuoc, dongGoc.IdLoThuoc, matHang.SoLuongTra, donGiaHoan, matHang.HoanTonVeKho, ngayDoiTra);
            (matHang.HoanTonVeKho ? danhSachHoanTon : danhSachHangLoi).Add(new YeuCauHoanTonLo(dongGoc.IdLoThuoc, matHang.SoLuongTra));
        }
    }

    private void ThucThiCapNhatDoiTraTrongGiaoDich(
        PhieuDoiTra phieuDoiTra,
        HoaDon hoaDonGoc,
        List<YeuCauHoanTonLo> danhSachHoanTon,
        List<YeuCauHoanTonLo> danhSachHangLoi,
        int idNguoiThucHien,
        DateTime ngayDoiTra,
        out int soDiemDaTru)
    {
        soDiemDaTru = 0;

        phieuDoiTra.HoanTat(ngayDoiTra);
        _khoPhieuDoiTra.ThemMoi(phieuDoiTra, _donViCongViec);

        if (danhSachHoanTon.Count > 0) _dichVuKho.HoanTonLoThuoc(danhSachHoanTon.AsReadOnly(), _donViCongViec);
        if (danhSachHangLoi.Count > 0)
        {
            _dichVuKho.GhiNhanHangLoiChoXuatHuy(phieuDoiTra.MaPhieuDoiTra, danhSachHangLoi.AsReadOnly(), idNguoiThucHien, ngayDoiTra, _donViCongViec);
        }

        if (hoaDonGoc.IdKhachHang.HasValue && phieuDoiTra.TongTienHoan > 0m)
        {
            KhachHang? khachHang = _khoKhachHang.LayTheoId(hoaDonGoc.IdKhachHang.Value, _donViCongViec);
            if (khachHang is not null)
            {
                int soDiemCanTru = KhachHang.TinhDiemTuSoTien(phieuDoiTra.TongTienHoan, _cungCapCauHinh?.HienTai.SoTienTrenMotDiemTichLuy);
                if (soDiemCanTru > 0)
                {
                    soDiemDaTru = khachHang.TruDiem(soDiemCanTru, ngayDoiTra);
                    _khoKhachHang.CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, ngayDoiTra, _donViCongViec);
                }
            }
        }
    }
}
