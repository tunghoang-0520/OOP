using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;

namespace NhaThuoc.WebApi.DichVu;

/// <summary>
/// Trợ giúp xuất file báo cáo qua GoF Factory Method (NhaMayXuatBaoCaoFactory) và trả về byte stream cho HTTP response.
/// </summary>
public static class TroGiupXuatBaoCaoStream
{
    public static (byte[] DuLieuByte, string LoaiNoiDung, string TenTep) XuatRaByte(
        NhaMayXuatBaoCaoFactory nhaMayXuat,
        string maDinhDang,
        YeuCauXuatBaoCao yeuCau,
        string tienToTep)
    {
        IBoXuatBaoCao boXuat = nhaMayXuat.TaoBoXuat(maDinhDang);
        string phanMoRong = boXuat.PhanMoRongTep.StartsWith('.') ? boXuat.PhanMoRongTep : $".{boXuat.PhanMoRongTep}";
        string duongDanTam = Path.Combine(Path.GetTempPath(), $"pharmcare_{Guid.NewGuid():N}{phanMoRong}");

        try
        {
            boXuat.XuatBaoCao(yeuCau, duongDanTam);
            byte[] duLieuByte = File.ReadAllBytes(duongDanTam);
            string tenTepTaiVe = $"{tienToTep}_{DateTime.Now:yyyyMMdd_HHmmss}{phanMoRong}";
            string loaiNoiDung = phanMoRong.ToLowerInvariant() switch
            {
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".pdf" => "application/pdf",
                ".csv" => "text/csv; charset=utf-8",
                _ => "application/octet-stream"
            };
            return (duLieuByte, loaiNoiDung, tenTepTaiVe);
        }
        finally
        {
            if (File.Exists(duongDanTam))
            {
                try
                {
                    File.Delete(duongDanTam);
                }
                catch (IOException)
                {
                    // Bỏ qua lỗi dọn file tạm
                }
            }
        }
    }
}
