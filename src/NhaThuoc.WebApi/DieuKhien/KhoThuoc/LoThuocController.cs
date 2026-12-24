using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("batches")]
[ApiController]
[Route("api/lo-thuoc")]
public sealed class LoThuocController : ControllerBase
{
    public sealed record YeuCauDanhDauHetHan(DateTime? NgayThamChieu);

    private readonly DichVuLoThuoc _dichVuLoThuoc;
    private readonly ICungCapCauHinhHeThong _cungCapCauHinhHeThong;

    public LoThuocController(DichVuLoThuoc dichVuLoThuoc, ICungCapCauHinhHeThong cungCapCauHinhHeThong)
    {
        _dichVuLoThuoc = dichVuLoThuoc;
        _cungCapCauHinhHeThong = cungCapCauHinhHeThong;
    }

    [HttpGet]
    public ActionResult<KetQuaQuanLyLoThuoc> TimKiem(
        [FromQuery] DateTime? ngayThamChieu = null,
        [FromQuery] int? soNgayCanhBao = null,
        [FromQuery] string? tuKhoa = null,
        [FromQuery] int? idThuoc = null,
        [FromQuery] TrangThaiLoThuoc? trangThai = null,
        [FromQuery] bool chiConTon = false,
        [FromQuery] bool chiCanHanHoacHetHan = false)
    {
        KetQuaQuanLyLoThuoc ketQua = _dichVuLoThuoc.TimKiemLo(
            ngayThamChieu: ngayThamChieu ?? DateTime.Today,
            soNgayCanhBao: soNgayCanhBao ?? _cungCapCauHinhHeThong.HienTai.SoNgayCanhBaoCanHan,
            tuKhoa: tuKhoa,
            idThuoc: idThuoc,
            trangThai: trangThai,
            chiConTon: chiConTon,
            chiCanHanHoacHetHan: chiCanHanHoacHetHan,
            soNgayKhoaXuatBan: _cungCapCauHinhHeThong.HienTai.SoNgayKhoaCanHan);

        return Ok(ketQua);
    }

    [HttpPost("danh-dau-het-han")]
    public IActionResult DanhDauHetHan([FromBody] YeuCauDanhDauHetHan? yeuCau)
    {
        DateTime ngayThamChieu = yeuCau?.NgayThamChieu ?? DateTime.Today;
        int soLoDaDanhDau = _dichVuLoThuoc.DanhDauCacLoHetHan(ngayThamChieu, DateTime.Now);
        return Ok(new { soLoDaDanhDau });
    }
}
