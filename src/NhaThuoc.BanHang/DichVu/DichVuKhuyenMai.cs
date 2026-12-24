using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Dịch vụ Quản lý Danh mục Khuyến mãi (BFD 2.4, BR14).
/// Kiểm soát RBAC tại tầng Service: chỉ Admin được thêm/sửa/khóa mềm CTKM;
/// DuocSi và ThuKho chỉ được xem và tra cứu CTKM hiệu lực.
/// </summary>
public sealed class DichVuKhuyenMai
{
    private readonly IKhoKhuyenMai _khoKhuyenMai;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuKhuyenMai(IKhoKhuyenMai khoKhuyenMai, INguoiDungHienTai nguoiDungHienTai)
    {
        ArgumentNullException.ThrowIfNull(khoKhuyenMai);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoKhuyenMai = khoKhuyenMai;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    public KhuyenMai? LayTheoId(int idKhuyenMai)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);

        if (idKhuyenMai <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã định danh khuyến mãi phải lớn hơn 0.");
        }

        return _khoKhuyenMai.LayTheoId(idKhuyenMai);
    }

    public KhuyenMai? LayTheoMa(string maKhuyenMai)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);

        if (string.IsNullOrWhiteSpace(maKhuyenMai))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khuyến mãi cần tìm không được để trống.");
        }

        return _khoKhuyenMai.LayTheoMa(maKhuyenMai.Trim());
    }

    public IReadOnlyList<KhuyenMai> TimKiem(
        string? tuKhoa = null,
        LoaiGiamGiaKhuyenMai? loaiGiamGia = null,
        bool? dangHoatDong = null,
        DateTime? ngayHieuLuc = null)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        return _khoKhuyenMai.TimKiem(tuKhoa, loaiGiamGia, dangHoatDong, ngayHieuLuc);
    }

    public IReadOnlyList<KhuyenMai> LayKhuyenMaiHieuLuc(DateTime? taiNgay = null)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        return _khoKhuyenMai.TimKiem(dangHoatDong: true, ngayHieuLuc: (taiNgay ?? DateTime.Now).Date);
    }

    public KhuyenMai TaoKhuyenMai(
        string maKhuyenMai,
        string tenChuongTrinh,
        LoaiGiamGiaKhuyenMai loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donHangToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null,
        PhamViApDungKhuyenMai phamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? idThuocApDung = null,
        HangKhachHang? hangKhachHangToiThieu = null,
        int? gioiHanLuotDung = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        if (!string.IsNullOrWhiteSpace(maKhuyenMai)
            && _khoKhuyenMai.LayTheoMa(maKhuyenMai.Trim().ToUpperInvariant()) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã khuyến mãi '{maKhuyenMai.Trim().ToUpperInvariant()}' đã tồn tại.");
        }

        var khuyenMai = new KhuyenMai(
            maKhuyenMai: maKhuyenMai,
            tenChuongTrinh: tenChuongTrinh,
            loaiGiamGia: loaiGiamGia,
            giaTriGiam: giaTriGiam,
            giamToiDa: giamToiDa,
            donHangToiThieu: donHangToiThieu,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            dangHoatDong: true,
            moTa: moTa,
            ngayTao: DateTime.Now,
            phamViApDung: phamViApDung,
            idThuocApDung: idThuocApDung,
            hangKhachHangToiThieu: hangKhachHangToiThieu,
            gioiHanLuotDung: gioiHanLuotDung);

        _khoKhuyenMai.ThemMoi(khuyenMai);
        return khuyenMai;
    }

    public KhuyenMai CapNhatKhuyenMai(
        int idKhuyenMai,
        string tenChuongTrinh,
        LoaiGiamGiaKhuyenMai loaiGiamGia,
        decimal giaTriGiam,
        decimal? giamToiDa,
        decimal donHangToiThieu,
        DateTime ngayBatDau,
        DateTime ngayKetThuc,
        string? moTa = null,
        PhamViApDungKhuyenMai phamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? idThuocApDung = null,
        HangKhachHang? hangKhachHangToiThieu = null,
        int? gioiHanLuotDung = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        KhuyenMai khuyenMai = _khoKhuyenMai.LayTheoId(idKhuyenMai)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy chương trình khuyến mãi #{idKhuyenMai}.");

        khuyenMai.CapNhatThongTin(
            tenChuongTrinh: tenChuongTrinh,
            loaiGiamGia: loaiGiamGia,
            giaTriGiam: giaTriGiam,
            giamToiDa: giamToiDa,
            donHangToiThieu: donHangToiThieu,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            moTa: moTa,
            thoiDiemHienTai: DateTime.Now,
            phamViApDung: phamViApDung,
            idThuocApDung: idThuocApDung,
            hangKhachHangToiThieu: hangKhachHangToiThieu,
            gioiHanLuotDung: gioiHanLuotDung);

        _khoKhuyenMai.CapNhat(khuyenMai);
        return khuyenMai;
    }

    public KhuyenMai DatTrangThaiHoatDong(int idKhuyenMai, bool dangHoatDong)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        KhuyenMai khuyenMai = _khoKhuyenMai.LayTheoId(idKhuyenMai)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy chương trình khuyến mãi #{idKhuyenMai}.");

        if (dangHoatDong)
        {
            khuyenMai.KichHoat(DateTime.Now);
        }
        else
        {
            khuyenMai.VoHieuHoa(DateTime.Now);
        }

        _khoKhuyenMai.CapNhat(khuyenMai);
        return khuyenMai;
    }

    public void XoaKhuyenMai(int idKhuyenMai)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        KhuyenMai khuyenMai = _khoKhuyenMai.LayTheoId(idKhuyenMai)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy chương trình khuyến mãi #{idKhuyenMai}.");

        if (khuyenMai.SoLuotDaDung > 0)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không thể xóa chương trình khuyến mãi đã có lượt sử dụng. Vui lòng tạm ngưng thay vì xóa.");
        }

        _khoKhuyenMai.Xoa(idKhuyenMai);
    }
}
