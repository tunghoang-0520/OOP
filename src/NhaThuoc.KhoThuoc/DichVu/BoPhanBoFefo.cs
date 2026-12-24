using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.DichVu;

/// <summary>
/// Thuật toán phân bổ xuất kho FEFO (First-Expired-First-Out) hoặc FIFO (First-In-First-Out) cho lô thuốc (BR03),
/// hỗ trợ khóa xuất bán lô cận hạn theo cấu hình kho.
/// </summary>
public sealed class BoPhanBoFefo
{
    public IReadOnlyList<KetQuaPhanBoLo> PhanBo(
        int idThuoc,
        int soLuongYeuCau,
        DateTime ngayBan,
        IEnumerable<LoThuoc> danhSachLoUngVien,
        DateTime? thoiDiemHienTai = null,
        string chienLuocXuatKho = "FEFO",
        int soNgayKhoaCanHan = 0)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc phân bổ FEFO phải lớn hơn 0.");
        }

        if (soLuongYeuCau <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng yêu cầu phân bổ FEFO phải lớn hơn 0.");
        }

        ArgumentNullException.ThrowIfNull(danhSachLoUngVien);

        List<LoThuoc> loDuocPhepBan = danhSachLoUngVien
            .Where(lo => lo.IdThuoc == idThuoc && lo.DuocPhepBanTai(ngayBan))
            .ToList();

        int tongTruocKhiKhoa = loDuocPhepBan.Sum(lo => lo.SoLuongTon);

        IEnumerable<LoThuoc> loMoKhoa = soNgayKhoaCanHan > 0
            ? loDuocPhepBan.Where(lo => (lo.HanSuDung.Date - ngayBan.Date).Days > soNgayKhoaCanHan)
            : loDuocPhepBan;

        bool dungFifo = string.Equals(chienLuocXuatKho?.Trim(), "FIFO", StringComparison.OrdinalIgnoreCase);
        var loHopLe = (dungFifo
            ? loMoKhoa
                .OrderBy(lo => lo.NgayTao)
                .ThenBy(lo => lo.IdPhieuNhap)
                .ThenBy(lo => lo.Id)
            : loMoKhoa
                .OrderBy(lo => lo.HanSuDung.Date)
                .ThenBy(lo => lo.Id))
            .ToList();

        int tongKhaDung = loHopLe.Sum(lo => lo.SoLuongTon);
        if (tongKhaDung < soLuongYeuCau)
        {
            if (soNgayKhoaCanHan > 0 && tongTruocKhiKhoa >= soLuongYeuCau)
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Thuốc #{idThuoc} chỉ còn lô cận hạn trong vòng {soNgayKhoaCanHan} ngày nên đã bị khóa xuất bán theo cấu hình kho.");
            }

            throw new NgoaiLeKhongDuTonKho(idThuoc, soLuongYeuCau, tongKhaDung);
        }

        var thoiDiemHieuLuc = thoiDiemHienTai ?? ngayBan;
        var ketQuaPhanBo = new List<KetQuaPhanBoLo>();
        int conLai = soLuongYeuCau;

        foreach (var lo in loHopLe)
        {
            if (conLai == 0)
            {
                break;
            }

            int soLuongLay = Math.Min(conLai, lo.SoLuongTon);
            lo.TruTonKho(soLuongLay, ngayBan, thoiDiemHieuLuc);

            ketQuaPhanBo.Add(new KetQuaPhanBoLo(
                IdLoThuoc: lo.Id,
                IdThuoc: lo.IdThuoc,
                SoLo: lo.SoLo,
                HanSuDung: lo.HanSuDung,
                SoLuongPhanBo: soLuongLay,
                GiaVonLichSu: lo.GiaVonLichSu));

            conLai -= soLuongLay;
        }

        return ketQuaPhanBo.AsReadOnly();
    }
}
