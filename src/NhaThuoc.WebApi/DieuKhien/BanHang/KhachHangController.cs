using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("customers")]
[ApiController]
[Route("api/khach-hang")]
public sealed class KhachHangController : ControllerBase
{
    public sealed record YeuCauTaoKhachHang(
        string MaKhachHang,
        string HoTen,
        string? SoDienThoai,
        DateTime? NgaySinh = null,
        byte? GioiTinh = null,
        string? DiaChi = null,
        string? SoCccd = null,
        string? SoTheBhyt = null,
        string? GhiChuDiUng = null);

    public sealed record YeuCauCapNhatKhachHang(
        string HoTen,
        string? SoDienThoai,
        DateTime? NgaySinh = null,
        byte? GioiTinh = null,
        string? DiaChi = null,
        string? SoCccd = null,
        string? SoTheBhyt = null,
        string? GhiChuDiUng = null);

    public sealed record YeuCauDatTrangThaiKhachHang(bool DangHoatDong);

    public sealed record YeuCauTaoNhanhKhachHang(
        string SoDienThoai,
        string HoTen);

    private readonly DichVuKhachHang _dichVuKhachHang;

    public KhachHangController(DichVuKhachHang dichVuKhachHang)
    {
        _dichVuKhachHang = dichVuKhachHang;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<KhachHang>> TimKiem(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] HangKhachHang? hang = null,
        [FromQuery] bool baoGomNgungHoatDong = false)
    {
        return Ok(_dichVuKhachHang.TimKiem(tuKhoa, hang, baoGomNgungHoatDong ? null : true));
    }

    [HttpGet("{id:int}")]
    public ActionResult<KhachHang> LayTheoId(int id)
    {
        KhachHang? khachHang = _dichVuKhachHang.LayTheoId(id);
        return khachHang is null ? NotFound() : Ok(khachHang);
    }

    [HttpGet("theo-so-dien-thoai")]
    public ActionResult<KhachHang> LayTheoSoDienThoai([FromQuery] string soDienThoai)
    {
        KhachHang? khachHang = _dichVuKhachHang.LayTheoSoDienThoai(soDienThoai);
        return khachHang is null ? NotFound() : Ok(khachHang);
    }

    [HttpPost("tao-nhanh")]
    public ActionResult<KhachHang> TaoNhanh([FromBody] YeuCauTaoNhanhKhachHang yeuCau)
    {
        KhachHang khachHang = _dichVuKhachHang.TaoNhanhTheoSoDienThoai(yeuCau.SoDienThoai, yeuCau.HoTen);
        return Ok(khachHang);
    }

    [HttpPost]
    public ActionResult<KhachHang> Tao([FromBody] YeuCauTaoKhachHang yeuCau)
    {
        KhachHang khachHang = _dichVuKhachHang.TaoKhachHang(
            yeuCau.MaKhachHang,
            yeuCau.HoTen,
            yeuCau.SoDienThoai,
            yeuCau.NgaySinh,
            yeuCau.GioiTinh,
            yeuCau.DiaChi,
            yeuCau.SoCccd,
            yeuCau.SoTheBhyt,
            yeuCau.GhiChuDiUng);
        return Ok(khachHang);
    }

    [HttpPut("{id:int}")]
    public ActionResult<KhachHang> CapNhat(int id, [FromBody] YeuCauCapNhatKhachHang yeuCau)
    {
        KhachHang khachHang = _dichVuKhachHang.CapNhatKhachHang(
            id,
            yeuCau.HoTen,
            yeuCau.SoDienThoai,
            yeuCau.NgaySinh,
            yeuCau.GioiTinh,
            yeuCau.DiaChi,
            yeuCau.SoCccd,
            yeuCau.SoTheBhyt,
            yeuCau.GhiChuDiUng);
        return Ok(khachHang);
    }

    [HttpPatch("{id:int}/trang-thai")]
    public ActionResult<KhachHang> DatTrangThaiHoatDong(int id, [FromBody] YeuCauDatTrangThaiKhachHang yeuCau)
    {
        return Ok(_dichVuKhachHang.DatTrangThaiHoatDong(id, yeuCau.DangHoatDong));
    }
}
