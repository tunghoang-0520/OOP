using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.DichVu;

public sealed record PhanBoTheoLoaiChungTu(
    string MaLoaiChungTu,
    int SoLuong,
    decimal TongTien,
    decimal TongTienHoanTat = 0m);

public sealed record BaoCaoKiemToanChungTu(
    int TongSoChungTu,
    int SoHoanTat,
    int SoNhap,
    int SoDaHuy,
    decimal TongTienHoanTat,
    IReadOnlyList<PhanBoTheoLoaiChungTu> PhanBoTheoLoai,
    IReadOnlyList<TomTatSoCaiChungTu> DanhSachTomTat);

/// <summary>
/// Động cơ kiểm toán chứng từ đa hình xuyên phân hệ (Cross-Module LSP — Tiêu chí 4.4).
/// Nhận cả PhieuNhap/PhieuXuatHuy/PhieuThanhToanCongNo (TV1) và HoaDon/PhieuDoiTra (TV2) qua ChungTuCoSo với 0 cast.
/// </summary>
public sealed class BoKiemToanChungTu
{
    public BaoCaoKiemToanChungTu TaoTomTatKiemToan(IEnumerable<ChungTuCoSo> cacChungTu)
    {
        ArgumentNullException.ThrowIfNull(cacChungTu);

        var danhSachTomTat = new List<TomTatSoCaiChungTu>();
        var nhomTheoLoai = new Dictionary<string, (int SoLuong, decimal TongTien, decimal HoanTat)>(StringComparer.OrdinalIgnoreCase);

        int soHoanTat = 0;
        int soNhap = 0;
        int soDaHuy = 0;
        decimal tongTienHoanTat = 0m;

        foreach (ChungTuCoSo chungTu in cacChungTu)
        {
            ArgumentNullException.ThrowIfNull(chungTu);

            if (chungTu.TrangThai == TrangThaiChungTu.HoanTat)
            {
                chungTu.KiemTraBatBienNghiepVu();
            }

            TomTatSoCaiChungTu tomTat = chungTu.LayTomTatSoCai();
            decimal soTien = chungTu.TinhTongTien();

            danhSachTomTat.Add(tomTat);

            decimal phanHoanTat = 0m;
            switch (tomTat.TrangThai)
            {
                case TrangThaiChungTu.HoanTat:
                    soHoanTat++;
                    tongTienHoanTat += soTien;
                    phanHoanTat = soTien;
                    break;
                case TrangThaiChungTu.Nhap:
                    soNhap++;
                    break;
                case TrangThaiChungTu.DaHuy:
                    soDaHuy++;
                    break;
            }

            if (nhomTheoLoai.TryGetValue(tomTat.MaLoaiChungTu, out var hienTai))
            {
                nhomTheoLoai[tomTat.MaLoaiChungTu] = (hienTai.SoLuong + 1, hienTai.TongTien + soTien, hienTai.HoanTat + phanHoanTat);
            }
            else
            {
                nhomTheoLoai[tomTat.MaLoaiChungTu] = (1, soTien, phanHoanTat);
            }
        }

        var danhSachPhanBo = nhomTheoLoai
            .OrderBy(capGiaTri => capGiaTri.Key, StringComparer.OrdinalIgnoreCase)
            .Select(capGiaTri => new PhanBoTheoLoaiChungTu(capGiaTri.Key, capGiaTri.Value.SoLuong, capGiaTri.Value.TongTien, capGiaTri.Value.HoanTat))
            .ToList()
            .AsReadOnly();

        return new BaoCaoKiemToanChungTu(
            TongSoChungTu: danhSachTomTat.Count,
            SoHoanTat: soHoanTat,
            SoNhap: soNhap,
            SoDaHuy: soDaHuy,
            TongTienHoanTat: tongTienHoanTat,
            PhanBoTheoLoai: danhSachPhanBo,
            DanhSachTomTat: danhSachTomTat.AsReadOnly());
    }
}
