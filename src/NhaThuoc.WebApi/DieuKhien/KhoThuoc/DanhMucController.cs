using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.HopDong;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("drugs")]
[ApiController]
[Route("api/danh-muc")]
public sealed class DanhMucController : ControllerBase
{
    private readonly DichVuDanhMuc _dichVuDanhMuc;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ICungCapCauHinhHeThong _cungCapCauHinhHeThong;

    public DanhMucController(
        DichVuDanhMuc dichVuDanhMuc,
        INguoiDungHienTai nguoiDungHienTai,
        ICungCapCauHinhHeThong cungCapCauHinhHeThong)
    {
        _dichVuDanhMuc = dichVuDanhMuc;
        _nguoiDungHienTai = nguoiDungHienTai;
        _cungCapCauHinhHeThong = cungCapCauHinhHeThong;
    }

    [HttpGet("quy-tac-kho")]
    public ActionResult<QuyTacKhoHoatDongDto> LayQuyTacKho()
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        CauHinhNghiepVuHeThong cauHinh = _cungCapCauHinhHeThong.HienTai;
        string[] danhSachDonVi = cauHinh.DanhSachDonViChuan
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return Ok(new QuyTacKhoHoatDongDto(
            DanhSachDonViChuan: danhSachDonVi,
            DinhMucTonToiThieuMacDinh: cauHinh.DinhMucTonToiThieuMacDinh,
            ChienLuocXuatKhoMacDinh: cauHinh.ChienLuocXuatKhoMacDinh,
            SoNgayCanhBaoCanHan: cauHinh.SoNgayCanhBaoCanHan,
            SoNgayKhoaCanHan: cauHinh.SoNgayKhoaCanHan,
            ChoPhepQuanTriMoKhoaCanHan: cauHinh.ChoPhepQuanTriMoKhoaCanHan));
    }

    [HttpGet("thuoc")]
    public ActionResult<IReadOnlyList<ThongTinTomTatThuocDto>> TimKiemThuoc(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] bool chiDuoiDinhMucToiThieu = false,
        [FromQuery] bool baoGomNgungHoatDong = false,
        [FromQuery] bool? laThuocKeDon = null)
    {
        return Ok(_dichVuDanhMuc.TimKiemThuoc(
            tuKhoa: tuKhoa,
            chiDuoiDinhMucToiThieu: chiDuoiDinhMucToiThieu,
            baoGomNgungHoatDong: baoGomNgungHoatDong,
            laThuocKeDon: laThuocKeDon));
    }

    [HttpPost("thuoc")]
    public IActionResult TaoThuoc([FromBody] YeuCauTaoThuoc yeuCau)
    {
        var thuoc = new Thuoc(
            maThuoc: yeuCau.MaThuoc,
            tenThuoc: yeuCau.TenThuoc,
            hoatChat: yeuCau.HoatChat,
            donViTinh: yeuCau.DonViTinh,
            giaNiemYet: yeuCau.GiaNiemYet,
            dinhMucTonToiThieu: yeuCau.DinhMucTonToiThieu,
            dieuKienBaoQuan: yeuCau.DieuKienBaoQuan,
            duocPhepDoiTra: yeuCau.DuocPhepDoiTra,
            maVach: yeuCau.MaVach,
            dinhMucTonToiDa: yeuCau.DinhMucTonToiDa,
            soDangKy: yeuCau.SoDangKy,
            dangBaoChe: yeuCau.DangBaoChe,
            hamLuong: yeuCau.HamLuong,
            nhaSanXuat: yeuCau.NhaSanXuat,
            laThuocKeDon: yeuCau.LaThuocKeDon,
            viTriLuuTru: yeuCau.ViTriLuuTru);
        int id = _dichVuDanhMuc.TaoThuoc(thuoc);
        return Ok(new { id });
    }

    [HttpPut("thuoc/{id:int}")]
    public IActionResult CapNhatThuoc(int id, [FromBody] YeuCauCapNhatThuoc yeuCau)
    {
        _dichVuDanhMuc.CapNhatThuoc(
            idThuoc: id,
            tenThuoc: yeuCau.TenThuoc,
            hoatChat: yeuCau.HoatChat,
            donViTinh: yeuCau.DonViTinh,
            giaNiemYet: yeuCau.GiaNiemYet,
            dinhMucTonToiThieu: yeuCau.DinhMucTonToiThieu,
            dieuKienBaoQuan: yeuCau.DieuKienBaoQuan,
            duocPhepDoiTra: yeuCau.DuocPhepDoiTra,
            maVach: yeuCau.MaVach,
            dinhMucTonToiDa: yeuCau.DinhMucTonToiDa,
            soDangKy: yeuCau.SoDangKy,
            dangBaoChe: yeuCau.DangBaoChe,
            hamLuong: yeuCau.HamLuong,
            nhaSanXuat: yeuCau.NhaSanXuat,
            laThuocKeDon: yeuCau.LaThuocKeDon,
            viTriLuuTru: yeuCau.ViTriLuuTru);
        return Ok(new { thongBao = "Cập nhật thuốc thành công." });
    }

    [HttpPatch("thuoc/{id:int}/trang-thai")]
    public IActionResult DatTrangThaiThuoc(int id, [FromBody] YeuCauDatTrangThaiHoatDong yeuCau)
    {
        _dichVuDanhMuc.DatTrangThaiHoatDongThuoc(id, yeuCau.DangHoatDong);
        return Ok(new { thongBao = "Cập nhật trạng thái thuốc thành công." });
    }

    [HttpGet("thuoc/quy-doi-don-vi")]
    public ActionResult<IReadOnlyDictionary<int, IReadOnlyList<QuyDoiDonViThuoc>>> LayTatCaQuyDoiDonVi()
    {
        return Ok(_dichVuDanhMuc.LayTatCaQuyDoiDonViThuoc());
    }

    [HttpGet("thuoc/{id:int}/quy-doi-don-vi")]
    public ActionResult<IReadOnlyList<QuyDoiDonViThuoc>> LayQuyDoiDonViThuoc(int id)
    {
        return Ok(_dichVuDanhMuc.LayQuyDoiDonViThuoc(id));
    }

    [HttpPut("thuoc/{id:int}/quy-doi-don-vi")]
    public ActionResult<IReadOnlyList<QuyDoiDonViThuoc>> LuuQuyDoiDonViThuoc(
        int id,
        [FromBody] YeuCauLuuQuyDoiDonVi yeuCau)
    {
        IReadOnlyList<YeuCauMucQuyDoiDonVi> cacMuc = yeuCau?.CacMuc ?? [];
        if (cacMuc.Any(muc => muc is null))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mục quy đổi đơn vị tính không được để trống (null).");
        }

        var danhSach = cacMuc
            .Select((muc, chiSo) => new QuyDoiDonViThuoc(
                idThuoc: id,
                tenDonVi: muc.TenDonVi,
                heSoQuyDoi: muc.HeSoQuyDoi,
                giaBan: muc.GiaBan,
                laDonViCoSo: muc.LaDonViCoSo,
                thuTuHienThi: chiSo))
            .ToList();

        return Ok(_dichVuDanhMuc.LuuQuyDoiDonViThuoc(id, danhSach));
    }

    [ChucNangPhanQuyen("suppliers")]
    [HttpGet("nha-cung-cap")]
    public ActionResult<IReadOnlyList<NhaCungCap>> LayDanhSachNhaCungCap(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] bool baoGomNgungHoatDong = false)
    {
        return Ok(_dichVuDanhMuc.LayDanhSachNhaCungCap(tuKhoa, baoGomNgungHoatDong));
    }

    [ChucNangPhanQuyen("suppliers")]
    [HttpPost("nha-cung-cap")]
    public IActionResult TaoNhaCungCap([FromBody] YeuCauTaoNhaCungCap yeuCau)
    {
        var nhaCungCap = new NhaCungCap(
            maNhaCungCap: yeuCau.MaNhaCungCap,
            tenNhaCungCap: yeuCau.TenNhaCungCap,
            maSoThue: yeuCau.MaSoThue,
            soDienThoai: yeuCau.SoDienThoai,
            email: yeuCau.Email,
            diaChi: yeuCau.DiaChi,
            nguoiLienHe: yeuCau.NguoiLienHe,
            hanThanhToanNgay: yeuCau.HanThanhToanNgay);
        int id = _dichVuDanhMuc.TaoNhaCungCap(nhaCungCap);
        return Ok(new { id });
    }

    [ChucNangPhanQuyen("suppliers")]
    [HttpPut("nha-cung-cap/{id:int}")]
    public IActionResult CapNhatNhaCungCap(int id, [FromBody] YeuCauCapNhatNhaCungCap yeuCau)
    {
        _dichVuDanhMuc.CapNhatNhaCungCap(
            id,
            yeuCau.TenNhaCungCap,
            yeuCau.MaSoThue,
            yeuCau.SoDienThoai,
            yeuCau.Email,
            yeuCau.DiaChi,
            yeuCau.NguoiLienHe,
            yeuCau.HanThanhToanNgay);
        return Ok(new { thongBao = "Cập nhật nhà cung cấp thành công." });
    }

    [ChucNangPhanQuyen("suppliers")]
    [HttpPatch("nha-cung-cap/{id:int}/trang-thai")]
    public IActionResult DatTrangThaiNhaCungCap(int id, [FromBody] YeuCauDatTrangThaiHoatDong yeuCau)
    {
        _dichVuDanhMuc.DatTrangThaiHoatDongNhaCungCap(id, yeuCau.DangHoatDong);
        return Ok(new { thongBao = "Cập nhật trạng thái nhà cung cấp thành công." });
    }
}
