using Moq;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests AAA Mock chéo hợp đồng TV1 (IDichVuKho &amp; IDichVuTruyVanKho) cho ThanhToanFacade (UT19–UT20).
/// Chứng minh TV2 kiểm thử độc lập 100% không cần SQL Server và không cần mã nguồn thực thi của TV1.
/// </summary>
public sealed class KiemThuThanhToanFacade
{
    private static readonly DateTime ThoiDiemBan = new(2026, 11, 22, 14, 30, 0);

    [Fact]
    public void UT19_HoanTatBanHang_VoiHaiLoFefoGia_LuuHaiDongTinhChinhXacLoiNhuanGopVaPhatSuKien()
    {
        // Arrange — Mock IDichVuKho (hợp đồng TV1) trả về 2 lô FEFO có giá vốn khác nhau:
        //   Lô #1:  10 hộp * giá vốn 15,000 = 150,000
        //   Lô #17: 10 hộp * giá vốn 16,500 = 165,000  => Tổng COGS = 315,000
        // Giá bán niêm yết = 25,000 => Tạm tính = 20 * 25,000 = 500,000
        // KH Bac (150đ) áp MemberTier 3% => Giảm giá = 15,000 => Tổng thanh toán = 485,000
        // Lợi nhuận gộp = 485,000 - 315,000 = 170,000; Điểm cộng = 48 => Điểm mới = 198 (Bac)
        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var khoHoaDonGia = new Mock<IKhoHoaDon>();
        var khoKhachHangGia = new Mock<IKhoKhachHang>();
        var donViCongViecGia = new Mock<IDonViCongViec>();
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>();

        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ Hoa", VaiTroNguoiDung.DuocSi);

        var khachHang = new KhachHang("KH002", "Trần Quốc Bảo", diemTichLuy: 150, id: 2);
        khoKhachHangGia.Setup(kho => kho.LayTheoId(2, donViCongViecGia.Object)).Returns(khachHang);

        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(
                IdThuoc: 1,
                MaThuoc: "TH001",
                TenThuoc: "Hapacol 500mg",
                HoatChat: "Paracetamol 500mg",
                DonViTinh: "Hộp",
                GiaNiemYet: 25_000m,
                DinhMucTonToiThieu: 20,
                TongTonKhaDung: 80,
                DangHoatDong: true));

        IReadOnlyList<KetQuaPhanBoLo> ketQuaFefoGia =
        [
            new KetQuaPhanBoLo(IdLoThuoc: 1, IdThuoc: 1, SoLo: "LO2609-TH01A", HanSuDung: new DateTime(2026, 12, 5), SoLuongPhanBo: 10, GiaVonLichSu: 15_000m),
            new KetQuaPhanBoLo(IdLoThuoc: 17, IdThuoc: 1, SoLo: "LO2610-TH01B", HanSuDung: new DateTime(2028, 6, 1), SoLuongPhanBo: 10, GiaVonLichSu: 16_500m)
        ];

        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 20, ThoiDiemBan, donViCongViecGia.Object))
            .Returns(ketQuaFefoGia);

        HoaDon? hoaDonDaLuu = null;
        khoHoaDonGia
            .Setup(kho => kho.ThemMoi(It.IsAny<HoaDon>(), donViCongViecGia.Object))
            .Callback<HoaDon, IDonViCongViec?>((hoaDon, _) =>
            {
                hoaDon.GanId(101);
                hoaDonDaLuu = hoaDon;
            })
            .Returns(101);

        var boChon = new BoChonChienLuocGiamGia(
        [
            new KhongGiamGiaStrategy(),
            new GiamGiaHangThanhVienStrategy(),
            new GiamGiaDonLonStrategy()
        ]);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            boChon,
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanh);

        // Act
        KetQuaHoanTatBanHang ketQua = thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-UT19-FEFO2",
            DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 20)],
            IdKhachHang: 2,
            MaChienLuocGiamGia: GiamGiaHangThanhVienStrategy.MaChienLuoc,
            PhuongThucThanhToan: PhuongThucThanhToan.TienMat,
            NgayBan: ThoiDiemBan));

        // Assert — đối chiếu chính xác từng dòng FEFO & từng đồng tính tay
        Assert.Same(hoaDonDaLuu, ketQua.HoaDon);
        Assert.Equal(101, ketQua.HoaDon.Id);
        Assert.Equal(2, ketQua.HoaDon.ChiTiet.Count);
        Assert.Equal(1, ketQua.HoaDon.ChiTiet[0].IdLoThuoc);
        Assert.Equal(15_000m, ketQua.HoaDon.ChiTiet[0].GiaVonLichSu);
        Assert.Equal(17, ketQua.HoaDon.ChiTiet[1].IdLoThuoc);
        Assert.Equal(16_500m, ketQua.HoaDon.ChiTiet[1].GiaVonLichSu);

        Assert.Equal(500_000m, ketQua.HoaDon.TamTinh);
        Assert.Equal(15_000m, ketQua.HoaDon.SoTienGiam);
        Assert.Equal(485_000m, ketQua.HoaDon.TongThanhToan);
        Assert.Equal(315_000m, ketQua.HoaDon.TinhTongGiaVon());
        Assert.Equal(170_000m, ketQua.HoaDon.TinhLoiNhuanGop());
        Assert.Equal(TrangThaiChungTu.HoanTat, ketQua.HoaDon.TrangThai);

        Assert.Equal(48, ketQua.DiemTichLuyNhanDuoc);
        Assert.Equal(198, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, ketQua.HangHienTai);

        // Verify ACID & Observer interaction
        donViCongViecGia.Verify(donVi => donVi.BatDauGiaoDich(), Times.Once);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
        donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Never);
        khoHoaDonGia.Verify(kho => kho.ThemMoi(It.IsAny<HoaDon>(), donViCongViecGia.Object), Times.Once);
        khoKhachHangGia.Verify(kho => kho.CapNhatDiemVaHang(2, 198, HangKhachHang.Bac, ThoiDiemBan, donViCongViecGia.Object), Times.Once);
        trucSuKienGia.Verify(
            truc => truc.PhatSuKien(It.Is<SuKienHoaDonHoanTat>(suKien =>
                suKien.IdHoaDon == 101 && suKien.MaHoaDon == "HD-UT19-FEFO2" && suKien.TongThanhToan == 485_000m)),
            Times.Once);
    }

    [Fact]
    public void UT20_HoanTatBanHang_KhiDichVuKhoNemKhongDuTon_KhongLuuHoaDonVaHoanTac()
    {
        // Arrange — Mock IDichVuKho (TV1) ném NgoaiLeKhongDuTonKho khi thiếu hàng
        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var khoHoaDonGia = new Mock<IKhoHoaDon>();
        var khoKhachHangGia = new Mock<IKhoKhachHang>();
        var donViCongViecGia = new Mock<IDonViCongViec>();
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>();

        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ Hoa", VaiTroNguoiDung.DuocSi);

        var khachHang = new KhachHang("KH001", "Nguyễn Minh Anh", diemTichLuy: 45, id: 1);
        khoKhachHangGia.Setup(kho => kho.LayTheoId(1, donViCongViecGia.Object)).Returns(khachHang);

        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(
                IdThuoc: 1,
                MaThuoc: "TH001",
                TenThuoc: "Hapacol 500mg",
                HoatChat: "Paracetamol 500mg",
                DonViTinh: "Hộp",
                GiaNiemYet: 25_000m,
                DinhMucTonToiThieu: 20,
                TongTonKhaDung: 12,
                DangHoatDong: true));

        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 50, ThoiDiemBan, donViCongViecGia.Object))
            .Throws(new NgoaiLeKhongDuTonKho(idThuoc: 1, soLuongYeuCau: 50, soLuongKhaDung: 12));

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()]),
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanh);

        // Act & Assert
        NgoaiLeKhongDuTonKho ngoaiLe = Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
            thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                MaHoaDon: "HD-UT20-OUTOFSTOCK",
                DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 50)],
                IdKhachHang: 1,
                NgayBan: ThoiDiemBan)));

        Assert.Equal(1, ngoaiLe.IdThuoc);
        Assert.Equal(50, ngoaiLe.SoLuongYeuCau);
        Assert.Equal(12, ngoaiLe.SoLuongKhaDung);
        Assert.Equal(45, khachHang.DiemTichLuy); // Điểm khách hàng không bị thay đổi

        // Verify: KHÔNG BAO GIỜ lưu HoaDon, KHÔNG cập nhật điểm KH, KHÔNG Commit, KHÔNG Publish Event, VÀ BẮT BUỘC Rollback!
        donViCongViecGia.Verify(donVi => donVi.BatDauGiaoDich(), Times.Once);
        donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Never);
        khoHoaDonGia.Verify(kho => kho.ThemMoi(It.IsAny<HoaDon>(), It.IsAny<IDonViCongViec?>()), Times.Never);
        khoKhachHangGia.Verify(kho => kho.CapNhatDiemVaHang(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<HangKhachHang>(), It.IsAny<DateTime>(), It.IsAny<IDonViCongViec?>()), Times.Never);
        trucSuKienGia.Verify(truc => truc.PhatSuKien(It.IsAny<SuKienHoaDonHoanTat>()), Times.Never);
    }

    [Fact]
    public void HoanTatBanHang_VoiDiemQuyDoi_TruDiemVaApDungGiamGia()
    {
        // Arrange
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(1, "banhang01", "Nhân Viên Bán Hàng", VaiTroNguoiDung.DuocSi);

        var khachHang = new KhachHang(
            maKhachHang: "KH01",
            hoTen: "Nguyễn Văn A",
            soDienThoai: "0901234567",
            diemTichLuy: 50,
            id: 1);

        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var khoHoaDonGia = new Mock<IKhoHoaDon>();
        var khoKhachHangGia = new Mock<IKhoKhachHang>();
        var donViCongViecGia = new Mock<IDonViCongViec>();
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>();

        khoKhachHangGia.Setup(kho => kho.LayTheoId(1, donViCongViecGia.Object)).Returns(khachHang);
        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(
                IdThuoc: 1,
                MaThuoc: "TH001",
                TenThuoc: "Hapacol 500mg",
                HoatChat: "Paracetamol 500mg",
                DonViTinh: "Hộp",
                GiaNiemYet: 50_000m,
                DinhMucTonToiThieu: 10,
                TongTonKhaDung: 100,
                DangHoatDong: true));

        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 2, ThoiDiemBan, donViCongViecGia.Object))
            .Returns([new KetQuaPhanBoLo(1, 10, "LOT01", ThoiDiemBan.AddMonths(12), 2, 30_000m)]);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()]),
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanh);

        // Act: TamTinh = 100,000; Doi 20 diem = 20,000 (<= 50% cap) -> Tong = 80,000 -> Tich 8 diem
        KetQuaHoanTatBanHang ketQua = thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-POS-POINTS",
            DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 2)],
            IdKhachHang: 1,
            NgayBan: ThoiDiemBan,
            SoDiemQuyDoi: 20));

        // Assert
        Assert.Equal(100_000m, ketQua.HoaDon.TamTinh);
        Assert.Equal(20_000m, ketQua.HoaDon.SoTienGiam);
        Assert.Equal(80_000m, ketQua.HoaDon.TongThanhToan);
        Assert.Equal("POINTS:20", ketQua.HoaDon.MaChienLuocGiamGia);
        Assert.Equal(38, khachHang.DiemTichLuy); // 50 - 20 + 8
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
        khoKhachHangGia.Verify(kho => kho.CapNhatDiemVaHang(1, 38, It.IsAny<HangKhachHang>(), ThoiDiemBan, donViCongViecGia.Object), Times.Once);
    }

    [Fact]
    public void HoanTatBanHang_VoiNhieuCheDoGiamGia_NemNgoaiLeQuyTac()
    {
        // Arrange
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(1, "admin", "Quản Trị Viên", VaiTroNguoiDung.QuanTriVien);
        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var donViCongViecGia = new Mock<IDonViCongViec>();
        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(1, "TH001", "Hapacol", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 1, ThoiDiemBan, donViCongViecGia.Object))
            .Returns([new KetQuaPhanBoLo(1, 10, "LOT01", ThoiDiemBan.AddMonths(12), 1, 30_000m)]);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            new Mock<IKhoHoaDon>().Object,
            new Mock<IKhoKhachHang>().Object,
            new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()]),
            donViCongViecGia.Object,
            new Mock<ITrucSuKienNhaThuoc>().Object,
            nguCanh);

        // Act & Assert
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                MaHoaDon: "HD-POS-MULTI",
                DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 1)],
                NgayBan: ThoiDiemBan,
                SoDiemQuyDoi: 10,
                SoTienGiamThuCong: 5_000m)));
    }

    [Fact]
    public void HoanTatBanHang_GiamGiaThuCongBoiDuocSi_KhiKhongChoPhep_NemNgoaiLeKhongCoQuyen()
    {
        // Arrange
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(2, "banhang01", "Nhân Viên Bán Hàng", VaiTroNguoiDung.DuocSi);

        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var donViCongViecGia = new Mock<IDonViCongViec>();

        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(1, "TH001", "Hapacol", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 1, ThoiDiemBan, donViCongViecGia.Object))
            .Returns([new KetQuaPhanBoLo(1, 10, "LOT01", ThoiDiemBan.AddMonths(12), 1, 30_000m)]);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            new Mock<IKhoHoaDon>().Object,
            new Mock<IKhoKhachHang>().Object,
            new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()]),
            donViCongViecGia.Object,
            new Mock<ITrucSuKienNhaThuoc>().Object,
            nguCanh);

        // Act & Assert
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                MaHoaDon: "HD-POS-MANUAL-DENY",
                DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 1)],
                NgayBan: ThoiDiemBan,
                SoTienGiamThuCong: 5_000m)));

        donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
    }

    [Fact]
    public void HuyHoaDon_Trong24GioSauKhiBanCoDoiDiem_HoanDiemDaTieuVaTruDiemDaCongTrongGiaoDich()
    {
        // Arrange — Khách hàng ban đầu có 50 điểm
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Nhân Viên Bán Hàng", VaiTroNguoiDung.DuocSi);

        var khachHang = new KhachHang(
            maKhachHang: "KH-BUG1",
            hoTen: "Nguyễn Văn A",
            soDienThoai: "0901234567",
            diemTichLuy: 50,
            id: 1);

        var dichVuKhoGia = new Mock<IDichVuKho>();
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>();
        var khoHoaDonGia = new Mock<IKhoHoaDon>();
        var khoKhachHangGia = new Mock<IKhoKhachHang>();
        var donViCongViecGia = new Mock<IDonViCongViec>();
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>();

        khoKhachHangGia.Setup(kho => kho.LayTheoId(1, donViCongViecGia.Object)).Returns(khachHang);
        khoKhachHangGia.Setup(kho => kho.LayTheoId(1, null)).Returns(khachHang);
        truyVanKhoGia
            .Setup(truyVan => truyVan.LayThongTinThuoc(1))
            .Returns(new ThongTinTomTatThuocDto(1, "TH001", "Hapacol 500mg", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(1, 2, ThoiDiemBan, donViCongViecGia.Object))
            .Returns([new KetQuaPhanBoLo(10, 1, "LOT01", ThoiDiemBan.AddMonths(12), 2, 30_000m)]);

        HoaDon? hoaDonDaLuu = null;
        khoHoaDonGia
            .Setup(kho => kho.ThemMoi(It.IsAny<HoaDon>(), donViCongViecGia.Object))
            .Callback<HoaDon, IDonViCongViec?>((hoaDon, _) =>
            {
                hoaDon.GanId(201);
                hoaDonDaLuu = hoaDon;
            })
            .Returns(201);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()]),
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanh);

        // Act 1 — Bán hàng dùng 20 điểm: TamTinh = 100,000; Giam = 20,000; Tong = 80,000; Tich = 8; Điểm còn 38
        KetQuaHoanTatBanHang ketQuaBan = thanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-BUG1-POINTS",
            DanhSachMatHang: [new YeuCauDongBanHang(IdThuoc: 1, SoLuong: 2)],
            IdKhachHang: 1,
            NgayBan: ThoiDiemBan,
            SoDiemQuyDoi: 20));

        Assert.Equal("POINTS:20", ketQuaBan.HoaDon.MaChienLuocGiamGia);
        Assert.Equal(8, ketQuaBan.DiemTichLuyNhanDuoc);
        Assert.Equal(38, khachHang.DiemTichLuy);

        // Arrange 2 — QuanTriVien hủy hóa đơn trong vòng 24h
        nguCanh.DatNguoiDungHienTai(1, "admin", "Chủ Nhà Thuốc", VaiTroNguoiDung.QuanTriVien);
        khoHoaDonGia.Setup(kho => kho.LayTheoId(201, null)).Returns(hoaDonDaLuu);
        khoHoaDonGia.Setup(kho => kho.LayTheoId(201, donViCongViecGia.Object)).Returns(hoaDonDaLuu);
        DateTime thoiDiemHuy = ThoiDiemBan.AddHours(2);

        // Act 2
        HoaDon hoaDonDaHuy = thanhToanFacade.HuyHoaDon(201, "Khách đổi ý trả lại hóa đơn", thoiDiemHuy);

        // Assert — Hoàn lại 20 điểm đã tiêu, trừ lại 8 điểm đã cộng: 38 - 8 + 20 = 50
        Assert.Equal(TrangThaiChungTu.DaHuy, hoaDonDaHuy.TrangThai);
        Assert.Equal(50, khachHang.DiemTichLuy);
        khoKhachHangGia.Verify(
            kho => kho.CapNhatDiemVaHang(1, 50, It.IsAny<HangKhachHang>(), thoiDiemHuy, donViCongViecGia.Object),
            Times.Once);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Exactly(2));
    }
}
