using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ApiController]
[Route("api/ban-hang")]
public sealed class BanHangController : ControllerBase
{
    public sealed record TuyChonChienLuocGiamGiaDto(string Ma, string TenHienThi);

    public sealed record YeuCauXemTruocGiamGia(
        decimal TamTinh,
        string? MaChienLuoc,
        int? IdKhachHang,
        DateTime? NgayBan,
        IReadOnlyList<DongGioHangXemTruoc>? DanhSachMatHang = null);

    public sealed record YeuCauHuyHoaDon(string LyDo);

    public sealed record QuyTacGiaThueBanHangDto(
        int BienLoiNhuanThuocKeDonPhanTram,
        int BienLoiNhuanThuocOtcPhanTram,
        int BienLoiNhuanTpcnPhanTram,
        int BienLoiNhuanMyPhamPhanTram,
        bool ChoPhepNhanVienGiamGiaThuCong,
        int ThueVatThuocPhanTram,
        int ThueVatVtytMyPhamPhanTram,
        int SoNgayChoPhepDoiTra,
        bool YeuCauHoaDonGocKhiDoiTra,
        int SoTienTrenMotDiemTichLuy,
        int GiaTriQuyDoiMotDiem,
        int PhanTramDoiDiemToiDa);

    private readonly DichVuBanHang _dichVuBanHang;
    private readonly ThanhToanFacade _thanhToanFacade;
    private readonly ICungCapCauHinhHeThong _cungCapCauHinhHeThong;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public BanHangController(
        DichVuBanHang dichVuBanHang,
        ThanhToanFacade thanhToanFacade,
        ICungCapCauHinhHeThong cungCapCauHinhHeThong,
        INguoiDungHienTai nguoiDungHienTai)
    {
        _dichVuBanHang = dichVuBanHang;
        _thanhToanFacade = thanhToanFacade;
        _cungCapCauHinhHeThong = cungCapCauHinhHeThong;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [HttpGet("quy-tac-ban-hang")]
    public ActionResult<QuyTacGiaThueBanHangDto> LayQuyTacBanHang()
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        CauHinhNghiepVuHeThong cauHinh = _cungCapCauHinhHeThong.HienTai;
        return Ok(new QuyTacGiaThueBanHangDto(
            BienLoiNhuanThuocKeDonPhanTram: cauHinh.BienLoiNhuanThuocKeDonPhanTram,
            BienLoiNhuanThuocOtcPhanTram: cauHinh.BienLoiNhuanThuocOtcPhanTram,
            BienLoiNhuanTpcnPhanTram: cauHinh.BienLoiNhuanTpcnPhanTram,
            BienLoiNhuanMyPhamPhanTram: cauHinh.BienLoiNhuanMyPhamPhanTram,
            ChoPhepNhanVienGiamGiaThuCong: cauHinh.ChoPhepNhanVienGiamGiaThuCong,
            ThueVatThuocPhanTram: cauHinh.ThueVatThuocPhanTram,
            ThueVatVtytMyPhamPhanTram: cauHinh.ThueVatVtytMyPhamPhanTram,
            SoNgayChoPhepDoiTra: cauHinh.SoNgayChoPhepDoiTra,
            YeuCauHoaDonGocKhiDoiTra: cauHinh.YeuCauHoaDonGocKhiDoiTra,
            SoTienTrenMotDiemTichLuy: cauHinh.SoTienTrenMotDiemTichLuy,
            GiaTriQuyDoiMotDiem: cauHinh.GiaTriQuyDoiMotDiem,
            PhanTramDoiDiemToiDa: cauHinh.PhanTramDoiDiemToiDa));
    }

    [ChucNangPhanQuyen("pos")]
    [HttpGet("chien-luoc-giam-gia")]
    public ActionResult<IReadOnlyList<TuyChonChienLuocGiamGiaDto>> LayChienLuocGiamGia([FromQuery] DateTime? taiNgay = null)
    {
        var danhSach = _dichVuBanHang.LayDanhSachChienLuocGiamGia(taiNgay)
            .Select(chienLuoc => new TuyChonChienLuocGiamGiaDto(chienLuoc.Ma, chienLuoc.TenHienThi))
            .ToList();
        return Ok(danhSach);
    }

    [ChucNangPhanQuyen("pos", ChiDoc = true)]
    [HttpPost("xem-truoc-giam-gia")]
    public ActionResult<KetQuaXemTruocGiamGia> XemTruocGiamGia([FromBody] YeuCauXemTruocGiamGia yeuCau)
    {
        return Ok(_dichVuBanHang.XemTruocGiamGia(
            yeuCau.TamTinh,
            yeuCau.MaChienLuoc,
            yeuCau.IdKhachHang,
            yeuCau.NgayBan,
            yeuCau.DanhSachMatHang));
    }

    [ChucNangPhanQuyen("invoices")]
    [HttpGet("hoa-don")]
    public ActionResult<IReadOnlyList<HoaDon>> TimKiemHoaDon(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idKhachHang = null,
        [FromQuery] int? idNguoiLap = null,
        [FromQuery] TrangThaiChungTu? trangThai = null,
        [FromQuery] string? tuKhoa = null)
    {
        return Ok(_dichVuBanHang.TimKiemHoaDon(
            tuNgay,
            denNgay,
            idKhachHang,
            idNguoiLap,
            trangThai,
            tuKhoa));
    }

    [ChucNangPhanQuyen("invoices")]
    [HttpGet("hoa-don/{id:int}")]
    public ActionResult<HoaDon> LayHoaDonTheoId(int id)
    {
        HoaDon? hoaDon = _dichVuBanHang.LayTheoId(id);
        return hoaDon is null ? NotFound() : Ok(hoaDon);
    }

    [ChucNangPhanQuyen("invoices")]
    [HttpGet("hoa-don/quan-ly")]
    public ActionResult<IReadOnlyList<TomTatQuanLyHoaDonDto>> TimKiemHoaDonQuanLy(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] TrangThaiChungTu? trangThai = null,
        [FromQuery] PhuongThucThanhToan? phuongThucThanhToan = null,
        [FromQuery] string? tuKhoa = null)
    {
        return Ok(_dichVuBanHang.TimKiemTomTatQuanLy(tuNgay, denNgay, trangThai, phuongThucThanhToan, tuKhoa));
    }

    [ChucNangPhanQuyen("invoices")]
    [HttpGet("hoa-don/{id:int}/chi-tiet")]
    public ActionResult<ChiTietQuanLyHoaDonDto> LayChiTietHoaDonQuanLy(int id)
    {
        ChiTietQuanLyHoaDonDto? chiTiet = _dichVuBanHang.LayChiTietQuanLy(id);
        return chiTiet is null ? NotFound() : Ok(chiTiet);
    }

    [ChucNangPhanQuyen("pos")]
    [HttpPost("hoa-don")]
    public ActionResult<KetQuaHoanTatBanHang> HoanTatBanHang([FromBody] YeuCauHoanTatBanHang yeuCau)
    {
        KetQuaHoanTatBanHang ketQua = _thanhToanFacade.HoanTatBanHang(yeuCau);
        return Ok(ketQua);
    }

    [ChucNangPhanQuyen("invoices")]
    [HttpPost("hoa-don/{id:int}/huy")]
    public ActionResult<HoaDon> HuyHoaDon(int id, [FromBody] YeuCauHuyHoaDon yeuCau)
    {
        HoaDon daHuy = _dichVuBanHang.HuyHoaDon(id, yeuCau.LyDo, DateTime.Now);
        return Ok(daHuy);
    }
}
