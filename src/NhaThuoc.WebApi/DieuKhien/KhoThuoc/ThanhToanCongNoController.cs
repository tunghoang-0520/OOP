using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("debt-payments")]
[ApiController]
[Route("api/thanh-toan-cong-no")]
public sealed class ThanhToanCongNoController : ControllerBase
{
    public sealed record YeuCauTaoThanhToanCongNo(
        string MaPhieuThanhToan,
        int IdNhaCungCap,
        decimal SoTienThanhToan,
        PhuongThucThanhToan PhuongThucThanhToan,
        string? SoChungTuThamChieu,
        string? GhiChu,
        DateTime? NgayThanhToan);

    public sealed record YeuCauHuyThanhToanCongNo(string LyDo);

    private readonly DichVuCongNoNcc _dichVuCongNoNcc;

    public ThanhToanCongNoController(DichVuCongNoNcc dichVuCongNoNcc)
    {
        _dichVuCongNoNcc = dichVuCongNoNcc;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PhieuThanhToanCongNo>> LayTatCa(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idNhaCungCap = null,
        [FromQuery] TrangThaiChungTu? trangThai = null)
    {
        return Ok(_dichVuCongNoNcc.LayDanhSachPhieuThanhToan(tuNgay, denNgay, idNhaCungCap, trangThai));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PhieuThanhToanCongNo> LayTheoId(int id)
    {
        PhieuThanhToanCongNo? phieu = _dichVuCongNoNcc.LayTheoId(id);
        return phieu is null ? NotFound() : Ok(phieu);
    }

    [HttpPost]
    public ActionResult<PhieuThanhToanCongNo> Tao([FromBody] YeuCauTaoThanhToanCongNo yeuCau)
    {
        PhieuThanhToanCongNo phieu = _dichVuCongNoNcc.ThanhToanCongNoNcc(
            maPhieuThanhToan: yeuCau.MaPhieuThanhToan,
            idNhaCungCap: yeuCau.IdNhaCungCap,
            soTienThanhToan: yeuCau.SoTienThanhToan,
            phuongThucThanhToan: yeuCau.PhuongThucThanhToan,
            soChungTuThamChieu: yeuCau.SoChungTuThamChieu,
            ghiChu: yeuCau.GhiChu,
            ngayThanhToan: yeuCau.NgayThanhToan);

        return Ok(phieu);
    }

    [HttpPost("{id:int}/huy")]
    public ActionResult<PhieuThanhToanCongNo> Huy(int id, [FromBody] YeuCauHuyThanhToanCongNo yeuCau)
    {
        PhieuThanhToanCongNo daHuy = _dichVuCongNoNcc.HuyPhieuThanhToan(id, yeuCau.LyDo, DateTime.Now);
        return Ok(daHuy);
    }
}
