using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("disposals")]
[ApiController]
[Route("api/xuat-huy")]
public sealed class XuatHuyController : ControllerBase
{
    public sealed record DongNhapXuatHuy(int IdLoThuoc, int SoLuongXuatHuy, decimal GiaVonLichSu = 0m);

    public sealed record YeuCauLuuPhieuXuatHuyTam(
        string MaPhieuXuatHuy,
        DateTime NgayLap,
        string LyDoXuatHuy,
        string? GhiChu,
        IReadOnlyList<DongNhapXuatHuy> DanhSachChiTiet,
        LoaiXuatHuy LoaiXuatHuy = LoaiXuatHuy.HetHanHoacHuHong);

    public sealed record YeuCauDanhGiaKiemKe(
        DateTime? NgayThamChieu,
        IReadOnlyList<DongNhapKiemKeKho> CacDong);

    public sealed record YeuCauHuyPhieuXuatHuy(string? LyDo);

    private readonly DichVuXuatHuy _dichVuXuatHuy;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public XuatHuyController(DichVuXuatHuy dichVuXuatHuy, INguoiDungHienTai nguoiDungHienTai)
    {
        _dichVuXuatHuy = dichVuXuatHuy;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [HttpGet("lo-co-the-huy")]
    public ActionResult<IReadOnlyList<DongBaoCaoLoTonKho>> LayCacLoCoTheXuatHuy()
    {
        return Ok(_dichVuXuatHuy.LayCacLoCoTheXuatHuy());
    }

    [ChucNangPhanQuyen("disposals", ChiDoc = true)]
    [HttpPost("kiem-ke/danh-gia")]
    public ActionResult<KetQuaDanhGiaKiemKe> DanhGiaKiemKe([FromBody] YeuCauDanhGiaKiemKe yeuCau)
    {
        if (yeuCau?.CacDong is null || yeuCau.CacDong.Any(dong => dong is null))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Danh sách dòng kiểm kê không hợp lệ hoặc chứa phần tử trống.");
        }

        return Ok(_dichVuXuatHuy.DanhGiaKiemKeKho(yeuCau.CacDong, yeuCau.NgayThamChieu));
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PhieuXuatHuy>> LayTatCa(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] TrangThaiChungTu? trangThai = null)
    {
        return Ok(_dichVuXuatHuy.LayDanhSachPhieuXuatHuy(tuNgay, denNgay, trangThai));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PhieuXuatHuy> LayTheoId(int id)
    {
        PhieuXuatHuy? phieu = _dichVuXuatHuy.LayPhieuXuatHuyTheoId(id);
        return phieu is null ? NotFound() : Ok(phieu);
    }

    [HttpPost]
    public IActionResult TaoPhieuTam([FromBody] YeuCauLuuPhieuXuatHuyTam yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        int idNguoiLap = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        if (yeuCau.DanhSachChiTiet is null || yeuCau.DanhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu xuất hủy phải có ít nhất 1 dòng lô thuốc.");
        }

        var phieu = new PhieuXuatHuy(
            maPhieuXuatHuy: yeuCau.MaPhieuXuatHuy,
            ngayLap: yeuCau.NgayLap,
            idNguoiLap: idNguoiLap,
            lyDoXuatHuy: yeuCau.LyDoXuatHuy,
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: yeuCau.GhiChu,
            loaiXuatHuy: yeuCau.LoaiXuatHuy);

        foreach (DongNhapXuatHuy dong in yeuCau.DanhSachChiTiet)
        {
            if (dong is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Dòng chi tiết phiếu xuất hủy không được để trống (null).");
            }

            decimal giaVonLichSu = _dichVuXuatHuy.LayGiaVonLichSuLo(dong.IdLoThuoc);
            phieu.ThemDongChiTiet(dong.IdLoThuoc, dong.SoLuongXuatHuy, giaVonLichSu);
        }

        int id = _dichVuXuatHuy.TaoPhieuXuatHuyTam(phieu);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public IActionResult CapNhatPhieuTam(int id, [FromBody] YeuCauLuuPhieuXuatHuyTam yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        int idNguoiLap = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        if (yeuCau.DanhSachChiTiet is null || yeuCau.DanhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu xuất hủy phải có ít nhất 1 dòng lô thuốc.");
        }

        var phieu = new PhieuXuatHuy(
            maPhieuXuatHuy: yeuCau.MaPhieuXuatHuy,
            ngayLap: yeuCau.NgayLap,
            idNguoiLap: idNguoiLap,
            lyDoXuatHuy: yeuCau.LyDoXuatHuy,
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: yeuCau.GhiChu,
            id: id,
            loaiXuatHuy: yeuCau.LoaiXuatHuy);

        foreach (DongNhapXuatHuy dong in yeuCau.DanhSachChiTiet)
        {
            if (dong is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Dòng chi tiết phiếu xuất hủy không được để trống (null).");
            }

            decimal giaVonLichSu = _dichVuXuatHuy.LayGiaVonLichSuLo(dong.IdLoThuoc);
            phieu.ThemDongChiTiet(dong.IdLoThuoc, dong.SoLuongXuatHuy, giaVonLichSu);
        }

        _dichVuXuatHuy.CapNhatPhieuXuatHuyTam(phieu);
        return Ok(new { thongBao = "Cập nhật phiếu xuất hủy nháp thành công." });
    }

    [HttpPost("{id:int}/duyet")]
    public IActionResult Duyet(int id)
    {
        _dichVuXuatHuy.DuyetPhieuXuatHuy(id, DateTime.Now);
        return Ok(new { thongBao = "Duyệt xuất hủy thành công." });
    }

    [HttpPost("{id:int}/huy")]
    public IActionResult Huy(int id, [FromBody] YeuCauHuyPhieuXuatHuy? yeuCau)
    {
        _dichVuXuatHuy.HuyPhieuXuatHuyTam(id, yeuCau?.LyDo, DateTime.Now);
        return Ok(new { thongBao = "Hủy phiếu xuất hủy nháp thành công." });
    }
}
