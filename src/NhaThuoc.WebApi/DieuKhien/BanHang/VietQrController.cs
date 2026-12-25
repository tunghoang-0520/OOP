using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("pos", ChiDoc = true)]
[ApiController]
[Route("api/vietqr")]
public sealed class VietQrController : ControllerBase
{
    public sealed record PhanHoiCauHinhVietQr(bool DaCauHinh, ThongTinTaiKhoanVietQr? CauHinh);

    public sealed record YeuCauTaoVietQr(
        string MaHoaDon,
        decimal SoTien);

    private readonly DichVuVietQr _dichVuVietQr;

    public VietQrController(DichVuVietQr dichVuVietQr)
    {
        _dichVuVietQr = dichVuVietQr;
    }

    [HttpGet("cau-hinh")]
    public ActionResult<PhanHoiCauHinhVietQr> LayCauHinh()
    {
        ThongTinTaiKhoanVietQr? cauHinh = _dichVuVietQr.LayCauHinhHienTai();
        return Ok(new PhanHoiCauHinhVietQr(cauHinh is not null, cauHinh));
    }

    [HttpPost("tao-ma")]
    public ActionResult<KetQuaChuoiVietQr> TaoQrDong([FromBody] YeuCauTaoVietQr yeuCau)
    {
        KetQuaChuoiVietQr ketQua = _dichVuVietQr.TaoQrDong(yeuCau.MaHoaDon, yeuCau.SoTien);
        return Ok(ketQua);
    }
}
