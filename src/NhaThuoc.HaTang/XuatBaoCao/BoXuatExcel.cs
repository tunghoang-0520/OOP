using ClosedXML.Excel;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.HaTang.XuatBaoCao;

/// <summary>
/// Bộ xuất báo cáo Excel (.xlsx) sử dụng ClosedXML tạo workbook trực tiếp.
/// </summary>
public sealed class BoXuatExcel : IBoXuatBaoCao
{
    private static readonly XLColor MauNenTieuDe = XLColor.FromHtml("#0F766E");
    private static readonly XLColor MauNenXenKe = XLColor.FromHtml("#F0FDFA");
    private static readonly XLColor MauVien = XLColor.FromHtml("#CBD5E1");

    private readonly ICungCapCauHinhHeThong? _boCungCapCauHinhHeThong;

    public BoXuatExcel(ICungCapCauHinhHeThong? boCungCapCauHinhHeThong = null)
    {
        _boCungCapCauHinhHeThong = boCungCapCauHinhHeThong;
    }

    public string MaDinhDang => "EXCEL";
    public string TenHienThi => "Excel (.xlsx)";
    public string PhanMoRongTep => ".xlsx";

    public void XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat)
    {
        ArgumentNullException.ThrowIfNull(yeuCau);

        if (string.IsNullOrWhiteSpace(duongDanTepXuat))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đường dẫn tệp xuất Excel không được để trống.");
        }

        if (yeuCau.TieuDeCot.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Báo cáo xuất Excel phải có ít nhất một cột tiêu đề.");
        }

        try
        {
            string? thuMuc = Path.GetDirectoryName(Path.GetFullPath(duongDanTepXuat));
            if (!string.IsNullOrWhiteSpace(thuMuc))
            {
                Directory.CreateDirectory(thuMuc);
            }

            using var soLamViec = new XLWorkbook();
            IXLWorksheet trangTinh = soLamViec.Worksheets.Add("Báo cáo");

            int soCot = yeuCau.TieuDeCot.Count;
            int doRongTieuDe = Math.Max(soCot, 2);
            int dong = VeKhoiTieuDe(trangTinh, yeuCau, _boCungCapCauHinhHeThong?.HienTai, doRongTieuDe);

            dong = VeBangDuLieu(trangTinh, dong, yeuCau.TieuDeCot, yeuCau.CacDong);

            if (yeuCau.TongHopSoLieu is not null && yeuCau.TongHopSoLieu.Count > 0)
            {
                VeTongHopSoLieu(trangTinh, dong + 1, yeuCau.TongHopSoLieu);
            }

            trangTinh.Columns(1, doRongTieuDe).AdjustToContents(10.0, 48.0);
            soLamViec.SaveAs(duongDanTepXuat);
        }
        catch (IOException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không thể ghi tệp Excel '{duongDanTepXuat}': {ngoaiLe.Message}", ngoaiLe);
        }
        catch (UnauthorizedAccessException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không có quyền ghi tệp Excel '{duongDanTepXuat}': {ngoaiLe.Message}", ngoaiLe);
        }
    }

    private static int VeKhoiTieuDe(
        IXLWorksheet trangTinh,
        YeuCauXuatBaoCao yeuCau,
        CauHinhNghiepVuHeThong? cauHinhHeThong,
        int doRong)
    {
        string tenNhaThuoc = !string.IsNullOrWhiteSpace(cauHinhHeThong?.TenNhaThuoc)
            ? cauHinhHeThong.TenNhaThuoc
            : CauHinhNghiepVuHeThong.MacDinhTenNhaThuoc;
        string diaChiNhaThuoc = !string.IsNullOrWhiteSpace(cauHinhHeThong?.DiaChiNhaThuoc)
            ? cauHinhHeThong.DiaChiNhaThuoc
            : CauHinhNghiepVuHeThong.MacDinhDiaChiNhaThuoc;
        string hotlineNhaThuoc = !string.IsNullOrWhiteSpace(cauHinhHeThong?.HotlineNhaThuoc)
            ? cauHinhHeThong.HotlineNhaThuoc
            : CauHinhNghiepVuHeThong.MacDinhHotlineNhaThuoc;

        int dong = 1;

        IXLRange vungTen = trangTinh.Range(dong, 1, dong, doRong).Merge();
        vungTen.Value = tenNhaThuoc;
        vungTen.Style.Font.Bold = true;
        vungTen.Style.Font.FontSize = 13;
        vungTen.Style.Font.FontColor = MauNenTieuDe;
        dong++;

        IXLRange vungLienHe = trangTinh.Range(dong, 1, dong, doRong).Merge();
        vungLienHe.Value = $"{diaChiNhaThuoc} | Hotline: {hotlineNhaThuoc}";
        vungLienHe.Style.Font.FontSize = 9.5;
        vungLienHe.Style.Font.FontColor = XLColor.FromHtml("#475569");
        dong += 2;

        IXLRange vungTieuDe = trangTinh.Range(dong, 1, dong, doRong).Merge();
        vungTieuDe.Value = yeuCau.TieuDeBaoCao ?? string.Empty;
        vungTieuDe.Style.Font.Bold = true;
        vungTieuDe.Style.Font.FontSize = 15;
        vungTieuDe.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        dong++;

        if (!string.IsNullOrWhiteSpace(yeuCau.PhuDe))
        {
            IXLRange vungPhuDe = trangTinh.Range(dong, 1, dong, doRong).Merge();
            vungPhuDe.Value = yeuCau.PhuDe;
            vungPhuDe.Style.Font.Italic = true;
            vungPhuDe.Style.Font.FontSize = 10;
            vungPhuDe.Style.Font.FontColor = XLColor.FromHtml("#475569");
            vungPhuDe.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            dong++;
        }

        string nguoiTao = string.IsNullOrWhiteSpace(yeuCau.NguoiTao) ? string.Empty : $" | Người xuất: {yeuCau.NguoiTao}";
        IXLRange vungThongTin = trangTinh.Range(dong, 1, dong, doRong).Merge();
        vungThongTin.Value = $"Ngày xuất: {yeuCau.ThoiDiemTao:dd/MM/yyyy HH:mm}{nguoiTao}";
        vungThongTin.Style.Font.FontSize = 9.5;
        vungThongTin.Style.Font.FontColor = XLColor.FromHtml("#64748B");
        vungThongTin.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        dong += 2;

        return dong;
    }

    private static int VeBangDuLieu(
        IXLWorksheet trangTinh,
        int dongTieuDe,
        IReadOnlyList<string> tieuDeCot,
        IReadOnlyList<IReadOnlyList<string>> cacDong)
    {
        int soCot = tieuDeCot.Count;

        for (int chiSo = 0; chiSo < soCot; chiSo++)
        {
            IXLCell o = trangTinh.Cell(dongTieuDe, chiSo + 1);
            o.Value = tieuDeCot[chiSo];
            o.Style.Font.Bold = true;
            o.Style.Font.FontColor = XLColor.White;
            o.Style.Fill.BackgroundColor = MauNenTieuDe;
            o.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            o.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            o.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            o.Style.Border.OutsideBorderColor = MauVien;
        }

        trangTinh.Row(dongTieuDe).Height = 22;

        int dongHienTai = dongTieuDe + 1;
        for (int chiSo = 0; chiSo < cacDong.Count; chiSo++)
        {
            IReadOnlyList<string> duLieuDong = cacDong[chiSo];
            bool laDongLe = chiSo % 2 == 1;

            for (int chiSoPhu = 0; chiSoPhu < soCot; chiSoPhu++)
            {
                IXLCell o = trangTinh.Cell(dongHienTai, chiSoPhu + 1);
                o.Value = chiSoPhu < duLieuDong.Count ? duLieuDong[chiSoPhu] : string.Empty;
                o.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                o.Style.Border.OutsideBorderColor = MauVien;

                if (laDongLe)
                {
                    o.Style.Fill.BackgroundColor = MauNenXenKe;
                }
            }

            dongHienTai++;
        }

        return dongHienTai;
    }

    private static void VeTongHopSoLieu(
        IXLWorksheet trangTinh,
        int dongBatDau,
        IReadOnlyDictionary<string, string> tongHopSoLieu)
    {
        int dongHienTai = dongBatDau;
        foreach (KeyValuePair<string, string> mucTongHop in tongHopSoLieu)
        {
            IXLCell oKhoa = trangTinh.Cell(dongHienTai, 1);
            oKhoa.Value = mucTongHop.Key;
            oKhoa.Style.Font.Bold = true;
            oKhoa.Style.Fill.BackgroundColor = MauNenXenKe;
            oKhoa.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            oKhoa.Style.Border.OutsideBorderColor = MauVien;

            IXLCell oGiaTri = trangTinh.Cell(dongHienTai, 2);
            oGiaTri.Value = mucTongHop.Value;
            oGiaTri.Style.Font.Bold = true;
            oGiaTri.Style.Fill.BackgroundColor = MauNenXenKe;
            oGiaTri.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            oGiaTri.Style.Border.OutsideBorderColor = MauVien;

            dongHienTai++;
        }
    }
}
