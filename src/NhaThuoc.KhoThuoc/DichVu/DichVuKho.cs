using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

/// <summary>
/// Dịch vụ Kho cung cấp hợp đồng ghi (IDichVuKho) và đọc (IDichVuTruyVanKho) cho phân hệ Bán thuốc.
/// </summary>
public sealed class DichVuKho : IDichVuKho, IDichVuTruyVanKho
{
    private readonly IKhoThuoc _khoThuoc;
    private readonly IKhoLoThuoc _khoLoThuoc;
    private readonly BoPhanBoFefo _boPhanBoFefo;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly IKhoPhieuXuatHuy? _khoPhieuXuatHuy;
    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;
    private readonly IKhoQuyDoiDonViThuoc? _khoQuyDoiDonVi;

    public DichVuKho(
        IKhoThuoc khoThuoc,
        IKhoLoThuoc khoLoThuoc,
        BoPhanBoFefo boPhanBoFefo,
        ITrucSuKienNhaThuoc trucSuKien,
        IKhoPhieuXuatHuy? khoPhieuXuatHuy = null,
        ICungCapCauHinhHeThong? cungCapCauHinh = null,
        IKhoQuyDoiDonViThuoc? khoQuyDoiDonVi = null)
    {
        ArgumentNullException.ThrowIfNull(khoThuoc);
        ArgumentNullException.ThrowIfNull(khoLoThuoc);
        ArgumentNullException.ThrowIfNull(boPhanBoFefo);
        ArgumentNullException.ThrowIfNull(trucSuKien);

        _khoThuoc = khoThuoc;
        _khoLoThuoc = khoLoThuoc;
        _boPhanBoFefo = boPhanBoFefo;
        _trucSuKien = trucSuKien;
        _khoPhieuXuatHuy = khoPhieuXuatHuy;
        _cungCapCauHinh = cungCapCauHinh;
        _khoQuyDoiDonVi = khoQuyDoiDonVi;
    }

    public IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(
        int idThuoc,
        int soLuong,
        DateTime ngayBan,
        IDonViCongViec donViCongViec)
        => PhanBoVaTruKhoFefo(idThuoc, soLuong, ngayBan, donViCongViec, boQuaKhoaCanHan: false);

    public IReadOnlyList<KetQuaPhanBoLo> PhanBoVaTruKhoFefo(
        int idThuoc,
        int soLuong,
        DateTime ngayBan,
        IDonViCongViec donViCongViec,
        bool boQuaKhoaCanHan)
    {
        ArgumentNullException.ThrowIfNull(donViCongViec);

        if (!donViCongViec.DangCoGiaoDich)
        {
            throw new NgoaiLeQuyTacNghiepVu("Phân bổ trừ kho FEFO phải chạy bên trong một giao dịch IDonViCongViec đang mở.");
        }

        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc cần xuất kho phải lớn hơn 0.");
        }

        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng xuất kho phải lớn hơn 0.");
        }

        Thuoc thuoc = _khoThuoc.LayTheoId(idThuoc, donViCongViec)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy thuốc #{idThuoc}.");

        if (!thuoc.DangHoatDong)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Thuốc '{thuoc.TenThuoc}' đã ngừng kinh doanh, không thể xuất bán.");
        }

        CauHinhNghiepVuHeThong? cauHinh = _cungCapCauHinh?.HienTai;
        string chienLuoc = cauHinh?.ChienLuocXuatKhoMacDinh ?? CauHinhNghiepVuHeThong.MacDinhChienLuocXuatKho;
        if (boQuaKhoaCanHan && _cungCapCauHinh is not null && cauHinh?.ChoPhepQuanTriMoKhoaCanHan != true)
        {
            throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống không cho phép mở khóa bán lô cận hạn.");
        }

        int soNgayKhoa = boQuaKhoaCanHan ? 0 : (cauHinh?.SoNgayKhoaCanHan ?? 0);

        IReadOnlyList<LoThuoc> loDuocPhepBan = _khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc(idThuoc, ngayBan, donViCongViec);
        IReadOnlyList<KetQuaPhanBoLo> ketQuaPhanBo = _boPhanBoFefo.PhanBo(
            idThuoc,
            soLuong,
            ngayBan,
            loDuocPhepBan,
            ngayBan,
            chienLuocXuatKho: chienLuoc,
            soNgayKhoaCanHan: soNgayKhoa);

        var tapIdDaPhanBo = ketQuaPhanBo.Select(ketQua => ketQua.IdLoThuoc).ToHashSet();
        foreach (var lo in loDuocPhepBan.Where(lo => tapIdDaPhanBo.Contains(lo.Id)))
        {
            _khoLoThuoc.CapNhat(lo, donViCongViec);
        }

        PhatBanChupTonKho(thuoc, loDuocPhepBan, $"Xuất bán theo {chienLuoc}", ngayBan, donViCongViec);
        return ketQuaPhanBo;
    }

    public void HoanTonLoThuoc(IReadOnlyList<YeuCauHoanTonLo> danhSachLo, IDonViCongViec donViCongViec)
    {
        ArgumentNullException.ThrowIfNull(danhSachLo);
        ArgumentNullException.ThrowIfNull(donViCongViec);

        if (!donViCongViec.DangCoGiaoDich)
        {
            throw new NgoaiLeQuyTacNghiepVu("Hoàn tồn kho phải chạy bên trong một giao dịch IDonViCongViec đang mở.");
        }

        if (danhSachLo.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Danh sách lô thuốc hoàn kho không được để trống.");
        }

        DateTime thoiDiemHienTai = DateTime.Now;
        Dictionary<int, int> soLuongTheoLo = GopSoLuongTheoIdLo(
            danhSachLo,
            muc => muc.IdLoThuoc,
            muc => muc.SoLuong,
            "Mã lô hoàn kho phải lớn hơn 0.",
            "Số lượng hoàn kho phải lớn hơn 0.");

        var cacIdThuocBiAnhHuong = new HashSet<int>();

        foreach ((int idLo, int tongSoLuong) in soLuongTheoLo)
        {
            LoThuoc lo = _khoLoThuoc.LayTheoId(idLo, donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{idLo} để hoàn kho.");

            lo.HoanTonKho(tongSoLuong, thoiDiemHienTai);
            _khoLoThuoc.CapNhat(lo, donViCongViec);
            cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
        }

        PhatBanChupChoDanhSachThuoc(cacIdThuocBiAnhHuong, "Hoàn tồn kho do hủy hóa đơn / đổi trả", thoiDiemHienTai, donViCongViec);
    }

    public void TruTonLoCuThe(IReadOnlyList<YeuCauTruTonLo> danhSachLo, DateTime ngayThamChieu, IDonViCongViec donViCongViec)
    {
        ArgumentNullException.ThrowIfNull(danhSachLo);
        ArgumentNullException.ThrowIfNull(donViCongViec);

        if (!donViCongViec.DangCoGiaoDich)
        {
            throw new NgoaiLeQuyTacNghiepVu("Trừ ngược tồn kho theo lô phải chạy bên trong một giao dịch IDonViCongViec đang mở.");
        }

        if (danhSachLo.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Danh sách lô thuốc cần trừ ngược tồn kho không được để trống.");
        }

        Dictionary<int, int> soLuongTheoLo = GopSoLuongTheoIdLo(
            danhSachLo,
            muc => muc.IdLoThuoc,
            muc => muc.SoLuong,
            "Mã lô cần trừ ngược tồn kho phải lớn hơn 0.",
            "Số lượng trừ ngược tồn kho phải lớn hơn 0.");

        var cacIdThuocBiAnhHuong = new HashSet<int>();

        foreach ((int idLo, int tongSoLuong) in soLuongTheoLo)
        {
            LoThuoc lo = _khoLoThuoc.LayTheoId(idLo, donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{idLo} để trừ ngược tồn kho.");

            lo.TruNguocTonDaHoan(tongSoLuong, ngayThamChieu);
            _khoLoThuoc.CapNhat(lo, donViCongViec);
            cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
        }

        PhatBanChupChoDanhSachThuoc(cacIdThuocBiAnhHuong, "Trừ ngược tồn kho do hủy phiếu đổi trả", ngayThamChieu, donViCongViec);
    }

    private static Dictionary<int, int> GopSoLuongTheoIdLo<T>(
        IReadOnlyList<T> danhSachMuc,
        Func<T, int> chonIdLo,
        Func<T, int> chonSoLuong,
        string thongBaoLoiIdLo,
        string thongBaoLoiSoLuong)
    {
        var soLuongTheoLo = new Dictionary<int, int>();

        foreach (T muc in danhSachMuc)
        {
            int idLo = chonIdLo(muc);
            if (idLo <= 0)
            {
                throw new NgoaiLeDuLieuKhongHopLe(thongBaoLoiIdLo);
            }

            int soLuong = chonSoLuong(muc);
            if (soLuong <= 0)
            {
                throw new NgoaiLeDuLieuKhongHopLe(thongBaoLoiSoLuong);
            }

            soLuongTheoLo[idLo] = soLuongTheoLo.TryGetValue(idLo, out int hienTai)
                ? checked(hienTai + soLuong)
                : soLuong;
        }

        return soLuongTheoLo;
    }

    private void PhatBanChupChoDanhSachThuoc(
        IEnumerable<int> cacIdThuoc,
        string lyDo,
        DateTime ngayThamChieu,
        IDonViCongViec donViCongViec)
    {
        foreach (int idThuoc in cacIdThuoc)
        {
            Thuoc? thuoc = _khoThuoc.LayTheoId(idThuoc, donViCongViec);
            if (thuoc is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> loDuocPhepBan = _khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc(idThuoc, ngayThamChieu, donViCongViec);
            PhatBanChupTonKho(thuoc, loDuocPhepBan, lyDo, ngayThamChieu, donViCongViec);
        }
    }

    public ThongTinTomTatThuocDto? LayThongTinThuoc(int idThuoc)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc tra cứu phải lớn hơn 0.");
        }

        return _khoThuoc.LayTomTatTheoId(idThuoc);
    }

    public void GhiNhanHangLoiChoXuatHuy(
        string maPhieuDoiTra,
        IReadOnlyList<YeuCauHoanTonLo> danhSachHangLoi,
        int idNguoiThucHien,
        DateTime ngayDoiTra,
        IDonViCongViec donViCongViec)
    {
        ArgumentNullException.ThrowIfNull(danhSachHangLoi);
        ArgumentNullException.ThrowIfNull(donViCongViec);

        if (!donViCongViec.DangCoGiaoDich)
        {
            throw new NgoaiLeQuyTacNghiepVu("Ghi nhận hàng lỗi chờ xuất hủy phải chạy bên trong một giao dịch IDonViCongViec đang mở.");
        }

        if (string.IsNullOrWhiteSpace(maPhieuDoiTra))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả không được để trống.");
        }

        if (danhSachHangLoi.Count == 0)
        {
            return;
        }

        if (_khoPhieuXuatHuy is null)
        {
            throw new InvalidOperationException("IKhoPhieuXuatHuy chưa được cấu hình cho DichVuKho.");
        }

        Dictionary<int, int> soLuongTheoLo = GopSoLuongTheoIdLo(
            danhSachHangLoi,
            muc => muc.IdLoThuoc,
            muc => muc.SoLuong,
            "Mã lô hàng lỗi phải lớn hơn 0.",
            "Số lượng hàng lỗi phải lớn hơn 0.");

        string maChuan = maPhieuDoiTra.Trim();
        string maTho = $"PXH-RT-{maChuan}";
        string maXuatHuy = maTho.Length <= 30 ? maTho : $"PXH-RT-{maChuan[^23..]}";
        var phieuXuatHuy = new PhieuXuatHuy(
            maPhieuXuatHuy: maXuatHuy,
            ngayLap: ngayDoiTra,
            idNguoiLap: idNguoiThucHien,
            lyDoXuatHuy: $"Hàng lỗi/hư hỏng từ phiếu đổi trả {maChuan}",
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: "Tự động tạo từ luồng đổi trả hàng lỗi (không cộng lại tồn kho bán lẻ).",
            ngayTao: ngayDoiTra);

        foreach ((int idLo, int soLuong) in soLuongTheoLo)
        {
            LoThuoc lo = _khoLoThuoc.LayTheoId(idLo, donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy lô thuốc #{idLo} để ghi nhận hàng lỗi.");
            phieuXuatHuy.ThemDongChiTiet(idLo, soLuong, lo.GiaVonLichSu, ngayDoiTra);
        }

        _khoPhieuXuatHuy.Them(phieuXuatHuy, donViCongViec);
    }

    public IReadOnlyList<ThongTinTomTatThuocDto> TimKiemThuocKhaDung(string? tuKhoa = null)
    {
        return _khoThuoc.TimKiem(
            tuKhoa: tuKhoa,
            chiDuoiDinhMucToiThieu: false,
            baoGomNgungHoatDong: false);
    }

    public IReadOnlyList<ThongTinQuyDoiDonViDto> LayQuyDoiDonViThuoc(int idThuoc)
    {
        if (idThuoc <= 0 || _khoQuyDoiDonVi is null)
        {
            return Array.Empty<ThongTinQuyDoiDonViDto>();
        }

        return _khoQuyDoiDonVi.LayTheoIdThuoc(idThuoc)
            .Select(quyDoi => new ThongTinQuyDoiDonViDto(
                quyDoi.Id,
                quyDoi.IdThuoc,
                quyDoi.TenDonVi,
                quyDoi.HeSoQuyDoi,
                quyDoi.GiaBan,
                quyDoi.LaDonViCoSo))
            .ToList()
            .AsReadOnly();
    }

    private void PhatBanChupTonKho(
        Thuoc thuoc,
        IReadOnlyList<LoThuoc> danhSachLo,
        string lyDo,
        DateTime thoiDiemPhatSinh,
        IDonViCongViec? donViCongViec = null)
    {
        int tonConLai = 0;
        DateTime? hanDungGanNhat = null;

        foreach (var lo in danhSachLo)
        {
            if (!lo.DuocPhepBanTai(thoiDiemPhatSinh))
            {
                continue;
            }

            tonConLai += lo.SoLuongTon;
            if (hanDungGanNhat is null || lo.HanSuDung < hanDungGanNhat.Value)
            {
                hanDungGanNhat = lo.HanSuDung;
            }
        }

        var suKienTonKho = new SuKienTonKhoThayDoi(
            IdThuoc: thuoc.Id,
            TenThuoc: thuoc.TenThuoc,
            SoLuongTonHienTai: tonConLai,
            DinhMucTonToiThieu: thuoc.DinhMucTonToiThieu,
            LyDo: lyDo,
            ThoiDiemPhatSinh: thoiDiemPhatSinh,
            HanSuDungGanNhat: hanDungGanNhat);

        if (donViCongViec is IDangKySauCommit dangKySauCommit && donViCongViec.DangCoGiaoDich)
        {
            dangKySauCommit.DangKySauCommit(() => _trucSuKien.PhatSuKien(suKienTonKho));
        }
        else
        {
            _trucSuKien.PhatSuKien(suKienTonKho);
        }
    }
}
