using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("promotions")]
[ApiController]
[Route("api/khuyen-mai")]
public sealed class KhuyenMaiController : ControllerBase
{
    public sealed record YeuCauTaoKhuyenMai(
        string MaKhuyenMai,
        string TenChuongTrinh,
        LoaiGiamGiaKhuyenMai LoaiGiamGia,
        decimal GiaTriGiam,
        decimal? GiamToiDa,
        decimal DonHangToiThieu,
        DateTime NgayBatDau,
        DateTime NgayKetThuc,
        string? MoTa,
        PhamViApDungKhuyenMai PhamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? IdThuocApDung = null,
        HangKhachHang? HangKhachHangToiThieu = null,
        int? GioiHanLuotDung = null);

    public sealed record YeuCauCapNhatKhuyenMai(
        string TenChuongTrinh,
        LoaiGiamGiaKhuyenMai LoaiGiamGia,
        decimal GiaTriGiam,
        decimal? GiamToiDa,
        decimal DonHangToiThieu,
        DateTime NgayBatDau,
        DateTime NgayKetThuc,
        string? MoTa,
        PhamViApDungKhuyenMai PhamViApDung = PhamViApDungKhuyenMai.ToanHoaDon,
        int? IdThuocApDung = null,
        HangKhachHang? HangKhachHangToiThieu = null,
        int? GioiHanLuotDung = null);

    public sealed record YeuCauDatTrangThaiKhuyenMai(bool DangHoatDong);

    private readonly DichVuKhuyenMai _dichVuKhuyenMai;

    public KhuyenMaiController(DichVuKhuyenMai dichVuKhuyenMai)
    {
        _dichVuKhuyenMai = dichVuKhuyenMai;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<KhuyenMai>> TimKiem(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] bool? dangHoatDong = null)
    {
        return Ok(_dichVuKhuyenMai.TimKiem(tuKhoa: tuKhoa, dangHoatDong: dangHoatDong));
    }

    [HttpGet("hieu-luc")]
    public ActionResult<IReadOnlyList<KhuyenMai>> LayHieuLuc([FromQuery] DateTime? taiNgay = null)
    {
        return Ok(_dichVuKhuyenMai.LayKhuyenMaiHieuLuc(taiNgay));
    }

    [HttpGet("{id:int}")]
    public ActionResult<KhuyenMai> LayTheoId(int id)
    {
        KhuyenMai? khuyenMai = _dichVuKhuyenMai.LayTheoId(id);
        return khuyenMai is null ? NotFound() : Ok(khuyenMai);
    }

    [HttpGet("theo-ma")]
    public ActionResult<KhuyenMai> LayTheoMa([FromQuery] string ma)
    {
        KhuyenMai? khuyenMai = _dichVuKhuyenMai.LayTheoMa(ma);
        return khuyenMai is null ? NotFound() : Ok(khuyenMai);
    }

    [HttpPost]
    public ActionResult<KhuyenMai> Tao([FromBody] YeuCauTaoKhuyenMai yeuCau)
    {
        KhuyenMai daTao = _dichVuKhuyenMai.TaoKhuyenMai(
            yeuCau.MaKhuyenMai,
            yeuCau.TenChuongTrinh,
            yeuCau.LoaiGiamGia,
            yeuCau.GiaTriGiam,
            yeuCau.GiamToiDa,
            yeuCau.DonHangToiThieu,
            yeuCau.NgayBatDau,
            yeuCau.NgayKetThuc,
            yeuCau.MoTa,
            yeuCau.PhamViApDung,
            yeuCau.IdThuocApDung,
            yeuCau.HangKhachHangToiThieu,
            yeuCau.GioiHanLuotDung);
        return Ok(daTao);
    }

    [HttpPut("{id:int}")]
    public ActionResult<KhuyenMai> CapNhat(int id, [FromBody] YeuCauCapNhatKhuyenMai yeuCau)
    {
        KhuyenMai daCapNhat = _dichVuKhuyenMai.CapNhatKhuyenMai(
            id,
            yeuCau.TenChuongTrinh,
            yeuCau.LoaiGiamGia,
            yeuCau.GiaTriGiam,
            yeuCau.GiamToiDa,
            yeuCau.DonHangToiThieu,
            yeuCau.NgayBatDau,
            yeuCau.NgayKetThuc,
            yeuCau.MoTa,
            yeuCau.PhamViApDung,
            yeuCau.IdThuocApDung,
            yeuCau.HangKhachHangToiThieu,
            yeuCau.GioiHanLuotDung);
        return Ok(daCapNhat);
    }

    [HttpPatch("{id:int}/trang-thai")]
    public ActionResult<KhuyenMai> DatTrangThaiHoatDong(int id, [FromBody] YeuCauDatTrangThaiKhuyenMai yeuCau)
    {
        return Ok(_dichVuKhuyenMai.DatTrangThaiHoatDong(id, yeuCau.DangHoatDong));
    }

    [HttpDelete("{id:int}")]
    public IActionResult Xoa(int id)
    {
        _dichVuKhuyenMai.XoaKhuyenMai(id);
        return NoContent();
    }
}
