using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("imports")]
[ApiController]
[Route("api/phieu-nhap")]
public sealed class PhieuNhapController : ControllerBase
{
    public sealed record DongNhapPhieuNhap(
        int IdThuoc,
        string SoLo,
        DateTime NgaySanXuat,
        DateTime HanSuDung,
        int SoLuong,
        decimal DonGiaNhap);

    public sealed record YeuCauLuuPhieuNhapTam(
        string MaPhieuNhap,
        DateTime NgayLap,
        int IdNhaCungCap,
        string? GhiChu,
        IReadOnlyList<DongNhapPhieuNhap> DanhSachChiTiet,
        decimal SoTienChietKhau = 0m,
        decimal PhanTramVat = 0m,
        decimal SoTienDaThanhToan = 0m);

    public sealed record YeuCauHuyPhieuNhap(string? LyDo);

    private readonly DichVuNhapKho _dichVuNhapKho;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public PhieuNhapController(
        DichVuNhapKho dichVuNhapKho,
        INguoiDungHienTai nguoiDungHienTai)
    {
        _dichVuNhapKho = dichVuNhapKho;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PhieuNhap>> LayTatCa(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idNhaCungCap = null,
        [FromQuery] TrangThaiChungTu? trangThai = null)
    {
        return Ok(_dichVuNhapKho.LayDanhSachPhieuNhap(tuNgay, denNgay, idNhaCungCap, trangThai));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PhieuNhap> LayTheoId(int id)
    {
        PhieuNhap? phieu = _dichVuNhapKho.LayPhieuNhapTheoId(id);
        return phieu is null ? NotFound() : Ok(phieu);
    }

    [HttpPost]
    public IActionResult TaoPhieuTam([FromBody] YeuCauLuuPhieuNhapTam yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        int idNguoiLap = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        if (yeuCau.DanhSachChiTiet is null || yeuCau.DanhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu nhập kho phải có ít nhất 1 dòng thuốc.");
        }

        var phieu = new PhieuNhap(
            maPhieuNhap: yeuCau.MaPhieuNhap,
            ngayLap: yeuCau.NgayLap,
            idNhaCungCap: yeuCau.IdNhaCungCap,
            idNguoiLap: idNguoiLap,
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: yeuCau.GhiChu);

        foreach (DongNhapPhieuNhap dong in yeuCau.DanhSachChiTiet)
        {
            if (dong is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Dòng chi tiết phiếu nhập không được để trống (null).");
            }

            phieu.ThemDongChiTiet(
                dong.IdThuoc,
                dong.SoLo,
                dong.NgaySanXuat,
                dong.HanSuDung,
                dong.SoLuong,
                dong.DonGiaNhap);
        }

        phieu.CapNhatDieuKhoanTaiChinh(yeuCau.SoTienChietKhau, yeuCau.PhanTramVat, yeuCau.SoTienDaThanhToan);

        int id = _dichVuNhapKho.TaoPhieuNhapTam(phieu);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public IActionResult CapNhatPhieuTam(int id, [FromBody] YeuCauLuuPhieuNhapTam yeuCau)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        int idNguoiLap = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(_nguoiDungHienTai);
        if (yeuCau.DanhSachChiTiet is null || yeuCau.DanhSachChiTiet.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Phiếu nhập kho phải có ít nhất 1 dòng thuốc.");
        }

        var phieu = new PhieuNhap(
            maPhieuNhap: yeuCau.MaPhieuNhap,
            ngayLap: yeuCau.NgayLap,
            idNhaCungCap: yeuCau.IdNhaCungCap,
            idNguoiLap: idNguoiLap,
            trangThai: TrangThaiChungTu.Nhap,
            ghiChu: yeuCau.GhiChu,
            id: id);

        foreach (DongNhapPhieuNhap dong in yeuCau.DanhSachChiTiet)
        {
            if (dong is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Dòng chi tiết phiếu nhập không được để trống (null).");
            }

            phieu.ThemDongChiTiet(
                dong.IdThuoc,
                dong.SoLo,
                dong.NgaySanXuat,
                dong.HanSuDung,
                dong.SoLuong,
                dong.DonGiaNhap);
        }

        phieu.CapNhatDieuKhoanTaiChinh(yeuCau.SoTienChietKhau, yeuCau.PhanTramVat, yeuCau.SoTienDaThanhToan);

        _dichVuNhapKho.CapNhatPhieuNhapTam(phieu);
        return Ok(new { thongBao = "Cập nhật phiếu nhập nháp thành công." });
    }

    [HttpPost("{id:int}/duyet")]
    public ActionResult<IReadOnlyList<LoThuoc>> Duyet(int id)
    {
        IReadOnlyList<LoThuoc> danhSachLo = _dichVuNhapKho.DuyetPhieuNhap(id, DateTime.Now);
        return Ok(danhSachLo);
    }

    [HttpPost("{id:int}/huy")]
    public IActionResult Huy(int id, [FromBody] YeuCauHuyPhieuNhap? yeuCau)
    {
        _dichVuNhapKho.HuyPhieuNhap(id, yeuCau?.LyDo, DateTime.Now);
        return Ok(new { thongBao = "Hủy phiếu nhập thành công." });
    }
}
