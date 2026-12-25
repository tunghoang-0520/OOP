using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.HaTang.CauHinh;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ApiController]
[Route("api/phan-quyen")]
public sealed class MaTranPhanQuyenController : ControllerBase
{
    private readonly DichVuMaTranPhanQuyen _dichVuMaTranPhanQuyen;

    public MaTranPhanQuyenController(DichVuMaTranPhanQuyen dichVuMaTranPhanQuyen)
    {
        _dichVuMaTranPhanQuyen = dichVuMaTranPhanQuyen;
    }

    [HttpGet]
    public ActionResult<BanChupMaTranPhanQuyenDto> LayMaTran()
    {
        return Ok(_dichVuMaTranPhanQuyen.LayMaTran());
    }

    [ChucNangPhanQuyen("permissions")]
    [HttpPut]
    public ActionResult<BanChupMaTranPhanQuyenDto> CapNhatMaTran([FromBody] YeuCauCapNhatMaTranPhanQuyen yeuCau)
    {
        return Ok(_dichVuMaTranPhanQuyen.CapNhatMaTran(yeuCau));
    }

    [ChucNangPhanQuyen("permissions")]
    [HttpPost("khoi-phuc")]
    public ActionResult<BanChupMaTranPhanQuyenDto> KhoiPhucMacDinh()
    {
        return Ok(_dichVuMaTranPhanQuyen.KhoiPhucMacDinh());
    }
}
