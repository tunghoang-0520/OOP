using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

/// <summary>
/// Dịch vụ Thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Bảo đảm giao dịch ACID qua IDonViCongViec và phân quyền RBAC tại tầng Service.
/// </summary>
public sealed class DichVuCongNoNcc
{
    private readonly IKhoPhieuThanhToanCongNo _khoThanhToanCongNo;
    private readonly IKhoNhaCungCap _khoNhaCungCap;
    private readonly IDonViCongViec _donViCongViec;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;

    public DichVuCongNoNcc(
        IKhoPhieuThanhToanCongNo khoThanhToanCongNo,
        IKhoNhaCungCap khoNhaCungCap,
        IDonViCongViec donViCongViec,
        INguoiDungHienTai nguoiDungHienTai,
        ICungCapCauHinhHeThong? cungCapCauHinh = null)
    {
        ArgumentNullException.ThrowIfNull(khoThanhToanCongNo);
        ArgumentNullException.ThrowIfNull(khoNhaCungCap);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoThanhToanCongNo = khoThanhToanCongNo;
        _khoNhaCungCap = khoNhaCungCap;
        _donViCongViec = donViCongViec;
        _nguoiDungHienTai = nguoiDungHienTai;
        _cungCapCauHinh = cungCapCauHinh;
    }

    public IReadOnlyList<PhieuThanhToanCongNo> LayDanhSachPhieuThanhToan(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? idNhaCungCap = null,
        TrangThaiChungTu? trangThai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        if (tuNgay.HasValue && denNgay.HasValue && denNgay.Value < tuNgay.Value)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        return _khoThanhToanCongNo.LayTatCa(tuNgay, denNgay, idNhaCungCap, trangThai);
    }

    public PhieuThanhToanCongNo? LayTheoId(int idPhieuThanhToan)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        if (idPhieuThanhToan <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu thanh toán công nợ phải lớn hơn 0.");
        }

        return _khoThanhToanCongNo.LayTheoId(idPhieuThanhToan);
    }

    /// <summary>
    /// Lập và hoàn tất phiếu thanh toán công nợ NCC trong 1 giao dịch ACID (BR13).
    /// </summary>
    public PhieuThanhToanCongNo ThanhToanCongNoNcc(
        string maPhieuThanhToan,
        int idNhaCungCap,
        decimal soTienThanhToan,
        PhuongThucThanhToan phuongThucThanhToan = PhuongThucThanhToan.ChuyenKhoan,
        string? soChungTuThamChieu = null,
        string? ghiChu = null,
        DateTime? ngayThanhToan = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);

        if (string.IsNullOrWhiteSpace(maPhieuThanhToan))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu chi công nợ không được để trống.");
        }

        if (idNhaCungCap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Vui lòng chọn nhà cung cấp cần thanh toán.");
        }

        string maChuan = maPhieuThanhToan.Trim();
        DateTime ngayHieuLuc = ngayThanhToan ?? DateTime.Now;
        var phieu = new PhieuThanhToanCongNo(
            maPhieuThanhToan: maChuan,
            ngayThanhToan: ngayHieuLuc,
            idNhaCungCap: idNhaCungCap,
            idNguoiLap: idNguoiThucHien,
            soTienThanhToan: soTienThanhToan,
            phuongThucThanhToan: phuongThucThanhToan,
            soChungTuThamChieu: soChungTuThamChieu,
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: ghiChu,
            ngayTao: ngayHieuLuc);

        _donViCongViec.BatDauGiaoDich();
        try
        {
            if (_khoThanhToanCongNo.LayTheoMa(maChuan, _donViCongViec) is not null)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Mã phiếu chi '{maChuan}' đã tồn tại trong hệ thống.");
            }

            NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(idNhaCungCap, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{idNhaCungCap}.");

            if (!nhaCungCap.DangHoatDong)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Nhà cung cấp '{nhaCungCap.TenNhaCungCap}' đã ngừng hợp tác.");
            }

            phieu.HoanTat(nhaCungCap.CongNoHienTai, ngayHieuLuc);
            _khoThanhToanCongNo.Them(phieu, _donViCongViec);

            nhaCungCap.GiamCongNo(soTienThanhToan, ngayHieuLuc);
            _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);

            _donViCongViec.XacNhanGiaoDich();
            return phieu;
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ trong vòng 24 giờ và hoàn lại dư nợ cho NCC (chỉ Admin — BR13).
    /// </summary>
    public PhieuThanhToanCongNo HuyPhieuThanhToan(int idPhieuThanhToan, string lyDo, DateTime? thoiDiemHuy = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);

        if (idPhieuThanhToan <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu chi cần hủy phải lớn hơn 0.");
        }

        DateTime thoiDiemHieuLuc = thoiDiemHuy ?? DateTime.Now;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            PhieuThanhToanCongNo phieu = _khoThanhToanCongNo.LayTheoId(idPhieuThanhToan, _donViCongViec)
                ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy phiếu thanh toán công nợ #{idPhieuThanhToan}.");

            bool daHoanTatTruocDo = phieu.TrangThai == TrangThaiChungTu.HoanTat;
            phieu.HuyPhieu(
                _nguoiDungHienTai.VaiTro!.Value,
                idNguoiThucHien,
                thoiDiemHieuLuc,
                lyDo,
                _cungCapCauHinh?.HienTai.SoGioChoPhepHuyHoaDon);
            _khoThanhToanCongNo.CapNhat(phieu, _donViCongViec);

            if (daHoanTatTruocDo)
            {
                NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(phieu.IdNhaCungCap, _donViCongViec)
                    ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{phieu.IdNhaCungCap}.");

                nhaCungCap.TangCongNo(phieu.SoTienThanhToan, thoiDiemHieuLuc);
                _khoNhaCungCap.CapNhat(nhaCungCap, _donViCongViec);
            }

            _donViCongViec.XacNhanGiaoDich();
            return phieu;
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }
    }
}
