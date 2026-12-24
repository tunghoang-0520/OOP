using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("returns")]
[ApiController]
[Route("api/doi-tra")]
public sealed class DoiTraController : ControllerBase
{
    public sealed record YeuCauHuyDoiTra(string LyDo);

    private readonly DichVuDoiTra _dichVuDoiTra;
    private readonly DichVuBanHang _dichVuBanHang;
    private readonly DichVuKhachHang _dichVuKhachHang;

    public DoiTraController(
        DichVuDoiTra dichVuDoiTra,
        DichVuBanHang dichVuBanHang,
        DichVuKhachHang dichVuKhachHang)
    {
        _dichVuDoiTra = dichVuDoiTra;
        _dichVuBanHang = dichVuBanHang;
        _dichVuKhachHang = dichVuKhachHang;
    }

    [HttpGet("hoa-don-hop-le")]
    public ActionResult<IReadOnlyList<HoaDon>> LayHoaDonHopLe([FromQuery] string? tuKhoa = null)
    {
        DateTime tuNgay = DateTime.Today.AddDays(-PhieuDoiTra.SoNgayDoiTraToiDa);
        DateTime denNgay = DateTime.Today;
        string? tuKhoaSach = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();
        int? idKhachHang = null;
        string? tuKhoaHoaDon = tuKhoaSach;

        if (!string.IsNullOrEmpty(tuKhoaSach))
        {
            KhachHang? theoSdt = _dichVuKhachHang.LayTheoSoDienThoai(tuKhoaSach);
            if (theoSdt is not null)
            {
                idKhachHang = theoSdt.Id;
                tuKhoaHoaDon = null;
            }
        }

        IReadOnlyList<HoaDon> danhSachHoaDon = _dichVuBanHang.TimKiemHoaDon(
            tuNgay: tuNgay,
            denNgay: denNgay,
            idKhachHang: idKhachHang,
            trangThai: TrangThaiChungTu.HoanTat,
            tuKhoa: tuKhoaHoaDon);

        return Ok(danhSachHoaDon.OrderByDescending(hoaDon => hoaDon.NgayLap).ToList());
    }

    [HttpGet("hoa-don/{idHoaDon:int}/dong-co-the-tra")]
    public ActionResult<IReadOnlyList<DongHoaDonCoTheDoiTraDto>> LayDongCoTheDoiTra(int idHoaDon)
    {
        return Ok(_dichVuDoiTra.LayCacDongCoTheDoiTra(idHoaDon));
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PhieuDoiTra>> TimKiem(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idHoaDonGoc = null,
        [FromQuery] TrangThaiChungTu? trangThai = null,
        [FromQuery] string? tuKhoa = null)
    {
        return Ok(_dichVuDoiTra.TimKiem(
            tuNgay,
            denNgay,
            idHoaDonGoc,
            trangThai,
            tuKhoa));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PhieuDoiTra> LayTheoId(int id)
    {
        PhieuDoiTra? phieu = _dichVuDoiTra.LayTheoId(id);
        return phieu is null ? NotFound() : Ok(phieu);
    }

    [HttpPost]
    public ActionResult<KetQuaDoiTra> TaoVaHoanTat([FromBody] YeuCauTaoPhieuDoiTra yeuCau)
    {
        KetQuaDoiTra ketQua = _dichVuDoiTra.TaoVaHoanTatDoiTra(yeuCau);
        return Ok(ketQua);
    }

    [HttpPost("{id:int}/huy")]
    public ActionResult<PhieuDoiTra> Huy(int id, [FromBody] YeuCauHuyDoiTra yeuCau)
    {
        PhieuDoiTra daHuy = _dichVuDoiTra.HuyPhieuDoiTra(id, yeuCau.LyDo, DateTime.Now);
        return Ok(daHuy);
    }
}
