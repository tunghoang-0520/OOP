using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MauThietKe;

public sealed record KetQuaChuoiVietQr(
    string ChuoiQr,
    string MaBinNganHang,
    string TenNganHang,
    string SoTaiKhoan,
    string TenChuTaiKhoan,
    decimal SoTien,
    string MaHoaDon,
    string NoiDungChuyenKhoan);

/// <summary>
/// Bộ sinh chuỗi chuẩn EMVCo Merchant-Presented QR / NAPAS 247 (QRIBFTTA) kèm CRC-16/CCITT-FALSE.
/// Hoạt động 100% offline, không phụ thuộc dịch vụ bên thứ ba.
/// </summary>
public sealed partial class BoTaoChuoiVietQrBuilder
{
    public const string NapasAid = "A000000727";
    public const string MaDichVuTaiKhoan = "QRIBFTTA";
    public const string MaTienTeVnd = "704";
    public const string MaQuocGiaVn = "VN";
    public const int DoDaiNoiDungToiDa = 50;

    public static KetQuaChuoiVietQr TaoChuoi(
        string maBinNganHang,
        string tenNganHang,
        string soTaiKhoan,
        string tenChuTaiKhoan,
        string? tienToNoiDung,
        string maHoaDon,
        decimal soTien)
    {
        string maBinDaCat = maBinNganHang?.Trim() ?? string.Empty;
        string tenNganHangDaCat = tenNganHang?.Trim() ?? string.Empty;
        string soTkDaCat = soTaiKhoan?.Trim() ?? string.Empty;
        string tenChuTkDaCat = tenChuTaiKhoan?.Trim() ?? string.Empty;

        if (!BieuThucMaBin().IsMatch(maBinDaCat))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã BIN ngân hàng (Napas) trong appsettings.json phải gồm đúng 6 chữ số.");
        }

        if (!BieuThucSoTaiKhoan().IsMatch(soTkDaCat))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tài khoản ngân hàng trong appsettings.json phải từ 4 đến 30 ký tự chữ hoặc số.");
        }

        if (string.IsNullOrWhiteSpace(tenNganHangDaCat) || string.IsNullOrWhiteSpace(tenChuTkDaCat))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thiếu tên ngân hàng hoặc tên chủ tài khoản VietQR trong appsettings.json.");
        }

        if (string.IsNullOrWhiteSpace(maHoaDon))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn để sinh mã VietQR không được để trống.");
        }

        if (soTien <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền thanh toán VietQR phải lớn hơn 0.");
        }

        long soTienLamTron = (long)Math.Round(soTien, 0, MidpointRounding.AwayFromZero);
        if (soTienLamTron <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền thanh toán VietQR sau làm tròn phải lớn hơn 0.");
        }

        string maHoaDonDaCat = maHoaDon.Trim();
        string noiDungChuyenKhoan = ChuanHoaNoiDungChuyenKhoan(tienToNoiDung, maHoaDonDaCat);

        string thongTinNganHang =
            DinhDangTlv("00", maBinDaCat) +
            DinhDangTlv("01", soTkDaCat);

        string thongTinTaiKhoanNhan =
            DinhDangTlv("00", NapasAid) +
            DinhDangTlv("01", thongTinNganHang) +
            DinhDangTlv("02", MaDichVuTaiKhoan);

        var boGhepChuoi = new StringBuilder();
        boGhepChuoi.Append(DinhDangTlv("00", "01")); // Payload Format Indicator
        boGhepChuoi.Append(DinhDangTlv("01", "12")); // Point of Initiation Method: 12 = Dynamic QR
        boGhepChuoi.Append(DinhDangTlv("38", thongTinTaiKhoanNhan));
        boGhepChuoi.Append(DinhDangTlv("53", MaTienTeVnd));
        boGhepChuoi.Append(DinhDangTlv("54", soTienLamTron.ToString(CultureInfo.InvariantCulture)));
        boGhepChuoi.Append(DinhDangTlv("58", MaQuocGiaVn));

        if (!string.IsNullOrEmpty(noiDungChuyenKhoan))
        {
            string duLieuBoSung = DinhDangTlv("08", noiDungChuyenKhoan);
            boGhepChuoi.Append(DinhDangTlv("62", duLieuBoSung));
        }

        boGhepChuoi.Append("6304");
        string chuoiChuaCrc = boGhepChuoi.ToString();
        ushort crc = TinhCrc16CcittFalse(chuoiChuaCrc);
        string chuoiDayDu = chuoiChuaCrc + crc.ToString("X4", CultureInfo.InvariantCulture);

        return new KetQuaChuoiVietQr(
            ChuoiQr: chuoiDayDu,
            MaBinNganHang: maBinDaCat,
            TenNganHang: tenNganHangDaCat,
            SoTaiKhoan: soTkDaCat,
            TenChuTaiKhoan: tenChuTkDaCat,
            SoTien: soTienLamTron,
            MaHoaDon: maHoaDonDaCat,
            NoiDungChuyenKhoan: noiDungChuyenKhoan);
    }

    [GeneratedRegex(@"^\d{6}$")]
    private static partial Regex BieuThucMaBin();

    [GeneratedRegex(@"^[A-Za-z0-9]{4,30}$")]
    private static partial Regex BieuThucSoTaiKhoan();

    public static string ChuanHoaNoiDungChuyenKhoan(string? tienTo, string maHoaDon)
    {
        string tho = string.IsNullOrWhiteSpace(tienTo)
            ? maHoaDon.Trim()
            : $"{tienTo.Trim()} {maHoaDon.Trim()}";

        string thayD = tho.Replace('đ', 'd').Replace('Đ', 'D');
        string phanTach = thayD.Normalize(NormalizationForm.FormD);

        var boGhepChuoi = new StringBuilder(phanTach.Length);
        bool truocLaKhoangTrang = false;

        foreach (char c in phanTach)
        {
            UnicodeCategory nhom = CharUnicodeInfo.GetUnicodeCategory(c);
            if (nhom == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if ((c >= 'A' && c <= 'Z') ||
                (c >= 'a' && c <= 'z') ||
                (c >= '0' && c <= '9') ||
                c == '-' ||
                c == '_')
            {
                boGhepChuoi.Append(c);
                truocLaKhoangTrang = false;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (!truocLaKhoangTrang && boGhepChuoi.Length > 0)
                {
                    boGhepChuoi.Append(' ');
                    truocLaKhoangTrang = true;
                }
            }
        }

        string chuanHoa = boGhepChuoi.ToString().Trim();
        if (chuanHoa.Length > DoDaiNoiDungToiDa)
        {
            chuanHoa = chuanHoa[..DoDaiNoiDungToiDa].TrimEnd();
        }

        return chuanHoa;
    }

    /// <summary>
    /// Tính CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF, không reflect, không XOR cuối).
    /// Vector chuẩn EMVCo: "123456789" -> 0x29B1.
    /// </summary>
    public static ushort TinhCrc16CcittFalse(string dauVao)
    {
        byte[] mangByte = Encoding.ASCII.GetBytes(dauVao);
        ushort crc = 0xFFFF;

        foreach (byte b in mangByte)
        {
            crc ^= (ushort)(b << 8);
            for (int chiSo = 0; chiSo < 8; chiSo++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }

        return crc;
    }

    private static string DinhDangTlv(string id, string giaTri)
    {
        return $"{id}{giaTri.Length:D2}{giaTri}";
    }
}
