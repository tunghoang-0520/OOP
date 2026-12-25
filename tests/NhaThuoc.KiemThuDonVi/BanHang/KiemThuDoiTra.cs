using Moq;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Quản lý Đổi Trả Thuốc (BFD 4.3, BR15):
/// - UT31: BVA biên hạn 7 ngày vs ngày thứ 8, vượt SL đã mua, cộng dồn 2 lần trả,
///         HoanTonVeKho = false (không gọi HoanTonLoThuoc) và Cross-Module LSP qua BoKiemToanChungTu.
/// - UT32: HoanTonVeKho = true (gọi IDichVuKho.HoanTonLoThuoc đúng 1 lần + trừ điểm KH),
///         ACID Fault-Injection Rollback và kiểm soát RBAC tầng Service (ThuKho/DuocSi).
/// </summary>
public sealed class KiemThuDoiTra
{
    [Fact]
    public void UT31_DoiTra_ThucThiBR15Han7NgaySoLuongCongDonVaLspLienPhanHe()
    {
        // Arrange — Hóa đơn gốc lập ngày 20/11/2026 mua 5 hộp lô #10 giá 65,000đ (đã trả trước đó 3 hộp -> còn 2 hộp)
        var ngayHoaDon = new DateTime(2026, 11, 20, 10, 0, 0);
        HoaDon hoaDonGoc = TaoHoaDonHoanTat(id: 100, maHoaDon: "HD-UT31", ngayBan: ngayHoaDon, idKhachHang: null, cacDong: [(1, 10, 5, 65_000m, 45_000m)]);

        var donViCongViecGia = new Mock<IDonViCongViec>(MockBehavior.Strict);
        donViCongViecGia.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViecGia.Setup(donVi => donVi.XacNhanGiaoDich());
        donViCongViecGia.Setup(donVi => donVi.HoanTacGiaoDich());

        var khoDoiTraGia = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraGia.Setup(kho => kho.LayTheoMa(It.IsAny<string>(), donViCongViecGia.Object)).Returns((PhieuDoiTra?)null);
        khoDoiTraGia.Setup(kho => kho.LaySoLuongDaTraTheoHoaDon(100, donViCongViecGia.Object))
            .Returns(new Dictionary<int, int> { [10] = 3 });
        khoDoiTraGia.Setup(kho => kho.ThemMoi(It.IsAny<PhieuDoiTra>(), It.IsAny<IDonViCongViec?>()))
            .Callback<PhieuDoiTra, IDonViCongViec?>((phieu, _) => phieu.GanId(501))
            .Returns(501);

        var khoHoaDonGia = new Mock<IKhoHoaDon>(MockBehavior.Strict);
        khoHoaDonGia.Setup(kho => kho.LayTheoId(100, donViCongViecGia.Object)).Returns(hoaDonGoc);

        var khoKhachHangGia = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        var dichVuKhoGia = new Mock<IDichVuKho>(MockBehavior.Strict);
        dichVuKhoGia.Setup(dichVuKho => dichVuKho.GhiNhanHangLoiChoXuatHuy(
            "PDT-DAY7-OK",
            It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(),
            3,
            new DateTime(2026, 11, 27, 16, 0, 0),
            donViCongViecGia.Object));

        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        trucSuKienGia.Setup(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraHoanTat>()));

        var nguCanhDuocSi = new NguCanhNguoiDungHienTai();
        nguCanhDuocSi.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi);

        var dichVu = new DichVuDoiTra(
            khoDoiTraGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            dichVuKhoGia.Object,
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanhDuocSi);

        // Act & Assert 1 — BVA ngày thứ 8 (28/11/2026 > 20/11 + 7 ngày) -> ném NgoaiLeQuyTacNghiepVu (BR15)
        var yeuCauNgay8 = new YeuCauTaoPhieuDoiTra(
            MaPhieuDoiTra: "PDT-DAY8",
            IdHoaDonGoc: 100,
            LyDo: "Trả quá hạn 7 ngày",
            DanhSachMatHang: [new YeuCauDongDoiTra(1, 10, 1, HoanTonVeKho: false)],
            NgayDoiTra: new DateTime(2026, 11, 28, 9, 0, 0));

        NgoaiLeQuyTacNghiepVu ngoaiLeHetHan = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => dichVu.TaoVaHoanTatDoiTra(yeuCauNgay8));
        Assert.Contains("BR15", ngoaiLeHetHan.Message, StringComparison.OrdinalIgnoreCase);

        // Act & Assert 2 — BVA cộng dồn vượt SL mua (đã trả 3 + xin trả 3 = 6 > 5) -> ném NgoaiLeQuyTacNghiepVu (BR15)
        var yeuCauVuotSl = new YeuCauTaoPhieuDoiTra(
            MaPhieuDoiTra: "PDT-OVER",
            IdHoaDonGoc: 100,
            LyDo: "Trả vượt SL còn lại",
            DanhSachMatHang: [new YeuCauDongDoiTra(1, 10, 3, HoanTonVeKho: false)],
            NgayDoiTra: new DateTime(2026, 11, 27, 15, 0, 0));

        NgoaiLeQuyTacNghiepVu ngoaiLeVuotSl = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => dichVu.TaoVaHoanTatDoiTra(yeuCauVuotSl));
        Assert.Contains("BR15", ngoaiLeVuotSl.Message, StringComparison.OrdinalIgnoreCase);
        donViCongViecGia.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Exactly(2));
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Never);
        khoDoiTraGia.Verify(kho => kho.ThemMoi(It.IsAny<PhieuDoiTra>(), It.IsAny<IDonViCongViec?>()), Times.Never);

        // Act & Assert 3 — BVA đúng biên ngày thứ 7 (27/11/2026) & đúng biên SL còn lại (2 hộp), HoanTonVeKho = false
        var yeuCauBienHopLe = new YeuCauTaoPhieuDoiTra(
            MaPhieuDoiTra: "PDT-DAY7-OK",
            IdHoaDonGoc: 100,
            LyDo: "Trả 2 hộp cuối cùng không nhập kho lại",
            DanhSachMatHang: [new YeuCauDongDoiTra(1, 10, 2, HoanTonVeKho: false)],
            NgayDoiTra: new DateTime(2026, 11, 27, 16, 0, 0));

        KetQuaDoiTra ketQua = dichVu.TaoVaHoanTatDoiTra(yeuCauBienHopLe);
        Assert.Equal(TrangThaiChungTu.HoanTat, ketQua.PhieuDoiTra.TrangThai);
        Assert.Equal(130_000m, ketQua.PhieuDoiTra.TongTienHoan); // 2 * 65,000 = 130,000
        Assert.Equal(0, ketQua.SoLoDaHoanTon);
        dichVuKhoGia.Verify(
            dichVuKho => dichVuKho.HoanTonLoThuoc(It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(), It.IsAny<IDonViCongViec>()),
            Times.Never);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);

        // Act & Assert 4 — Hợp đồng đa hình ChungTuCoSo trên PhieuDoiTra
        ChungTuCoSo chungTuCoSo = ketQua.PhieuDoiTra;
        chungTuCoSo.KiemTraBatBienNghiepVu();
        TomTatSoCaiChungTu soCai = chungTuCoSo.LayTomTatSoCai();
        Assert.Equal("RETURN", soCai.MaLoaiChungTu);
        Assert.Equal(TrangThaiChungTu.HoanTat, soCai.TrangThai);
        Assert.Equal(130_000m, chungTuCoSo.TinhTongTien());
        Assert.Equal(130_000m, soCai.TongTien);
    }

    [Fact]
    public void UT32_DichVuDoiTra_HoanTonLoFefoHoanTacKhiLoiVaThucThiRbac()
    {
        // Arrange 1 — Happy path HoanTonVeKho = true cho khách hàng thành viên KH002 (150 điểm Bac)
        var ngayHoaDon = new DateTime(2026, 11, 22, 10, 0, 0);
        var ngayDoiTra = new DateTime(2026, 11, 25, 11, 0, 0);
        HoaDon hoaDonGoc = TaoHoaDonHoanTat(
            id: 101,
            maHoaDon: "HD-UT32",
            ngayBan: ngayHoaDon,
            idKhachHang: 2,
            cacDong: [(1, 10, 4, 65_000m, 45_000m), (2, 11, 2, 100_000m, 70_000m)]);

        var khachHang = new KhachHang("KH002", "Trần Thị Bình", diemTichLuy: 150, id: 2);

        IReadOnlyList<YeuCauHoanTonLo>? danhSachHoanDaBat = null;
        var dichVuKhoGia = new Mock<IDichVuKho>(MockBehavior.Strict);
        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.HoanTonLoThuoc(It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(), It.IsAny<IDonViCongViec>()))
            .Callback<IReadOnlyList<YeuCauHoanTonLo>, IDonViCongViec>((cacMuc, _) => danhSachHoanDaBat = cacMuc);

        var donViCongViecGia = new Mock<IDonViCongViec>(MockBehavior.Strict);
        donViCongViecGia.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViecGia.Setup(donVi => donVi.XacNhanGiaoDich());

        var khoDoiTraGia = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraGia.Setup(kho => kho.LayTheoMa("PDT-UT32-OK", donViCongViecGia.Object)).Returns((PhieuDoiTra?)null);
        khoDoiTraGia.Setup(kho => kho.LaySoLuongDaTraTheoHoaDon(101, donViCongViecGia.Object)).Returns(new Dictionary<int, int>());
        khoDoiTraGia.Setup(kho => kho.ThemMoi(It.IsAny<PhieuDoiTra>(), It.IsAny<IDonViCongViec?>()))
            .Callback<PhieuDoiTra, IDonViCongViec?>((phieu, _) => phieu.GanId(601))
            .Returns(601);

        var khoHoaDonGia = new Mock<IKhoHoaDon>(MockBehavior.Strict);
        khoHoaDonGia.Setup(kho => kho.LayTheoId(101, donViCongViecGia.Object)).Returns(hoaDonGoc);

        var khoKhachHangGia = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        khoKhachHangGia.Setup(kho => kho.LayTheoId(2, It.IsAny<IDonViCongViec?>())).Returns(khachHang);
        khoKhachHangGia.Setup(kho => kho.CapNhatDiemVaHang(2, 127, HangKhachHang.Bac, ngayDoiTra, It.IsAny<IDonViCongViec?>()));

        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        trucSuKienGia.Setup(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraHoanTat>()));

        var nguCanhDuocSi = new NguCanhNguoiDungHienTai();
        nguCanhDuocSi.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi);

        var dichVu = new DichVuDoiTra(
            khoDoiTraGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            dichVuKhoGia.Object,
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanhDuocSi);

        var yeuCau = new YeuCauTaoPhieuDoiTra(
            MaPhieuDoiTra: "PDT-UT32-OK",
            IdHoaDonGoc: 101,
            LyDo: "Khách đổi 2 hộp lô #10 và 1 hộp lô #11 nguyên tem",
            DanhSachMatHang:
            [
                new YeuCauDongDoiTra(1, 10, 2, HoanTonVeKho: true),
                new YeuCauDongDoiTra(2, 11, 1, HoanTonVeKho: true)
            ],
            NgayDoiTra: ngayDoiTra);

        // Act 1
        KetQuaDoiTra ketQua = dichVu.TaoVaHoanTatDoiTra(yeuCau);

        // Assert 1 — 2*65k + 1*100k = 230,000đ -> trừ 23 điểm (150 -> 127), HoanTonLoThuoc gọi đúng 1 lần với 2 lô
        Assert.Equal(230_000m, ketQua.PhieuDoiTra.TongTienHoan);
        Assert.Equal(23, ketQua.SoDiemDaTru);
        Assert.Equal(2, ketQua.SoLoDaHoanTon);
        Assert.NotNull(danhSachHoanDaBat);
        Assert.Equal(2, danhSachHoanDaBat!.Count);
        Assert.Contains(danhSachHoanDaBat, muc => muc.IdLoThuoc == 10 && muc.SoLuong == 2);
        Assert.Contains(danhSachHoanDaBat, muc => muc.IdLoThuoc == 11 && muc.SoLuong == 1);
        dichVuKhoGia.Verify(dichVuKho => dichVuKho.HoanTonLoThuoc(It.IsAny<IReadOnlyList<YeuCauHoanTonLo>>(), donViCongViecGia.Object), Times.Once);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
        trucSuKienGia.Verify(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraHoanTat>()), Times.Once);

        // Arrange & Act 2 — Fault-Injection Rollback: CapNhatDiemVaHang ném NgoaiLeTruyCapDuLieu sau khi TV1 HoanTonLoThuoc
        var uowRollback = new Mock<IDonViCongViec>(MockBehavior.Strict);
        uowRollback.Setup(donVi => donVi.BatDauGiaoDich());
        uowRollback.Setup(donVi => donVi.HoanTacGiaoDich());

        var khoKhachHangLoi = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        khoKhachHangLoi.Setup(kho => kho.LayTheoId(2, uowRollback.Object)).Returns(new KhachHang("KH002", "Trần Thị Bình", diemTichLuy: 150, id: 2));
        khoKhachHangLoi.Setup(kho => kho.CapNhatDiemVaHang(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<HangKhachHang>(), It.IsAny<DateTime>(), uowRollback.Object))
            .Throws(new NgoaiLeTruyCapDuLieu("Tiêm lỗi SQL lúc trừ điểm đổi trả"));

        var khoDoiTraLoi = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraLoi.Setup(kho => kho.LayTheoMa("PDT-FAULT", uowRollback.Object)).Returns((PhieuDoiTra?)null);
        khoDoiTraLoi.Setup(kho => kho.LaySoLuongDaTraTheoHoaDon(101, uowRollback.Object)).Returns(new Dictionary<int, int>());
        khoDoiTraLoi.Setup(kho => kho.ThemMoi(It.IsAny<PhieuDoiTra>(), uowRollback.Object)).Returns(602);
        khoHoaDonGia.Setup(kho => kho.LayTheoId(101, uowRollback.Object)).Returns(hoaDonGoc);

        var trucSuKienLoi = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        var dichVuLoi = new DichVuDoiTra(
            khoDoiTraLoi.Object, khoHoaDonGia.Object, khoKhachHangLoi.Object, dichVuKhoGia.Object,
            uowRollback.Object, trucSuKienLoi.Object, nguCanhDuocSi);

        Assert.Throws<NgoaiLeTruyCapDuLieu>(() => dichVuLoi.TaoVaHoanTatDoiTra(yeuCau with { MaPhieuDoiTra = "PDT-FAULT" }));
        uowRollback.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
        uowRollback.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Never);
        trucSuKienLoi.Verify(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraHoanTat>()), Times.Never);

        // Act & Assert 3 — RBAC: ThuKho bị chặn lập đổi trả; DuocSi bị chặn hủy phiếu đổi trả
        var nguCanhThuKho = new NguCanhNguoiDungHienTai();
        nguCanhThuKho.DatNguoiDungHienTai(2, "kho01", "Dược sĩ Kho", VaiTroNguoiDung.ThuKho);
        var dichVuThuKho = new DichVuDoiTra(
            khoDoiTraGia.Object, khoHoaDonGia.Object, khoKhachHangGia.Object, dichVuKhoGia.Object,
            donViCongViecGia.Object, trucSuKienGia.Object, nguCanhThuKho);

        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVuThuKho.TaoVaHoanTatDoiTra(yeuCau));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.HuyPhieuDoiTra(601, "Dược sĩ tự hủy"));

        // QuanTriVien hủy phiếu quá 24h -> chặn BR15
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            ketQua.PhieuDoiTra.Huy(VaiTroNguoiDung.QuanTriVien, ngayDoiTra.AddHours(24).AddMinutes(1), "Quá 24 giờ"));
    }

    [Fact]
    public void UT33_DichVuDoiTra_HuyPhieuDoiTra_TruNguocTonDaHoanHoanTacKhiLoiVaBaoVeBienLo()
    {
        // Arrange 1 — Phiếu đổi trả HoanTat có HoanTonVeKho = true (Lô #10, SL 2, giá 65,000đ -> 130,000đ = 13 điểm)
        var ngayDoiTra = new DateTime(2026, 11, 25, 10, 0, 0);
        var thoiDiemHuy = ngayDoiTra.AddHours(2);

        PhieuDoiTra TaoPhieuDoiTraHoanTat(int id, string ma, bool hoanTon)
        {
            var phieu = new PhieuDoiTra(
                maPhieuDoiTra: ma,
                idHoaDonGoc: 101,
                idNguoiLap: 3,
                lyDo: "Khách trả hàng nguyên tem",
                ngayLap: ngayDoiTra,
                idKhachHang: 2,
                id: id,
                ngayTao: ngayDoiTra);
            phieu.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 10, soLuongTra: 2, donGiaHoanLichSu: 65_000m, hoanTonVeKho: hoanTon, thoiDiemHienTai: ngayDoiTra);
            phieu.HoanTat(ngayDoiTra);
            return phieu;
        }

        PhieuDoiTra phieuCoHoanTon = TaoPhieuDoiTraHoanTat(701, "PDT-UT33-RESTOCK", hoanTon: true);
        var khachHang = new KhachHang("KH002", "Trần Thị Bình", diemTichLuy: 127, id: 2);

        IReadOnlyList<YeuCauTruTonLo>? danhSachTruDaBat = null;
        var dichVuKhoGia = new Mock<IDichVuKho>(MockBehavior.Strict);
        dichVuKhoGia
            .Setup(dichVuKho => dichVuKho.TruTonLoCuThe(It.IsAny<IReadOnlyList<YeuCauTruTonLo>>(), thoiDiemHuy, It.IsAny<IDonViCongViec>()))
            .Callback<IReadOnlyList<YeuCauTruTonLo>, DateTime, IDonViCongViec>((cacMuc, _, _) => danhSachTruDaBat = cacMuc);

        var khoDoiTraGia = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraGia.Setup(kho => kho.LayTheoId(701, null)).Returns(phieuCoHoanTon);
        khoDoiTraGia.Setup(kho => kho.CapNhatTrangThai(phieuCoHoanTon, It.IsAny<IDonViCongViec?>()));

        var khoHoaDonGia = new Mock<IKhoHoaDon>(MockBehavior.Strict);
        var khoKhachHangGia = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        khoKhachHangGia.Setup(kho => kho.LayTheoId(2, It.IsAny<IDonViCongViec?>())).Returns(khachHang);
        khoKhachHangGia.Setup(kho => kho.CapNhatDiemVaHang(2, 140, HangKhachHang.Bac, thoiDiemHuy, It.IsAny<IDonViCongViec?>()));

        var donViCongViecGia = new Mock<IDonViCongViec>(MockBehavior.Strict);
        donViCongViecGia.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViecGia.Setup(donVi => donVi.XacNhanGiaoDich());

        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        trucSuKienGia.Setup(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraDaHuy>()));
        var nguCanhAdmin = new NguCanhNguoiDungHienTai();
        nguCanhAdmin.DatNguoiDungHienTai(1, "admin", "Quản trị viên", VaiTroNguoiDung.QuanTriVien);

        var dichVu = new DichVuDoiTra(
            khoDoiTraGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            dichVuKhoGia.Object,
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanhAdmin);

        // Act 1 — QuanTriVien hủy phiếu đổi trả có hoàn kho -> trừ ngược đúng Lô #10 SL 2 + cộng hoàn 13 điểm (127 -> 140)
        PhieuDoiTra phieuDaHuy = dichVu.HuyPhieuDoiTra(701, "Hủy phiếu hoàn nhầm", thoiDiemHuy);

        // Assert 1
        Assert.Equal(TrangThaiChungTu.DaHuy, phieuDaHuy.TrangThai);
        Assert.NotNull(danhSachTruDaBat);
        YeuCauTruTonLo dongTru = Assert.Single(danhSachTruDaBat!);
        Assert.Equal(10, dongTru.IdLoThuoc);
        Assert.Equal(2, dongTru.SoLuong);
        dichVuKhoGia.Verify(
            dichVuKho => dichVuKho.TruTonLoCuThe(It.IsAny<IReadOnlyList<YeuCauTruTonLo>>(), thoiDiemHuy, donViCongViecGia.Object),
            Times.Once);
        donViCongViecGia.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);

        // Act & Assert 2 — Phiếu có HoanTonVeKho = false -> KHÔNG gọi TruTonLoCuThe
        PhieuDoiTra phieuKhongHoanTon = TaoPhieuDoiTraHoanTat(702, "PDT-UT33-NOREST", hoanTon: false);
        var dichVuKhoKhongHoan = new Mock<IDichVuKho>(MockBehavior.Strict);
        var khoDoiTraKhongHoan = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraKhongHoan.Setup(kho => kho.LayTheoId(702, null)).Returns(phieuKhongHoanTon);
        khoDoiTraKhongHoan.Setup(kho => kho.CapNhatTrangThai(phieuKhongHoanTon, It.IsAny<IDonViCongViec?>()));
        var khoKhachHangKhongHoan = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        khoKhachHangKhongHoan.Setup(kho => kho.LayTheoId(2, It.IsAny<IDonViCongViec?>())).Returns(new KhachHang("KH002", "Trần Thị Bình", diemTichLuy: 127, id: 2));
        khoKhachHangKhongHoan.Setup(kho => kho.CapNhatDiemVaHang(2, 140, HangKhachHang.Bac, thoiDiemHuy, It.IsAny<IDonViCongViec?>()));
        var uowKhongHoan = new Mock<IDonViCongViec>(MockBehavior.Strict);
        uowKhongHoan.Setup(donVi => donVi.BatDauGiaoDich());
        uowKhongHoan.Setup(donVi => donVi.XacNhanGiaoDich());

        var dichVuKhongHoan = new DichVuDoiTra(
            khoDoiTraKhongHoan.Object, khoHoaDonGia.Object, khoKhachHangKhongHoan.Object,
            dichVuKhoKhongHoan.Object, uowKhongHoan.Object, trucSuKienGia.Object, nguCanhAdmin);

        PhieuDoiTra phieuDaHuyKhongHoan = dichVuKhongHoan.HuyPhieuDoiTra(702, "Hủy phiếu không hoàn kho", thoiDiemHuy);
        Assert.Equal(TrangThaiChungTu.DaHuy, phieuDaHuyKhongHoan.TrangThai);
        dichVuKhoKhongHoan.Verify(
            dichVuKho => dichVuKho.TruTonLoCuThe(It.IsAny<IReadOnlyList<YeuCauTruTonLo>>(), It.IsAny<DateTime>(), It.IsAny<IDonViCongViec>()),
            Times.Never);

        // Act & Assert 3 — Fault-Injection Rollback khi CapNhatDiemVaHang ném lỗi sau TruTonLoCuThe
        PhieuDoiTra phieuLoi = TaoPhieuDoiTraHoanTat(703, "PDT-UT33-FAULT", hoanTon: true);
        var khoDoiTraLoi = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTraLoi.Setup(kho => kho.LayTheoId(703, null)).Returns(phieuLoi);
        khoDoiTraLoi.Setup(kho => kho.CapNhatTrangThai(phieuLoi, It.IsAny<IDonViCongViec?>()));
        var khoKhachHangLoi = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        khoKhachHangLoi.Setup(kho => kho.LayTheoId(2, It.IsAny<IDonViCongViec?>())).Returns(new KhachHang("KH002", "Trần Thị Bình", diemTichLuy: 127, id: 2));
        khoKhachHangLoi.Setup(kho => kho.CapNhatDiemVaHang(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<HangKhachHang>(), It.IsAny<DateTime>(), It.IsAny<IDonViCongViec?>()))
            .Throws(new NgoaiLeTruyCapDuLieu("Tiêm lỗi SQL lúc cộng lại điểm khi hủy đổi trả"));
        var uowLoi = new Mock<IDonViCongViec>(MockBehavior.Strict);
        uowLoi.Setup(donVi => donVi.BatDauGiaoDich());
        uowLoi.Setup(donVi => donVi.HoanTacGiaoDich());
        var trucSuKienLoi = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);

        var dichVuLoi = new DichVuDoiTra(
            khoDoiTraLoi.Object, khoHoaDonGia.Object, khoKhachHangLoi.Object,
            dichVuKhoGia.Object, uowLoi.Object, trucSuKienLoi.Object, nguCanhAdmin);

        Assert.Throws<NgoaiLeTruyCapDuLieu>(() => dichVuLoi.HuyPhieuDoiTra(703, "Tiêm lỗi rollback", thoiDiemHuy));
        uowLoi.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);
        uowLoi.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Never);
        trucSuKienLoi.Verify(truc => truc.PhatSuKien(It.IsAny<SuKienPhieuDoiTraDaHuy>()), Times.Never);
    }

    [Fact]
    public void TaoVaHoanTatDoiTra_ThuocBaoQuanLanhKhongChoDoiTra_NemNgoaiLeQuyTac()
    {
        DateTime ngayBan = new(2026, 4, 1, 9, 0, 0);
        DateTime ngayDoiTra = new(2026, 4, 3, 10, 0, 0);
        HoaDon hoaDon = TaoHoaDonHoanTat(801, "HD-COLD-01", ngayBan, idKhachHang: null, [(15, 30, 2, 420_000m, 350_000m)]);

        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        donViCongViec.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViec.Setup(donVi => donVi.HoanTacGiaoDich());

        var khoDoiTra = new Mock<IKhoPhieuDoiTra>(MockBehavior.Strict);
        khoDoiTra.Setup(kho => kho.LayTheoMa("PDT-COLD-01", donViCongViec.Object)).Returns((PhieuDoiTra?)null);
        khoDoiTra.Setup(kho => kho.LaySoLuongDaTraTheoHoaDon(801, donViCongViec.Object)).Returns(new Dictionary<int, int>());

        var khoHoaDon = new Mock<IKhoHoaDon>(MockBehavior.Strict);
        khoHoaDon.Setup(kho => kho.LayTheoId(801, donViCongViec.Object)).Returns(hoaDon);

        var truyVanKho = new Mock<IDichVuTruyVanKho>(MockBehavior.Strict);
        truyVanKho.Setup(truyVan => truyVan.LayThongTinThuoc(15)).Returns(new ThongTinTomTatThuocDto(
            IdThuoc: 15,
            MaThuoc: "TH015",
            TenThuoc: "Insulin Mixtard 30/70",
            HoatChat: "Insulin Human",
            DonViTinh: "Hộp 5 bút",
            GiaNiemYet: 420_000m,
            DinhMucTonToiThieu: 10,
            TongTonKhaDung: 20,
            DangHoatDong: true,
            DieuKienBaoQuan: "Bảo quản lạnh 2-8°C",
            DuocPhepDoiTra: false));

        var nguCanhDuocSi = new NguCanhNguoiDungHienTai();
        nguCanhDuocSi.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi);

        var dichVu = new DichVuDoiTra(
            khoDoiTra.Object,
            khoHoaDon.Object,
            new Mock<IKhoKhachHang>(MockBehavior.Strict).Object,
            new Mock<IDichVuKho>(MockBehavior.Strict).Object,
            donViCongViec.Object,
            new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict).Object,
            nguCanhDuocSi,
            truyVanKho.Object);

        var yeuCau = new YeuCauTaoPhieuDoiTra(
            "PDT-COLD-01",
            801,
            "Khách đổi ý",
            [new YeuCauDongDoiTra(15, 30, 1, HoanTonVeKho: true)],
            NgayDoiTra: ngayDoiTra);

        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => dichVu.TaoVaHoanTatDoiTra(yeuCau));
        Assert.Contains("Bảo quản lạnh 2-8°C", ngoaiLe.Message);
    }

    private static HoaDon TaoHoaDonHoanTat(
        int id,
        string maHoaDon,
        DateTime ngayBan,
        int? idKhachHang,
        IReadOnlyList<(int IdThuoc, int IdLoThuoc, int SoLuong, decimal GiaBan, decimal GiaVon)> cacDong)
    {
        var hoaDon = new HoaDon(maHoaDon, ngayBan, idNguoiLap: 3, idKhachHang: idKhachHang, id: id, ngayTao: ngayBan);
        foreach (var dong in cacDong)
        {
            hoaDon.ThemDongChiTiet(dong.IdThuoc, dong.IdLoThuoc, dong.SoLuong, dong.GiaBan, dong.GiaVon, ngayBan);
        }

        hoaDon.HoanTat(0, ngayBan);
        return hoaDon;
    }
}
