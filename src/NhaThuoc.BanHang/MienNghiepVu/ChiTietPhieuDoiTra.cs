using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Dòng chi tiết thuốc trong Phiếu Đổi Trả (Bảng n–n #5: PhieuDoiTra ↔ Thuoc/LoThuoc, BR15).
/// Lưu snapshot DonGiaHoanLichSu và cờ HoanTonVeKho (quyết định có gọi hoàn lô FEFO sang TV1 hay không).
/// </summary>
public sealed class ChiTietPhieuDoiTra : ThucTheCoSo
{
    public int IdPhieuDoiTra { get; private set; }
    public int IdThuoc { get; private set; }
    public int IdLoThuoc { get; private set; }
    public int SoLuongTra { get; private set; }
    public decimal DonGiaHoanLichSu { get; private set; }
    public bool HoanTonVeKho { get; private set; }

    public decimal ThanhTienHoan => SoLuongTra * DonGiaHoanLichSu;

    public ChiTietPhieuDoiTra(
        int idThuoc,
        int idLoThuoc,
        int soLuongTra,
        decimal donGiaHoanLichSu,
        bool hoanTonVeKho = true,
        int idPhieuDoiTra = 0,
        int id = 0)
        : base(id)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc đổi trả phải lớn hơn 0.");
        }

        if (idLoThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã lô thuốc đổi trả phải lớn hơn 0.");
        }

        if (soLuongTra <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng đổi trả phải lớn hơn 0 (BR15).");
        }

        if (donGiaHoanLichSu <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn giá hoàn lịch sử phải lớn hơn 0.");
        }

        if (idPhieuDoiTra < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả không hợp lệ.");
        }

        IdPhieuDoiTra = idPhieuDoiTra;
        IdThuoc = idThuoc;
        IdLoThuoc = idLoThuoc;
        SoLuongTra = soLuongTra;
        DonGiaHoanLichSu = donGiaHoanLichSu;
        HoanTonVeKho = hoanTonVeKho;
    }

    public void GanVaoPhieuDoiTra(int idPhieuDoiTra)
    {
        if (idPhieuDoiTra <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu đổi trả gắn kết phải lớn hơn 0.");
        }

        IdPhieuDoiTra = idPhieuDoiTra;
    }
}
