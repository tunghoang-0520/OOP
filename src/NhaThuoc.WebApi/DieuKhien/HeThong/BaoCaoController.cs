using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.TrungGian;
using NhaThuoc.WebApi.DichVu;

namespace NhaThuoc.WebApi.DieuKhien;

[Authorize]
[ApiController]
[Route("api/bao-cao")]
public sealed class BaoCaoController : ControllerBase
{
    private readonly ICungCapCauHinhHeThong _cungCapCauHinhHeThong;
    private readonly ICungCapMaTranPhanQuyen _cungCapMaTranPhanQuyen;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly DichVuBaoCaoKho _dichVuBaoCaoKho;
    private readonly DichVuBaoCaoTongHop _dichVuBaoCaoTongHop;
    private readonly NhaMayXuatBaoCaoFactory _nhaMayXuatBaoCao;
    private readonly BoKiemToanChungTu _boKiemToan;
    private readonly DichVuNhapKho _dichVuNhapKho;
    private readonly DichVuXuatHuy _dichVuXuatHuy;
    private readonly DichVuCongNoNcc _dichVuCongNoNcc;
    private readonly DichVuBanHang _dichVuBanHang;
    private readonly DichVuDoiTra _dichVuDoiTra;

    public BaoCaoController(
        ICungCapCauHinhHeThong cungCapCauHinhHeThong,
        ICungCapMaTranPhanQuyen cungCapMaTranPhanQuyen,
        INguoiDungHienTai nguoiDungHienTai,
        DichVuBaoCaoKho dichVuBaoCaoKho,
        DichVuBaoCaoTongHop dichVuBaoCaoTongHop,
        NhaMayXuatBaoCaoFactory nhaMayXuatBaoCao,
        BoKiemToanChungTu boKiemToan,
        DichVuNhapKho dichVuNhapKho,
        DichVuXuatHuy dichVuXuatHuy,
        DichVuCongNoNcc dichVuCongNoNcc,
        DichVuBanHang dichVuBanHang,
        DichVuDoiTra dichVuDoiTra)
    {
        _cungCapCauHinhHeThong = cungCapCauHinhHeThong;
        _cungCapMaTranPhanQuyen = cungCapMaTranPhanQuyen;
        _nguoiDungHienTai = nguoiDungHienTai;
        _dichVuBaoCaoKho = dichVuBaoCaoKho;
        _dichVuBaoCaoTongHop = dichVuBaoCaoTongHop;
        _nhaMayXuatBaoCao = nhaMayXuatBaoCao;
        _boKiemToan = boKiemToan;
        _dichVuNhapKho = dichVuNhapKho;
        _dichVuXuatHuy = dichVuXuatHuy;
        _dichVuCongNoNcc = dichVuCongNoNcc;
        _dichVuBanHang = dichVuBanHang;
        _dichVuDoiTra = dichVuDoiTra;
    }

    [HttpGet("dinh-dang-xuat")]
    public ActionResult<IReadOnlyList<TuyChonDinhDangBaoCao>> LayDinhDangXuat()
    {
        return Ok(_nhaMayXuatBaoCao.LayCacDinhDangHoTro());
    }

    [ChucNangPhanQuyen("reports-inventory")]
    [HttpGet("bc01")]
    public ActionResult<KetQuaBaoCaoTonKhoCanHan> LayBc01(
        [FromQuery] DateTime? ngayThamChieu = null,
        [FromQuery] int? soNgayCanhBao = null,
        [FromQuery] int? idThuoc = null,
        [FromQuery] TrangThaiLoThuoc? trangThai = null,
        [FromQuery] bool chiCanHanHoacHetHan = false)
    {
        return Ok(_dichVuBaoCaoKho.LayBaoCaoTonKhoVaCanHan(
            ngayThamChieu: ngayThamChieu ?? DateTime.Today,
            soNgayCanhBao: soNgayCanhBao ?? _cungCapCauHinhHeThong.HienTai.SoNgayCanhBaoCanHan,
            idThuoc: idThuoc,
            trangThai: trangThai,
            chiCanHanHoacHetHan: chiCanHanHoacHetHan));
    }

    [ChucNangPhanQuyen("reports-procurement")]
    [HttpGet("bc02")]
    public ActionResult<KetQuaBaoCaoNhapHangCongNo> LayBc02(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idNhaCungCap = null)
    {
        DateTime den = (denNgay ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        DateTime tu = (tuNgay ?? den.Date.AddMonths(-3)).Date;
        return Ok(_dichVuBaoCaoKho.LayBaoCaoNhapHangVaCongNo(tu, den, idNhaCungCap));
    }

    [ChucNangPhanQuyen("reports-revenue")]
    [HttpGet("bc03")]
    public ActionResult<IReadOnlyList<DongBaoCaoDoanhThu>> LayBc03(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] int? idNguoiLap = null)
    {
        DateTime den = (denNgay ?? DateTime.Today).Date;
        DateTime tu = (tuNgay ?? new DateTime(den.Year, den.Month, 1).AddMonths(-2)).Date;
        return Ok(_dichVuBaoCaoTongHop.LayBaoCaoDoanhThu(tu, den, idNguoiLap));
    }

    [ChucNangPhanQuyen("reports-prescriptions")]
    [HttpGet("bc04")]
    public ActionResult<KetQuaBaoCaoDonThuoc> LayBc04(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] string? boLocRx = "RX",
        [FromQuery] string? tuKhoa = null)
    {
        DateTime den = (denNgay ?? DateTime.Today).Date;
        DateTime tu = (tuNgay ?? new DateTime(den.Year, den.Month, 1).AddMonths(-2)).Date;
        return Ok(_dichVuBaoCaoTongHop.LayBaoCaoDonThuoc(tu, den, boLocRx, tuKhoa));
    }

    [ChucNangPhanQuyen("reports-profit")]
    [HttpGet("bc05")]
    public ActionResult<TomTatLoiNhuanTongHopDto> LayBc05(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null)
    {
        DateTime den = (denNgay ?? DateTime.Today).Date;
        DateTime tu = (tuNgay ?? new DateTime(den.Year, den.Month, 1).AddMonths(-2)).Date;
        return Ok(_dichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(tu, den));
    }

    [HttpGet("kiem-toan-chung-tu")]
    public ActionResult<BaoCaoKiemToanChungTu> KiemToanChungTu(
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);

        DateTime den = (denNgay ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        DateTime tu = (tuNgay ?? DateTime.Today.AddMonths(-6)).Date;

        var danhSachChungTu = new List<ChungTuCoSo>();
        danhSachChungTu.AddRange(_dichVuNhapKho.LayDanhSachPhieuNhap(tu, den));
        danhSachChungTu.AddRange(_dichVuXuatHuy.LayDanhSachPhieuXuatHuy(tu, den));
        danhSachChungTu.AddRange(_dichVuCongNoNcc.LayDanhSachPhieuThanhToan(tu, den));
        danhSachChungTu.AddRange(_dichVuBanHang.TimKiemHoaDon(tu, den));
        danhSachChungTu.AddRange(_dichVuDoiTra.TimKiem(tu, den));

        return Ok(_boKiemToan.TaoTomTatKiemToan(danhSachChungTu));
    }

    [HttpGet("xuat/{loaiBaoCao}")]
    public IActionResult XuatBaoCao(
        string loaiBaoCao,
        [FromQuery] string dinhDang = "EXCEL",
        [FromQuery] DateTime? tuNgay = null,
        [FromQuery] DateTime? denNgay = null,
        [FromQuery] DateTime? ngayThamChieu = null,
        [FromQuery] int? soNgayCanhBao = null,
        [FromQuery] int? idNhaCungCap = null,
        [FromQuery] int? idNguoiLap = null,
        [FromQuery] string? boLocRx = "RX",
        [FromQuery] string? tuKhoa = null,
        [FromQuery] int? idThuoc = null,
        [FromQuery] TrangThaiLoThuoc? trangThai = null,
        [FromQuery] bool chiCanHanHoacHetHan = false)
    {
        string loaiChuanHoa = loaiBaoCao.ToLowerInvariant();
        string? maChucNang = loaiChuanHoa switch
        {
            "bc01" => "reports-inventory",
            "bc02" => "reports-procurement",
            "bc03" => "reports-revenue",
            "bc04" => "reports-prescriptions",
            "bc05" => "reports-profit",
            _ => null
        };

        if (maChucNang is null)
        {
            return BadRequest(new { maLoi = "INVALID_REPORT_TYPE", thongBao = $"Loại báo cáo '{loaiBaoCao}' không được hỗ trợ." });
        }

        IReadOnlyList<VaiTroNguoiDung> cacVaiTroDuocPhep = _cungCapMaTranPhanQuyen.LayCacVaiTroDuocPhep(maChucNang);
        if (_nguoiDungHienTai.VaiTro is null || !cacVaiTroDuocPhep.Contains(_nguoiDungHienTai.VaiTro.Value))
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                cacVaiTroDuocPhep,
                _nguoiDungHienTai.VaiTro,
                $"Vai trò '{_nguoiDungHienTai.VaiTro?.ToString() ?? "Anonymous"}' không có quyền xuất báo cáo '{loaiBaoCao}' theo ma trận phân quyền hiện tại.");
        }

        using var _ = KiemTraVaiTro.BatDauPhamViChucNangDong(cacVaiTroDuocPhep);

        DateTime den = (denNgay ?? DateTime.Today).Date;
        DateTime tu = (tuNgay ?? den.AddMonths(-3)).Date;
        DateTime mocKiemTra = (ngayThamChieu ?? DateTime.Today).Date;
        int nguongCanhBao = soNgayCanhBao ?? _cungCapCauHinhHeThong.HienTai.SoNgayCanhBaoCanHan;
        string nguoiTao = _nguoiDungHienTai.HoTen ?? _nguoiDungHienTai.TenDangNhap ?? "System";

        YeuCauXuatBaoCao yeuCauXuat;
        string tienTo;

        switch (loaiChuanHoa)
        {
            case "bc01":
            {
                KetQuaBaoCaoTonKhoCanHan tonKho = _dichVuBaoCaoKho.LayBaoCaoTonKhoVaCanHan(
                    mocKiemTra, nguongCanhBao, idThuoc, trangThai, chiCanHanHoacHetHan);
                yeuCauXuat = new YeuCauXuatBaoCao(
                    TieuDeBaoCao: "BÁO CÁO TỒN KHO",
                    PhuDe: $"Mốc kiểm tra: {mocKiemTra:dd/MM/yyyy} | Ngưỡng cận date: {nguongCanhBao} ngày",
                    ThoiDiemTao: DateTime.Now,
                    NguoiTao: nguoiTao,
                    TieuDeCot:
                    [
                        "Mã thuốc", "Tên thuốc", "ĐVT", "Số lô",
                        "NSX", "HSD", "Còn lại (ngày)", "SL Tồn", "Giá vốn", "Giá trị tồn", "Trạng thái"
                    ],
                    CacDong: tonKho.DanhSachMuc.Select(muc => (IReadOnlyList<string>)
                    [
                        muc.Dong.MaThuoc,
                        muc.Dong.TenThuoc,
                        muc.Dong.DonViTinh,
                        muc.Dong.SoLo,
                        muc.Dong.NgaySanXuat.ToString("dd/MM/yyyy"),
                        muc.Dong.HanSuDung.ToString("dd/MM/yyyy"),
                        muc.SoNgayConLai.ToString(),
                        $"{muc.Dong.SoLuongTon:#,##0}",
                        $"{muc.Dong.GiaVonLichSu:#,##0}",
                        $"{muc.GiaTriTon:#,##0}",
                        muc.DaHetHan ? "Hết hạn" : muc.CanHan ? "Cận date" : "An toàn"
                    ]).ToList(),
                    TongHopSoLieu: new Dictionary<string, string>
                    {
                        ["Tổng số lô"] = $"{tonKho.TongSoLo:#,##0}",
                        ["Số lô cận date / hết hạn"] = $"{tonKho.SoLoCanHan:#,##0} / {tonKho.SoLoHetHan:#,##0}",
                        ["Tổng ĐVT tồn kho"] = $"{tonKho.TongDonViTonKho:#,##0}",
                        ["Tổng giá trị tồn kho"] = $"{tonKho.TongGiaTriVonTonKho:#,##0} đ"
                    });
                tienTo = "BC01_TonKho";
                break;
            }
            case "bc02":
            {
                KetQuaBaoCaoNhapHangCongNo congNo = _dichVuBaoCaoKho.LayBaoCaoNhapHangVaCongNo(tu, den.Date.AddDays(1).AddSeconds(-1), idNhaCungCap);
                yeuCauXuat = new YeuCauXuatBaoCao(
                    TieuDeBaoCao: "BÁO CÁO NHẬP HÀNG",
                    PhuDe: $"Từ ngày {tu:dd/MM/yyyy} đến ngày {den:dd/MM/yyyy}",
                    ThoiDiemTao: DateTime.Now,
                    NguoiTao: nguoiTao,
                    TieuDeCot:
                    [
                        "Mã NCC", "Tên nhà cung cấp", "Số phiếu nhập", "Tổng tiền nhập kỳ", "Đã thanh toán kỳ", "Công nợ hiện tại"
                    ],
                    CacDong: congNo.TomTatNhaCungCap.Select(nhaCungCap => (IReadOnlyList<string>)
                    [
                        nhaCungCap.MaNhaCungCap,
                        nhaCungCap.TenNhaCungCap,
                        $"{nhaCungCap.SoPhieuNhapHoanTatTrongKy:#,##0}",
                        $"{nhaCungCap.TongTienNhapTrongKy:#,##0}",
                        $"{nhaCungCap.TongDaThanhToanTrongKy:#,##0}",
                        $"{nhaCungCap.CongNoHienTai:#,##0}"
                    ]).ToList(),
                    TongHopSoLieu: new Dictionary<string, string>
                    {
                        ["Tổng số phiếu nhập hoàn tất"] = $"{congNo.TongSoPhieuNhapHoanTat:#,##0}",
                        ["Tổng giá trị nhập kỳ"] = $"{congNo.TongTienNhap:#,##0} đ",
                        ["Tổng đã thanh toán kỳ"] = $"{congNo.TongCongNoDaTraTrongKy:#,##0} đ",
                        ["Tổng công nợ phải trả"] = $"{congNo.TongCongNoHienTai:#,##0} đ"
                    });
                tienTo = "BC02_NhapHang";
                break;
            }
            case "bc03":
            {
                IReadOnlyList<DongBaoCaoDoanhThu> cacDong = _dichVuBaoCaoTongHop.LayBaoCaoDoanhThu(tu, den, idNguoiLap);
                yeuCauXuat = _dichVuBaoCaoTongHop.TaoYeuCauXuatBc03(tu, den, cacDong);
                tienTo = "BC03_DoanhThu";
                break;
            }
            case "bc04":
            {
                KetQuaBaoCaoDonThuoc baoCao = _dichVuBaoCaoTongHop.LayBaoCaoDonThuoc(tu, den, boLocRx, tuKhoa);
                yeuCauXuat = _dichVuBaoCaoTongHop.TaoYeuCauXuatBc04(baoCao);
                tienTo = "BC04_DonThuoc";
                break;
            }
            case "bc05":
            {
                TomTatLoiNhuanTongHopDto tomTat = _dichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(tu, den);
                yeuCauXuat = _dichVuBaoCaoTongHop.TaoYeuCauXuatBc05(tomTat);
                tienTo = "BC05_LoiNhuan";
                break;
            }
            default:
                return BadRequest(new { maLoi = "INVALID_REPORT_TYPE", thongBao = $"Loại báo cáo '{loaiBaoCao}' không được hỗ trợ." });
        }

        (byte[] duLieuByte, string loaiNoiDung, string tenTep) = TroGiupXuatBaoCaoStream.XuatRaByte(
            _nhaMayXuatBaoCao,
            dinhDang,
            yeuCauXuat,
            tienTo);

        return File(duLieuByte, loaiNoiDung, tenTep);
    }
}
