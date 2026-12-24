using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuTichHop.BanHang;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (18 bảng 3NF + 190 dòng Seed Data)
/// kiểm chứng đầu–cuối Đổi trả liên phân hệ + ACID Rollback + RBAC (IT13)
/// và Danh mục Khuyến mãi + BC03/BC05 sau đổi trả + xuất Excel/PDF (IT14) và IT15.
/// </summary>
[Collection(NhomKiemThuTichHopBanHang.Ten)]
public sealed class KiemThuTichHopDoiTraVaKhuyenMai
{
    private readonly CoSoDuLieuKiemThuBanHang _csdl;

    public KiemThuTichHopDoiTraVaKhuyenMai(CoSoDuLieuKiemThuBanHang csdl)
    {
        _csdl = csdl;
    }

    [Fact]
    public void IT13_DoiTra_HoanTonKhoTv1RollbackGiaLapLoiVaRbacTrenDbThat()
    {
        // Arrange — Nạp sạch Seed Data; chọn HD #8 (HD-202612-001, HoanTat, 2026-12-01 09:00)
        // gồm Lô #62 (TH062, SL 5, giá bán 50,000đ, sau giảm 10% KM còn 45,000đ, tồn seed 45),
        // KH #2 (KH002, 240 điểm Bac). Seed có sẵn 2 phiếu đổi trả + 2 dòng chi tiết.
        _csdl.KhoiTaoLaiDuLieuMauSach();

        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);
        Assert.Equal(2, _csdl.LaySoLuongPhieuDoiTra());
        Assert.Equal(2, _csdl.LaySoLuongChiTietPhieuDoiTra());

        var thoiDiemTra = new DateTime(2026, 12, 1, 10, 0, 0); // Trong hạn <= 7 ngày (BR15)

        // 1. RBAC: ThuKho (kho01) bị chặn lập phiếu đổi trả ngay tại Service
        using (PhamViKiemThuBanHang phamViRbac = _csdl.TaoPhamVi())
        {
            phamViRbac.DangNhapThuKho();

            Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
                phamViRbac.DichVuDoiTra.TaoVaHoanTatDoiTra(new YeuCauTaoPhieuDoiTra(
                    MaPhieuDoiTra: "PDT-IT13-BLOCKED-WH",
                    IdHoaDonGoc: 8,
                    LyDo: "Thủ kho thử lập đổi trả vượt UI",
                    DanhSachMatHang: [new YeuCauDongDoiTra(IdThuoc: 62, IdLoThuoc: 62, SoLuongTra: 2, HoanTonVeKho: true)],
                    NgayDoiTra: thoiDiemTra)));
        }

        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);
        Assert.Equal(2, _csdl.LaySoLuongPhieuDoiTra());

        // 2. Fault-Injection ACID Rollback: tiêm lỗi ở bước trừ điểm KH sau khi TV1 đã hoàn tồn Lô #62
        KhoKhachHangGiaLapLoi? boBocLoi = null;
        using (PhamViKiemThuBanHang phamViLoi = _csdl.TaoPhamVi(khoGoc =>
        {
            boBocLoi = new KhoKhachHangGiaLapLoi(khoGoc, loiKhiCapNhatDiem: true);
            return boBocLoi;
        }))
        {
            phamViLoi.DangNhapDuocSi();

            var boQuanSatRollback = new BoQuanSatGhiNhan<SuKienPhieuDoiTraHoanTat>();
            phamViLoi.TrucSuKien.DangKy(boQuanSatRollback);

            NgoaiLeTruyCapDuLieu ngoaiLe;
            try
            {
                ngoaiLe = Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
                    phamViLoi.DichVuDoiTra.TaoVaHoanTatDoiTra(new YeuCauTaoPhieuDoiTra(
                        MaPhieuDoiTra: "PDT-IT13-ROLLBACK",
                        IdHoaDonGoc: 8,
                        LyDo: "Kiểm chứng Fault-Injection ACID Rollback IT13",
                        DanhSachMatHang: [new YeuCauDongDoiTra(IdThuoc: 62, IdLoThuoc: 62, SoLuongTra: 2, HoanTonVeKho: true)],
                        NgayDoiTra: thoiDiemTra)));
            }
            finally
            {
                phamViLoi.TrucSuKien.HuyDangKy(boQuanSatRollback);
            }

            Assert.Contains("FAULT_INJECTION", ngoaiLe.Message);
            Assert.NotNull(boBocLoi);
            Assert.Equal(1, boBocLoi.SoLanTiemLoi);
            Assert.False(phamViLoi.DonViCongViec.DangCoGiaoDich);
            Assert.Empty(boQuanSatRollback.DanhSachSuKien);
        }

        // Xác nhận từ kết nối SQL độc lập: Rollback 100%, không cộng đúp tồn kho TV1, không có phiếu mồ côi
        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);
        Assert.Equal(2, _csdl.LaySoLuongPhieuDoiTra());
        Assert.Equal(2, _csdl.LaySoLuongChiTietPhieuDoiTra());
        Assert.False(_csdl.TonTaiMaPhieuDoiTra("PDT-IT13-ROLLBACK"));

        // 3. Luồng chuẩn đầu–cuối: DuocSi trả một phần 2 hộp TH062 (Lô #62, HoanTonVeKho = true) trên HD #8
        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi();
        phamVi.DangNhapDuocSi();

        var boQuanSatHoanTat = new BoQuanSatGhiNhan<SuKienPhieuDoiTraHoanTat>();
        phamVi.TrucSuKien.DangKy(boQuanSatHoanTat);

        KetQuaDoiTra ketQua;
        try
        {
            ketQua = phamVi.DichVuDoiTra.TaoVaHoanTatDoiTra(new YeuCauTaoPhieuDoiTra(
                MaPhieuDoiTra: "PDT-IT13-OK",
                IdHoaDonGoc: 8,
                LyDo: "Khách trả lại 2 hộp nguyên tem trong vòng 24 giờ (IT13)",
                DanhSachMatHang: [new YeuCauDongDoiTra(IdThuoc: 62, IdLoThuoc: 62, SoLuongTra: 2, HoanTonVeKho: true)],
                GhiChu: "Hoàn tiền mặt + hoàn tồn kho Lô #62",
                NgayDoiTra: thoiDiemTra));
        }
        finally
        {
            phamVi.TrucSuKien.HuyDangKy(boQuanSatHoanTat);
        }

        // Assert kết quả đầu–cuối bằng hằng số tính tay: 2 * 45,000 (sau giảm 10% KM) = 90,000đ -> trừ 9 điểm (240 -> 231)
        Assert.Equal(TrangThaiChungTu.HoanTat, ketQua.PhieuDoiTra.TrangThai);
        Assert.Equal(90_000m, ketQua.PhieuDoiTra.TongTienHoan);
        Assert.Equal(9, ketQua.SoDiemDaTru);
        Assert.Equal(1, ketQua.SoLoDaHoanTon);

        BanChupPhieuDoiTraDb? phieuDaLuu = _csdl.LayBanChupPhieuDoiTra(ketQua.PhieuDoiTra.Id);
        Assert.NotNull(phieuDaLuu);
        Assert.Equal("PDT-IT13-OK", phieuDaLuu.MaPhieuDoiTra);
        Assert.Equal(8, phieuDaLuu.IdHoaDonGoc);
        Assert.Equal(2, phieuDaLuu.IdKhachHang);
        Assert.Equal(90_000m, phieuDaLuu.TongTienHoan);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuDaLuu.TrangThai);

        Assert.Equal(3, _csdl.LaySoLuongPhieuDoiTra());
        Assert.Equal(3, _csdl.LaySoLuongChiTietPhieuDoiTra());

        // Tồn kho Lô #62 bên TV1 tăng chính xác 45 + 2 = 47
        BanChupLoThuocDb lo62Sau = _csdl.LayBanChupLoThuoc(62);
        Assert.Equal(47, lo62Sau.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.DangBan, lo62Sau.TrangThai);

        // Điểm tích lũy KH002 giảm chính xác 240 - 9 = 231 (vẫn Bac >= 100)
        BanChupKhachHangDb khachSauTra = _csdl.LayBanChupKhachHang(2);
        Assert.Equal(231, khachSauTra.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khachSauTra.HangKhachHang);

        // Kiểm tra SL còn được phép trả cập nhật đúng (đã mua 5, đã trả 2 -> còn 3)
        IReadOnlyList<DongHoaDonCoTheDoiTraDto> cacDongConLai = phamVi.DichVuDoiTra.LayCacDongCoTheDoiTra(8);
        DongHoaDonCoTheDoiTraDto dongLo62 = Assert.Single(cacDongConLai, dong => dong.IdLoThuoc == 62);
        Assert.Equal(5, dongLo62.SoLuongDaMua);
        Assert.Equal(2, dongLo62.SoLuongDaTra);
        Assert.Equal(3, dongLo62.SoLuongConDuocTra);

        // Observer phát sự kiện đúng 1 lần sau Commit
        SuKienPhieuDoiTraHoanTat suKien = Assert.Single(boQuanSatHoanTat.DanhSachSuKien);
        Assert.Equal("PDT-IT13-OK", suKien.MaPhieuDoiTra);
        Assert.Equal(90_000m, suKien.TongTienHoan);
        Assert.True(suKien.DaHoanTonKho);

        // 4. RBAC khi hủy phiếu đổi trả HoanTat: DuocSi bị chặn; QuanTriVien hủy thành công trong 24h & hoàn lại điểm KH
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuDoiTra.HuyPhieuDoiTra(ketQua.PhieuDoiTra.Id, "Dược sĩ tự hủy phiếu đổi trả", thoiDiemTra.AddHours(1)));
        Assert.Equal(TrangThaiChungTu.HoanTat, _csdl.LayBanChupPhieuDoiTra(ketQua.PhieuDoiTra.Id)!.TrangThai);

        phamVi.DangNhapQuanTriVien();
        PhieuDoiTra phieuDaHuy = phamVi.DichVuDoiTra.HuyPhieuDoiTra(
            ketQua.PhieuDoiTra.Id,
            "Admin hủy phiếu đổi trả nhầm trong hạn 24h (IT13)",
            thoiDiemTra.AddHours(2));

        Assert.Equal(TrangThaiChungTu.DaHuy, phieuDaHuy.TrangThai);
        Assert.Equal(TrangThaiChungTu.DaHuy, _csdl.LayBanChupPhieuDoiTra(ketQua.PhieuDoiTra.Id)!.TrangThai);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);
        // Quan trọng (BR15): Hủy phiếu đổi trả HoanTat phải trừ ngược lại đúng 2 hộp đã hoàn kho về Lô #62 (47 -> 45)
        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
    }

    [Fact]
    public void IT14_KhuyenMaiCrudThanhToan_Bc03Bc05SauDoiTraVaXuatFile_ThanhCongDauCuoi()
    {
        // Arrange — Nạp sạch Seed Data 190 dòng (4 CTKM + 2 phiếu đổi trả mẫu)
        _csdl.KhoiTaoLaiDuLieuMauSach();

        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi();
        var tuNgay = new DateTime(2026, 9, 1);
        var denNgay = new DateTime(2026, 12, 1);
        var thoiDiemBan = new DateTime(2026, 12, 1, 11, 0, 0);

        // 1. DichVuKhuyenMai CRUD + RBAC trên SQL Server thật
        phamVi.DangNhapDuocSi();
        Assert.Equal(4, phamVi.DichVuKhuyenMai.TimKiem().Count);
        Assert.Equal(2, phamVi.DichVuKhuyenMai.LayKhuyenMaiHieuLuc(thoiDiemBan.Date).Count);

        // DuocSi bị chặn tạo mới CTKM (BR14 RBAC)
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            phamVi.DichVuKhuyenMai.TaoKhuyenMai(
                maKhuyenMai: "KM-BLOCKED-PHARM",
                tenChuongTrinh: "Dược sĩ không được tạo CTKM",
                loaiGiamGia: LoaiGiamGiaKhuyenMai.PhanTram,
                giaTriGiam: 10m,
                giamToiDa: 50_000m,
                donHangToiThieu: 100_000m,
                ngayBatDau: new DateTime(2026, 11, 25),
                ngayKetThuc: new DateTime(2026, 12, 10)));

        phamVi.DangNhapQuanTriVien();
        KhuyenMai kmMoi = phamVi.DichVuKhuyenMai.TaoKhuyenMai(
            maKhuyenMai: "KM-IT14-DEC15",
            tenChuongTrinh: "Ưu đãi tháng 12 (-15%, trần 80k)",
            loaiGiamGia: LoaiGiamGiaKhuyenMai.PhanTram,
            giaTriGiam: 15m,
            giamToiDa: 80_000m,
            donHangToiThieu: 200_000m,
            ngayBatDau: new DateTime(2026, 11, 25),
            ngayKetThuc: new DateTime(2026, 12, 10),
            moTa: "Kiểm thử tích hợp CRUD KhuyenMai IT14");

        // Cập nhật sang -20% trần 50,000đ và kiểm tra khóa mềm / mở lại
        phamVi.DichVuKhuyenMai.CapNhatKhuyenMai(
            idKhuyenMai: kmMoi.Id,
            tenChuongTrinh: "Ưu đãi tháng 12 (-20%, trần 50k)",
            loaiGiamGia: LoaiGiamGiaKhuyenMai.PhanTram,
            giaTriGiam: 20m,
            giamToiDa: 50_000m,
            donHangToiThieu: 200_000m,
            ngayBatDau: new DateTime(2026, 11, 25),
            ngayKetThuc: new DateTime(2026, 12, 10),
            moTa: "Cập nhật mức giảm tối đa 50,000đ");

        phamVi.DichVuKhuyenMai.DatTrangThaiHoatDong(kmMoi.Id, dangHoatDong: false);
        Assert.False(phamVi.DichVuKhuyenMai.LayTheoId(kmMoi.Id)!.DangHoatDong);
        phamVi.DichVuKhuyenMai.DatTrangThaiHoatDong(kmMoi.Id, dangHoatDong: true);

        KhuyenMai? kmTaiLai = phamVi.DichVuKhuyenMai.LayTheoMa("KM-IT14-DEC15");
        Assert.NotNull(kmTaiLai);
        Assert.Equal(20m, kmTaiLai.GiaTriGiam);
        Assert.Equal(50_000m, kmTaiLai.GiamToiDa);
        Assert.True(kmTaiLai.DangHoatDong);

        // 2. Áp GiamGiaKhuyenMaiStrategy (KM:KM-IT14-DEC15) vào HoanTatBanHang
        // Bán 20 hộp TH001 (20,000đ, vốn Lô #1 = 15,000đ): TamTinh = 400,000đ -> 20% = 80,000đ bị chặn trần 50,000đ
        // => TongThanhToan = 350,000đ, COGS = 300,000đ, Lô #1 còn 35 - 20 = 15
        phamVi.DangNhapDuocSi();
        string maChienLuocKm = $"{GiamGiaKhuyenMaiStrategy.TienToMa}KM-IT14-DEC15";
        KetQuaHoanTatBanHang ketQuaBan = phamVi.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-IT14-PROMO",
            DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 20)],
            IdKhachHang: null,
            MaChienLuocGiamGia: maChienLuocKm,
            PhuongThucThanhToan: PhuongThucThanhToan.TienMat,
            GhiChu: "Áp dụng KM-IT14-DEC15 từ danh mục KhuyenMai",
            NgayBan: thoiDiemBan));

        Assert.Equal(TrangThaiChungTu.HoanTat, ketQuaBan.HoaDon.TrangThai);
        Assert.Equal(400_000m, ketQuaBan.HoaDon.TamTinh);
        Assert.Equal(50_000m, ketQuaBan.HoaDon.SoTienGiam);
        Assert.Equal(350_000m, ketQuaBan.HoaDon.TongThanhToan);
        Assert.Equal(15, _csdl.LayBanChupLoThuoc(1).SoLuongTon);

        // 3. Lập phiếu đổi trả có hoàn kho (HoanTonVeKho = true) cho 2 hộp TH001 của hóa đơn vừa lập:
        // => TongTienHoan = 2 * 17,500 = 35,000đ; Giá vốn hoàn kho = 2 * 15,000 = 30,000đ; Lô #1 hoàn về 17
        KetQuaDoiTra ketQuaTra = phamVi.DichVuDoiTra.TaoVaHoanTatDoiTra(
            new YeuCauTaoPhieuDoiTra(
                MaPhieuDoiTra: "PDT-IT14-COGS",
                IdHoaDonGoc: ketQuaBan.HoaDon.Id,
                LyDo: "Trả 2 hộp nguyên tem để kiểm chứng BC03 & BC05 trừ doanh thu + trừ COGS",
                DanhSachMatHang: [new YeuCauDongDoiTra(IdThuoc: 1, IdLoThuoc: 1, SoLuongTra: 2, HoanTonVeKho: true)],
                NgayDoiTra: thoiDiemBan.AddMinutes(30)));

        Assert.Equal(35_000m, ketQuaTra.PhieuDoiTra.TongTienHoan);
        Assert.Equal(17, _csdl.LayBanChupLoThuoc(1).SoLuongTon);

        // 4. Đối chứng 100% số liệu tính tay BC03 & BC05 sau khi có khuyến mãi + đổi trả hoàn kho
        phamVi.DangNhapQuanTriVien();
        TomTatLoiNhuanTongHopDto bc05 = phamVi.DichVuBaoCaoTongHop.LayBaoCaoLoiNhuanGop(tuNgay, denNgay);
        IReadOnlyList<DongBaoCaoDoanhThu> bc03 = phamVi.DichVuBaoCaoTongHop.LayBaoCaoDoanhThu(tuNgay, denNgay);

        Assert.Equal(8, bc05.SoHoaDonHoanTat);
        Assert.Equal(1_820_000m, bc05.TongTamTinh);
        Assert.Equal(105_000m, bc05.TongGiamGia);
        Assert.Equal(95_000m, bc05.TongTienHoanDoiTra);
        Assert.Equal(1_620_000m, bc05.DoanhThuThuan);
        Assert.Equal(1_287_750m, bc05.TongGiaVon);
        Assert.Equal(450_000m, bc05.TongThietHaiXuatHuy);
        Assert.Equal(-117_750m, bc05.LoiNhuanGop);
        Assert.Equal(-7.27m, bc05.BienLoiNhuanGopPhanTram);
        Assert.Equal(bc05.TongGiaVon, bc05.ChiTietThuoc.Sum(thuoc => thuoc.TongGiaVonBan));

        // Đối chiếu chéo BC03 khớp 100% BC05
        Assert.Equal(8, bc03.Sum(dong => dong.SoHoaDon));
        Assert.Equal(95_000m, bc03.Sum(dong => dong.TongTienHoanDoiTra));
        Assert.Equal(1_620_000m, bc03.Sum(dong => dong.DoanhThuThuan));
        Assert.Equal(1_287_750m, bc03.Sum(dong => dong.TongGiaVon));
        Assert.Equal(332_250m, bc03.Sum(dong => dong.LoiNhuanGop));

        // 5. Kiểm tra xuất file .xlsx và .pdf sạch cho BC05
        YeuCauXuatBaoCao yeuCauBc05 = phamVi.DichVuBaoCaoTongHop.TaoYeuCauXuatBc05(bc05);

        string thuMucTam = Path.Combine(Path.GetTempPath(), $"Pharmacy_IT14_{Guid.NewGuid():N}");
        Directory.CreateDirectory(thuMucTam);
        try
        {
            IBoXuatBaoCao xuatExcel = phamVi.NhaMayXuatBaoCaoFactory.TaoBoXuat("EXCEL");
            IBoXuatBaoCao xuatPdf = phamVi.NhaMayXuatBaoCaoFactory.TaoBoXuat("PDF");

            string bc05Xlsx = Path.Combine(thuMucTam, "BC05_TongHop.xlsx");
            string bc05Pdf = Path.Combine(thuMucTam, "BC05_TongHop.pdf");

            xuatExcel.XuatBaoCao(yeuCauBc05, bc05Xlsx);
            xuatPdf.XuatBaoCao(yeuCauBc05, bc05Pdf);

            KiemTraTepOfficeZipHopLe(bc05Xlsx);
            KiemTraTepPdfHopLe(bc05Pdf);
        }
        finally
        {
            if (Directory.Exists(thuMucTam))
            {
                Directory.Delete(thuMucTam, recursive: true);
            }
        }
    }

    [Fact]
    public void IT15_HuyDoiTraRollbackVaBaoVeTonKho_DoiMatKhau_VaKiemToanLienPhanHe_ThanhCongTrenDbThat()
    {
        // Arrange — Nạp sạch Seed Data
        _csdl.KhoiTaoLaiDuLieuMauSach();
        var thoiDiemThaoTac = new DateTime(2026, 12, 1, 10, 0, 0);

        // 1. Lập phiếu đổi trả có hoàn kho 2 hộp Lô #62 (45 -> 47) trên HD #8 (KH #2: 240 -> 231)
        int idPhieuDoiTraMoi;
        using (PhamViKiemThuBanHang phamViTao = _csdl.TaoPhamVi())
        {
            phamViTao.DangNhapDuocSi();
            KetQuaDoiTra ketQua = phamViTao.DichVuDoiTra.TaoVaHoanTatDoiTra(new YeuCauTaoPhieuDoiTra(
                MaPhieuDoiTra: "PDT-IT15-REV",
                IdHoaDonGoc: 8,
                LyDo: "Hoàn kho 2 hộp Lô #62 kiểm chứng hủy hoàn ngược (IT15)",
                DanhSachMatHang: [new YeuCauDongDoiTra(IdThuoc: 62, IdLoThuoc: 62, SoLuongTra: 2, HoanTonVeKho: true)],
                NgayDoiTra: thoiDiemThaoTac));
            idPhieuDoiTraMoi = ketQua.PhieuDoiTra.Id;
        }

        Assert.Equal(47, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(231, _csdl.LayBanChupKhachHang(2).DiemTichLuy);

        // 2. Fault-Injection ACID Rollback khi Admin hủy phiếu đổi trả:
        KhoKhachHangGiaLapLoi? boBocLoiHuy = null;
        using (PhamViKiemThuBanHang phamViLoi = _csdl.TaoPhamVi(khoGoc =>
        {
            boBocLoiHuy = new KhoKhachHangGiaLapLoi(khoGoc, loiKhiCapNhatDiem: true);
            return boBocLoiHuy;
        }))
        {
            phamViLoi.DangNhapQuanTriVien();
            Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
                phamViLoi.DichVuDoiTra.HuyPhieuDoiTra(idPhieuDoiTraMoi, "Tiêm lỗi khi hủy đổi trả", thoiDiemThaoTac.AddHours(1)));
            Assert.Equal(1, boBocLoiHuy!.SoLanTiemLoi);
            Assert.False(phamViLoi.DonViCongViec.DangCoGiaoDich);
        }

        // Xác nhận Rollback sạch trên SQL Server độc lập: tồn Lô #62 vẫn 47, phiếu vẫn HoanTat, điểm vẫn 231
        Assert.Equal(47, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(TrangThaiChungTu.HoanTat, _csdl.LayBanChupPhieuDoiTra(idPhieuDoiTraMoi)!.TrangThai);
        Assert.Equal(231, _csdl.LayBanChupKhachHang(2).DiemTichLuy);

        // 3. Chặn hủy đổi trả khi tồn Lô #62 không còn đủ để trừ ngược (bán 46 hộp -> Lô #62 còn 1 < 2)
        using (PhamViKiemThuBanHang phamViBaoVe = _csdl.TaoPhamVi())
        {
            phamViBaoVe.DangNhapDuocSi();
            phamViBaoVe.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                MaHoaDon: "HD-IT15-DRAIN",
                DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 62, SoLuong: 46)],
                NgayBan: thoiDiemThaoTac.AddMinutes(30)));

            Assert.Equal(1, _csdl.LayBanChupLoThuoc(62).SoLuongTon);

            phamViBaoVe.DangNhapQuanTriVien();
            Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
                phamViBaoVe.DichVuDoiTra.HuyPhieuDoiTra(idPhieuDoiTraMoi, "Hủy khi lô không đủ tồn", thoiDiemThaoTac.AddHours(2)));
        }

        Assert.Equal(1, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(TrangThaiChungTu.HoanTat, _csdl.LayBanChupPhieuDoiTra(idPhieuDoiTraMoi)!.TrangThai);

        // 4. DichVuXacThucNguoiDung.DoiMatKhauCaNhan + DangXuat roundtrip trên SQL Server thật
        using (PhamViKiemThuBanHang phamViAuth = _csdl.TaoPhamVi())
        {
            NguoiDung daDangNhap = phamViAuth.DichVuXacThucNguoiDung.DangNhap("banhang01", "BanHang@123");
            Assert.Equal(VaiTroNguoiDung.DuocSi, daDangNhap.VaiTro);

            phamViAuth.DichVuXacThucNguoiDung.DoiMatKhauCaNhan("BanHang@123", "BanHangNew@2026");
            phamViAuth.DichVuXacThucNguoiDung.DangXuat();
            Assert.False(phamViAuth.NguCanhNguoiDung.DaDangNhap);

            Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => phamViAuth.DichVuXacThucNguoiDung.DangNhap("banhang01", "BanHang@123"));
            NguoiDung dangNhapLai = phamViAuth.DichVuXacThucNguoiDung.DangNhap("banhang01", "BanHangNew@2026");
            Assert.Equal("banhang01", dangNhapLai.TenDangNhap);
        }

        // 5. BoKiemToanChungTu chạy Cross-Module LSP trên các loại ChungTuCoSo thực nạp từ SQL Server
        using (PhamViKiemThuBanHang phamViKiemToan = _csdl.TaoPhamVi())
        {
            phamViKiemToan.DangNhapQuanTriVien();
            var tuNgay = new DateTime(2026, 9, 1);
            var denNgay = new DateTime(2026, 12, 31, 23, 59, 59);

            var tatCaChungTu = new List<ChungTuCoSo>();
            tatCaChungTu.AddRange(phamViKiemToan.DichVuNhapKho.LayDanhSachPhieuNhap(tuNgay, denNgay));
            tatCaChungTu.AddRange(phamViKiemToan.DichVuXuatHuy.LayDanhSachPhieuXuatHuy(tuNgay, denNgay));
            tatCaChungTu.AddRange(phamViKiemToan.DichVuCongNoNcc.LayDanhSachPhieuThanhToan(tuNgay, denNgay));
            tatCaChungTu.AddRange(phamViKiemToan.DichVuBanHang.TimKiemHoaDon(tuNgay, denNgay));
            tatCaChungTu.AddRange(phamViKiemToan.DichVuDoiTra.TimKiem(tuNgay, denNgay));

            BaoCaoKiemToanChungTu baoCao = phamViKiemToan.BoKiemToanChungTu.TaoTomTatKiemToan(tatCaChungTu);

            Assert.Equal(tatCaChungTu.Count, baoCao.TongSoChungTu);
            Assert.True(baoCao.SoHoanTat > 0);
            Assert.True(baoCao.TongTienHoanTat > 0m);
            Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PN" && phanBo.SoLuong > 0);
            Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PXH" && phanBo.SoLuong > 0);
            Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PCN" && phanBo.SoLuong > 0);
            Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "HD" && phanBo.SoLuong > 0);
            Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "RETURN" && phanBo.SoLuong > 0);
        }
    }

    private static void KiemTraTepOfficeZipHopLe(string duongDanTep)
    {
        Assert.True(File.Exists(duongDanTep), $"Không tìm thấy tệp Excel đã xuất: {duongDanTep}");
        byte[] bytes = File.ReadAllBytes(duongDanTep);
        Assert.True(bytes.Length > 1024, $"Tệp Excel quá nhỏ ({bytes.Length} bytes).");
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
    }

    private static void KiemTraTepPdfHopLe(string duongDanTep)
    {
        Assert.True(File.Exists(duongDanTep), $"Không tìm thấy tệp PDF đã xuất: {duongDanTep}");
        byte[] bytes = File.ReadAllBytes(duongDanTep);
        Assert.True(bytes.Length > 1024, $"Tệp PDF quá nhỏ ({bytes.Length} bytes).");
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'D', bytes[2]);
        Assert.Equal((byte)'F', bytes[3]);
        Assert.Equal((byte)'-', bytes[4]);
    }

    private sealed class BoQuanSatGhiNhan<TSuKien> : IBoQuanSatSuKien<TSuKien>
    {
        public List<TSuKien> DanhSachSuKien { get; } = [];

        public void XuLy(TSuKien suKienMien) => DanhSachSuKien.Add(suKienMien);
    }
}
