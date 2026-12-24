using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Dòng chi tiết trong Phiếu xuất hủy lô thuốc hết hạn / hỏng.
/// </summary>
public sealed class ChiTietPhieuXuatHuy : ThucTheCoSo
{
    public int IdPhieuXuatHuy { get; private set; }
    public int IdLoThuoc { get; private set; }
    public int SoLuongXuatHuy { get; private set; }
    public decimal GiaVonLichSu { get; private set; }
    public decimal GiaTriThietHai => SoLuongXuatHuy * GiaVonLichSu;

    public ChiTietPhieuXuatHuy(
        int idLoThuoc,
        int soLuongXuatHuy,
        decimal giaVonLichSu,
        int idPhieuXuatHuy = 0,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (idLoThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã lô thuốc xuất hủy phải lớn hơn 0.");
        }

        if (idPhieuXuatHuy < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy không hợp lệ.");
        }

        if (soLuongXuatHuy <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (giaVonLichSu <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn giá vốn lịch sử của lô hủy phải lớn hơn 0.");
        }

        IdPhieuXuatHuy = idPhieuXuatHuy;
        IdLoThuoc = idLoThuoc;
        SoLuongXuatHuy = soLuongXuatHuy;
        GiaVonLichSu = giaVonLichSu;
    }

    public void CapNhatSoLuong(int soLuongXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        if (soLuongXuatHuy <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng xuất hủy phải lớn hơn 0.");
        }

        SoLuongXuatHuy = soLuongXuatHuy;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    internal void GanIdPhieuXuatHuy(int idPhieuXuatHuy)
    {
        if (idPhieuXuatHuy <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu xuất hủy gán cho chi tiết phải lớn hơn 0.");
        }

        IdPhieuXuatHuy = idPhieuXuatHuy;
    }
}
