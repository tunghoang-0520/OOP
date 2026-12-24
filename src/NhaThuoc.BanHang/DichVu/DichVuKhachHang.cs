using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Dịch vụ quản lý Khách hàng và hạng điểm tích lũy (BR10).
/// Kiểm soát RBAC tại tầng Service: ThuKho chỉ được xem; Admin/DuocSi được tạo và cập nhật.
/// </summary>
public sealed class DichVuKhachHang
{
    private readonly IKhoKhachHang _khoKhachHang;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuKhachHang(IKhoKhachHang khoKhachHang, INguoiDungHienTai nguoiDungHienTai)
    {
        ArgumentNullException.ThrowIfNull(khoKhachHang);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoKhachHang = khoKhachHang;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    public KhachHang? LayTheoId(int idKhachHang)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);

        if (idKhachHang <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã khách hàng phải lớn hơn 0.");
        }

        return _khoKhachHang.LayTheoId(idKhachHang);
    }

    public KhachHang? LayTheoSoDienThoai(string soDienThoai)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);

        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số điện thoại cần tra cứu không được để trống.");
        }

        return _khoKhachHang.LayTheoSoDienThoai(soDienThoai.Trim());
    }

    public IReadOnlyList<KhachHang> TimKiem(
        string? tuKhoa = null,
        HangKhachHang? hangKhachHang = null,
        bool? dangHoatDong = null)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        return _khoKhachHang.TimKiem(tuKhoa, hangKhachHang, dangHoatDong);
    }

    public KhachHang TaoKhachHang(
        string maKhachHang,
        string hoTen,
        string? soDienThoai = null,
        DateTime? ngaySinh = null,
        byte? gioiTinh = null,
        string? diaChi = null,
        string? soCccd = null,
        string? soTheBhyt = null,
        string? ghiChuDiUng = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (!string.IsNullOrWhiteSpace(maKhachHang) && _khoKhachHang.LayTheoMa(maKhachHang.Trim()) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã khách hàng '{maKhachHang.Trim()}' đã tồn tại.");
        }

        var khachHang = new KhachHang(
            maKhachHang: maKhachHang,
            hoTen: hoTen,
            soDienThoai: soDienThoai,
            diemTichLuy: 0,
            dangHoatDong: true,
            ngayTao: DateTime.Now,
            ngaySinh: ngaySinh,
            gioiTinh: gioiTinh,
            diaChi: diaChi,
            soCccd: soCccd,
            soTheBhyt: soTheBhyt,
            ghiChuDiUng: ghiChuDiUng);

        _khoKhachHang.ThemMoi(khachHang);
        return khachHang;
    }

    public KhachHang TaoNhanhTheoSoDienThoai(string soDienThoai, string hoTen)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số điện thoại khách hàng không được để trống.");
        }

        string sdtDaCat = soDienThoai.Trim();
        KhachHang? daCo = _khoKhachHang.LayTheoSoDienThoai(sdtDaCat);
        if (daCo is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Số điện thoại '{sdtDaCat}' đã tồn tại ({daCo.MaKhachHang} - {daCo.HoTen}).");
        }

        string maKhachHang = TaoMaKhachHangDuyNhat();
        var khachHang = new KhachHang(
            maKhachHang: maKhachHang,
            hoTen: hoTen,
            soDienThoai: sdtDaCat,
            diemTichLuy: 0,
            dangHoatDong: true,
            ngayTao: DateTime.Now);

        _khoKhachHang.ThemMoi(khachHang);
        return khachHang;
    }

    private string TaoMaKhachHangDuyNhat()
    {
        string maCoSo = $"KH{DateTime.Now:yyMMddHHmmss}";
        if (_khoKhachHang.LayTheoMa(maCoSo) is null)
        {
            return maCoSo;
        }

        for (int chiSo = 1; chiSo <= 99; chiSo++)
        {
            string ungVien = $"{maCoSo}{chiSo:00}";
            if (_khoKhachHang.LayTheoMa(ungVien) is null)
            {
                return ungVien;
            }
        }

        return $"KH{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    public KhachHang CapNhatKhachHang(
        int idKhachHang,
        string hoTen,
        string? soDienThoai = null,
        DateTime? ngaySinh = null,
        byte? gioiTinh = null,
        string? diaChi = null,
        string? soCccd = null,
        string? soTheBhyt = null,
        string? ghiChuDiUng = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        KhachHang khachHang = _khoKhachHang.LayTheoId(idKhachHang)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy khách hàng #{idKhachHang}.");

        DateTime? ngaySinhHieuLuc = ngaySinh ?? khachHang.NgaySinh;
        byte? gioiTinhHieuLuc = gioiTinh ?? khachHang.GioiTinh;
        string? diaChiHieuLuc = diaChi ?? khachHang.DiaChi;
        string? cccdHieuLuc = soCccd ?? khachHang.SoCccd;
        string? bhytHieuLuc = soTheBhyt ?? khachHang.SoTheBhyt;
        string? diUngHieuLuc = ghiChuDiUng is null
            ? khachHang.GhiChuDiUng
            : (string.IsNullOrWhiteSpace(ghiChuDiUng) ? null : ghiChuDiUng.Trim());

        DateTime thoiDiemHienTai = DateTime.Now;
        khachHang.CapNhatHoSo(
            hoTen: hoTen,
            soDienThoai: soDienThoai,
            diaChi: diaChiHieuLuc,
            ngaySinh: ngaySinhHieuLuc,
            gioiTinh: gioiTinhHieuLuc,
            soCccd: cccdHieuLuc,
            soTheBhyt: bhytHieuLuc,
            ghiChuDiUng: diUngHieuLuc,
            thoiDiemHienTai: thoiDiemHienTai);

        _khoKhachHang.CapNhat(khachHang);
        return khachHang;
    }

    public KhachHang DatTrangThaiHoatDong(int idKhachHang, bool dangHoatDong)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        KhachHang khachHang = _khoKhachHang.LayTheoId(idKhachHang)
            ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy khách hàng #{idKhachHang}.");

        DateTime thoiDiemHienTai = DateTime.Now;
        if (dangHoatDong)
        {
            khachHang.KichHoat(thoiDiemHienTai);
        }
        else
        {
            khachHang.VoHieuHoa(thoiDiemHienTai);
        }

        _khoKhachHang.CapNhat(khachHang);
        return khachHang;
    }
}
