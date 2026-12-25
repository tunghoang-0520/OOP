using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

// Kiểm kê & xuất hủy lô thuốc hết hạn/hỏng (UC03, BR04: chỉ QuanTriVien được duyệt)
public sealed partial class DichVuXuatHuy
{
    private readonly IKhoPhieuXuatHuy _khoPhieuXuatHuy;
    private readonly IKhoLoThuoc _khoLoThuoc;
    private readonly IKhoThuoc _khoThuoc;
    private readonly IDonViCongViec _donViCongViec;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;

    public DichVuXuatHuy(
        IKhoPhieuXuatHuy khoPhieuXuatHuy,
        IKhoLoThuoc khoLoThuoc,
        IKhoThuoc khoThuoc,
        IDonViCongViec donViCongViec,
        INguoiDungHienTai nguoiDungHienTai,
        ITrucSuKienNhaThuoc trucSuKien)
    {
        ArgumentNullException.ThrowIfNull(khoPhieuXuatHuy);
        ArgumentNullException.ThrowIfNull(khoLoThuoc);
        ArgumentNullException.ThrowIfNull(khoThuoc);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);
        ArgumentNullException.ThrowIfNull(trucSuKien);

        _khoPhieuXuatHuy = khoPhieuXuatHuy;
        _khoLoThuoc = khoLoThuoc;
        _khoThuoc = khoThuoc;
        _donViCongViec = donViCongViec;
        _nguoiDungHienTai = nguoiDungHienTai;
        _trucSuKien = trucSuKien;
    }

    public IReadOnlyList<PhieuXuatHuy> LayDanhSachPhieuXuatHuy(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        TrangThaiChungTu? trangThai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        return _khoPhieuXuatHuy.LayTatCa(tuNgay, denNgay, trangThai);
    }

    public PhieuXuatHuy? LayPhieuXuatHuyTheoId(int idPhieuXuatHuy)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        return _khoPhieuXuatHuy.LayTheoId(idPhieuXuatHuy);
    }

    public decimal LayGiaVonLichSuLo(int idLoThuoc)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        if (idLoThuoc <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã lô thuốc phải lớn hơn 0.");
        LoThuoc lo = _khoLoThuoc.LayTheoId(idLoThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{idLoThuoc}.");
        return lo.GiaVonLichSu;
    }

    public int TaoPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        if (phieuXuatHuy.TrangThai != TrangThaiChungTu.Nhap)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                phieuXuatHuy.TrangThai.ToString(),
                TrangThaiChungTu.Nhap.ToString(),
                "Chỉ được tạo phiếu xuất hủy mới ở trạng thái Nhap.");
        }

        phieuXuatHuy.KiemTraBatBienNghiepVu();
        if (phieuXuatHuy.TuPhieuDoiTraHangLoi)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Mã phiếu xuất hủy không được bắt đầu bằng tiền tố hệ thống '{PhieuXuatHuy.TienToTuPhieuDoiTra}'.");
        }

        _donViCongViec.BatDauGiaoDich();
        try
        {
            bool trungMa = _khoPhieuXuatHuy.LayTatCa(donViCongViec: _donViCongViec).Any(phieu =>
                string.Equals(phieu.MaPhieuXuatHuy, phieuXuatHuy.MaPhieuXuatHuy, StringComparison.OrdinalIgnoreCase));
            if (trungMa)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu xuất hủy '{phieuXuatHuy.MaPhieuXuatHuy}' đã tồn tại trong hệ thống.");
            }

            KiemTraCacDongNhap(phieuXuatHuy, _donViCongViec);
            int maPhieuMoi = _khoPhieuXuatHuy.Them(phieuXuatHuy, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
            return maPhieuMoi;
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    public void CapNhatPhieuXuatHuyTam(PhieuXuatHuy phieuXuatHuy)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        if (phieuXuatHuy.Id <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy cần cập nhật phải lớn hơn 0.");
        if (phieuXuatHuy.TrangThai != TrangThaiChungTu.Nhap)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                phieuXuatHuy.TrangThai.ToString(),
                TrangThaiChungTu.Nhap.ToString(),
                "Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Nhap.");
        }

        phieuXuatHuy.KiemTraBatBienNghiepVu();
        if (phieuXuatHuy.TuPhieuDoiTraHangLoi)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Mã phiếu xuất hủy không được bắt đầu bằng tiền tố hệ thống '{PhieuXuatHuy.TienToTuPhieuDoiTra}'.");
        }

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuXuatHuy hienCo = _khoPhieuXuatHuy.LayTheoId(phieuXuatHuy.Id, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu xuất hủy #{phieuXuatHuy.Id}.");

            if (hienCo.TrangThai != TrangThaiChungTu.Nhap)
            {
                throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                    hienCo.TrangThai.ToString(),
                    TrangThaiChungTu.Nhap.ToString(),
                    $"Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Nhap (trạng thái hiện tại: {hienCo.TrangThai}).");
            }

            if (!string.Equals(hienCo.MaPhieuXuatHuy, phieuXuatHuy.MaPhieuXuatHuy, StringComparison.OrdinalIgnoreCase))
            {
                bool trungMa = _khoPhieuXuatHuy.LayTatCa(donViCongViec: _donViCongViec).Any(phieu =>
                    phieu.Id != phieuXuatHuy.Id
                    && string.Equals(phieu.MaPhieuXuatHuy, phieuXuatHuy.MaPhieuXuatHuy, StringComparison.OrdinalIgnoreCase));
                if (trungMa)
                {
                    throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu xuất hủy '{phieuXuatHuy.MaPhieuXuatHuy}' đã tồn tại trong hệ thống.");
                }
            }

            KiemTraCacDongNhap(phieuXuatHuy, _donViCongViec);
            _khoPhieuXuatHuy.CapNhat(phieuXuatHuy, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    public IReadOnlyList<DongBaoCaoLoTonKho> LayCacLoCoTheXuatHuy()
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        return _khoLoThuoc.LayDongBaoCaoTonKho()
            .Where(dong => dong.TrangThai != TrangThaiLoThuoc.DaHuy && dong.SoLuongTon > 0)
            .OrderBy(dong => dong.HanSuDung)
            .ThenBy(dong => dong.MaThuoc)
            .ToList()
            .AsReadOnly();
    }

    public void HuyPhieuXuatHuyTam(int idPhieuXuatHuy, string? lyDo = null, DateTime? thoiDiemHienTai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        if (idPhieuXuatHuy <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy cần hủy phải lớn hơn 0.");

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuXuatHuy phieu = _khoPhieuXuatHuy.LayTheoId(idPhieuXuatHuy, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu xuất hủy #{idPhieuXuatHuy}.");

            phieu.HuyPhieu(lyDo, thoiDiemHienTai);
            _khoPhieuXuatHuy.CapNhat(phieu, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    // BR04: chỉ Admin được duyệt phiếu xuất hủy trong ACID Transaction
    public void DuyetPhieuXuatHuy(int idPhieuXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        if (idPhieuXuatHuy <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy cần duyệt phải lớn hơn 0.");

        int idQuanTriVien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        DateTime thoiDiemHieuLuc = thoiDiemHienTai ?? DateTime.Now;
        var cacIdThuocBiAnhHuong = new HashSet<int>();
        string maPhieu;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuXuatHuy phieu = _khoPhieuXuatHuy.LayTheoId(idPhieuXuatHuy, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu xuất hủy #{idPhieuXuatHuy}.");

            maPhieu = phieu.MaPhieuXuatHuy;
            phieu.DuyetPhieu(idQuanTriVien, thoiDiemHieuLuc);

            foreach (var dong in phieu.DanhSachChiTiet)
            {
                LoThuoc lo = _khoLoThuoc.LayTheoId(dong.IdLoThuoc, _donViCongViec)
                    ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{dong.IdLoThuoc}.");

                if (!phieu.TuPhieuDoiTraHangLoi)
                {
                    lo.XuatHuyTonKho(dong.SoLuongXuatHuy, thoiDiemHieuLuc);
                    _khoLoThuoc.CapNhat(lo, _donViCongViec);
                    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
                }
            }

            _khoPhieuXuatHuy.CapNhat(phieu, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        if (cacIdThuocBiAnhHuong.Count > 0)
        {
            PhatSuKienTonKhoThayDoi(cacIdThuocBiAnhHuong, $"Duyệt xuất hủy {maPhieu}", thoiDiemHieuLuc);
        }
    }

    private void KiemTraCacDongNhap(PhieuXuatHuy phieuXuatHuy, IDonViCongViec? donViCongViec = null)
    {
        foreach (var dong in phieuXuatHuy.DanhSachChiTiet)
        {
            LoThuoc lo = _khoLoThuoc.LayTheoId(dong.IdLoThuoc, donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{dong.IdLoThuoc}.");

            if (!phieuXuatHuy.TuPhieuDoiTraHangLoi &&
                (lo.TrangThai == TrangThaiLoThuoc.DaHuy || lo.SoLuongTon < dong.SoLuongXuatHuy))
            {
                throw new NgoaiLeQuyTacNghiepVu($"Lô thuốc '{lo.SoLo}' không đủ tồn kho ({lo.SoLuongTon}) hoặc đã xuất hủy.");
            }
        }
    }

    private void PhatSuKienTonKhoThayDoi(IEnumerable<int> cacIdThuoc, string lyDo, DateTime thoiDiemPhatSinh)
    {
        foreach (int idThuoc in cacIdThuoc)
        {
            Thuoc? thuoc = _khoThuoc.LayTheoId(idThuoc);
            if (thuoc is null) continue;

            IReadOnlyList<LoThuoc> loDuocPhepBan = _khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc(idThuoc, thoiDiemPhatSinh);
            int tonConLai = loDuocPhepBan.Sum(lo => lo.SoLuongTon);
            DateTime? hanDungGanNhat = loDuocPhepBan.Select(lo => (DateTime?)lo.HanSuDung).Min();

            _trucSuKien.PhatSuKien(new SuKienTonKhoThayDoi(
                thuoc.Id,
                thuoc.TenThuoc,
                tonConLai,
                thuoc.DinhMucTonToiThieu,
                lyDo,
                thoiDiemPhatSinh,
                hanDungGanNhat));
        }
    }
}
