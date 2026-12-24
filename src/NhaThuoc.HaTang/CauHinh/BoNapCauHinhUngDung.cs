using System.Text.Json;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.HaTang.CauHinh;

/// <summary>
/// Đối tượng cấu hình bất biến dùng chung cho toàn bộ ứng dụng TV1 ↔ TV2.
/// </summary>
public sealed record CauHinhUngDungNhaThuoc(
    string ChuoiKetNoi,
    int SoNgayCanhBaoCanHan,
    int SoGioChoPhepHuyHoaDon,
    int ThoiGianChoLenhGiay,
    string ThuMucNhatKy,
    string DuongDanTepNguon,
    string MaBinNganHangVietQr = "",
    string TenNganHangVietQr = "",
    string SoTaiKhoanVietQr = "",
    string TenChuTaiKhoanVietQr = "",
    string? TienToNoiDungVietQr = null);

/// <summary>
/// Bộ nạp cấu hình duy nhất đọc từ tệp appsettings.json (0 hard-code chuỗi kết nối hay đường dẫn máy).
/// </summary>
public static class BoNapCauHinhUngDung
{
    public const string TenTepCauHinhMacDinh = "appsettings.json";
    public const string BienMoiTruongDuongDanCauHinh = "PHARMACY_CONFIG_PATH";

    private static readonly JsonSerializerOptions TuyChonJson = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>
    /// Nạp và kiểm tra hợp lệ toàn bộ cấu hình ứng dụng từ tệp JSON.
    /// </summary>
    public static CauHinhUngDungNhaThuoc NapCauHinh(string? duongDanTepCauHinh = null)
    {
        string duongDanDaGiai = XacDinhDuongDanTepCauHinh(duongDanTepCauHinh);

        if (!File.Exists(duongDanDaGiai))
        {
            throw new NgoaiLeTruyCapDuLieu(
                $"Không tìm thấy tệp cấu hình '{duongDanDaGiai}'. " +
                "Vui lòng sao chép 'appsettings.example.json' thành 'appsettings.json' và điền chuỗi kết nối 'ConnectionStrings:PharmacyDb'.");
        }

        CauHinhJsonGoc? goc;
        try
        {
            string noiDungJson = File.ReadAllText(duongDanDaGiai);
            goc = JsonSerializer.Deserialize<CauHinhJsonGoc>(noiDungJson, TuyChonJson);
        }
        catch (JsonException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu(
                $"Tệp cấu hình '{duongDanDaGiai}' có định dạng JSON không hợp lệ: {ngoaiLe.Message}",
                ngoaiLe);
        }
        catch (IOException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu(
                $"Không thể đọc tệp cấu hình '{duongDanDaGiai}': {ngoaiLe.Message}",
                ngoaiLe);
        }
        catch (UnauthorizedAccessException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu(
                $"Không có quyền truy cập tệp cấu hình '{duongDanDaGiai}': {ngoaiLe.Message}",
                ngoaiLe);
        }

        string? chuoiKetNoi = goc?.ConnectionStrings?.PharmacyDb?.Trim();
        if (string.IsNullOrWhiteSpace(chuoiKetNoi))
        {
            throw new NgoaiLeTruyCapDuLieu(
                $"Thiếu chuỗi kết nối bắt buộc 'ConnectionStrings:PharmacyDb' trong tệp cấu hình '{duongDanDaGiai}'.");
        }

        CauHinhJsonUngDung mucUngDung = goc?.AppSettings ?? new CauHinhJsonUngDung();

        int soNgayCanhBaoCanHan = KiemTraSoDuong(mucUngDung.NearExpiryWarningDays ?? 30, "AppSettings:NearExpiryWarningDays");
        int soGioChoPhepHuyHoaDon = KiemTraSoDuong(mucUngDung.InvoiceCancelWindowHours ?? 24, "AppSettings:InvoiceCancelWindowHours");
        int thoiGianChoLenhGiay = KiemTraSoDuong(mucUngDung.CommandTimeoutSeconds ?? 30, "AppSettings:CommandTimeoutSeconds");
        string thuMucNhatKy = string.IsNullOrWhiteSpace(mucUngDung.LogDirectory)
            ? "logs"
            : mucUngDung.LogDirectory.Trim();

        CauHinhJsonVietQr mucVietQr = goc?.VietQr ?? new CauHinhJsonVietQr();

        return new CauHinhUngDungNhaThuoc(
            ChuoiKetNoi: chuoiKetNoi,
            SoNgayCanhBaoCanHan: soNgayCanhBaoCanHan,
            SoGioChoPhepHuyHoaDon: soGioChoPhepHuyHoaDon,
            ThoiGianChoLenhGiay: thoiGianChoLenhGiay,
            ThuMucNhatKy: thuMucNhatKy,
            DuongDanTepNguon: duongDanDaGiai,
            MaBinNganHangVietQr: mucVietQr.BankBin?.Trim() ?? string.Empty,
            TenNganHangVietQr: mucVietQr.BankShortName?.Trim() ?? string.Empty,
            SoTaiKhoanVietQr: mucVietQr.AccountNumber?.Trim() ?? string.Empty,
            TenChuTaiKhoanVietQr: mucVietQr.AccountName?.Trim() ?? string.Empty,
            TienToNoiDungVietQr: string.IsNullOrWhiteSpace(mucVietQr.TransferPrefix)
                ? null
                : mucVietQr.TransferPrefix.Trim());
    }

    /// <summary>
    /// Đọc trực tiếp chuỗi kết nối cơ sở dữ liệu duy nhất từ appsettings.json.
    /// </summary>
    public static string LayChuoiKetNoi(string? duongDanTepCauHinh = null)
    {
        return NapCauHinh(duongDanTepCauHinh).ChuoiKetNoi;
    }

    /// <summary>
    /// Xác định đường dẫn tệp cấu hình theo thứ tự ưu tiên:
    /// (1) tham số truyền vào, (2) biến môi trường PHARMACY_CONFIG_PATH,
    /// (3) thư mục chạy AppContext.BaseDirectory, (4) thư mục làm việc hiện tại.
    /// </summary>
    public static string XacDinhDuongDanTepCauHinh(string? duongDanChiDinh = null)
    {
        if (!string.IsNullOrWhiteSpace(duongDanChiDinh))
        {
            return Path.GetFullPath(duongDanChiDinh.Trim());
        }

        string? duongDanBienMoiTruong = Environment.GetEnvironmentVariable(BienMoiTruongDuongDanCauHinh);
        if (!string.IsNullOrWhiteSpace(duongDanBienMoiTruong))
        {
            return Path.GetFullPath(duongDanBienMoiTruong.Trim());
        }

        string ungVienThuMucChay = Path.Combine(AppContext.BaseDirectory, TenTepCauHinhMacDinh);
        if (File.Exists(ungVienThuMucChay))
        {
            return ungVienThuMucChay;
        }

        string ungVienThuMucHienTai = Path.Combine(Directory.GetCurrentDirectory(), TenTepCauHinhMacDinh);
        if (File.Exists(ungVienThuMucHienTai))
        {
            return ungVienThuMucHienTai;
        }

        return ungVienThuMucChay;
    }

    private static int KiemTraSoDuong(int giaTri, string tenThamSo)
    {
        if (giaTri <= 0)
        {
            throw new NgoaiLeTruyCapDuLieu($"Tham số cấu hình '{tenThamSo}' phải lớn hơn 0 (giá trị hiện tại: {giaTri}).");
        }

        return giaTri;
    }

    private sealed class CauHinhJsonGoc
    {
        public CauHinhJsonKetNoi? ConnectionStrings { get; init; }
        public CauHinhJsonUngDung? AppSettings { get; init; }
        public CauHinhJsonVietQr? VietQr { get; init; }
    }

    private sealed class CauHinhJsonVietQr
    {
        public string? BankBin { get; init; }
        public string? BankShortName { get; init; }
        public string? AccountNumber { get; init; }
        public string? AccountName { get; init; }
        public string? TransferPrefix { get; init; }
    }

    private sealed class CauHinhJsonKetNoi
    {
        public string? PharmacyDb { get; init; }
    }

    private sealed class CauHinhJsonUngDung
    {
        public int? NearExpiryWarningDays { get; init; }
        public int? InvoiceCancelWindowHours { get; init; }
        public int? CommandTimeoutSeconds { get; init; }
        public string? LogDirectory { get; init; }
    }
}
