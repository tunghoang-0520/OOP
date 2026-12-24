using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KiemThuTichHop.BanHang;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (01_TaoLuocDo_3NF.sql + 02_DuLieuMau_120Plus.sql)
/// kiểm chứng Báo cáo Tổng hợp liên phân hệ BC05 (IT07) và Phân quyền RBAC 3 vai trò tại tầng Service (IT10).
/// </summary>
[Collection(NhomKiemThuTichHopBanHang.Ten)]
public sealed class KiemThuTichHopBaoCaoVaPhanQuyen
{
    private readonly CoSoDuLieuKiemThuBanHang _csdl;

    public KiemThuTichHopBaoCaoVaPhanQuyen(CoSoDuLieuKiemThuBanHang csdl)
    {
        _csdl = csdl;
    }

    [Fact]
    public void IT07_BaoCaoTongHop_BC05_KhopSoLieuTinhTayVaLoaiTruHoaDonDaHuy()
    {
        // Arrange — Nạp sạch Seed Data (02_DuLieuMau_120Plus.sql);
        // Kỳ báo cáo: 01/09/2026 – 01/12/2026 (7 HĐ HoanTat, 1 DaHuy, 5 PN HoanTat, 1 PXH HoanTat, 1 PDT HoanTat)
        _csdl.KhoiTaoLaiDuLieuMauSach();

        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi();
        phamVi.DangNhapQuanTriVien();

        var tuNgay = new DateTime(2026, 9, 1);
        var denNgay = new DateTime(2026, 12, 1);

        // Act — Gọi trực tiếp DichVuBaoCaoTongHop (BC05 + đối chiếu chéo BC03 & BC04)
        TomTatLoiNhuanTongHopDto bc05 = phamVi.DichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(tuNgay, denNgay);
        IReadOnlyList<DongBaoCaoDoanhThu> bc03All = phamVi.DichVuBaoCaoTongHop.LayBaoCaoDoanhThu(tuNgay, denNgay);
        KetQuaBaoCaoDonThuoc bc04Rx = phamVi.DichVuBaoCaoTongHop.LayBaoCaoDonThuoc(tuNgay, denNgay, "RX");
        KetQuaBaoCaoDonThuoc bc04All = phamVi.DichVuBaoCaoTongHop.LayBaoCaoDonThuoc(tuNgay, denNgay, "ALL");

        // Assert BC05 — 100% hằng số tính tay (đồng bộ trừ TH-202611-001 HoanTat 60,000đ, hoàn COGS 45,000đ, loại trừ Nhap & DaHuy)
        Assert.Equal(7, bc05.SoHoaDonHoanTat);
        Assert.Equal(1, bc05.SoHoaDonDaHuy);
        Assert.Equal(1_420_000m, bc05.TongTamTinh);
        Assert.Equal(55_000m, bc05.TongGiamGia);
        Assert.Equal(60_000m, bc05.TongTienHoanDoiTra);       // TH-202611-001 (HoanTat, HoanTonVeKho = 1)
        Assert.Equal(1_305_000m, bc05.DoanhThuThuan);        // 1,365,000 - 60,000
        Assert.Equal(1_017_750m, bc05.TongGiaVon);           // 1,062,750 - 45,000 (HoanTonVeKho = 1)
        Assert.Equal(450_000m, bc05.TongThietHaiXuatHuy);    // XH-202610-001 (HoanTat TV1)
        Assert.Equal(394_273_125m, bc05.TongGiaTriNhap);     // 5 PhieuNhap HoanTat (TV1)
        Assert.Equal(-162_750m, bc05.LoiNhuanGop);           // 1,305,000 - 1,017,750 - 450,000
        Assert.Equal(-12.47m, bc05.BienLoiNhuanGopPhanTram); // ROUND(-162,750 / 1,305,000 * 100, 2)
        Assert.Equal(102, bc05.ChiTietThuoc.Count);

        // Assert đối chiếu chéo BC03 — Tổng và theo nhân viên (đã trừ hoàn đổi trả TH-202611-001 trên HD #6 / NV #3)
        Assert.Equal(7, bc03All.Sum(dong => dong.SoHoaDon));
        Assert.Equal(60_000m, bc03All.Sum(dong => dong.TongTienHoanDoiTra));
        Assert.Equal(1_305_000m, bc03All.Sum(dong => dong.DoanhThuThuan));
        Assert.Equal(1_017_750m, bc03All.Sum(dong => dong.TongGiaVon));
        Assert.Equal(287_250m, bc03All.Sum(dong => dong.LoiNhuanGop));

        Assert.Equal(200_000m, bc03All.Where(dong => dong.IdNguoiLap == 1).Sum(dong => dong.DoanhThuThuan));
        Assert.Equal(670_000m, bc03All.Where(dong => dong.IdNguoiLap == 3).Sum(dong => dong.DoanhThuThuan));
        Assert.Equal(435_000m, bc03All.Where(dong => dong.IdNguoiLap == 5).Sum(dong => dong.DoanhThuThuan));

        // Assert đối chiếu chéo BC04 — Báo cáo Đơn thuốc (Rx / OTC)
        Assert.Equal(7, bc04Rx.TongSoHoaDon);
        Assert.Equal(1, bc04Rx.SoHoaDonKeDon);
        Assert.Equal(6, bc04Rx.SoHoaDonChiOtc);
        Assert.Equal(3, bc04Rx.TongSoLuongThuocKeDon);
        Assert.Equal(195_000m, bc04Rx.DoanhThuThuocKeDon);
        Assert.Equal(1_225_000m, bc04Rx.DoanhThuThuocOtc);
        Assert.Equal(13.73m, bc04Rx.TyTrongDoanhThuRxPhanTram);
        Assert.Single(bc04Rx.ChiTiet);
        Assert.Equal("HD-202610-001", bc04Rx.ChiTiet[0].MaHoaDon);
        Assert.Equal("TH101", bc04Rx.ChiTiet[0].MaThuoc);
        Assert.True(bc04Rx.ChiTiet[0].LaThuocKeDon);
        Assert.Equal(3, bc04Rx.ChiTiet[0].SoLuong);
        Assert.Equal(195_000m, bc04Rx.ChiTiet[0].ThanhTien);
        Assert.Equal(7, bc04All.ChiTiet.Count);
    }

    [Fact]
    public void IT10_PhanQuyenTangDichVu_ThucThiQuyenQuanTriVienDuocSiVaThuKho()
    {
        // Arrange — Nạp sạch Seed Data; kiểm chứng RBAC gọi thẳng tầng Service/Facade (vượt UI) với đủ 3 vai trò
        _csdl.KhoiTaoLaiDuLieuMauSach();

        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi();
        var thoiDiemThamChieu = new DateTime(2026, 12, 1, 10, 0, 0);

        // 1. Vai trò DuocSi (banhang01): bị CHẶN hủy hóa đơn & bị CHẶN xem BC05
        phamVi.DangNhapDuocSi();

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuBanHang.HuyHoaDon(8, "Dược sĩ tự hủy vượt UI", thoiDiemThamChieu));

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(new DateTime(2026, 9, 1), new DateTime(2026, 12, 1)));

        // Xác nhận DB không hề thay đổi khi bị chặn RBAC
        Assert.Equal(TrangThaiChungTu.HoanTat, _csdl.LayBanChupHoaDon(8)!.TrangThai);
        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);

        // 2. Vai trò ThuKho (kho01): bị CHẶN bán hàng HoanTatBanHang & bị CHẶN hủy hóa đơn
        phamVi.DangNhapThuKho();

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                MaHoaDon: "HD-IT10-BLOCKED-WH",
                DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 2)],
                IdKhachHang: 4,
                NgayBan: thoiDiemThamChieu)));

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuBanHang.HuyHoaDon(8, "Thủ kho tự hủy vượt UI", thoiDiemThamChieu));

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuBaoCaoTongHop.LayBaoCaoDonThuoc(new DateTime(2026, 9, 1), new DateTime(2026, 12, 1)));

        Assert.Equal(8, _csdl.LaySoLuongHoaDon());
        Assert.False(_csdl.TonTaiMaHoaDon("HD-IT10-BLOCKED-WH"));
        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);

        // 3. Vai trò QuanTriVien (admin): ĐƯỢC PHÉP chạy cả HoanTatBanHang, HuyHoaDon và xem BC05
        phamVi.DangNhapQuanTriVien();

        // Bán 2 hộp TH001 (2 * 20,000 = 40,000 -> +4 điểm) cho KH004 (99đ -> 103đ thăng hạng Bac!)
        KetQuaHoanTatBanHang ketQuaBan = phamVi.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-IT10-ADMIN-OK",
            DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 2)],
            IdKhachHang: 4,
            MaChienLuocGiamGia: KhongGiamGiaStrategy.MaChienLuoc,
            PhuongThucThanhToan: PhuongThucThanhToan.TienMat,
            NgayBan: thoiDiemThamChieu));

        Assert.Equal(TrangThaiChungTu.HoanTat, ketQuaBan.HoaDon.TrangThai);
        Assert.Equal(40_000m, ketQuaBan.HoaDon.TongThanhToan);
        Assert.Equal(4, ketQuaBan.DiemTichLuyNhanDuoc);
        Assert.Equal(HangKhachHang.CoBan, ketQuaBan.HangTruocDo);
        Assert.Equal(HangKhachHang.Bac, ketQuaBan.HangHienTai);

        Assert.Equal(33, _csdl.LayBanChupLoThuoc(1).SoLuongTon);
        BanChupKhachHangDb khach4SauBan = _csdl.LayBanChupKhachHang(4);
        Assert.Equal(103, khach4SauBan.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khach4SauBan.HangKhachHang);

        // QuanTriVien tiếp tục hủy chính hóa đơn vừa lập trong hạn 1 giờ -> hoàn tồn Lô #1 về 35 & hạ hạng KH004 về 99 CoBan
        phamVi.DichVuBanHang.HuyHoaDon(ketQuaBan.HoaDon.Id, "Admin hủy hóa đơn kiểm chứng RBAC IT10", thoiDiemThamChieu.AddHours(1));

        Assert.Equal(TrangThaiChungTu.DaHuy, _csdl.LayBanChupHoaDon(ketQuaBan.HoaDon.Id)!.TrangThai);
        Assert.Equal(35, _csdl.LayBanChupLoThuoc(1).SoLuongTon);
        BanChupKhachHangDb khach4SauHuy = _csdl.LayBanChupKhachHang(4);
        Assert.Equal(99, khach4SauHuy.DiemTichLuy);
        Assert.Equal(HangKhachHang.CoBan, khach4SauHuy.HangKhachHang);

        // QuanTriVien xem BC05 thành công (7 HĐ HoanTat giữ nguyên, 2 HĐ DaHuy gồm 1 seed + 1 vừa hủy)
        TomTatLoiNhuanTongHopDto bc05Sau = phamVi.DichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(
            new DateTime(2026, 9, 1),
            new DateTime(2026, 12, 1));
        Assert.Equal(7, bc05Sau.SoHoaDonHoanTat);
        Assert.Equal(2, bc05Sau.SoHoaDonDaHuy);
        Assert.Equal(60_000m, bc05Sau.TongTienHoanDoiTra);
        Assert.Equal(-162_750m, bc05Sau.LoiNhuanGop);
    }
}
