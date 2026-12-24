namespace NhaThuoc.DungChung.HopDong;

/// <summary>
/// Tập tham số cấu hình lõi toàn hệ thống đọc từ tệp cấu hình ngoài appsettings.json.
/// </summary>
public sealed record CauHinhNghiepVuHeThong(
    int SoNgayCanhBaoCanHan,
    int SoGioChoPhepHuyHoaDon,
    int SoNgayChoPhepDoiTra,
    int GiaTriDonHangLonToiThieu = CauHinhNghiepVuHeThong.MacDinhGiaTriDonHangLonToiThieu,
    int PhanTramGiamDonHangLon = CauHinhNghiepVuHeThong.MacDinhPhanTramGiamDonHangLon,
    int GiamToiDaDonHangLon = CauHinhNghiepVuHeThong.MacDinhGiamToiDaDonHangLon,
    int ThoiGianChoLenhGiay = CauHinhNghiepVuHeThong.MacDinhThoiGianChoLenhGiay,
    string ThuMucNhatKy = CauHinhNghiepVuHeThong.MacDinhThuMucNhatKy,
    string TenNhaThuoc = CauHinhNghiepVuHeThong.MacDinhTenNhaThuoc,
    string DiaChiNhaThuoc = CauHinhNghiepVuHeThong.MacDinhDiaChiNhaThuoc,
    string HotlineNhaThuoc = CauHinhNghiepVuHeThong.MacDinhHotlineNhaThuoc,
    string MaSoThueNhaThuoc = "",
    string SoGiayPhepGpp = "",
    string TenDuocSiPhuTrach = "",
    int SoNgayKhoaCanHan = CauHinhNghiepVuHeThong.MacDinhSoNgayKhoaCanHan,
    bool ChoPhepQuanTriMoKhoaCanHan = true,
    int DinhMucTonToiThieuMacDinh = CauHinhNghiepVuHeThong.MacDinhDinhMucTonToiThieu,
    int DinhMucTonToiDaMacDinh = CauHinhNghiepVuHeThong.MacDinhDinhMucTonToiDa,
    string ChienLuocXuatKhoMacDinh = CauHinhNghiepVuHeThong.MacDinhChienLuocXuatKho,
    string DanhSachDonViChuan = CauHinhNghiepVuHeThong.MacDinhDanhSachDonViChuan,
    string CheDoLamTronLieu = CauHinhNghiepVuHeThong.MacDinhCheDoLamTronLieu,
    int BienLoiNhuanThuocKeDonPhanTram = CauHinhNghiepVuHeThong.MacDinhBienLoiNhuanThuocKeDonPhanTram,
    int BienLoiNhuanThuocOtcPhanTram = CauHinhNghiepVuHeThong.MacDinhBienLoiNhuanThuocOtcPhanTram,
    int BienLoiNhuanTpcnPhanTram = CauHinhNghiepVuHeThong.MacDinhBienLoiNhuanTpcnPhanTram,
    int BienLoiNhuanMyPhamPhanTram = CauHinhNghiepVuHeThong.MacDinhBienLoiNhuanMyPhamPhanTram,
    bool ChoPhepNhanVienGiamGiaThuCong = CauHinhNghiepVuHeThong.MacDinhChoPhepNhanVienGiamGiaThuCong,
    int ThueVatThuocPhanTram = CauHinhNghiepVuHeThong.MacDinhThueVatThuocPhanTram,
    int ThueVatVtytMyPhamPhanTram = CauHinhNghiepVuHeThong.MacDinhThueVatVtytMyPhamPhanTram,
    bool YeuCauHoaDonGocKhiDoiTra = CauHinhNghiepVuHeThong.MacDinhYeuCauHoaDonGocKhiDoiTra,
    int SoTienTrenMotDiemTichLuy = CauHinhNghiepVuHeThong.MacDinhSoTienTrenMotDiemTichLuy,
    int GiaTriQuyDoiMotDiem = CauHinhNghiepVuHeThong.MacDinhGiaTriQuyDoiMotDiem,
    int PhanTramDoiDiemToiDa = CauHinhNghiepVuHeThong.MacDinhPhanTramDoiDiemToiDa,
    string MaBinNganHangVietQr = "",
    string TenNganHangVietQr = "",
    string SoTaiKhoanVietQr = "",
    string TenChuTaiKhoanVietQr = "",
    string? TienToNoiDungVietQr = null)
{
    public const int MacDinhSoNgayCanhBaoCanHan = 30;
    public const int MacDinhSoGioChoPhepHuyHoaDon = 24;
    public const int MacDinhSoNgayChoPhepDoiTra = 7;
    public const int MacDinhGiaTriDonHangLonToiThieu = 1_000_000;
    public const int MacDinhPhanTramGiamDonHangLon = 5;
    public const int MacDinhGiamToiDaDonHangLon = 200_000;
    public const int MacDinhThoiGianChoLenhGiay = 30;
    public const string MacDinhThuMucNhatKy = "logs";
    public const string MacDinhTenNhaThuoc = "PharmCare Pro — Nhà thuốc GPP";
    public const string MacDinhDiaChiNhaThuoc = "Chi nhánh Trung tâm - Hà Nội";
    public const string MacDinhHotlineNhaThuoc = "1900 1234";
    public const int MacDinhSoNgayKhoaCanHan = 0;
    public const int MacDinhDinhMucTonToiThieu = 20;
    public const int MacDinhDinhMucTonToiDa = 500;
    public const string MacDinhChienLuocXuatKho = "FEFO";
    public const string MacDinhDanhSachDonViChuan = "Hộp,Vỉ,Viên,Chai,Tuýp,Gói,Ống,Lọ";
    public const string MacDinhCheDoLamTronLieu = "ROUND_UP";
    public const int MacDinhBienLoiNhuanThuocKeDonPhanTram = 15;
    public const int MacDinhBienLoiNhuanThuocOtcPhanTram = 20;
    public const int MacDinhBienLoiNhuanTpcnPhanTram = 25;
    public const int MacDinhBienLoiNhuanMyPhamPhanTram = 30;
    public const bool MacDinhChoPhepNhanVienGiamGiaThuCong = false;
    public const int MacDinhThueVatThuocPhanTram = 5;
    public const int MacDinhThueVatVtytMyPhamPhanTram = 8;
    public const bool MacDinhYeuCauHoaDonGocKhiDoiTra = true;
    public const int MacDinhSoTienTrenMotDiemTichLuy = 10_000;
    public const int MacDinhGiaTriQuyDoiMotDiem = 1_000;
    public const int MacDinhPhanTramDoiDiemToiDa = 50;

    public static CauHinhNghiepVuHeThong MacDinh { get; } = new(
        MacDinhSoNgayCanhBaoCanHan,
        MacDinhSoGioChoPhepHuyHoaDon,
        MacDinhSoNgayChoPhepDoiTra);
}

/// <summary>
/// Nguồn cung cấp cấu hình hệ thống bất biến nạp từ appsettings.json.
/// </summary>
public interface ICungCapCauHinhHeThong
{
    CauHinhNghiepVuHeThong HienTai { get; }
}
