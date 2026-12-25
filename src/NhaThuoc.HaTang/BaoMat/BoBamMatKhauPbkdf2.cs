using System.Security.Cryptography;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.HaTang.BaoMat;

/// <summary>
/// Cài đặt chuẩn PBKDF2-HMAC-SHA256 kèm salt ngẫu nhiên 16 bytes và so sánh constant-time
/// (<see cref="CryptographicOperations.FixedTimeEquals"/>) nhằm chống tấn công Rainbow Table &amp; Timing Attack.
/// </summary>
public sealed class BoBamMatKhauPbkdf2 : IBoBamMatKhau
{
    private const string DinhDanhThuatToan = "PBKDF2-SHA256";
    private const char KyTuPhanCach = '$';
    private const int KichThuocMuoiByte = 16;
    private const int KichThuocKhoaByte = 32;
    private const int SoVongLapMacDinh = 100_000;
    private const int SoVongLapToiThieu = 10_000;
    private const int SoVongLapToiDa = 1_000_000;

    private readonly int _soVongLap;

    public BoBamMatKhauPbkdf2(int soVongLap = SoVongLapMacDinh)
    {
        if (soVongLap < SoVongLapToiThieu)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Số vòng lặp PBKDF2 phải tối thiểu {SoVongLapToiThieu:N0} để đảm bảo an toàn mật khẩu.");
        }

        _soVongLap = soVongLap;
    }

    /// <inheritdoc />
    public string BamMatKhau(string matKhauThuan)
    {
        if (string.IsNullOrWhiteSpace(matKhauThuan))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mật khẩu cần băm không được để trống.");
        }

        byte[] muoi = RandomNumberGenerator.GetBytes(KichThuocMuoiByte);
        byte[] khoaDanXuat = Rfc2898DeriveBytes.Pbkdf2(
            matKhauThuan,
            muoi,
            _soVongLap,
            HashAlgorithmName.SHA256,
            KichThuocKhoaByte);

        return string.Join(
            KyTuPhanCach,
            DinhDanhThuatToan,
            _soVongLap.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Convert.ToBase64String(muoi),
            Convert.ToBase64String(khoaDanXuat));
    }

    /// <inheritdoc />
    public bool XacThucMatKhau(string matKhauThuan, string chuoiBamLuuTru)
    {
        if (string.IsNullOrEmpty(matKhauThuan) || string.IsNullOrWhiteSpace(chuoiBamLuuTru))
        {
            return false;
        }

        string[] cacPhan = chuoiBamLuuTru.Trim().Split(KyTuPhanCach);
        if (cacPhan.Length != 4)
        {
            return false;
        }

        if (!string.Equals(cacPhan[0], DinhDanhThuatToan, StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(
                cacPhan[1],
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out int soVongLap)
            || soVongLap < SoVongLapToiThieu
            || soVongLap > SoVongLapToiDa)
        {
            return false;
        }

        if (!ThuGiaiMaBase64(cacPhan[2], out byte[] muoi) || muoi.Length < KichThuocMuoiByte)
        {
            return false;
        }

        if (!ThuGiaiMaBase64(cacPhan[3], out byte[] khoaMongDoi) || khoaMongDoi.Length == 0)
        {
            return false;
        }

        byte[] khoaThucTe = Rfc2898DeriveBytes.Pbkdf2(
            matKhauThuan,
            muoi,
            soVongLap,
            HashAlgorithmName.SHA256,
            khoaMongDoi.Length);

        return CryptographicOperations.FixedTimeEquals(khoaThucTe, khoaMongDoi);
    }

    private static bool ThuGiaiMaBase64(string chuoiBase64, out byte[] duLieuByte)
    {
        if (string.IsNullOrWhiteSpace(chuoiBase64))
        {
            duLieuByte = Array.Empty<byte>();
            return false;
        }

        byte[] boDem = new byte[(chuoiBase64.Length * 3 / 4) + 3];
        if (!Convert.TryFromBase64String(chuoiBase64, boDem, out int soByteDaGhi))
        {
            duLieuByte = Array.Empty<byte>();
            return false;
        }

        duLieuByte = boDem[..soByteDaGhi];
        return true;
    }
}
