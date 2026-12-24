using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.BanHang.MienNghiepVu;

/// <summary>
/// Chi tiết dòng thuốc bán trong Hóa đơn (bảng n-n #4: HoaDon &lt;-&gt; Thuoc/LoThuoc).
/// Lưu cứng snapshot DonGiaBanLichSu &amp; GiaVonLichSu theo từng lô FEFO để bảo toàn lịch sử tài chính (BR08).
/// </summary>
public sealed class ChiTietHoaDon : ThucTheCoSo
{
    public int IdHoaDon { get; private set; }
    public int IdThuoc { get; private set; }
    public int IdLoThuoc { get; private set; }
    public int SoLuong { get; private set; }
    public decimal DonGiaBanLichSu { get; private set; }
    public decimal GiaVonLichSu { get; private set; }

    public decimal ThanhTien => SoLuong * DonGiaBanLichSu;
    public decimal TongGiaVon => SoLuong * GiaVonLichSu;

    public ChiTietHoaDon(
        int idHoaDon,
        int idThuoc,
        int idLoThuoc,
        int soLuong,
        decimal donGiaBanLichSu,
        decimal giaVonLichSu,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (idHoaDon < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn không được âm.");
        }

        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (idLoThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã lô thuốc FEFO trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng bán trên chi tiết hóa đơn phải lớn hơn 0.");
        }

        if (donGiaBanLichSu <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn giá bán lịch sử phải lớn hơn 0 (BR08).");
        }

        if (giaVonLichSu < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn giá vốn lịch sử không được âm (BR08).");
        }

        IdHoaDon = idHoaDon;
        IdThuoc = idThuoc;
        IdLoThuoc = idLoThuoc;
        SoLuong = soLuong;
        DonGiaBanLichSu = donGiaBanLichSu;
        GiaVonLichSu = giaVonLichSu;
    }

    /// <summary>
    /// Tính lợi nhuận gộp trước giảm giá trên từng dòng theo snapshot giá bán và giá vốn lô FEFO.
    /// </summary>
    public decimal TinhLoiNhuanGop()
    {
        return (DonGiaBanLichSu - GiaVonLichSu) * SoLuong;
    }

    public void GanVaoHoaDon(int idHoaDon)
    {
        if (idHoaDon <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (IdHoaDon > 0 && IdHoaDon != idHoaDon)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Dòng chi tiết đã thuộc hóa đơn #{IdHoaDon}, không thể chuyển sang #{idHoaDon}.");
        }

        IdHoaDon = idHoaDon;
    }
}
