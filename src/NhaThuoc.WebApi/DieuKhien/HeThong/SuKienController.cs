using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.DichVu;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ApiController]
[Route("api/su-kien")]
public sealed class SuKienController : ControllerBase
{
    private readonly ICungCapCauHinhHeThong _cungCapCauHinhHeThong;
    private readonly QuanSatTonThapObserver _quanSatTonThap;
    private readonly QuanSatCanHanObserver _quanSatCanHan;
    private readonly QuanSatDashboardObserver _quanSatDashboard;
    private readonly IDichVuTruyVanKho _dichVuTruyVanKho;
    private readonly DichVuLoThuoc _dichVuLoThuoc;
    private readonly BoPhatSuKienThoiGianThuc _boPhatSuKien;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public SuKienController(
        ICungCapCauHinhHeThong cungCapCauHinhHeThong,
        QuanSatTonThapObserver quanSatTonThap,
        QuanSatCanHanObserver quanSatCanHan,
        QuanSatDashboardObserver quanSatDashboard,
        IDichVuTruyVanKho dichVuTruyVanKho,
        DichVuLoThuoc dichVuLoThuoc,
        BoPhatSuKienThoiGianThuc boPhatSuKien,
        INguoiDungHienTai nguoiDungHienTai)
    {
        _cungCapCauHinhHeThong = cungCapCauHinhHeThong;
        _quanSatTonThap = quanSatTonThap;
        _quanSatCanHan = quanSatCanHan;
        _quanSatDashboard = quanSatDashboard;
        _dichVuTruyVanKho = dichVuTruyVanKho;
        _dichVuLoThuoc = dichVuLoThuoc;
        _boPhatSuKien = boPhatSuKien;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [HttpGet("canh-bao")]
    public ActionResult<IReadOnlyList<MucCanhBaoKho>> LayCanhBao()
    {
        var danhSachCanhBao = new List<MucCanhBaoKho>();
        danhSachCanhBao.AddRange(_quanSatTonThap.LayCanhBaoHienTai());
        danhSachCanhBao.AddRange(_quanSatCanHan.LayCanhBaoHienTai());

        // Bổ sung quét thực tế từ DB để chuông cảnh báo luôn hiển thị ngay khi vừa đăng nhập
        IReadOnlyList<ThongTinTomTatThuocDto> danhSachThuoc = _dichVuTruyVanKho.TimKiemThuocKhaDung();
        foreach (ThongTinTomTatThuocDto thuoc in danhSachThuoc.Where(mucThuoc => mucThuoc.DangHoatDong && mucThuoc.TongTonKhaDung <= mucThuoc.DinhMucTonToiThieu))
        {
            if (!danhSachCanhBao.Any(canhBao => canhBao.DanhMuc == "Tồn kho tối thiểu" && canhBao.IdThuoc == thuoc.IdThuoc))
            {
                danhSachCanhBao.Add(new MucCanhBaoKho(
                    DanhMuc: "Tồn kho tối thiểu",
                    MucDo: thuoc.TongTonKhaDung == 0 ? MucDoCanhBaoKho.NghiemTrong : MucDoCanhBaoKho.CanhBao,
                    IdThuoc: thuoc.IdThuoc,
                    TieuDe: $"Tồn dưới định mức: {thuoc.TenThuoc}",
                    ThongDiep: $"{thuoc.MaThuoc} — Tồn {thuoc.TongTonKhaDung} {thuoc.DonViTinh} (ĐM tối thiểu {thuoc.DinhMucTonToiThieu}).",
                    ThoiDiemPhatSinh: DateTime.Now));
            }
        }

        KetQuaQuanLyLoThuoc ketQuaLo = _dichVuLoThuoc.TimKiemLo(
            ngayThamChieu: DateTime.Today,
            soNgayCanhBao: _cungCapCauHinhHeThong.HienTai.SoNgayCanhBaoCanHan,
            chiConTon: true,
            chiCanHanHoacHetHan: true);

        foreach (MucQuanLyLoThuoc lo in ketQuaLo.DanhSachMuc.Take(10))
        {
            if (!danhSachCanhBao.Any(canhBao => canhBao.DanhMuc == "Hạn sử dụng (FEFO)" && canhBao.IdThuoc == lo.Dong.IdThuoc))
            {
                danhSachCanhBao.Add(new MucCanhBaoKho(
                    DanhMuc: "Hạn sử dụng (FEFO)",
                    MucDo: lo.DaHetHan ? MucDoCanhBaoKho.NghiemTrong : MucDoCanhBaoKho.CanhBao,
                    IdThuoc: lo.Dong.IdThuoc,
                    TieuDe: lo.DaHetHan ? $"Lô hết hạn: {lo.Dong.SoLo}" : $"Lô cận date: {lo.Dong.SoLo}",
                    ThongDiep: $"{lo.Dong.TenThuoc} • Tồn {lo.Dong.SoLuongTon} {lo.Dong.DonViTinh} • HSD {lo.Dong.HanSuDung:dd/MM/yyyy} ({(lo.DaHetHan ? "Đã quá hạn" : $"Còn {Math.Max(0, lo.SoNgayConLai)} ngày")}).",
                    ThoiDiemPhatSinh: DateTime.Now));
            }
        }

        return Ok(danhSachCanhBao
            .OrderByDescending(canhBao => canhBao.MucDo)
            .ThenByDescending(canhBao => canhBao.ThoiDiemPhatSinh)
            .ToList());
    }

    [HttpGet("chi-so")]
    public ActionResult<BanChupChiSoDashboard> LayChiSo()
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        return Ok(_quanSatDashboard.LayBanChup());
    }

    [HttpGet("luong")]
    public async Task MoLuongSuKien(CancellationToken maHuy)
    {
        bool duocNhanChiSoBanHang = _nguoiDungHienTai.VaiTro is VaiTroNguoiDung.QuanTriVien or VaiTroNguoiDung.DuocSi;
        Response.Headers.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        (Guid idKhach, var boDoc) = _boPhatSuKien.DangKyNhan();
        try
        {
            string jsonKhoiTao = JsonSerializer.Serialize(new
            {
                tenSuKien = "ket-noi",
                duLieu = new { thoiGianMayChu = DateTime.Now }
            });
            await Response.WriteAsync($"data: {jsonKhoiTao}\n\n", maHuy);
            await Response.Body.FlushAsync(maHuy);

            await foreach (string thongDiep in boDoc.ReadAllAsync(maHuy))
            {
                if (!duocNhanChiSoBanHang && thongDiep.Contains("\"cap-nhat-chi-so\"", StringComparison.Ordinal))
                {
                    continue;
                }

                await Response.WriteAsync($"data: {thongDiep}\n\n", maHuy);
                await Response.Body.FlushAsync(maHuy);
            }
        }
        catch (OperationCanceledException)
        {
            // Client đóng kết nối SSE bình thường khi unmount
        }
        finally
        {
            _boPhatSuKien.HuyDangKyNhan(idKhach);
        }
    }
}
