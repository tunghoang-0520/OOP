using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Thực thể Thuốc dùng chung giữa phân hệ Kho (TV1) và Bán thuốc (TV2).
/// </summary>
public sealed class Thuoc : ThucTheCoSo
{
    public string MaThuoc { get; private set; }
    public string? MaVach { get; private set; }
    public string TenThuoc { get; private set; }
    public string HoatChat { get; private set; }
    public string DonViTinh { get; private set; }
    public decimal GiaNiemYet { get; private set; }
    public int DinhMucTonToiThieu { get; private set; }
    public int? DinhMucTonToiDa { get; private set; }
    public string DieuKienBaoQuan { get; private set; }
    public bool DuocPhepDoiTra { get; private set; }
    public bool DangHoatDong { get; private set; }
    public string? SoDangKy { get; private set; }
    public string? DangBaoChe { get; private set; }
    public string? HamLuong { get; private set; }
    public string? NhaSanXuat { get; private set; }
    public bool LaThuocKeDon { get; private set; }
    public string? ViTriLuuTru { get; private set; }

    public Thuoc(
        string maThuoc,
        string tenThuoc,
        string hoatChat,
        string donViTinh,
        decimal giaNiemYet,
        int dinhMucTonToiThieu,
        bool dangHoatDong = true,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        string? dieuKienBaoQuan = null,
        bool duocPhepDoiTra = true,
        string? maVach = null,
        int? dinhMucTonToiDa = null,
        string? soDangKy = null,
        string? dangBaoChe = null,
        string? hamLuong = null,
        string? nhaSanXuat = null,
        bool laThuocKeDon = false,
        string? viTriLuuTru = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        MaThuoc = YeuCauChuoi(maThuoc, "Mã thuốc");
        MaVach = ChuanHoaMaVach(maVach);
        TenThuoc = YeuCauChuoi(tenThuoc, "Tên thuốc");
        HoatChat = YeuCauChuoi(hoatChat, "Hoạt chất");
        DonViTinh = YeuCauChuoi(donViTinh, "Đơn vị tính");
        GiaNiemYet = KiemTraGia(giaNiemYet);
        DinhMucTonToiThieu = KiemTraDinhMuc(dinhMucTonToiThieu);
        DinhMucTonToiDa = KiemTraDinhMucToiDa(dinhMucTonToiDa, DinhMucTonToiThieu);
        DieuKienBaoQuan = string.IsNullOrWhiteSpace(dieuKienBaoQuan) ? "Thường" : dieuKienBaoQuan.Trim();
        DuocPhepDoiTra = duocPhepDoiTra;
        DangHoatDong = dangHoatDong;
        SoDangKy = ChuanHoaChuoiTuyChon(soDangKy, 50, "Số đăng ký");
        DangBaoChe = ChuanHoaChuoiTuyChon(dangBaoChe, 100, "Dạng bào chế");
        HamLuong = ChuanHoaChuoiTuyChon(hamLuong, 100, "Hàm lượng");
        NhaSanXuat = ChuanHoaChuoiTuyChon(nhaSanXuat, 150, "Nhà sản xuất");
        LaThuocKeDon = laThuocKeDon;
        ViTriLuuTru = ChuanHoaChuoiTuyChon(viTriLuuTru, 100, "Vị trí lưu kho");
    }

    public void CapNhatThongTin(
        string tenThuoc,
        string hoatChat,
        string donViTinh,
        DateTime? thoiDiemHienTai = null,
        string? dieuKienBaoQuan = null,
        bool? duocPhepDoiTra = null,
        string? maVach = null,
        string? soDangKy = null,
        string? dangBaoChe = null,
        string? hamLuong = null,
        string? nhaSanXuat = null,
        bool? laThuocKeDon = null,
        string? viTriLuuTru = null)
    {
        TenThuoc = YeuCauChuoi(tenThuoc, "Tên thuốc");
        HoatChat = YeuCauChuoi(hoatChat, "Hoạt chất");
        DonViTinh = YeuCauChuoi(donViTinh, "Đơn vị tính");
        if (maVach is not null)
        {
            MaVach = ChuanHoaMaVach(maVach);
        }
        if (dieuKienBaoQuan is not null)
        {
            DieuKienBaoQuan = string.IsNullOrWhiteSpace(dieuKienBaoQuan) ? "Thường" : dieuKienBaoQuan.Trim();
        }
        if (duocPhepDoiTra.HasValue)
        {
            DuocPhepDoiTra = duocPhepDoiTra.Value;
        }
        if (soDangKy is not null)
        {
            SoDangKy = ChuanHoaChuoiTuyChon(soDangKy, 50, "Số đăng ký");
        }
        if (dangBaoChe is not null)
        {
            DangBaoChe = ChuanHoaChuoiTuyChon(dangBaoChe, 100, "Dạng bào chế");
        }
        if (hamLuong is not null)
        {
            HamLuong = ChuanHoaChuoiTuyChon(hamLuong, 100, "Hàm lượng");
        }
        if (nhaSanXuat is not null)
        {
            NhaSanXuat = ChuanHoaChuoiTuyChon(nhaSanXuat, 150, "Nhà sản xuất");
        }
        if (laThuocKeDon.HasValue)
        {
            LaThuocKeDon = laThuocKeDon.Value;
        }
        if (viTriLuuTru is not null)
        {
            ViTriLuuTru = ChuanHoaChuoiTuyChon(viTriLuuTru, 100, "Vị trí lưu kho");
        }
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void DoiGiaNiemYet(decimal giaMoi, DateTime? thoiDiemHienTai = null)
    {
        GiaNiemYet = KiemTraGia(giaMoi);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void CapNhatDinhMucTonToiThieu(int dinhMucMoi, DateTime? thoiDiemHienTai = null)
    {
        int dinhMucHopLe = KiemTraDinhMuc(dinhMucMoi);
        if (DinhMucTonToiDa.HasValue && DinhMucTonToiDa.Value <= dinhMucHopLe)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Định mức tồn kho tối đa phải lớn hơn định mức tối thiểu.");
        }
        DinhMucTonToiThieu = dinhMucHopLe;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void CapNhatDinhMucTonToiDa(int? dinhMucToiDaMoi, DateTime? thoiDiemHienTai = null)
    {
        DinhMucTonToiDa = KiemTraDinhMucToiDa(dinhMucToiDaMoi, DinhMucTonToiThieu);
        DanhDauCapNhat(thoiDiemHienTai);
    }

    private static int? KiemTraDinhMucToiDa(int? dinhMucToiDa, int dinhMucToiThieu)
    {
        if (!dinhMucToiDa.HasValue)
        {
            return null;
        }

        if (dinhMucToiDa.Value <= 0 || dinhMucToiDa.Value <= dinhMucToiThieu)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Định mức tồn kho tối đa phải lớn hơn 0 và lớn hơn định mức tối thiểu.");
        }

        return dinhMucToiDa.Value;
    }

    public void VoHieuHoa(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = false;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void KichHoat(DateTime? thoiDiemHienTai = null)
    {
        DangHoatDong = true;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    private static string? ChuanHoaMaVach(string? maVach) =>
        ChuanHoaChuoiTuyChon(maVach, 50, "Mã vạch (Barcode)");

    private static string? ChuanHoaChuoiTuyChon(string? giaTri, int doDaiToiDa, string tenTruong)
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            return null;
        }

        string chuoiDaCat = giaTri.Trim();
        if (chuoiDaCat.Length > doDaiToiDa)
        {
            throw new NgoaiLeDuLieuKhongHopLe($"{tenTruong} không được vượt quá {doDaiToiDa} ký tự.");
        }

        return chuoiDaCat;
    }

    private static string YeuCauChuoi(string giaTri, string tenTruong)
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"{tenTruong} không được để trống.");
        }

        return giaTri.Trim();
    }

    private static decimal KiemTraGia(decimal gia)
    {
        if (gia <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giá bán niêm yết phải lớn hơn 0.");
        }

        return gia;
    }

    private static int KiemTraDinhMuc(int dinhMuc)
    {
        if (dinhMuc < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Định mức tồn tối thiểu không được âm.");
        }

        return dinhMuc;
    }
}
