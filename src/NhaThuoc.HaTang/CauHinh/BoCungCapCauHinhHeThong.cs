using NhaThuoc.DungChung.HopDong;

namespace NhaThuoc.HaTang.CauHinh;

/// <summary>
/// Bộ cung cấp cấu hình hệ thống đọc duy nhất từ tệp appsettings.json (0 phụ thuộc DB).
/// </summary>
public sealed class BoCungCapCauHinhHeThong : ICungCapCauHinhHeThong
{
    public CauHinhNghiepVuHeThong HienTai { get; }

    public BoCungCapCauHinhHeThong(CauHinhNghiepVuHeThong cauHinhBanDau)
    {
        ArgumentNullException.ThrowIfNull(cauHinhBanDau);
        HienTai = cauHinhBanDau;
    }

    public static CauHinhNghiepVuHeThong TuCauHinhUngDung(CauHinhUngDungNhaThuoc cauHinhUngDung)
    {
        ArgumentNullException.ThrowIfNull(cauHinhUngDung);

        return new CauHinhNghiepVuHeThong(
            SoNgayCanhBaoCanHan: cauHinhUngDung.SoNgayCanhBaoCanHan,
            SoGioChoPhepHuyHoaDon: cauHinhUngDung.SoGioChoPhepHuyHoaDon,
            SoNgayChoPhepDoiTra: CauHinhNghiepVuHeThong.MacDinhSoNgayChoPhepDoiTra,
            ThoiGianChoLenhGiay: cauHinhUngDung.ThoiGianChoLenhGiay,
            ThuMucNhatKy: cauHinhUngDung.ThuMucNhatKy,
            MaBinNganHangVietQr: cauHinhUngDung.MaBinNganHangVietQr,
            TenNganHangVietQr: cauHinhUngDung.TenNganHangVietQr,
            SoTaiKhoanVietQr: cauHinhUngDung.SoTaiKhoanVietQr,
            TenChuTaiKhoanVietQr: cauHinhUngDung.TenChuTaiKhoanVietQr,
            TienToNoiDungVietQr: cauHinhUngDung.TienToNoiDungVietQr);
    }
}
