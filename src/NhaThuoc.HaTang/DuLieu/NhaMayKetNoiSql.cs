using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.CauHinh;

namespace NhaThuoc.HaTang.DuLieu;

/// <summary>
/// Nhà máy tạo kết nối SQL Server từ cấu hình ngoài appsettings.json (0 hard-code).
/// </summary>
public sealed class NhaMayKetNoiSql
{
    private readonly string _chuoiKetNoi;

    public int ThoiGianChoLenhGiay { get; }

    public NhaMayKetNoiSql(CauHinhUngDungNhaThuoc cauHinh)
    {
        ArgumentNullException.ThrowIfNull(cauHinh);

        if (string.IsNullOrWhiteSpace(cauHinh.ChuoiKetNoi))
        {
            throw new NgoaiLeTruyCapDuLieu("Chuỗi kết nối CSDL không được để trống.");
        }

        _chuoiKetNoi = cauHinh.ChuoiKetNoi;
        ThoiGianChoLenhGiay = cauHinh.ThoiGianChoLenhGiay > 0 ? cauHinh.ThoiGianChoLenhGiay : 30;
    }

    public NhaMayKetNoiSql(string chuoiKetNoi, int thoiGianChoLenhGiay = 30)
    {
        if (string.IsNullOrWhiteSpace(chuoiKetNoi))
        {
            throw new NgoaiLeTruyCapDuLieu("Chuỗi kết nối CSDL không được để trống.");
        }

        if (thoiGianChoLenhGiay <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Thời gian chờ lệnh SQL phải lớn hơn 0.");
        }

        _chuoiKetNoi = chuoiKetNoi.Trim();
        ThoiGianChoLenhGiay = thoiGianChoLenhGiay;
    }

    public static NhaMayKetNoiSql TuCauHinhUngDung(string? duongDanTepCauHinh = null)
    {
        return new NhaMayKetNoiSql(BoNapCauHinhUngDung.NapCauHinh(duongDanTepCauHinh));
    }

    public SqlConnection TaoKetNoi()
    {
        return new SqlConnection(_chuoiKetNoi);
    }
}
