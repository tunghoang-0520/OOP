using System.Text.Json;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.WebApi.TrungGian;

/// <summary>
/// Global Exception Handler ánh xạ toàn bộ NgoaiLeNghiepVuNhaThuoc sang JSON HTTP Status chuẩn (0 lộ stack trace).
/// </summary>
public sealed class BoXuLyNgoaiLeNghiepVuMiddleware
{
    private readonly RequestDelegate _tiepTheo;
    private readonly ILogger<BoXuLyNgoaiLeNghiepVuMiddleware> _nhatKy;

    public BoXuLyNgoaiLeNghiepVuMiddleware(RequestDelegate tiepTheo, ILogger<BoXuLyNgoaiLeNghiepVuMiddleware> nhatKy)
    {
        _tiepTheo = tiepTheo;
        _nhatKy = nhatKy;
    }

    public async Task InvokeAsync(HttpContext nguCanh)
    {
        try
        {
            await _tiepTheo(nguCanh);
        }
        catch (Exception ngoaiLe) when (!nguCanh.Response.HasStarted)
        {
            await GhiPhanHoiLoiAsync(nguCanh, ngoaiLe);
        }
    }

    private async Task GhiPhanHoiLoiAsync(HttpContext nguCanh, Exception ngoaiLe)
    {
        int maTrangThai;
        string maLoi;
        string thongBao = ngoaiLe.Message;
        object? chiTiet = null;

        switch (ngoaiLe)
        {
            case NgoaiLeDuLieuKhongHopLe ngoaiLeDuLieu:
                maTrangThai = StatusCodes.Status400BadRequest;
                maLoi = ngoaiLeDuLieu.MaLoi;
                break;

            case NgoaiLeKhongCoQuyenTruyCap ngoaiLeQuyen:
                maTrangThai = StatusCodes.Status403Forbidden;
                maLoi = ngoaiLeQuyen.MaLoi;
                chiTiet = new
                {
                    cacVaiTroYeuCau = ngoaiLeQuyen.CacVaiTroYeuCau.Select(vaiTro => vaiTro.ToString()).ToArray(),
                    vaiTroThucTe = ngoaiLeQuyen.VaiTroThucTe?.ToString()
                };
                break;

            case NgoaiLeKhongDuTonKho ngoaiLeTonKho:
                maTrangThai = StatusCodes.Status409Conflict;
                maLoi = ngoaiLeTonKho.MaLoi;
                chiTiet = new
                {
                    idThuoc = ngoaiLeTonKho.IdThuoc,
                    soLuongYeuCau = ngoaiLeTonKho.SoLuongYeuCau,
                    soLuongKhaDung = ngoaiLeTonKho.SoLuongKhaDung
                };
                break;

            case NgoaiLeChuyenTrangThaiKhongHopLe ngoaiLeTrangThai:
                maTrangThai = StatusCodes.Status422UnprocessableEntity;
                maLoi = ngoaiLeTrangThai.MaLoi;
                chiTiet = new
                {
                    trangThaiHienTai = ngoaiLeTrangThai.TrangThaiHienTai,
                    trangThaiMucTieu = ngoaiLeTrangThai.TrangThaiMucTieu
                };
                break;

            case NgoaiLeQuyTacNghiepVu ngoaiLeNghiepVu:
                maTrangThai = StatusCodes.Status422UnprocessableEntity;
                maLoi = ngoaiLeNghiepVu.MaLoi;
                break;

            case NgoaiLeTruyCapDuLieu ngoaiLeCsdl:
                _nhatKy.LogError(ngoaiLeCsdl, "Lỗi truy cập dữ liệu: {Message}", ngoaiLeCsdl.Message);
                maTrangThai = StatusCodes.Status500InternalServerError;
                maLoi = ngoaiLeCsdl.MaLoi;
                thongBao = "Lỗi truy cập cơ sở dữ liệu. Vui lòng thử lại hoặc liên hệ quản trị viên.";
                break;

            default:
                _nhatKy.LogError(ngoaiLe, "Lỗi hệ thống không mong muốn: {Message}", ngoaiLe.Message);
                maTrangThai = StatusCodes.Status500InternalServerError;
                maLoi = "INTERNAL_SERVER_ERROR";
                thongBao = "Đã xảy ra lỗi hệ thống không mong muốn. Vui lòng thử lại hoặc liên hệ quản trị viên.";
                break;
        }

        nguCanh.Response.StatusCode = maTrangThai;
        nguCanh.Response.ContentType = "application/json; charset=utf-8";

        string duLieuJson = JsonSerializer.Serialize(new
        {
            maLoi,
            thongBao,
            chiTiet
        });

        await nguCanh.Response.WriteAsync(duLieuJson);
    }
}
