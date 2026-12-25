using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

/// <summary>
/// Dịch vụ Nhập kho thuốc (UC02) cài đặt BR01, BR02, RBAC &amp; giao dịch ACID đa bảng.
/// </summary>
public sealed class DichVuNhapKho
{
    private readonly IKhoPhieuNhap _khoPhieuNhap;
    private readonly IKhoLoThuoc _khoLoThuoc;
    private readonly IKhoNhaCungCap _khoNhaCungCap;
    private readonly IKhoThuoc _khoThuoc;
    private readonly IDonViCongViec _donViCongViec;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;

    public DichVuNhapKho(
        IKhoPhieuNhap khoPhieuNhap,
        IKhoLoThuoc khoLoThuoc,
        IKhoNhaCungCap khoNhaCungCap,
        IKhoThuoc khoThuoc,
        IDonViCongViec donViCongViec,
        INguoiDungHienTai nguoiDungHienTai,
        ITrucSuKienNhaThuoc trucSuKien)
    {
        ArgumentNullException.ThrowIfNull(khoPhieuNhap);
        ArgumentNullException.ThrowIfNull(khoLoThuoc);
        ArgumentNullException.ThrowIfNull(khoNhaCungCap);
        ArgumentNullException.ThrowIfNull(khoThuoc);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);
        ArgumentNullException.ThrowIfNull(trucSuKien);

        _khoPhieuNhap = khoPhieuNhap;
        _khoLoThuoc = khoLoThuoc;
        _khoNhaCungCap = khoNhaCungCap;
        _khoThuoc = khoThuoc;
        _donViCongViec = donViCongViec;
        _nguoiDungHienTai = nguoiDungHienTai;
        _trucSuKien = trucSuKien;
    }

    public IReadOnlyList<PhieuNhap> LayDanhSachPhieuNhap(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        return _khoPhieuNhap.LayTatCa(tuNgay, denNgay, idNhaCungCap, trangThai);
    }

    public PhieuNhap? LayPhieuNhapTheoId(int idPhieuNhap)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        return _khoPhieuNhap.LayTheoId(idPhieuNhap);
    }

    public int TaoPhieuNhapTam(PhieuNhap phieuNhap)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(phieuNhap);

        if (phieuNhap.TrangThai != TrangThaiChungTu.Nhap)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                phieuNhap.TrangThai.ToString(),
                TrangThaiChungTu.Nhap.ToString(),
                "Chỉ được tạo mới phiếu nhập ở trạng thái Nhap.");
        }

        phieuNhap.KiemTraBatBienNghiepVu();

        _donViCongViec.BatDauGiaoDich();
        try
        {
            bool trungMa = _khoPhieuNhap.LayTatCa(donViCongViec: _donViCongViec).Any(phieu =>
                string.Equals(phieu.MaPhieuNhap, phieuNhap.MaPhieuNhap, StringComparison.OrdinalIgnoreCase));
            if (trungMa)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu nhập '{phieuNhap.MaPhieuNhap}' đã tồn tại trong hệ thống.");
            }

            KiemTraNhaCungCapVaThuocHoatDong(phieuNhap, _donViCongViec);
            int maPhieuMoi = _khoPhieuNhap.Them(phieuNhap, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
            return maPhieuMoi;
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    public void CapNhatPhieuNhapTam(PhieuNhap phieuNhap)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(phieuNhap);

        if (phieuNhap.Id <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập cần cập nhật phải lớn hơn 0.");
        }

        if (phieuNhap.TrangThai != TrangThaiChungTu.Nhap)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                phieuNhap.TrangThai.ToString(),
                TrangThaiChungTu.Nhap.ToString(),
                "Chỉ được chỉnh sửa phiếu nhập ở trạng thái Nhap.");
        }

        phieuNhap.KiemTraBatBienNghiepVu();

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuNhap hienCo = _khoPhieuNhap.LayTheoId(phieuNhap.Id, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu nhập #{phieuNhap.Id}.");

            if (hienCo.TrangThai != TrangThaiChungTu.Nhap)
            {
                throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                    hienCo.TrangThai.ToString(),
                    TrangThaiChungTu.Nhap.ToString(),
                    $"Chỉ được chỉnh sửa phiếu nhập ở trạng thái Nhap (trạng thái hiện tại: {hienCo.TrangThai}).");
            }

            if (!string.Equals(hienCo.MaPhieuNhap, phieuNhap.MaPhieuNhap, StringComparison.OrdinalIgnoreCase))
            {
                bool trungMa = _khoPhieuNhap.LayTatCa(donViCongViec: _donViCongViec).Any(phieu =>
                    phieu.Id != phieuNhap.Id
                    && string.Equals(phieu.MaPhieuNhap, phieuNhap.MaPhieuNhap, StringComparison.OrdinalIgnoreCase));
                if (trungMa)
                {
                    throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu nhập '{phieuNhap.MaPhieuNhap}' đã tồn tại trong hệ thống.");
                }
            }

            KiemTraNhaCungCapVaThuocHoatDong(phieuNhap, _donViCongViec);
            _khoPhieuNhap.CapNhat(phieuNhap, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    public IReadOnlyList<LoThuoc> DuyetPhieuNhap(int idPhieuNhap, DateTime? thoiDiemHienTai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        if (idPhieuNhap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập cần duyệt phải lớn hơn 0.");
        }

        DateTime thoiDiemHieuLuc = thoiDiemHienTai ?? DateTime.Now;
        IReadOnlyList<LoThuoc> cacLoMoiTao;
        PhieuNhap phieuNhap;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            phieuNhap = _khoPhieuNhap.LayTheoId(idPhieuNhap, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu nhập #{idPhieuNhap}.");

            NhaCungCap nhaCungCap = KiemTraNhaCungCapVaThuocHoatDong(phieuNhap, _donViCongViec);

            cacLoMoiTao = phieuNhap.DuyetPhieu(thoiDiemHieuLuc);
            _khoPhieuNhap.CapNhat(phieuNhap, _donViCongViec);

            foreach (var lo in cacLoMoiTao)
            {
                _khoLoThuoc.Them(lo, _donViCongViec);
            }

            decimal tienTangCongNo = phieuNhap.SoTienTangCongNo;
            if (tienTangCongNo > 0m)
            {
                nhaCungCap.TangCongNo(tienTangCongNo, thoiDiemHieuLuc);
                _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
            }

            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        PhatSuKienTonKho(cacLoMoiTao.Select(lo => lo.IdThuoc), $"Duyệt phiếu nhập {phieuNhap.MaPhieuNhap}", thoiDiemHieuLuc);
        return cacLoMoiTao;
    }

    public void HuyPhieuNhap(int idPhieuNhap, string? lyDo = null, DateTime? thoiDiemHienTai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        if (idPhieuNhap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập cần hủy phải lớn hơn 0.");
        }

        DateTime thoiDiemHieuLuc = thoiDiemHienTai ?? DateTime.Now;
        var cacIdThuocBiAnhHuong = new HashSet<int>();
        string maPhieuNhap;
        bool daHoanTatTruocDo;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuNhap phieuNhap = _khoPhieuNhap.LayTheoId(idPhieuNhap, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu nhập #{idPhieuNhap}.");

            maPhieuNhap = phieuNhap.MaPhieuNhap;
            daHoanTatTruocDo = phieuNhap.TrangThai == TrangThaiChungTu.HoanTat;

            if (daHoanTatTruocDo)
            {
                IReadOnlyList<LoThuoc> cacLo = _khoLoThuoc.LayTheoIdPhieuNhap(idPhieuNhap, _donViCongViec);
                bool coLoDaSuDung = cacLo.Any(lo => !lo.CoTheHuyPhieuNhap());
                phieuNhap.HuyPhieu(coLoDaSuDung, lyDo, thoiDiemHieuLuc);

                foreach (var lo in cacLo)
                {
                    lo.DanhDauHuyDoPhieuNhap(thoiDiemHieuLuc);
                    _khoLoThuoc.CapNhat(lo, _donViCongViec);
                    cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
                }

                decimal tienGiamCongNo = phieuNhap.SoTienTangCongNo;
                if (tienGiamCongNo > 0m)
                {
                    NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(phieuNhap.IdNhaCungCap, _donViCongViec)
                        ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{phieuNhap.IdNhaCungCap}.");

                    nhaCungCap.GiamCongNo(tienGiamCongNo, thoiDiemHieuLuc);
                    _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
                }
            }
            else
            {
                phieuNhap.HuyPhieu(false, lyDo, thoiDiemHieuLuc);
            }

            _khoPhieuNhap.CapNhat(phieuNhap, _donViCongViec);
            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        if (daHoanTatTruocDo && cacIdThuocBiAnhHuong.Count > 0)
        {
            PhatSuKienTonKho(cacIdThuocBiAnhHuong, $"Hủy phiếu nhập {maPhieuNhap}", thoiDiemHieuLuc);
        }
    }

    private NhaCungCap KiemTraNhaCungCapVaThuocHoatDong(PhieuNhap phieuNhap, IDonViCongViec? donViCongViec = null)
    {
        NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(phieuNhap.IdNhaCungCap, donViCongViec)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{phieuNhap.IdNhaCungCap}.");

        if (!nhaCungCap.DangHoatDong)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Nhà cung cấp '{nhaCungCap.TenNhaCungCap}' đã ngừng hợp tác.");
        }

        foreach (int idThuoc in phieuNhap.DanhSachChiTiet.Select(chiTiet => chiTiet.IdThuoc).Distinct())
        {
            Thuoc thuoc = _khoThuoc.LayTheoId(idThuoc, donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy thuốc #{idThuoc}.");

            if (!thuoc.DangHoatDong)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Thuốc '{thuoc.TenThuoc}' đã ngừng kinh doanh, không thể nhập kho.");
            }
        }

        return nhaCungCap;
    }

    private void PhatSuKienTonKho(IEnumerable<int> cacIdThuoc, string lyDo, DateTime thoiDiemPhatSinh)
    {
        foreach (int idThuoc in cacIdThuoc.Distinct())
        {
            Thuoc? thuoc = _khoThuoc.LayTheoId(idThuoc);
            if (thuoc is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> danhSachLo = _khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc(idThuoc, thoiDiemPhatSinh);
            int tongTon = danhSachLo.Sum(lo => lo.SoLuongTon);
            DateTime? hanDungGanNhat = danhSachLo.Select(lo => (DateTime?)lo.HanSuDung).Min();

            _trucSuKien.PhatSuKien(new SuKienTonKhoThayDoi(
                IdThuoc: thuoc.Id,
                TenThuoc: thuoc.TenThuoc,
                SoLuongTonHienTai: tongTon,
                DinhMucTonToiThieu: thuoc.DinhMucTonToiThieu,
                LyDo: lyDo,
                ThoiDiemPhatSinh: thoiDiemPhatSinh,
                HanSuDungGanNhat: hanDungGanNhat));
        }
    }
}
