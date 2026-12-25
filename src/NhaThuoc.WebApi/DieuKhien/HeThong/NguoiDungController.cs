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
        KiemTraDuongDanAnhBangCap(yeuCau.DuongDanAnhBangCap);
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
        KiemTraDuongDanAnhBangCap(yeuCau.DuongDanAnhBangCap);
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

        string phanMoRongChuan = phanMoRong.ToLowerInvariant();

        await using Stream luongDoc = file.OpenReadStream();
        byte[] dauTep = new byte[12];
        int soByteDaDoc = 0;
        while (soByteDaDoc < dauTep.Length)
        {
            int daDoc = await luongDoc.ReadAsync(dauTep.AsMemory(soByteDaDoc, dauTep.Length - soByteDaDoc), maHuy);
            if (daDoc == 0)
            {
                break;
            }
            soByteDaDoc += daDoc;
        }

        if (!KiemTraMagicBytesAnh(dauTep.AsSpan(0, soByteDaDoc), phanMoRongChuan))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Nội dung tệp không khớp với định dạng ảnh PNG, JPEG hoặc WEBP hợp lệ.");
        }

        string thuMucTaiLen = LayThuMucAnhBangCap();
        Directory.CreateDirectory(thuMucTaiLen);

        string tenTep = $"degree-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{phanMoRongChuan}";
        string duongDanDayDu = Path.Combine(thuMucTaiLen, tenTep);

        await using (var luongGhi = new FileStream(duongDanDayDu, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await luongGhi.WriteAsync(dauTep.AsMemory(0, soByteDaDoc), maHuy);
            await luongDoc.CopyToAsync(luongGhi, maHuy);
        }

        return Ok(new PhanHoiTaiAnhBangCap($"/api/nguoi-dung/anh-bang-cap/{tenTep}"));
    }

    [Authorize]
    [HttpGet("anh-bang-cap/{tenTep}")]
    public IActionResult LayAnhBangCap(string tenTep)
    {
        if (string.IsNullOrWhiteSpace(tenTep))
        {
            return NotFound();
        }

        string tenAnToan = Path.GetFileName(tenTep);
        if (string.IsNullOrWhiteSpace(tenAnToan) || !string.Equals(tenAnToan, tenTep, StringComparison.Ordinal))
        {
            return BadRequest(new { maLoi = "INVALID_FILE_NAME", thongBao = "Tên tệp ảnh không hợp lệ." });
        }

        string phanMoRong = Path.GetExtension(tenAnToan).ToLowerInvariant();
        string? loaiNoiDung = phanMoRong switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => null
        };

        if (loaiNoiDung is null)
        {
            return NotFound();
        }

        string thuMucTaiLen = Path.GetFullPath(LayThuMucAnhBangCap());
        string duongDanDayDu = Path.GetFullPath(Path.Combine(thuMucTaiLen, tenAnToan));
        if (!duongDanDayDu.StartsWith(thuMucTaiLen + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { maLoi = "INVALID_FILE_NAME", thongBao = "Tên tệp ảnh không hợp lệ." });
        }

        if (!System.IO.File.Exists(duongDanDayDu))
        {
            return NotFound();
        }

        return PhysicalFile(duongDanDayDu, loaiNoiDung);
    }

    private string LayThuMucAnhBangCap() =>
        Path.Combine(_moiTruong.ContentRootPath, "App_Data", "uploads", "degrees");

    private static bool KiemTraMagicBytesAnh(ReadOnlySpan<byte> dauTep, string phanMoRongChuan) =>
        phanMoRongChuan switch
        {
            ".png" => dauTep.Length >= 8 &&
                      dauTep[0] == 0x89 && dauTep[1] == 0x50 && dauTep[2] == 0x4E && dauTep[3] == 0x47 &&
                      dauTep[4] == 0x0D && dauTep[5] == 0x0A && dauTep[6] == 0x1A && dauTep[7] == 0x0A,
            ".jpg" or ".jpeg" => dauTep.Length >= 3 &&
                                 dauTep[0] == 0xFF && dauTep[1] == 0xD8 && dauTep[2] == 0xFF,
            ".webp" => dauTep.Length >= 12 &&
                       dauTep[0] == 0x52 && dauTep[1] == 0x49 && dauTep[2] == 0x46 && dauTep[3] == 0x46 &&
                       dauTep[8] == 0x57 && dauTep[9] == 0x45 && dauTep[10] == 0x42 && dauTep[11] == 0x50,
            _ => false
        };

    private static void KiemTraDuongDanAnhBangCap(string? duongDan)
    {
        if (string.IsNullOrWhiteSpace(duongDan))
        {
            return;
        }

        string chuanHoa = duongDan.Trim();
        if (chuanHoa.Contains("..", StringComparison.Ordinal) ||
            chuanHoa.Contains('\\', StringComparison.Ordinal))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đường dẫn ảnh bằng cấp/chứng chỉ không hợp lệ.");
        }

        bool hopLe =
            chuanHoa.StartsWith("/api/nguoi-dung/anh-bang-cap/", StringComparison.OrdinalIgnoreCase) ||
            chuanHoa.StartsWith("/uploads/degrees/", StringComparison.OrdinalIgnoreCase);

        if (!hopLe)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                "Đường dẫn ảnh bằng cấp/chứng chỉ chỉ được chấp nhận khi bắt đầu bằng '/api/nguoi-dung/anh-bang-cap/' hoặc '/uploads/degrees/'.");
        }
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
