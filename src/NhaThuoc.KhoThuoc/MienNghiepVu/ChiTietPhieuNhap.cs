using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Dòng chi tiết trong Phiếu nhập kho thuốc (BR01).
/// </summary>
public sealed class ChiTietPhieuNhap : ThucTheCoSo
{
    public const int SoNgayHanDungToiThieuKhiNhap = 30;

    public int IdPhieuNhap { get; private set; }
    public int IdThuoc { get; private set; }
    public string SoLo { get; private set; }
    public DateTime NgaySanXuat { get; private set; }
    public DateTime HanSuDung { get; private set; }
    public int SoLuong { get; private set; }
    public decimal DonGiaNhap { get; private set; }
    public decimal ThanhTien => SoLuong * DonGiaNhap;

    public ChiTietPhieuNhap(
        int idThuoc,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        int idPhieuNhap = 0,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc trong chi tiết phiếu nhập phải lớn hơn 0.");
        }

        if (idPhieuNhap < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập không hợp lệ.");
        }

        IdThuoc = idThuoc;
        IdPhieuNhap = idPhieuNhap;
        SoLo = KiemTraSoLo(soLo);
        KiemTraNgaySanXuatVaHanDung(ngaySanXuat, hanSuDung);
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuong = KiemTraSoLuong(soLuong);
        DonGiaNhap = KiemTraDonGia(donGiaNhap);
    }

    public void KiemTraHanDungKhiNhap(DateTime ngayNhap)
    {
        if (NgaySanXuat.Date > ngayNhap.Date)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Lô thuốc '{SoLo}' có ngày sản xuất ({NgaySanXuat:dd/MM/yyyy}) không được lớn hơn ngày nhập ({ngayNhap:dd/MM/yyyy}) (BR01).");
        }

        if (HanSuDung.Date <= ngayNhap.Date.AddDays(SoNgayHanDungToiThieuKhiNhap))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc '{SoLo}' có hạn sử dụng ({HanSuDung:dd/MM/yyyy}) phải lớn hơn ngày nhập tối thiểu {SoNgayHanDungToiThieuKhiNhap} ngày (BR01).");
        }
    }

    public void CapNhatDong(
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? thoiDiemHienTai = null)
    {
        SoLo = KiemTraSoLo(soLo);
        KiemTraNgaySanXuatVaHanDung(ngaySanXuat, hanSuDung);
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuong = KiemTraSoLuong(soLuong);
        DonGiaNhap = KiemTraDonGia(donGiaNhap);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    internal void GanIdPhieuNhap(int idPhieuNhap)
    {
        if (idPhieuNhap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập gán cho chi tiết phải lớn hơn 0.");
        }

        IdPhieuNhap = idPhieuNhap;
    }

    private static string KiemTraSoLo(string soLo)
    {
        if (string.IsNullOrWhiteSpace(soLo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lô trong chi tiết nhập không được để trống.");
        }

        return soLo.Trim();
    }

    private static void KiemTraNgaySanXuatVaHanDung(DateTime ngaySanXuat, DateTime hanSuDung)
    {
        if (ngaySanXuat == default || hanSuDung == default || hanSuDung.Date <= ngaySanXuat.Date)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Hạn sử dụng phải lớn hơn ngày sản xuất (BR01).");
        }
    }

    private static int KiemTraSoLuong(int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng nhập phải lớn hơn 0 (BR01).");
        }

        return soLuong;
    }

    private static decimal KiemTraDonGia(decimal donGiaNhap)
    {
        if (donGiaNhap <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn giá nhập phải lớn hơn 0 (BR01).");
        }

        return donGiaNhap;
    }
}
