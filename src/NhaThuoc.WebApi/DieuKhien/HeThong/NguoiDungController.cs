using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.TrungGian;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ChucNangPhanQuyen("users")]
[ApiController]
[Route("api/nguoi-dung")]
public sealed class NguoiDungController : ControllerBase
{
    private static readonly HashSet<string> PhanMoRongAnhHopLe = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    private const long KichThuocAnhToiDaByte = 5 * 1024 * 1024;

    public sealed record YeuCauTaoNguoiDung(
        string? MaNguoiDung,
        string TenDangNhap,
        string MatKhau,
        string HoTen,
        VaiTroNguoiDung VaiTro = VaiTroNguoiDung.DuocSi,
        string? SoDienThoai = null,
        string? Email = null,
        string? DiaChi = null,
        string? BangCap = null,
        string? SoBangCap = null,
        string? NoiCapBangCap = null,
        DateTime? NgayCapBangCap = null,
        string? DuongDanAnhBangCap = null);

    public sealed record YeuCauCapNhatNguoiDung(
        string HoTen,
        VaiTroNguoiDung? VaiTro = null,
        string? SoDienThoai = null,
        string? Email = null,
        string? DiaChi = null,
        string? BangCap = null,
        string? SoBangCap = null,
        string? NoiCapBangCap = null,
        DateTime? NgayCapBangCap = null,
        string? DuongDanAnhBangCap = null);

    public sealed record YeuCauDoiVaiTroNguoiDung(VaiTroNguoiDung VaiTro);
    public sealed record YeuCauDatLaiMatKhau(string MatKhauMoi);
    public sealed record PhanHoiTaiAnhBangCap(string DuongDanAnh);

    private readonly DichVuXacThucNguoiDung _dichVuXacThuc;
    private readonly IWebHostEnvironment _moiTruong;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public NguoiDungController(
        DichVuXacThucNguoiDung dichVuXacThuc,
        IWebHostEnvironment moiTruong,
        INguoiDungHienTai nguoiDungHienTai)
    {
        _dichVuXacThuc = dichVuXacThuc;
        _moiTruong = moiTruong;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<NguoiDung>> TimKiem(
        [FromQuery] string? tuKhoa = null,
        [FromQuery] VaiTroNguoiDung? vaiTro = null,
        [FromQuery] bool? dangHoatDong = null)
    {
        return Ok(_dichVuXacThuc.TimKiemNguoiDung(tuKhoa, vaiTro, dangHoatDong));
    }

    [HttpPost]
    public ActionResult<NguoiDung> Tao([FromBody] YeuCauTaoNguoiDung yeuCau)
    {
        NguoiDung nguoiDung = _dichVuXacThuc.TaoNguoiDung(
            yeuCau.MaNguoiDung ?? string.Empty,
            yeuCau.TenDangNhap,
            yeuCau.MatKhau,
            yeuCau.HoTen,
            yeuCau.VaiTro,
            yeuCau.SoDienThoai,
            yeuCau.Email,
            yeuCau.DiaChi,
            yeuCau.BangCap,
            yeuCau.SoBangCap,
            yeuCau.NoiCapBangCap,
            yeuCau.NgayCapBangCap,
            yeuCau.DuongDanAnhBangCap);
        return Ok(nguoiDung);
    }

    [HttpPut("{id:int}")]
    public ActionResult<NguoiDung> CapNhat(int id, [FromBody] YeuCauCapNhatNguoiDung yeuCau)
    {
        NguoiDung nguoiDung = _dichVuXacThuc.CapNhatNguoiDung(
            id,
            yeuCau.HoTen,
            yeuCau.VaiTro,
            yeuCau.SoDienThoai,
            yeuCau.Email,
            yeuCau.DiaChi,
            yeuCau.BangCap,
            yeuCau.SoBangCap,
            yeuCau.NoiCapBangCap,
            yeuCau.NgayCapBangCap,
            yeuCau.DuongDanAnhBangCap);
        return Ok(nguoiDung);
    }

    [HttpPut("{id:int}/vai-tro")]
    public ActionResult<NguoiDung> DoiVaiTro(int id, [FromBody] YeuCauDoiVaiTroNguoiDung yeuCau)
    {
        return Ok(_dichVuXacThuc.DoiVaiTroNguoiDung(id, yeuCau.VaiTro));
    }

    [HttpPost("anh-bang-cap")]
    [RequestSizeLimit(KichThuocAnhToiDaByte)]
    public async Task<ActionResult<PhanHoiTaiAnhBangCap>> TaiAnhBangCap(
        IFormFile? file,
        CancellationToken maHuy)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        if (file is null || file.Length == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Vui lòng chọn tệp ảnh bằng cấp hoặc chứng chỉ để tải lên.");
        }

        if (file.Length > KichThuocAnhToiDaByte)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Kích thước ảnh bằng cấp/chứng chỉ không được vượt quá 5 MB.");
        }

        string phanMoRong = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(phanMoRong) || !PhanMoRongAnhHopLe.Contains(phanMoRong))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Định dạng ảnh không hợp lệ. Chỉ hỗ trợ PNG, JPG, JPEG hoặc WEBP.");
        }

        string thuMucWeb = _moiTruong.WebRootPath;
        if (string.IsNullOrWhiteSpace(thuMucWeb))
        {
            thuMucWeb = Path.Combine(_moiTruong.ContentRootPath, "wwwroot");
        }

        string thuMucTaiLen = Path.Combine(thuMucWeb, "uploads", "degrees");
        Directory.CreateDirectory(thuMucTaiLen);

        string tenTep = $"degree-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{phanMoRong.ToLowerInvariant()}";
        string duongDanDayDu = Path.Combine(thuMucTaiLen, tenTep);

        await using (var luong = new FileStream(duongDanDayDu, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(luong, maHuy);
        }

        return Ok(new PhanHoiTaiAnhBangCap($"/uploads/degrees/{tenTep}"));
    }

    [HttpPost("{id:int}/dat-lai-mat-khau")]
    public IActionResult DatLaiMatKhau(int id, [FromBody] YeuCauDatLaiMatKhau yeuCau)
    {
        _dichVuXacThuc.DatLaiMatKhauNguoiDung(id, yeuCau.MatKhauMoi);
        return Ok(new { thongBao = "Đặt lại mật khẩu thành công." });
    }

    [HttpPost("{id:int}/khoa")]
    public ActionResult<NguoiDung> Khoa(int id)
    {
        return Ok(_dichVuXacThuc.KhoaNguoiDung(id));
    }

    [HttpPost("{id:int}/mo-khoa")]
    public ActionResult<NguoiDung> MoKhoa(int id)
    {
        return Ok(_dichVuXacThuc.MoKhoaNguoiDung(id));
    }

    [HttpDelete("{id:int}")]
    public IActionResult Xoa(int id)
    {
        _dichVuXacThuc.XoaNguoiDung(id);
        return Ok(new { thongBao = "Xóa tài khoản thành công." });
    }
}
