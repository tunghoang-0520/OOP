using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.HaTang.DuLieu;

/// <summary>
/// Tiện ích dùng chung cho các SQL Repository để mở kết nối an toàn hoặc dùng chung DonViCongViecSql.
/// </summary>
internal static class TroGiupKhoSql
{
    public static TResult ThucThiVoiKetNoi<TResult>(
        NhaMayKetNoiSql nhaMayKetNoi,
        IDonViCongViec? donViCongViec,
        Func<SqlConnection, SqlTransaction?, TResult> hanhDong)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        ArgumentNullException.ThrowIfNull(hanhDong);

        if (donViCongViec is not null)
        {
            if (donViCongViec is not DonViCongViecSql donViSql)
            {
                throw new ArgumentException("IDonViCongViec phải là thực thể DonViCongViecSql.", nameof(donViCongViec));
            }

            try
            {
                var ketNoi = donViSql.DamBaoMoKetNoi();
                return hanhDong(ketNoi, donViSql.GiaoDichHienTai);
            }
            catch (SqlException ngoaiLe)
            {
                throw new NgoaiLeTruyCapDuLieu($"Lỗi truy vấn cơ sở dữ liệu: {ngoaiLe.Message}", ngoaiLe);
            }
        }

        using var ketNoiDocLap = nhaMayKetNoi.TaoKetNoi();
        try
        {
            ketNoiDocLap.Open();
            return hanhDong(ketNoiDocLap, null);
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Lỗi truy vấn cơ sở dữ liệu: {ngoaiLe.Message}", ngoaiLe);
        }
    }

    public static void ThucThiVoiKetNoi(
        NhaMayKetNoiSql nhaMayKetNoi,
        IDonViCongViec? donViCongViec,
        Action<SqlConnection, SqlTransaction?> hanhDong)
    {
        ThucThiVoiKetNoi(nhaMayKetNoi, donViCongViec, (ketNoi, giaoDich) =>
        {
            hanhDong(ketNoi, giaoDich);
            return true;
        });
    }

    public static SqlCommand TaoLenh(
        SqlConnection ketNoi,
        SqlTransaction? giaoDich,
        string cauLenhSql,
        int thoiGianChoLenhGiay)
    {
        var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = cauLenhSql;
        lenhSql.Transaction = giaoDich;
        lenhSql.CommandTimeout = thoiGianChoLenhGiay > 0 ? thoiGianChoLenhGiay : 30;
        return lenhSql;
    }

    public static void ThemThamSo(SqlCommand lenhSql, string tenThamSo, SqlDbType kieuDuLieu, object? giaTri)
    {
        var thamSo = lenhSql.Parameters.Add(tenThamSo, kieuDuLieu);
        thamSo.Value = giaTri ?? DBNull.Value;
    }

    public static void ThemThamSoDecimal(SqlCommand lenhSql, string tenThamSo, decimal giaTri)
    {
        var thamSo = lenhSql.Parameters.Add(tenThamSo, SqlDbType.Decimal);
        thamSo.Precision = 18;
        thamSo.Scale = 2;
        thamSo.Value = giaTri;
    }

    public static void ThemThamSoDecimal(SqlCommand lenhSql, string tenThamSo, decimal? giaTri)
    {
        var thamSo = lenhSql.Parameters.Add(tenThamSo, SqlDbType.Decimal);
        thamSo.Precision = 18;
        thamSo.Scale = 2;
        thamSo.Value = giaTri.HasValue ? giaTri.Value : DBNull.Value;
    }
}
