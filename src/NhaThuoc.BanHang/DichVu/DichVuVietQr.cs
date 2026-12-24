using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.DichVu;

/// <summary>
/// Thông tin tài khoản ngân hàng VietQR đọc từ cấu hình ngoài appsettings.json.
/// </summary>
public sealed record ThongTinTaiKhoanVietQr(
    string MaBinNganHang,
    string TenNganHang,
    string SoTaiKhoan,
    string TenChuTaiKhoan,
    string? TienToNoiDung);

/// <summary>
/// Dịch vụ sinh mã VietQR động cho POS dựa trên cấu hình ngoài appsettings.json (không cần bảng DB riêng).
/// </summary>
public sealed class DichVuVietQr
{
    private readonly ICungCapCauHinhHeThong _cungCapCauHinh;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuVietQr(ICungCapCauHinhHeThong cungCapCauHinh, INguoiDungHienTai nguoiDungHienTai)
    {
        ArgumentNullException.ThrowIfNull(cungCapCauHinh);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _cungCapCauHinh = cungCapCauHinh;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    public ThongTinTaiKhoanVietQr? LayCauHinhHienTai()
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        CauHinhNghiepVuHeThong cauHinh = _cungCapCauHinh.HienTai;
        if (string.IsNullOrWhiteSpace(cauHinh.MaBinNganHangVietQr) ||
            string.IsNullOrWhiteSpace(cauHinh.SoTaiKhoanVietQr) ||
            string.IsNullOrWhiteSpace(cauHinh.TenChuTaiKhoanVietQr))
        {
            return null;
        }

        return new ThongTinTaiKhoanVietQr(
            MaBinNganHang: cauHinh.MaBinNganHangVietQr,
            TenNganHang: string.IsNullOrWhiteSpace(cauHinh.TenNganHangVietQr) ? cauHinh.MaBinNganHangVietQr : cauHinh.TenNganHangVietQr,
            SoTaiKhoan: cauHinh.SoTaiKhoanVietQr,
            TenChuTaiKhoan: cauHinh.TenChuTaiKhoanVietQr,
            TienToNoiDung: cauHinh.TienToNoiDungVietQr);
    }

    public KetQuaChuoiVietQr TaoQrDong(string maHoaDon, decimal soTien)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);

        ThongTinTaiKhoanVietQr? cauHinh = LayCauHinhHienTai();
        if (cauHinh is null)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                "Chưa cấu hình tài khoản ngân hàng VietQR. Vui lòng thiết lập mục 'VietQr' trong tệp appsettings.json.");
        }

        return BoTaoChuoiVietQrBuilder.TaoChuoi(
            cauHinh.MaBinNganHang,
            cauHinh.TenNganHang,
            cauHinh.SoTaiKhoan,
            cauHinh.TenChuTaiKhoan,
            cauHinh.TienToNoiDung,
            maHoaDon,
            soTien);
    }
}
